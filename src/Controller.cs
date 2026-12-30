using System;

// Turns the wheel to an angle by adjusting the push about 100 times a second.
// Every push goes through here, and Sense() enforces the limits in Settings.cs.
public class Controller
{
    const int StepMs = 8;
    const double NudgeLimit = 0.30, NudgeRate = 0.08;   // FindDirection: hardest push, and how fast it builds up per second

    readonly IWheel wheel;
    readonly Screen screen;
    readonly Action checkStop;

    double force;             // current push, positive is right
    double direction = 1;     // +1 or -1: which way a positive push turns this wheel
    double friction;          // push that overcomes friction, measured by FindDirection
    double integral;          // slowly growing correction
    double target;            // where the wheel should be now
    double speed, lastAngle, lastTime;

    public Controller(IWheel wheel, Screen screen, Action checkStop) { this.wheel = wheel; this.screen = screen; this.checkStop = checkStop; }

    static double Clamp(double value, double limit) { return Math.Max(-limit, Math.Min(limit, value)); }

    void ResetSpeed() { lastAngle = wheel.Angle(); lastTime = wheel.Now(); speed = 0; }

    // Forget earlier moves and treat the current position as the starting point.
    public void StartFromHere() { ResetSpeed(); integral = 0; target = wheel.Angle(); }

    // Reads the angle, updates the smoothed speed and stops the demo if a limit is broken.
    double Sense()
    {
        double angle = wheel.Angle(), now = wheel.Now(), dt = Math.Max(.001, now - lastTime);
        speed += ((angle - lastAngle) / dt - speed) * Math.Min(1, dt / (dt + .01));
        lastAngle = angle; lastTime = now;
        checkStop();
        if (Math.Abs(angle) > Settings.MaxAngle) throw new StopDemo("turned past the angle limit");
        if (Math.Abs(speed) > Settings.MaxSpeed) throw new StopDemo("turning too fast");
        if (Math.Abs(force) > .27 && wheel.QuietMs() > 1500) throw new StopDemo("wheel is not moving");
        return angle;
    }

    // Pushes gently harder until the wheel moves, to learn which way a push turns it and how much friction there is.
    public void FindDirection()
    {
        ResetSpeed();
        double startAngle = wheel.Angle(), startTime = wheel.Now();
        while (true)
        {
            wheel.Wait(StepMs);
            double angle = Sense();
            force = Math.Min(NudgeLimit, (wheel.Now() - startTime) * NudgeRate);
            wheel.Force(force);
            screen.Bar(wheel, force, false);
            if (Math.Abs(angle - startAngle) > 2)
            {
                direction = Math.Sign(angle - startAngle);
                friction = Math.Min(.08, force * .6);
                break;
            }
            if (wheel.Now() - startTime > 7) throw new StopDemo("wheel did not respond to force feedback");
        }
        force = 0;
        wheel.Force(0);
        integral = 0;
        screen.Bar(wheel, force, true);
    }

    // Follows a smooth path (a half cosine: slow, fast, slow) to the angle and returns where the wheel ended up.
    public double TurnTo(Turn turn)
    {
        bool centring = turn.Angle == 0;
        double from = target, size = turn.Angle - from, rate = Math.PI / turn.Seconds;
        double start = wheel.Now(), end = turn.Seconds + turn.Hold, last = start, offCentre = start;
        while (true)
        {
            wheel.Wait(StepMs);
            double angle = Sense(), now = wheel.Now(), t = now - start, dt = now - last;
            last = now;

            // A centring turn gets up to 3 more seconds, until it has been still within 1 degree for 0.3 s.
            if (Math.Abs(turn.Angle - angle) > 1 || Math.Abs(speed) > 5) offCentre = now;
            if (t >= end && (!centring || now - offCentre > .3 || t >= end + 3)) break;

            // The push needed depends on where the path is now, but the wheel can only be
            // compared with where the path was one reaction delay ago.
            bool moving = t < turn.Seconds;
            double phase = Math.PI * Math.Min(1, t / turn.Seconds);
            double delayed = Math.PI * Math.Max(0, Math.Min(1, (t - Settings.ReactionDelay) / turn.Seconds));
            double pathSpeed = moving ? size / 2 * rate * Math.Sin(phase) : 0;
            double pathAcceleration = moving ? size / 2 * rate * rate * Math.Cos(phase) : 0;
            double expectedSpeed = delayed < Math.PI ? size / 2 * rate * Math.Sin(delayed) : 0;
            target = from + size * (1 - Math.Cos(delayed)) / 2;
            double error = target - angle;

            UpdateIntegral(error, dt, moving, centring);
            double push = Settings.PositionGain * error
                        + Settings.SpeedGain * (expectedSpeed - speed)
                        + Settings.AccelerationGain * pathAcceleration
                        + Settings.Drag * pathSpeed
                        + (Math.Abs(pathSpeed) > 3 ? friction * Math.Sign(pathSpeed) : 0)
                        + integral;
            force = Clamp(push, Settings.MaxForce);
            wheel.Force(force * direction);
            screen.Bar(wheel, force, false);
        }
        target = turn.Angle;
        screen.Bar(wheel, force, true);
        return wheel.Angle();
    }

    void UpdateIntegral(double error, double dt, bool moving, bool centring)
    {
        if (centring && !moving)
        {
            // Build up until friction gives way, then let go quickly so the wheel does not overshoot.
            bool close = Math.Abs(error) <= .7;
            if (close || integral * error < 0) integral *= 1 - Math.Min(1, dt * 8);
            if (!close)
            {
                double step = Math.Sign(error) * Math.Min(4, Math.Max(2, Math.Abs(error)));
                integral = Clamp(integral + Settings.CentringIntegral * step * dt, Settings.CentringLimit);
            }
        }
        else if (moving || Math.Abs(error) > 2)
        {
            double gain = moving ? Settings.MovingIntegral : Settings.HoldingIntegral;
            integral = Clamp(integral + gain * error * dt, Settings.IntegralLimit);
        }
        else integral *= 1 - Math.Min(1, dt * 3);
    }

    // Vibrates the wheel and returns how far it moved in total, in degrees.
    public double Vibrate(Vibration vibration)
    {
        double lowest = wheel.Angle(), highest = lowest;
        ResetSpeed();
        int ms = (int)Math.Round(vibration.Seconds * 1000);
        wheel.Vibrate(vibration.Force, (int)Math.Round(1000 / vibration.PerSecond), ms);
        double start = wheel.Now();
        while (wheel.Now() - start < ms / 1000.0)
        {
            wheel.Wait(StepMs);
            double angle = Sense();
            lowest = Math.Min(lowest, angle);
            highest = Math.Max(highest, angle);
        }
        wheel.Stop();
        wheel.Wait(400);
        return highest - lowest;
    }

    // Fades the push out instead of letting go suddenly.
    public void Release()
    {
        double held = force;
        for (int i = 10; i >= 0; i--)
        {
            force = held * i / 10;
            wheel.Force(force * direction);
            wheel.Wait(25);
        }
        force = 0;
        wheel.Stop();
    }
}
