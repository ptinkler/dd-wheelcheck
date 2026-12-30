// degrees (negative = left), seconds, force 0-1 of base strength
public static class Settings
{
    // must match SEN on the base
    public const double SteeringRange = 1080;

    public const int Countdown = 5;

    // name, angle, seconds to get there, seconds to hold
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

    // name, force, Hz, seconds, min degrees to pass
    // higher Hz = less movement
    public static readonly Vibration SlowShake = new Vibration("slow shake", 0.35, 4, 1.8, 0.3);
    public static readonly Vibration FastVibration = new Vibration("fast vibration", 0.45, 10, 2.5, 0.1);

    public const double TurnTolerance = 10;
    public const double CentreTolerance = 2;

    public const double MaxForce = 0.55;
    public const double MaxAngle = 150;   // stops the demo
    public const double MaxSpeed = 500;   // deg/s, stops the demo

    // Podium DD1
    public const string ProductId = "0006";

    // run -Sim after changing
    public const double PositionGain = 0.010;   // per deg of error
    public const double SpeedGain = 0.0026;   // per deg/s of error
    public const double AccelerationGain = 0.00012;   // inertia
    public const double Drag = 0.0020;   // per deg/s
    public const double ReactionDelay = 0.03;   // seconds

    public const double MovingIntegral = 0.004, HoldingIntegral = 0.025, IntegralLimit = 0.08;
    // higher limit to break friction near centre
    public const double CentringIntegral = 0.025, CentringLimit = 0.20;
}
