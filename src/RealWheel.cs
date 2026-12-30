using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32.SafeHandles;

// A wheel, real or simulated. Angles in degrees, force from -1 to 1 of the strength set on the base.
public interface IWheel
{
    double Now();                 // seconds
    void Wait(int ms);
    double Angle();
    double QuietMs();             // time since the wheel last reported a position
    void Force(double force);     // steady push, until changed
    void Vibrate(double force, int periodMs, int ms);
    void Stop();                  // no force at all
}

// The angle is read straight from the wheel's USB (HID) reports; force feedback goes through SDL2.
public class RealWheel : IWheel, IDisposable
{
    readonly Stopwatch clock = Stopwatch.StartNew();
    volatile int position = -1;   // 0 to 65535, or -1 before the first report
    volatile bool disconnected;
    long lastReport;
    IntPtr haptic;
    int pushEffect = -1;
    public string Name;

    public RealWheel(string sdlPath, string inputPath)
    {
        timeBeginPeriod(1);       // makes Thread.Sleep accurate to about 1 ms
        StartReading(inputPath);
        OpenForceFeedback(sdlPath);
    }

    void StartReading(string path)
    {
        var handle = CreateFileW(path, 0x80000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);   // read only, shared
        IntPtr description;
        if (handle.IsInvalid || !HidD_GetPreparsedData(handle, out description)) throw new StopDemo("cannot read the wheel's position");
        var caps = new byte[64];
        HidP_GetCaps(description, caps);
        int reportLength = BitConverter.ToUInt16(caps, 4);
        var stream = new FileStream(handle, FileAccess.Read, 1);
        new Thread(() =>
        {
            try
            {
                var report = new byte[reportLength];
                int length;
                while ((length = stream.Read(report, 0, reportLength)) > 0)
                {
                    uint value;
                    if (HidP_GetUsageValue(0, 1, 0, 0x30, out value, description, report, (uint)length) != 0x110000) continue;   // X axis
                    position = (int)value;
                    Interlocked.Exchange(ref lastReport, clock.ElapsedMilliseconds);
                }
            }
            catch { }
            disconnected = true;
        }) { IsBackground = true }.Start();
    }

    void OpenForceFeedback(string sdlPath)
    {
        if (LoadLibrary(sdlPath) == IntPtr.Zero) throw new StopDemo("cannot load SDL2.dll");
        if (SDL_Init(0x1000) != 0) throw SdlError("force feedback");
        for (int i = 0; i < SDL_NumHaptics() && haptic == IntPtr.Zero; i++)
        {
            string name = Marshal.PtrToStringAnsi(SDL_HapticName(i)) ?? "";
            if (!name.ToUpper().Contains("FANATEC")) continue;
            IntPtr device = SDL_HapticOpen(i);
            if (device == IntPtr.Zero) continue;
            if ((SDL_HapticQuery(device) & 3) == 3) { haptic = device; Name = name; }   // steady push and sine wave
            else SDL_HapticClose(device);
        }
        if (haptic == IntPtr.Zero) throw new StopDemo("cannot open force feedback (close the Fanatec app and joy.cpl)");
    }

    public bool Live { get { return position >= 0 && !disconnected; } }
    public double Now() { return clock.Elapsed.TotalSeconds; }
    public void Wait(int ms) { Thread.Sleep(ms); }
    public double QuietMs() { return clock.ElapsedMilliseconds - Interlocked.Read(ref lastReport); }

    public double Angle()
    {
        if (!Live) throw new StopDemo("lost contact with the wheel");
        return (position - 32768) / 65536.0 * Settings.SteeringRange;
    }

    // The byte positions below are those of SDL_HapticConstant and SDL_HapticPeriodic.
    static byte[] NewEffect(int type, int ms)
    {
        var effect = new byte[128];
        Put(effect, 0, type, 2);
        effect[4] = 1;             // direction given as x, y, z
        Put(effect, 8, 1, 4);      // x
        Put(effect, 20, ms, 4);
        return effect;
    }

    static void Put(byte[] bytes, int offset, int value, int size) { for (int i = 0; i < size; i++) bytes[offset + i] = (byte)(value >> (8 * i)); }

