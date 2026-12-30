# dd-wheelcheck

A hands-off demo and self-test for the Fanatec Podium DD1 wheel base. The wheel runs through a light show, turns itself to set angles, vibrates, and then lists what passed.

```
=== BIG TURNS ===
  L [--O-----------------|--------------------] R   angle -091   force 02%
  L [--------------------|-----------------O--] R   angle +089   force 01%
  L [--O-----------------|--------------------] R   angle -091   force 01%
  L [--------------------O--------------------] R   angle -001   force 05%

=== RESULTS ===
  ✓  left 90: asked -90, reached -91
  ✓  right 90: asked +90, reached +89
  ...
  ✓  ALL TESTS PASSED
```

## Run it

You need Windows with the Fanatec driver, and the wheel base connected by USB. There is nothing to build or install: PowerShell compiles the C# each time.

1. Set `SteeringRange` in [`Settings.cs`](Settings.cs) to the steering range (SEN) on your base.
2. Close the Fanatec app and games, and centre the wheel.
3. Run the command below. The wheel turns itself up to 90° each way.

```powershell
powershell -ExecutionPolicy Bypass -File demo.ps1
```

| Option | What it does |
| --- | --- |
| *(none)* | the full demo |
| `-Check` | checks the wheel is found, no force |
| `-Leds` | lights and display only, no force |
| `-Sim` | tests the controller on simulated wheels, no hardware needed |

From WSL, use `./demo.sh` with `--check`, `--leds` or `--sim`.

Ctrl+C stops the demo and releases the wheel. It also stops by itself if the wheel turns too far or too fast, does not move when pushed, or loses its connection.

## Change it

Everything worth changing is in [`Settings.cs`](Settings.cs), which has the angles, speeds, vibration, force limit and controller tuning. For example, to make a turn faster, lower its first time:

```csharp
//       name       angle  seconds to get there  seconds to hold
new Turn("left 90", -90,   1.4,                  0.6),
```

Run `-Sim` after changing turns or tuning. It plays the routine on 432 simulated wheels of different weight, friction and strength, and lists any that miss a target.

The light show is `Show()` in [`src/Lights.cs`](src/Lights.cs), and the order of the tests is `Routine()` in [`src/Demo.cs`](src/Demo.cs).

## How it works

| File | Purpose |
| --- | --- |
| `demo.ps1` | compiles the C#, finds the wheel and starts the demo |
| `src/Demo.cs` | the routine and its results |
| `src/Controller.cs` | turns the wheel to an angle |
| `src/RealWheel.cs` | reads the steering angle, sends force feedback |
| `src/SimWheel.cs` | the simulated wheel and its tests |
| `src/Lights.cs` | rim lights and display |
| `src/Screen.cs` | what is printed |
| `SDL2.dll` | force feedback library |

**Turning.** Force feedback can only push, not go to an angle, so the controller reads the angle about 100 times a second and adjusts the push. Each turn follows a smooth path (slow, fast, slow). The push is mostly predicted from the path, by allowing for drag, friction and the wheel's weight, and then corrected by how far off the wheel is. The wheel reacts about 30 ms late, so it is compared with where the path was 30 ms ago.

**Centring.** Friction can hold the wheel a few degrees off centre. The push builds up slowly until the wheel comes free, then drops away so it does not overshoot.

**First push.** The demo starts by pushing gently harder until the wheel moves. That shows which way a push turns it and how much friction there is.

**Vibration.** Movement shrinks with the square of the shaking speed. At 20 shakes per second it can be felt but hardly seen, so the demo uses 10.

**Lights.** The rim is controlled by HID output reports:

| Report | Device | Bytes |
| --- | --- | --- |
| Rev lights | `COL03`, 64 bytes | `FF 01 00`, then 9 colours |
| Flag lights | `COL03`, 64 bytes | `FF 01 01`, then 6 colours |
| Display | `COL01`, 8 bytes | `01 F8 09 01 02`, then 3 characters |

Colours are two bytes each, high byte first, in BGR565. Display characters are one byte with a bit per segment.

## Tested with

A Podium DD1 (base firmware 3.0.4.3) with the Podium F1 rim, on Windows with PowerShell 5.1. Other bases have a different `ProductId`, and rims with other lights may need changes in `src/Lights.cs`.

## Credits

- USB byte formats for the lights and display: [hid-fanatecff](https://github.com/gotzl/hid-fanatecff), a Linux driver for Fanatec wheels.
- Force feedback uses [SDL2](https://www.libsdl.org/). `SDL2.dll` is the unmodified 64-bit file from the [2.32.10 release](https://github.com/libsdl-org/SDL/releases/tag/release-2.32.10), under the [zlib licence](https://www.libsdl.org/license.php).

Not affiliated with Fanatec. [MIT licence](LICENSE).
