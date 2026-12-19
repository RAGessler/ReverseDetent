# Reverse Detent - Thrust Reverse on the Throttle

Puts the C-75 Mercator's thrust reversers on the throttle in Nuclear Option. Below idle there is now a third range: forward, airbrake, reverse. Reverse can also engage by itself on touchdown.

It works on any aircraft with jet thrust reversers. In the base game that is only the C-75; other aircraft are not affected.

## Requirements

- Nuclear Option with BepInEx 5

## Install

Put `ReverseDetent.dll` in `BepInEx/plugins/ReverseDetent/`.

## Use

With the throttle on keys or gamepad buttons:

1. Hold throttle down. It stops at `AIRBRAKE`, as usual.
2. Release, then hold throttle down again to go into reverse. It stays where you let go, and the HUD shows `REV 60%`.
3. Hold throttle up to come back to idle. Release and press again for forward thrust.

Good to know:

- Reverse needs a wheel on the ground. If you make the second press during the flare and keep holding it, reverse starts at touchdown.
- The engines stay at idle until the reversers are open.
- A bounce of under a second keeps reverse on. Anything longer stows it.
- The game's own reverse control still works.

## Multiplayer

Client-side only. Only the player flying needs the mod; the server and other players do not. It sets the same throttle and reverse inputs as the game's own controls, so others should see your reversers open as normal.

This is based on how the game's code works and has not been tested in multiplayer yet. Servers may have their own rules about mods.

## Settings

In `BepInEx/config/ragessler.reversedetent.cfg`, created the first time the mod runs:

| Setting | Default | What it does |
| --- | --- | --- |
| `Enabled` | `true` | Turns the mod on or off |
| `ThrottleInput` | `Buttons` | Set to `Axis` for a physical throttle lever. The bottom of its travel becomes reverse |
| `AutoReverseOnTouchdown` | `false` | Goes to full reverse after touchdown, once the throttle is at idle. `Buttons` only |
| `AutoStowSpeedKmh` | `40` | Automatic reverse switches off below this speed |
| `AllowInFlight` | `false` | Allows the throttle to enter reverse in the air |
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
