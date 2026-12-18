# A Place for Every Potion VR

![A Place for Every Potion in VR: a glowing bottle held in the hand, with the belt and shelves around it](docs/scrreenshot.jpg)

A VR mod for **A Place for Every Potion** (Steam app 5189500). It runs the game in a PC VR headset through OpenXR,
using [MelonLoader](https://github.com/LavaGang/MelonLoader).

> **Unofficial mod.** It is not made or supported by the game's developer. Report problems here, not to them.
> Work in progress: the game is playable seated or standing with controllers. Open items and the technical details
> are in **[TODO.md](TODO.md)**.

![Quest 2 controllers with the button layout](docs/controls-quest2.svg)

## Features

- Stereo rendering and 6DoF head tracking: the headset decides where the hero looks, walks and picks up.
- Smooth locomotion with snap turn (default) or smooth turn. Menus are world-locked panels you can look around.
- Both hands have a laser for menus and for reaching things at a distance.
- **Potion belt:** bottles you carry hang at your waist. Take one out with either hand, pour by tilting one bottle
  over another, shelve, throw or hang it back.
- **Physical grabbing:** close an empty hand on a bottle and it is in your hand. Hand outlines show what each grip
  would take.
- Every change goes through the game's own actions, so reach, capacity and essence rules apply, and the co-op mod
  sees the same events.
- A **VR** entry in the main and pause menu for the settings worth changing while playing.

## Controls

The full button mapping for Quest and Index controllers, and the hand gestures, are in **[CONTROLS.md](CONTROLS.md)**.
In short (right-handed):

- Left stick: move, click to sprint. Right stick: turn (left/right), undo (down).
- Either trigger: interact where that hand's laser points, click in menus. Trigger on a bottle: set it down or shelve it.
- Either grip: grab into that hand; let go to drop, shelve or hang the bottle back on the belt.
- X / Y: previous / next bottle. A: jump, B: duck (toggle; cancel in menus), menu: pause.
- Tap the right stick click: skills board. Hold it 1 s (stick centred): recenter.

## Requirements

- The Steam version of the game, on Windows or on Linux with Proton.
- A PC VR headset and an **OpenXR runtime**: SteamVR, WiVRn, Monado, Virtual Desktop, Oculus/Meta, WMR, ...
- MelonLoader **0.7.x** (tested with 0.7.3).

## Installation

1. **Install MelonLoader 0.7.x** into the game folder: run `MelonLoader.Installer.exe` from the
   [MelonLoader releases](https://github.com/LavaGang/MelonLoader/releases), select `A Place for Every Potion.exe`,
   pick 0.7.3 (or a newer 0.7.x). Start the game once, then close it.
2. **Install Unity's OpenXR plugin** into the game. It is not bundled with this mod (Unity Companion License):

   ```sh
   tools/install-openxr.sh "/path/to/A Place for Every Potion"
   ```

   The manual steps are in [TODO.md](TODO.md#installation-details).
3. **Install the mod:** put `PotionVR.dll` into `<game>/Mods/`.
4. Start your OpenXR runtime, then the game.

### Linux / Proton

Set the game's Steam launch options to

```
WINEDLLOVERRIDES="version=n,b" %command% -force-d3d11
```

Runtimes that talk over a socket (WiVRn, Monado) also need their socket exposed to Steam's container, for example
`PRESSURE_VESSEL_FILESYSTEMS_RW=$XDG_RUNTIME_DIR/wivrn/comp_ipc` in front of the launch options. See
[TODO.md](TODO.md#linux--proton-notes).

## Settings

Most settings can be changed in the game: **VR** in the main menu or the pause menu. The file is
`<game>/UserData/MelonPreferences.cfg`, section `[PotionVR]`, and it is re-read while the game runs, so a saved change
applies within about a second. Only `Enabled` and `Runtime` need a restart. The full list is in
[TODO.md](TODO.md#settings). The most used ones:

| Key | Default | Meaning |
|---|---|---|
| `HandMode` | `"belt"` | `belt`: bottles at the waist, taken out with either hand. `row`: the bottle row follows the left hand. |
| `LeftHanded` | `false` | Swap the controller roles. |
| `SnapTurn` | `true` | Turn in steps (`true`) or smoothly (`false`). |
| `DuckToggle` | `true` | Press B to duck, press again to stand up. |
| `DesktopView` | `"mirror"` | What the monitor shows: `mirror`, `spectator` (experimental), `off`. |
| `DebugInput` | `false` | Log the controller input for bug reports. |

## Troubleshooting

- **The game runs flat:** the OpenXR plugin is missing (step 2 above). The log says `OpenXR plugin not installed`.
- **Bug report:** set `DebugInput = true` in the cfg, play the moment that goes wrong, and send
  `<game>/MelonLoader/Latest.log`. The log's `[PotionVR]` lines are the mod's; `settings reloaded` lines confirm
  each saved change.
- **Monitor is black under Proton:** keep `DesktopView = mirror`; details in [TODO.md](TODO.md#settings).

More on the log, the command-line flags and the test scripts is in [TODO.md](TODO.md#debugging) and
[TODO.md](TODO.md#testing-without-a-headset).

## Building from source

```sh
dotnet build -c Release
```

Needs the .NET SDK (6 or newer) and the game with MelonLoader installed and started once. The build copies
`PotionVR.dll` into `<game>/Mods`. Details are in [TODO.md](TODO.md#building-from-source).

## Known issues and TODO

Open items, known limits, the co-op mod compatibility and the technical reference are in **[TODO.md](TODO.md)**.

## License

[MIT](LICENSE). Unity's OpenXR plugin is not part of this mod; it is fetched from Unity under its own license.
