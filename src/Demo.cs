using System;
using System.Collections.Generic;
using System.Threading;

// One move of the routine: turn to an angle, then hold it.
public class Turn
{
    public readonly string Name;
    public readonly double Angle, Seconds, Hold;
    public Turn(string name, double angle, double seconds, double hold) { Name = name; Angle = angle; Seconds = seconds; Hold = hold; }
}

public class Vibration
{
    public readonly string Name;
    public readonly double Force, PerSecond, Seconds, PassDegrees;
    public Vibration(string name, double force, double perSecond, double seconds, double passDegrees)
    { Name = name; Force = force; PerSecond = perSecond; Seconds = seconds; PassDegrees = passDegrees; }
}

// Thrown to end the demo early. The wheel is always released on the way out.
public class StopDemo : Exception { public StopDemo(string reason) : base(reason) { } }

// Runs the routine and keeps the results.
public class Demo
{
    readonly IWheel wheel;
    readonly Lights lights;       // null on a simulated wheel
    readonly Screen screen;
    readonly Controller controller;
    public readonly List<string> Failed = new List<string>();
    readonly List<KeyValuePair<bool, string>> results = new List<KeyValuePair<bool, string>>();
    volatile bool stopRequested;

    public Demo(IWheel wheel, Lights lights, Screen screen)
    {
        this.wheel = wheel; this.lights = lights; this.screen = screen;
        controller = new Controller(wheel, screen, CheckStop);
    }

    // Safe to call from another thread, such as the Ctrl+C handler.
    public void RequestStop() { stopRequested = true; }
    void CheckStop() { if (stopRequested) throw new StopDemo("stopped by the user"); }

    void Routine()
    {
        if (lights != null)
        {
            screen.Title("LIGHTS AND DISPLAY");
            lights.Show(ms => { wheel.Wait(ms); CheckStop(); });
            Record(lights.Error == null, "lights and display: " + (lights.Error ?? "all commands accepted"));
        }

        screen.Title("FORCE FEEDBACK");
        controller.FindDirection();
        Record(true, "motor responds to force feedback");
        controller.StartFromHere();
        Run(new Turn("centre", 0, 1.2, 0.8));

        screen.Title("SWEEPS");
        Run(Settings.Sweeps);

        screen.Title("BIG TURNS");
        Run(Settings.BigTurns);

        screen.Title("QUICK MOVES");
        Run(Settings.QuickMoves);
        controller.Release();

        screen.Title("SLOW SHAKE");
        Run(Settings.SlowShake);

        screen.Title("FAST VIBRATION");
        Run(Settings.FastVibration);

        screen.Title("BACK TO CENTRE");
        controller.StartFromHere();
        Run(new Turn("centre", 0, 1.2, 1.0));
        controller.Release();
    }

    void Run(params Turn[] turns)
    {
        foreach (var turn in turns)
        {
            double reached = controller.TurnTo(turn);
            double tolerance = turn.Angle == 0 ? Settings.CentreTolerance : Settings.TurnTolerance;
            Record(Math.Abs(reached - turn.Angle) <= tolerance,
                turn.Name + ": asked " + turn.Angle.ToString("+0;-0;0") + ", reached " + reached.ToString("+0;-0;0"));
        }
    }

    void Run(Vibration vibration)
    {
        double moved = controller.Vibrate(vibration);
        Record(moved >= vibration.PassDegrees, vibration.Name + ": wheel moved " + moved.ToString("0.0") + " degrees");
    }

    void Record(bool ok, string text)
    {
        results.Add(new KeyValuePair<bool, string>(ok, text));
        if (!ok) Failed.Add(text);
    }

    // Returns true if every test passed.
    public bool Play()
    {
        try { Routine(); }
        catch (StopDemo e) { Record(false, "STOPPED: " + e.Message); }
        finally { wheel.Stop(); }
        screen.Results(results, Failed.Count == 0);
        return Failed.Count == 0;
    }

    // ---- Entry points called by demo.ps1. Each returns true on success. ----

    public static bool Real(string sdl, string inputPath, string lightsPath, bool checkOnly)
    {
        try
        {
            using (var wheel = new RealWheel(sdl, inputPath))
            {
                Console.WriteLine("  Device  " + wheel.Name);
                Console.WriteLine("  Time    " + DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
                for (int i = 0; i < 30 && !wheel.Live; i++) Thread.Sleep(100);
                if (!wheel.Live) throw new StopDemo("no steering position yet: turn the wheel a little and run again");
                Console.WriteLine("  Angle   " + wheel.Angle().ToString("0") + " degrees\n");
                if (checkOnly) { Console.WriteLine("Check OK, no force sent"); return true; }
                if (Math.Abs(wheel.Angle()) > 100) throw new StopDemo("centre the wheel by hand first");

                using (var lights = new Lights(inputPath, lightsPath))
                {
                    var demo = new Demo(wheel, lights, new Screen(false));
                    // Handle Ctrl+C ourselves, so the wheel is released before the program ends.
                    Console.CancelKeyPress += (s, e) => { e.Cancel = true; demo.RequestStop(); };
                    for (int i = Settings.Countdown; i > 0; i--)
                    {
                        Console.Write("\r  Starting in " + i + " ");
                        Thread.Sleep(1000);
                        if (demo.stopRequested) return false;
                    }
                    Console.Write("\r                    \r");
                    return demo.Play();
                }
            }
        }
        catch (StopDemo e) { Console.WriteLine("Stopped: " + e.Message); return false; }
    }

    public static bool LightsOnly(string inputPath, string lightsPath)
    {
        try
        {
            using (var lights = new Lights(inputPath, lightsPath))
            {
                lights.Show(Thread.Sleep);
                Thread.Sleep(100);
                Console.WriteLine(lights.Error == null ? "All light commands accepted, no force sent" : "Lights failed: " + lights.Error);
                return lights.Error == null;
            }
        }
        catch (StopDemo e) { Console.WriteLine("Stopped: " + e.Message); return false; }
    }
}
