# Reverse Detent - Thrust Reverse on the Throttle

Puts the C-75 Mercator's thrust reversers on the throttle in Nuclear Option. Below idle there is now a third range: forward, airbrake, reverse. Reverse can also engage by itself on touchdown.

It works on any aircraft with jet thrust reversers. In the base game that is only the C-75. The [MC-260 Chimera](https://github.com/Aryx3D/Aryx-MC260-Chimera) mod is supported too, but not required. Other aircraft are not affected.

![A C-75 landing: the throttle readout goes from AIRBRAKE to REV 100% at touchdown and the aircraft slows down](docs/demo.webp)

## Requirements

- Nuclear Option with BepInEx 5

## Install

Put `ReverseDetent.dll` in `BepInEx/plugins/ReverseDetent/`.

## Use

With the throttle on keys or gamepad buttons:

1. Hold throttle down. It stops at `AIRBRAKE`, as usual.
2. Release, then hold throttle down again to go into reverse. It stays where you let go, and the HUD shows `REV 60%`.
3. Hold throttle up to come out of reverse and go straight to forward thrust.

Good to know:

- Reverse needs a wheel on the ground. If you make the second press during the flare and keep holding it, reverse starts at touchdown.
- The engines stay at idle until the reversers are open. The HUD throttle follows your lever, so it moves first.
- Bouncing does not cancel reverse. If you leave the ground, it stays on until you throttle up.
- The game's own reverse control still works.

## MC-260 Chimera

If you have Aryx's MC-260 Chimera installed, the throttle works the same way on it. Its reversers differ in a few ways:

- They open with the brake, so the wheel brakes are on while you are in reverse.
- They only open on the ground with the gear down, and not if you are already nearly stopped. The engines stay at idle in that case.
- The flaps are not touched.

Written for Chimera 1.2.7.1. If a later version changes its reversers, support for it switches off and the C-75 keeps working.

## Multiplayer

Client-side only. Only the player flying needs the mod; the server and other players do not. It sets the same throttle and reverse inputs as the game's own controls, so others should see your reversers open as normal.


## Settings

In `BepInEx/config/ragessler.reversedetent.cfg`, created the first time the mod runs:

| Setting | Default | What it does |
| --- | --- | --- |
| `Enabled` | `true` | Turns the mod on or off |
| `ThrottleInput` | `Buttons` | Set to `Axis` for a physical throttle lever. The bottom of its travel becomes reverse |
| `AutoReverseOnTouchdown` | `false` | Goes to full reverse after touchdown, once the throttle is at idle. `Buttons` only |
| `AutoStowSpeedKmh` | `40` | Automatic reverse switches off below this speed |
| `AllowInFlight` | `false` | Allows the throttle to enter reverse in the air. No effect on the Chimera |
| `RampSeconds` | `1` | How long to hold throttle down to reach full reverse. `Buttons` only |
| `AxisReverseZone` | `0.3` | Share of the lever's travel used for reverse. `Axis` only |

`Axis` mode has only been tested in simulation, not with a real throttle. Reports are welcome.

## Build

On Windows, with the game and BepInEx installed:

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

Pass `-Game "D:\path\to\Nuclear Option"` if the game is not in the default Steam folder, and `-Install` to copy the result into the game. No SDK is needed. The script runs the throttle logic tests and builds `bin\ReverseDetent.dll`.

## AI assistance

This mod was written with substantial AI assistance (Claude).

## License

[MIT](LICENSE). Not affiliated with Shockfront Studios.
