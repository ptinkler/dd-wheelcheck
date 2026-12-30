using System;
using System.Collections.Generic;

// What the demo prints. A quiet screen prints nothing, for simulated runs.
public class Screen
{
    readonly bool quiet;
    int lastFrame = -1;
    public Screen(bool quiet) { this.quiet = quiet; }

    public void Title(string text) { if (!quiet) Console.WriteLine("\n=== " + text + " ==="); }

    // Live position bar, 5 degrees per character, redrawn 20 times a second. The last one stays on screen.
    public void Bar(IWheel wheel, double force, bool last)
    {
        if (quiet) return;
        int frame = (int)(wheel.Now() * 20);
        if (frame == lastFrame && !last) return;
        lastFrame = frame;
        double angle = wheel.Angle();
        var bar = new string('-', 41).ToCharArray();
        bar[20] = '|';
        bar[Math.Max(0, Math.Min(40, 20 + (int)Math.Round(angle / 5)))] = 'O';
        Console.Write("\r  L [" + new string(bar) + "] R   angle " + angle.ToString("+000;-000; 000")
            + "   force " + (Math.Abs(force) * 100).ToString("00") + "%  ");
        if (last) Console.WriteLine();
    }

    public void Results(List<KeyValuePair<bool, string>> results, bool allPassed)
    {
        if (quiet) return;
        Console.WriteLine("\n\n=== RESULTS ===");
        foreach (var result in results) Mark(result.Key, result.Value);
        Console.WriteLine();
        Mark(allPassed, allPassed ? "ALL TESTS PASSED" : "NOT ALL TESTS PASSED");
    }

    static void Mark(bool ok, string text)
    {
        Console.Write("  ");
        Console.ForegroundColor = ok ? ConsoleColor.Green : ConsoleColor.Red;
        Console.Write(ok ? "\u2713" : "X");
        Console.ResetColor();
        Console.WriteLine("  " + text);
    }
}
