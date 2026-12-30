// Everything you are likely to want to change. Edit, save and run again: there is nothing to build.
// Angles are in degrees (negative is left), times in seconds.
// Forces are a fraction of the strength set on the wheel base: 0.55 is 55%.
public static class Settings
{
    // Must match the steering range (SEN) set on the base, or every angle will be wrong.
    public const double SteeringRange = 1080;

    // Seconds between pressing Enter and the wheel starting to move.
    public const int Countdown = 5;

    // ---- The routine -------------------------------------------------------------------
    // Turn(name, angle to turn to, time to get there, time to hold it there)
    // Shorter times are faster. A turn to 0 also waits until the wheel is properly centred.

    public static readonly Turn[] Sweeps =
    {
        new Turn("left 60",  -60, 1.4, 0.8),
        new Turn("right 60",  60, 1.6, 0.6),
        new Turn("centre",     0, 1.1, 0.7),
    };

    public static readonly Turn[] BigTurns =
    {
        new Turn("left 90",  -90, 1.4, 0.6),
        new Turn("right 90",  90, 2.0, 0.6),
        new Turn("left 90",  -90, 2.0, 0.6),
        new Turn("centre",     0, 1.4, 0.8),
    };

    public static readonly Turn[] QuickMoves =
    {
        new Turn("quick left",  -30, 0.8, 0.6),
        new Turn("quick right",  30, 0.8, 0.6),
        new Turn("quick left",  -30, 0.8, 0.6),
        new Turn("quick right",  30, 0.8, 0.6),
        new Turn("quick left",  -30, 0.8, 0.6),
        new Turn("quick right",  30, 0.8, 0.6),
        new Turn("centre",        0, 0.8, 0.8),
    };

    // Vibration(name, force, shakes per second, how long, movement in degrees needed to pass)
    // Faster shaking moves the wheel much less: 20 per second is felt but hardly seen.
    public static readonly Vibration SlowShake = new Vibration("slow shake", 0.35, 4, 1.8, 0.3);
    public static readonly Vibration FastVibration = new Vibration("fast vibration", 0.45, 10, 2.5, 0.1);

    // How close a turn must end to its target to pass.
    public const double TurnTolerance = 10;
    public const double CentreTolerance = 2;

    // ---- Limits ------------------------------------------------------------------------
    // Turns never push harder than MaxForce. Going past MaxAngle or MaxSpeed stops the demo.
    public const double MaxForce = 0.55;
    public const double MaxAngle = 150;
    public const double MaxSpeed = 500;   // degrees per second

    // ---- Wheel base --------------------------------------------------------------------
    // USB product ID. 0006 is the Podium DD1, the only base this has been run on.
    public const string ProductId = "0006";

    // ---- Controller tuning -------------------------------------------------------------
    // Tuned on a DD1 at one strength setting. Run "demo.ps1 -Sim" after changing any of these.
    public const double PositionGain = 0.010;      // push per degree away from the target
    public const double SpeedGain = 0.0026;        // push per degree/second away from the target speed
    public const double AccelerationGain = 0.00012; // extra push to get the wheel's weight moving and to stop it
    public const double Drag = 0.0020;             // push needed per degree/second just to keep turning
    public const double ReactionDelay = 0.03;      // seconds before the wheel responds to a push

    // A slowly growing push that removes the last few degrees of error, and its limit.
    public const double MovingIntegral = 0.004, HoldingIntegral = 0.025, IntegralLimit = 0.08;
    // The same while centring. The higher limit is what frees a wheel held off centre by friction.
    public const double CentringIntegral = 0.025, CentringLimit = 0.20;
}
