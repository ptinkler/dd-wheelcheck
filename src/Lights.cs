using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32.SafeHandles;

// setters store state, background thread sends it (rim can be slow)
public class Lights : IDisposable
{
    // BGR565
    public const int Off = 0, Red = 0x001F, Green = 0x07E0, Blue = 0xF800, Yellow = 0x07FF, Purple = 0xF81F, Cyan = 0xFFE0, White = 0xFFFF;
    const int RevCount = 9, FlagCount = 6;
    static readonly int[] RevColours = { Green, Green, Green, Red, Red, Red, Blue, Blue, Blue };

    // 7-segment bits: 1 top, 2 top right, 4 bottom right, 8 bottom, 16 bottom left, 32 top left, 64 middle
    static readonly byte[] Digits = { 63, 6, 91, 79, 102, 109, 125, 7, 127, 111 };
    const byte LetterD = 94, LetterI = 6;

    const int RevReport = 0, FlagReport = 1, DisplayReport = 2;
    readonly FileStream displayStream, lightStream;
    readonly byte[][] wanted = new byte[3][], sent = new byte[3][];
    readonly object locker = new object();
    readonly Thread sender;
    volatile bool closing;
    public volatile string Error;   // null = ok

    public Lights(string inputPath, string lightsPath)
    {
        displayStream = Open(inputPath);
        lightStream = Open(lightsPath);
        sender = new Thread(SendLoop) { IsBackground = true };
        sender.Start();
    }

    static FileStream Open(string path)
    {
        var handle = CreateFileW(path, 0xC0000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);   // read/write, shared
        if (handle.IsInvalid) throw new StopDemo("cannot open the rim lights");
        return new FileStream(handle, FileAccess.Write, 1);
    }

    void SendLoop()
    {
        try
        {
            while (true)
            {
                bool last = closing;
                for (int i = 0; i < wanted.Length; i++)
                {
                    byte[] report;
                    lock (locker) report = wanted[i];
                    if (report == null || report == sent[i]) continue;
                    var stream = i == DisplayReport ? displayStream : lightStream;
                    stream.Write(report, 0, report.Length);
                    stream.Flush();
                    sent[i] = report;
                }
                if (last) return;
                Thread.Sleep(15);
            }
        }
        catch (Exception e) { Error = e.Message; }
    }

    // FF 01 <0 rev, 1 flags>, 2 bytes per light
    void SetColours(int report, int[] colours)
    {
        var bytes = new byte[64];
        bytes[0] = 0xFF; bytes[1] = 1; bytes[2] = (byte)report;
        for (int i = 0; i < colours.Length; i++)
        {
            bytes[3 + 2 * i] = (byte)(colours[i] >> 8);
            bytes[4 + 2 * i] = (byte)colours[i];
        }
        lock (locker) wanted[report] = bytes;
    }

    static int[] Repeat(int colour, int count) { var a = new int[count]; for (int i = 0; i < count; i++) a[i] = colour; return a; }

    public void Rev(int[] colours) { SetColours(RevReport, colours); }
    public void Flags(int colour) { SetColours(FlagReport, Repeat(colour, FlagCount)); }
    public void All(int colour) { Rev(Repeat(colour, RevCount)); Flags(colour); }

    public void RevLevel(int count)
    {
        var colours = new int[RevCount];
        Array.Copy(RevColours, colours, count);
        Rev(colours);
    }

    // 01 F8 09 01 02, 1 byte per character
    void Display(byte left, byte middle, byte right) { lock (locker) wanted[DisplayReport] = new byte[] { 1, 0xF8, 9, 1, 2, left, middle, right }; }
    void DisplayDigit(int digit) { Display(0, 0, Digits[digit]); }

    public void Clear() { All(Off); Display(0, 0, 0); }

    public void Dispose()
    {
        Clear();
        closing = true;
        sender.Join(1000);
        displayStream.Dispose();
        lightStream.Dispose();
    }

    // wait may throw to stop early
    public void Show(Action<int> wait)
    {
        Flags(Off);
        for (int i = 0; i <= 9; i++) { RevLevel(i); Display(Digits[i], Digits[i], Digits[i]); wait(140); }

        for (int i = 0; i < 8; i++) { All(i % 2 == 0 ? Blue : Off); wait(90); }

        Display(LetterD, LetterD, LetterI);
        foreach (int colour in new[] { Red, Yellow, Green, Cyan, Blue, Purple, White }) { All(colour); wait(330); }

        Flags(Off);
        foreach (int colour in new[] { Red, Green, Blue })
            for (int i = 0; i < 2 * RevCount; i++)
            {
                var lit = new int[RevCount];
                int position = i < RevCount ? i : 2 * RevCount - 1 - i;
                lit[position] = colour;
                if (position > 0) lit[position - 1] = colour;
                Rev(lit);
                wait(35);
            }

        All(Off);
        for (int i = 1; i <= 5; i++)
        {
            var lit = new int[RevCount];
            for (int k = 5 - i; k <= 3 + i; k++) lit[k] = Red;
            Rev(lit);
            DisplayDigit(6 - i);
            wait(450);
        }
        All(Green);
        DisplayDigit(0);
        wait(700);
        Clear();
    }

    [DllImport("kernel32", SetLastError = true, CharSet = CharSet.Unicode)]
    static extern SafeFileHandle CreateFileW(string path, uint access, uint share, IntPtr security, uint disposition, uint flags, IntPtr template);
}
