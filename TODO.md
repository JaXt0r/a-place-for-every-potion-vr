# TODO

What's still to do in the VR mod, roughly by priority, and what's done. The [README](README.md) describes what the
mod does and how to use it. Items are tested headless (Monado simulator, `tools/vrtest.sh`) unless they say
otherwise.

## Open

### Needs a headset check

These are fixed in the simulator but not yet confirmed on a real headset:

- [ ] Physical grabbing: grab what the hand is on, let go anywhere, hand dots and reach buzz

- [ ] Trigger clicks in menus
- [ ] Live desktop window (left-eye mirror)
- [ ] Controller aim matches the laser
- [ ] Laser and bottles in the hand in the right place when looking down (the hand camera now follows the headset)
- [ ] Bottles in the hand stand along the fist (`GripPitch = 90`); tilting to pour feels right
- [ ] Bottles in the hand and the laser hidden behind shelves and walls (depth-tested now)
- [ ] Belt position: 0.28 m below and 0.42 m ahead of the eyes, bottles 0.14 m apart
- [ ] Duck with the left trigger (toggle)
- [ ] A stick pushed down hard enough to click neither ducks nor recenters

### Controls rework

The planned layout, its controller map and the decisions behind it are in [CONTROLS.md](CONTROLS.md#planned-layout).

- [ ] A laser on both hands; each trigger interacts and clicks menus at its own laser
- [ ] Grip pulls the bottle the laser points at into that hand when the hand touches none (remote grab into the hand)
- [ ] Duck moves to B (toggle); B stays Cancel in menus
- [ ] Previous / next bottle on X / Y (Index: left A / B; Index pause on the left trackpad click)
- [ ] Skills board on a tap of the right stick click; held 1 s still recenters
- [ ] Undo on the right stick down
- [ ] Skills board zoom in / out on the right stick up / down (now the right grip zooms in, nothing zooms out)
- [ ] Drop: trigger at a table or the floor sets the hand's bottle down there; at nothing it does nothing
- [ ] Trigger on a free slot shelves the hand's own bottle, else the selected one
- [ ] Row mode keeps the grip for raise / pour
- [ ] Update the "Current layout" tables in CONTROLS.md and the README summary once built

### Bugs and limits

- [ ] **Desktop spectator view** (`DesktopView = spectator`) renders only the background. Use `mirror` (the default).
- [ ] **No post-processing in VR.** URP post-processing renders black under OpenXR multi-pass in this build, so it is
      turned off. The scene is darker than on a monitor, with no bloom or colour grading.
- [ ] **Floor height is not calibrated.** The game's eye is at 1.82 m, so floor bottles need `DuckHeight` or a little
      bending.
- [ ] **Apron bottles** can be taken, shelved and put down by hand, but not poured.
- [ ] **Undo (X) after hand grabs and let-goes is untested**: they call the game's grab and release directly, which
      may not record an undo step the way the aimed Interact does.
- [ ] **Hands don't push things**: a hand only grabs; it does not knock or push bottles.
- [ ] **The pause panel is small.** Tune `MenuWidth` / `MenuDistance`.
- [ ] **Button prompts flip:** while pointing, the game's prompts show keyboard/mouse symbols.

### Co-op

- [ ] The co-op mod's status bar and name labels (IMGUI) are not visible in the headset.
- [ ] Co-op text boxes can't be left with B (keyboard needed).

### Tier 3 (later)

- [ ] Pushing and knocking bottles with the hands (the game has `PotionFacade.Knock`; needs a co-op sync check).
- [ ] Room-scale pushing (walking in the room moves the hero and collides).
- [ ] Co-op VR overlays: the co-op status and the other player's name in the headset; send leaning and hand poses.

## Done

### Tier 1: playable in VR

- [x] Stereo rendering through OpenXR (Unity OpenXR plugin injected by `tools/install-openxr.sh`, not bundled)
- [x] 6DoF head tracking; the headset drives the hero's look
- [x] Smooth locomotion, snap turn (default) or smooth turn
- [x] All game actions on the controllers through a virtual gamepad
- [x] Menus world-locked in 3D, HUD in view
- [x] No head bob, landing bounce or zoom
- [x] Recenter (hold the centred right stick click 1 s, or the runtime's recenter)
- [x] Unit tests for the control mapping; in-game test scripts and the headless Monado runner

### Tier 2: hands

- [x] Laser pointer for menus (trigger clicks)
- [x] Aiming with the right controller (walking still follows the head)
- [x] Tilt to pour (raise with Confirm, pour with Interact on a pour target)
- [x] Throwing by letting go during a fast swing
- [x] Haptics
- [x] Potion belt: take bottles out with either hand, pour hand to hand, into vats and shelved bottles
- [x] Grab from the world and shelve into a free slot by hand
- [x] Duck (hold the right stick down)
- [x] `HandMode = row` keeps the bottle row at the left hand

### Fixed after the first real-headset session (Quest via WiVRn)

- [x] Menu trigger only selected: the game's Input System also saw the XR controllers; its view of them is now disabled
- [x] Aim looked ~90° off: the game's centre crosshair followed the head; it is hidden (`GameCrosshair`)
- [x] Belt was too low
- [x] Ducking recentered (a hard-pushed stick clicks); recenter now needs a centred click held 1 s
- [x] Desktop window black or frozen under Proton: the mod copies the left eye to the window itself (`DesktopView`)
- [x] All tuning values are settings that apply live when the cfg is saved
- [x] `DebugInput` log for bug reports

### Fixed after the second real-headset session

- [x] Laser in the lab far too high: the game's hand overlay camera (which draws the laser, the belt and the bottles
      in the hands) followed the hero's look instead of the headset. It now gets the head pose every frame and is
      depth-tested against the scene, so hand objects no longer draw over everything.
- [x] Bottles in the hand were turned ~55° back: OpenXR's grip pose points along the fist, the mod took its up axis.
      Now converted once when reading the controller (`GripPitch`).
- [x] Belt bottles too close together, too low and too near: 0.14 m apart, 0.28 m below and 0.42 m ahead of the eyes
- [x] Duck moved from holding the right stick down to a left-trigger toggle (`DuckToggle`); the right stick down
      selects the previous bottle again
- [x] Button mapping documented in [CONTROLS.md](CONTROLS.md)
- [x] One log line per controller shows whether the runtime gives an aim pose and how it sits against the hand

### Physical grabbing

- [x] A closing hand takes the bottle it is on with the game's own grab (`HeroPotionPicker.Grab`), no aim: other
      bottles in between and the hero's reach no longer matter. Into the apron when the hand row is full.
- [x] Letting go next to a free slot shelves with the game's `ShelveInto`, also apron bottles
- [x] Letting go away from the belt (`BeltReturnRadius`) drops the bottle where the hand is, like the game's drop
      (out of the row, recorded as dropped, the same parent); slowly above a surface it floats onto it (`LetGo`)
- [x] Hand dots (`HandMarkers`) and a light buzz when a bottle comes into reach
- [x] `persist:` log of the game's bottle records (what the co-op mod syncs), with `DebugInput` and in tests
- [x] Test script `physical.txt`
