using System;
using System.Collections.Generic;

// A simulated wheel with weight, friction, drag and a 20 ms delay, for testing the controller without hardware.
// Friction and drag are relative to the motor's torque, like the forces in Settings.cs.
public class SimWheel : IWheel
{
    const double Step = .001, DegreesPerRadian = 57.3;
    readonly double torque, inertia, friction, drag, direction;
    readonly Queue<double> delay = new Queue<double>();
    double time, angle, speed, force, lastMoved;
    double shakeForce, shakePeriod, shakeEnd;

    public SimWheel(double torque, double inertia, double friction, double drag, double angle, double direction)
    {
        this.torque = torque; this.inertia = inertia; this.friction = friction * torque; this.drag = drag * torque;
        this.angle = angle; this.direction = direction;
        for (int i = 0; i < 20; i++) delay.Enqueue(0);
    }

    public double Now() { return time; }
    public double Angle() { return Math.Round(angle * 60) / 60; }
    public double QuietMs() { return (time - lastMoved) * 1000; }
    public void Force(double value) { force = value; }
    public void Vibrate(double value, int periodMs, int ms) { force = 0; shakeForce = value; shakePeriod = periodMs / 1000.0; shakeEnd = time + ms / 1000.0; }
    public void Stop() { force = 0; shakeEnd = 0; }

    public void Wait(int ms)
    {
        for (int i = 0; i < ms; i++)
        {
            delay.Enqueue(force);
            double push = delay.Dequeue();
            if (time < shakeEnd) push += shakeForce * Math.Cos(2 * Math.PI * time / shakePeriod);
            double motor = push * direction * torque;

            bool still = Math.Abs(speed) < .5;
            if (still && Math.Abs(motor) < friction) speed = 0;
            else
            {
                double sign = still ? Math.Sign(motor) : Math.Sign(speed);
                double next = speed + (motor - sign * friction * .8 - speed * drag) / inertia * DegreesPerRadian * Step;
                speed = speed * next < 0 ? 0 : next;
            }
            angle += speed * Step;
            if (speed != 0) lastMoved = time;
            time += Step;
        }
    }

    // Runs the whole demo on many different wheels. Returns true if all of them pass and a dead motor does not.
    public static bool TestAll()
    {
        int count = 0, failed = 0;
        foreach (double torque in new[] { 2.0, 2.8, 4, 8 })
        foreach (double inertia in new[] { .03, .05, .08 })
        foreach (double friction in new[] { .05, .08, .11, .14 })
        foreach (double drag in new[] { .001, .002, .003 })
        foreach (var start in new[] { new[] { -40.0, 1 }, new[] { -40.0, -1 }, new[] { 5.0, 1 } })   // angle, direction
        {
            count++;
            var demo = new Demo(new SimWheel(torque, inertia, friction, drag, start[0], start[1]), null, new Screen(true));
            if (demo.Play()) continue;
            failed++;
            Console.WriteLine("torque " + torque + ", inertia " + inertia + ", friction " + friction + ", drag " + drag
                + ", start " + start[0] + ": " + string.Join("; ", demo.Failed));
        }
        Console.WriteLine("simulated wheels: " + count + ", failed: " + failed);

        var dead = new Demo(new SimWheel(0, .05, .1, .002, 5, 1), null, new Screen(true));
        bool caught = !dead.Play();
        Console.WriteLine("dead motor reported as failed: " + caught);
        return failed == 0 && caught;
    }
}
