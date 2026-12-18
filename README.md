# A Place for Every Potion VR

A VR mod for **A Place for Every Potion** (Steam app 5189500). It runs the game in a PC VR headset
through OpenXR, using [MelonLoader](https://github.com/LavaGang/MelonLoader).

> **Unofficial mod.** It is not made or supported by the game's developer. Report problems here, not to them.
> Work in progress: the game is playable seated or standing with controllers, but hands and motion controls are
> not done yet.

## What it does

**Done (Tier 1):**

- Stereo rendering in the headset through OpenXR.
- 6DoF head tracking. In the lab the headset decides where the hero looks: walking direction, the aim ray and
  what you pick up follow your head.
- Smooth locomotion on the stick, with snap turn (default) or smooth turn.
- Every game action on the VR controllers. The controllers drive a virtual gamepad, so the game's own gamepad
  bindings do the work and no game logic is changed.
- Menus and the HUD are moved into the 3D view (screen-space overlays never reach the headset). Menus are
  world-locked: you can look around them; the HUD stays in view during gameplay.
- No head bob, no landing bounce, no zoom (all of them move or warp the view without you moving).
- Recenter: hold the right stick click for one second, or use your runtime's recenter.
- URP post-processing is switched off on the game's cameras, because it renders black under OpenXR in this
  build. The scene loses bloom and colour grading.

**Done (Tier 2):**

- Laser pointer for the world-locked menus (point with the right controller, click with the trigger).
- Aiming with the right controller: grabbing, shelving and pouring at a distance follow where the controller
  points, walking still follows your head.
- **The potion belt** (default, `HandMode = belt`): the bottles you carry hang at your waist. Take one out with
  either hand by closing the grip on it, let go to hang it back.
  - Tilt a bottle over the bottle in your other hand to pour into it (the game's own pour: only the same essence,
    or into an empty bottle; a refused pour gives a double buzz).
  - Tilt a bottle towards a vat or a shelved bottle to pour there.
  - Let go of a bottle next to a free shelf slot to shelve it; let go during a fast swing to throw it.
  - Close an empty hand on a bottle in the world (a shelf, the floor, the pile) to grab it.
  - Duck (hold the right stick down) to reach the floor without bending down.
- With `HandMode = row` the game's bottle row follows the left hand instead, as before: tilt the left hand to
  pour, flick it to throw.
- Haptics: aim on a new target, a bottle entering or leaving the hand, snap turn, menu clicks, pours.

Every change to the game goes through the game's own actions (grab, shelve, select, raise, pour, drop), so reach,
capacity and essence rules apply, and the co-op mod sees the same events as with a gamepad.

## Controls

Right-handed layout; with `LeftHanded = true` the two hands swap roles.

| VR controller | In the lab | In menus | Game action (gamepad binding) |
|---|---|---|---|
| Left stick | Move | Navigate | Move (left stick) / Navigate |
| Left stick click | Sprint | – | Sprint (left stick press) |
| Right stick left/right | Turn (snap 30° or smooth) | Navigate | – (VR turn) / Navigate (right stick) |
| Right stick up | Next bottle (one step per push; belt mode: a fallback) | Navigate | PotionSelectNext (right shoulder) |
| Right stick down | Belt mode: duck while held (view, hands and belt go down 0.7 m; also when the stick clicks). Row mode: previous bottle | Navigate | – (VR only) / PotionSelectPrevious (left shoulder) |
| Right stick click, hold 1 s with the stick centred | Recenter (a click while the stick is pushed, e.g. ducking, never recenters) | Recenter | – (VR only) |
| Right trigger | Grab / place | – | Interact (West) |
| Right grip (analog) | Belt mode: hold a bottle (see below). Row mode: raise / pour | – | – / PotionConfirm (right trigger) |
| Left grip | Belt mode: hold a bottle. Row mode: hold, swing and let go to throw | – | – (VR only) |
| A | Jump | Submit | Jump / Submit (South) |
| B | Drop | Cancel / back | Drop / Cancel (East) |
| X | Undo | – | Undo (North) |
| Y | Skills board | – | SkillsBoard (Select) |
| Menu button (either hand) | Pause | Pause / resume | Pause (Start) |

**Hands and the belt (belt mode):**

| Gesture | Effect |
|---|---|
| Close the grip on a belt bottle | That hand holds it (it becomes the game's selected bottle). |
| Open the grip | The bottle hangs back on the belt. |
| Open the grip next to a free shelf slot | The bottle is shelved there. |
| Open the grip during a fast swing (> 1.8 m/s) | The bottle is thrown with the hand's velocity. |
| Tilt a held bottle (> 100°) over the other hand's bottle | Pour into it; straighten to stop. |
| Tilt a held bottle towards a vat or a shelved bottle | Pour there (aimed with that hand). |
| Close an empty hand on a bottle in the world | Grab it (the game checks reach and room). |
| Hold the right stick down | Duck: reach the floor without bending. Release to stand up. |

The belt follows your body, not your gaze: it turns with you once your head turns more than 30° away.
Apron rows (once unlocked in the game) hang below the hand row; apron bottles can be taken out and looked at, but
pouring and shelving work with the hand row only.

The game's Zoom (left trigger) is not mapped and is disabled in VR. Sticks have a radial deadzone of 0.15.
Snap turn and bottle selection fire once per push and re-arm when the stick returns near the centre.

## Requirements

- The Steam version of the game, on Windows or on Linux with Proton.
- A PC VR headset and an **OpenXR runtime**: SteamVR, WiVRn, Monado, Virtual Desktop, Oculus/Meta, WMR, …
  The mod uses whichever runtime is set as the system's active OpenXR runtime.
- MelonLoader **0.7.x** (tested with 0.7.3).

## Installation

1. **Install MelonLoader 0.7.x** into the game folder: download `MelonLoader.Installer.exe` from the
   [MelonLoader releases](https://github.com/LavaGang/MelonLoader/releases), select
   `A Place for Every Potion.exe`, pick version 0.7.3 (or newer 0.7.x). Start the game once and let MelonLoader set
   itself up, then close it. (On Linux, see the Proton notes below first.)

2. **Install Unity's OpenXR plugin into the game.** The game ships without it, and it is not bundled with this mod
   (Unity Companion License). Either run

   ```sh
   tools/install-openxr.sh "/path/to/A Place for Every Potion"
   ```

   (it downloads `com.unity.xr.openxr` 1.18.1 from Unity's public package registry and copies the files), or do it
   by hand: download `https://download.packages.unity.com/com.unity.xr.openxr/-/com.unity.xr.openxr-1.18.1.tgz`,
   unpack it, and copy, inside the game folder (`<game>` = the folder with `A Place for Every Potion.exe`):

   | From the package | To |
   |---|---|
   | `package/Runtime/windows/x64/UnityOpenXR.dll` | `<game>/A Place for Every Potion_Data/Plugins/x86_64/` |
   | `package/RuntimeLoaders/windows/x64/openxr_loader.dll` | `<game>/A Place for Every Potion_Data/Plugins/x86_64/` |
   | `package/Runtime/UnitySubsystemsManifest.json` | `<game>/A Place for Every Potion_Data/UnitySubsystems/UnityOpenXR/` |
   | `package/Runtime/MockRuntime/windows/x64/*.dll` (optional, for testing) | `<game>/PotionVR/MockRuntime/` |

   Without these files the mod logs `OpenXR plugin not installed (...) missing` and the game runs flat.

3. **Install the mod:** put `PotionVR.dll` into `<game>/Mods/`.

4. Start your OpenXR runtime, then the game.

### Linux / Proton notes

- Set the game's Steam launch options to

  ```
  WINEDLLOVERRIDES="version=n,b" %command% -force-d3d11
  ```

  `version=n,b` lets MelonLoader's proxy DLL load under Wine; `-force-d3d11` selects the renderer that the OpenXR
  path is tested with.
- Proton bridges OpenXR to the native Linux runtime. Runtimes that talk over a socket (WiVRn, Monado) need that
  socket visible inside Steam's runtime container, e.g. add
  `PRESSURE_VESSEL_FILESYSTEMS_RW=$XDG_RUNTIME_DIR/wivrn/comp_ipc` (WiVRn) or
  `PRESSURE_VESSEL_FILESYSTEMS_RW=$XDG_RUNTIME_DIR/monado_comp_ipc` (Monado) in front of the launch options. The
  exact socket path depends on your runtime version.

## Settings

All settings live in `<game>/UserData/MelonPreferences.cfg`, section `[PotionVR]` (written on first start, with a
comment per key). **The file is re-read while the game runs:** edit and save it, and within about a second the log
shows `settings reloaded: <key>=<value>, ...` and the new values apply. No restart is needed, except for `Enabled` and
`Runtime`. Values out of range are clamped.

| Key | Default | Meaning |
|---|---|---|
| **General** | | |
| `Enabled` | `true` | Start the game in VR (restart needed). |
| `Runtime` | `"default"` | `default`: the system's OpenXR runtime. `mock`: Unity's mock runtime (no headset; needs the mock DLLs from step 2). Restart needed. |
| `TestScript` | `""` | Developer testing: path of a test script to run (relative to the game folder). Empty: none. |
| `HandMode` | `"belt"` | `belt`: bottles at the waist, taken out with either hand. `row`: the game's bottle row follows the left hand. Command line: `--vr-hands belt\|row`. |
| `LeftHanded` | `false` | Swap the controller roles. |
| `DebugInput` | `false` | Log the input state once per second, plus every click, turn, duck, recenter and vibration (see below). |
| `GameCrosshair` | `false` | Show the game's centre crosshair. It sits where the head looks, while aiming follows the controller, so it is hidden by default. |
| `DesktopView` | `"mirror"` | What the monitor shows: `mirror` (the left eye), `spectator` (experimental, not working yet: meant as a steadier camera with a wider view for people watching, but it currently shows only the background), `off`. |
| **Turning** | | |
| `SnapTurn` | `true` | Turn in steps (`true`) or smoothly (`false`). |
| `SnapTurnDegrees` | `30` | Degrees per snap turn. |
| `SmoothTurnDegreesPerSecond` | `120` | Smooth turn speed at full stick. |
| **Menus** | | |
| `MenuDistance` | `1.6` | Distance of the menu panels in metres (applies the next time a menu opens). |
| `MenuWidth` | `1.9` | Width of the menu panels in metres (applies the next time a menu opens). |
| **Belt** | | |
| `BeltBelowHead` | `0.35` | Belt height below the eyes in metres, measured from the headset, so it stays at your waist when you crouch or duck. Smaller: higher. At 0.35 m below and 0.35 m ahead the belt sits 45° below straight ahead. |
| `BeltForward` | `0.35` | Belt distance in front of the body in metres. |
| `BeltSpacing` | `0.11` | Distance between bottles on the belt in metres. |
| `BeltCurve` | `0.8` | How much the belt curves around the body (0: straight). |
| `BeltFollowDegrees` | `30` | The belt turns with the body once the head looks more than this far away. |
| `BeltTakeRadius` | `0.12` | A closing hand takes a belt bottle within this distance (m). |
| **Bottles in the hand** | | |
| `BottleScale` | `1` | Size of bottles on the belt and in the hands (1: as on the shelves). |
| `BottleOffsetX` / `Y` / `Z` | `0` / `-0.06` / `0` | Bottle position relative to the grip in metres (right, up along the controller, forward). |
| **Pouring, grabbing, throwing** | | |
| `TiltPourDegrees` | `100` | Tilting a held bottle this far from upright starts pouring. |
| `TiltStopDegrees` | `60` | Straightening below this stops pouring. |
| `PourOverRadius` | `0.15` | Pouring into the other hand's bottle works within this distance (m). |
| `GrabRadius` | `0.1` | An empty hand grabs a bottle in the world within this distance (m). |
| `ShelveRadius` | `0.15` | Letting go next to a free shelf slot within this distance shelves the bottle (m). |
| `ThrowSpeed` | `1.8` | Letting go while the hand moves faster than this (m/s) throws. |
| **Ducking, feedback, spectator** | | |
| `DuckHeight` | `0.7` | How far the view goes down while ducking (right stick held down), in metres. |
| `DuckSeconds` | `0.15` | Time to duck down or stand up. |
| `HapticStrength` | `1` | Vibration strength (0: off, up to 2). |
| `SpectatorFov` | `75` | `DesktopView = spectator`: field of view in degrees. |
| `SpectatorSmoothing` | `0.9` | `DesktopView = spectator`: how calm the camera is (0: follows the head exactly, 0.99: very slow). |

**Desktop view.** Under Proton, Unity's own mirror view (the left eye copied to the game window) never reaches the
window: the window is presented only about 20 times a second, on frames without that copy, so it stays black or
frozen on the last loading screen. The mod therefore copies a picture into the window itself at the end of every
frame:
- `mirror`: the left eye, cropped to the window's shape.
- `spectator`: a separate camera that renders into its own texture. Experimental: it currently draws only the
  background, not the scene.
- `off`: a black window.

The log confirms it a few seconds after the start and after every change, for example
`desktop view: mirror, ... copied to the window in 290/290 frames (source left eye 1680x1760)`.
The window updates at about 20 fps, which is what Unity gives it while the headset runs.

**DebugInput.** With `DebugInput = true` (switchable while playing), `MelonLoader/Latest.log` gets an `input:` block
every second:
- the head pose and both controllers' grip and aim poses in tracking space
- trigger, grip, stick and button values
- the game state and control scheme
- the drawn aim ray next to the ray the game's aim sensor really used (with the angle between them)
- the game's target and how far it is from the ray
- the belt height and the duck offset

It also logs one line for every pointer press and release (with the selected menu entry), turn, duck, recenter
(with its cause, such as button or runtime) and vibration. Turn it on, play the moment that goes wrong, and send
the log.

Command-line flags (Steam launch options, after `%command%`) override the file:

- `--no-vr`: start flat, the mod stays idle.
- `--vr-runtime mock`: use Unity's mock OpenXR runtime.
- `--vr-test <script>`: run a test script (see below).

## Building from source

Needs the .NET SDK (6 or newer) and the game with MelonLoader installed and started once (the build references
MelonLoader's generated `Il2CppAssemblies`).

```sh
dotnet build -c Release
```

The game folder defaults to the standard Steam library location (`~/.local/share/Steam/steamapps/common/...` on
Linux, `C:\Program Files (x86)\Steam\steamapps\common\...` on Windows). Point elsewhere with
`-p:GameDir="/path/to/A Place for Every Potion"` or a `Directory.Build.props.user` next to `PotionVR.csproj`.
After building, `PotionVR.dll` is copied into `<game>/Mods`; add `-p:NoDeploy=true` to skip that.

## Testing without a headset

**Unit tests** cover the controller mapping (`src/Input/ControlMapper.cs`: deadzone, snap/smooth turn, trigger
hysteresis, button mapping in gameplay and menus, recenter hold and its centred-stick rule, left-handed swap) and the
belt, pouring and gesture maths. They need no game files:

```sh
dotnet test tests/PotionVR.Tests
```

**In-game test scripts** replace the headset and controllers with scripted values and drive the real game. Run with
`--vr-test <script>` (usually with `--vr-runtime mock`), or set `TestScript`. Results go to
`MelonLoader/Latest.log` (lines prefixed `[test]`), screenshots (desktop and each eye) to an `out` folder next to
the script. `tools/deploy-tests.sh` copies `tests/scripts/*.txt` into `<game>/PotionVR/tests/`.

On Linux, `tools/vrtest.sh <name> [timeout]` runs `tests/scripts/<name>.txt` end to end against a headless Monado
(simulated headset, null compositor). It needs `monado-service`, an OpenVR runtime for Proton's OpenXR bridge
(xrizer), and the Monado socket exposed to the Steam container (see the comments in the script). It restarts
Steam.

Script commands (one per line, `#` starts a comment; angles in degrees):

| Command | Effect |
|---|---|
| `wait SECONDS` | Pause the script. |
| `waitstate STATE [TIMEOUT]` | Wait for a game state (e.g. `Playing`), default timeout 60 s. |
| `log TEXT` | Write a line to the log. |
| `head X Y Z PITCH YAW ROLL` | Set the headset pose (tracking space). |
| `hand left\|right X Y Z PITCH YAW ROLL` | Set a controller pose (marks it tracked). |
| `stick left\|right X Y` | Set a thumbstick. |
| `trigger left\|right VALUE`, `grip left\|right VALUE` | Set an analog value (0..1). |
| `button left\|right primary\|secondary\|stick\|menu 0\|1` | Press or release a button. |
| `tap left\|right primary\|secondary\|stick\|menu\|trigger\|grip [SECONDS]` | Press, wait (default 0.2 s), release. |
| `screenshot NAME` | Save `NAME_desktop.png` and `NAME_eye0/1.png`. |
| `state` | Log game state, XR state, camera, hero and look values. |
| `expect state=STATE \| xr=STATE \| inlevel=true\|false \| gamepad=true\|false` | Check a value; a mismatch counts as a failure. |
| `cameras` | Log the scene's cameras. |
| `cam NAME post\|xr\|enabled\|mask\|clear\|unstack\|stereo VALUE` | Experiment on a camera (debugging). |
| `handmode belt\|row` | Switch the hand mode for this run. |
| `belt` | Log what the belt and each hand hold, and the belt bottle positions. |
| `handbelt left\|right I [DX DY DZ]` | Put a hand on belt bottle I. |
| `handat left\|right potion\|shelved\|freeslot\|slot\|vat\|uidN [N] [DY]` | Put a hand on a world target. |
| `pourover left\|right` | Hold that hand's bottle tilted over the other hand's bottle. |
| `tilt left\|right DEGREES` | Roll a hand about its aim direction. |
| `expect lefthand=\|righthand=empty\|full`, `held=N`, `raised=`, `thrown=`, `aim=` | More checks. |
| `noise 0..1` | Add sensor noise like a real controller (trigger/grip rest values, stick drift, tremble). |
| `quest DEGREES` | Derive the grip pose from the scripted (aim) pose like a real controller: grip pitched against the aim ray (0: same pose). |
| `handrot left\|right PITCH YAW ROLL` | Turn a controller, keeping its position. |
| `aimcheck [MAXDEG]` | Log the drawn ray, the game's aim ray and target; with MAXDEG, fail if the game's ray or its focused target is off the drawn ray. |
| `debuginput 0\|1`, `desktopview mirror\|spectator\|off` | Switch these settings for the run. |
| `setpref KEY VALUE` | Edit `MelonPreferences.cfg` like a player would (exercises the hot reload). |
| `uidump` | Log the UI under the pointer, the Input System devices and the control scheme. |
| `expect window=NAME`, `duck=down\|up`, `recenters=N`, `xrdevices=disabled`, `beltdrop=M`, `setting:KEY=VALUE` | More checks. |
| `quit` | Log the failure count and quit the game. |

Example scripts: `tests/scripts/smoke.txt` (XR starts, menu renders in both eyes), `lab.txt` (continue the save,
look, turn, walk, pause), `move.txt`, `menu_real.txt` and `lab_real.txt` (real-controller conventions: noise, grip
and aim poses apart, trigger click in the main menu, aim straight down, duck with a clicking stick, belt at 45°, hot
reload, desktop views).

## Co-op mod compatibility

The [co-op mod](https://github.com/csermet/A-Place-for-Every-Potion-Coop-Mod) and this mod can be installed
together. The only game method both patch is `GameStateMachine.Enter`, where both only add a postfix, and the
co-op mod reads nothing this mod overrides in a harmful way. Known limits:

- **Your pose is shared correctly.** The co-op mod sends the hero position and `HeroLook` yaw/pitch; this mod
  sets those from the headset, so the other player sees where you look. Leaning (room-scale head movement) and
  tracked hands are not sent.
- **Its on-screen text is not visible in the headset.** The co-op status bar and the other player's name label
  are drawn with Unity's IMGUI, which only reaches the desktop window. The other player's body is a normal 3D
  object and is visible. The co-op window itself (from the main or pause menu) is a regular game window and
  shows up in VR.
- **Text boxes need the keyboard.** Typing a name or an IP address in the co-op window uses the physical
  keyboard, and while a text box is focused only Enter/Escape on the keyboard (or a mouse click) leaves it;
  the controller's Cancel button is blocked there. Host/join from the list works with controllers.
- **Undo (X) does nothing while connected:** the co-op mod disables undo in co-op.

## Known issues

Open items, roughly by priority. Tested headless only unless marked otherwise.

- **Needs a headset check** (fixed in the simulator, not yet confirmed on a real headset):
  - trigger clicks in menus
  - live desktop window (left-eye mirror)
  - controller aim matching the laser
  - belt height
  - duck with a clicking stick
- **Desktop spectator view** (`DesktopView = spectator`) is experimental and renders only the background. Use `mirror` (the default).
- **No post-processing in VR.** URP post-processing renders black under OpenXR multi-pass in this build, so it is turned off. The scene is darker than on a monitor, with no bloom or colour grading.
- **Hand-held bottles and the aim ray draw on top of everything** (the game's hand overlay camera).
- **Floor height is not calibrated.** The game's eye is at 1.82 m, so floor bottles need `DuckHeight` or a little bending.
- **Apron bottles** can be taken from and returned to the belt, but not poured or shelved by hand. Untested in-game.
- **The pause panel is small.** Tune `MenuWidth` / `MenuDistance`.
- **Button prompts flip:** while pointing, the game's prompts show keyboard/mouse symbols.
- **Co-op:**
  - the co-op mod's status bar and name labels (IMGUI) are not visible in the headset
  - co-op text boxes can't be left with B (keyboard needed)

## License

[MIT](LICENSE). Unity's OpenXR plugin is not part of this mod; it is fetched from Unity under its own license.