    int Start(byte[] effect, string what)
    {
        int id = SDL_HapticNewEffect(haptic, effect);
        if (id < 0 || SDL_HapticRunEffect(haptic, id, 1) != 0) throw SdlError(what);
        return id;
    }

    public void Force(double force)
    {
        var effect = NewEffect(1, 60000);                     // SDL_HAPTIC_CONSTANT
        Put(effect, 30, (int)(force * 32767), 2);
        if (pushEffect < 0) pushEffect = Start(effect, "force feedback");
        else if (SDL_HapticUpdateEffect(haptic, pushEffect, effect) != 0) throw SdlError("force feedback");
    }

    public void Vibrate(double force, int periodMs, int ms)
    {
        Stop();
        var effect = NewEffect(2, ms);                        // SDL_HAPTIC_SINE
        Put(effect, 30, periodMs, 2);
        Put(effect, 32, (int)(force * 32767), 2);
        Put(effect, 36, 9000, 2);                             // start at the peak, so the wheel shakes around where it is
        Start(effect, "vibration");
    }

    public void Stop()
    {
        if (haptic == IntPtr.Zero) return;
        SDL_HapticStopAll(haptic);
        if (pushEffect >= 0) { SDL_HapticDestroyEffect(haptic, pushEffect); pushEffect = -1; }
    }

    public void Dispose()
    {
        Stop();
        if (haptic != IntPtr.Zero) SDL_HapticClose(haptic);
        haptic = IntPtr.Zero;
        SDL_Quit();
    }

    static StopDemo SdlError(string what) { return new StopDemo(what + ": " + Marshal.PtrToStringAnsi(SDL_GetError())); }

    // ---- Windows ----
    [DllImport("kernel32", SetLastError = true, CharSet = CharSet.Unicode)] static extern IntPtr LoadLibrary(string path);
    [DllImport("kernel32", SetLastError = true, CharSet = CharSet.Unicode)]
    static extern SafeFileHandle CreateFileW(string path, uint access, uint share, IntPtr security, uint disposition, uint flags, IntPtr template);
    [DllImport("winmm")] static extern int timeBeginPeriod(int ms);
    [DllImport("hid")] static extern bool HidD_GetPreparsedData(SafeFileHandle device, out IntPtr description);
    [DllImport("hid")] static extern int HidP_GetCaps(IntPtr description, byte[] caps);
    [DllImport("hid")]
    static extern int HidP_GetUsageValue(int type, ushort page, ushort link, ushort usage, out uint value, IntPtr description, byte[] report, uint length);

    // ---- SDL2 ----
    const string Sdl = "SDL2.dll";
    const CallingConvention Cdecl = CallingConvention.Cdecl;
    [DllImport(Sdl, CallingConvention = Cdecl)] static extern int SDL_Init(uint flags);
    [DllImport(Sdl, CallingConvention = Cdecl)] static extern void SDL_Quit();
    [DllImport(Sdl, CallingConvention = Cdecl)] static extern IntPtr SDL_GetError();
    [DllImport(Sdl, CallingConvention = Cdecl)] static extern int SDL_NumHaptics();
    [DllImport(Sdl, CallingConvention = Cdecl)] static extern IntPtr SDL_HapticName(int index);
    [DllImport(Sdl, CallingConvention = Cdecl)] static extern IntPtr SDL_HapticOpen(int index);
    [DllImport(Sdl, CallingConvention = Cdecl)] static extern uint SDL_HapticQuery(IntPtr haptic);
    [DllImport(Sdl, CallingConvention = Cdecl)] static extern int SDL_HapticNewEffect(IntPtr haptic, byte[] effect);
    [DllImport(Sdl, CallingConvention = Cdecl)] static extern int SDL_HapticUpdateEffect(IntPtr haptic, int id, byte[] effect);
    [DllImport(Sdl, CallingConvention = Cdecl)] static extern int SDL_HapticRunEffect(IntPtr haptic, int id, uint times);
    [DllImport(Sdl, CallingConvention = Cdecl)] static extern int SDL_HapticStopAll(IntPtr haptic);
    [DllImport(Sdl, CallingConvention = Cdecl)] static extern void SDL_HapticDestroyEffect(IntPtr haptic, int id);
    [DllImport(Sdl, CallingConvention = Cdecl)] static extern void SDL_HapticClose(IntPtr haptic);
}
