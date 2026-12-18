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
- [ ] Belt position: 0.40 m below and 0.42 m ahead of the eyes, bottles 0.14 m apart (tunable in the VR menu)
- [ ] Both hands outline the bottle their grip would take (floor, shelves, at the laser); the grip takes that one
- [ ] The VR entry and window in the main and pause menu, clicked with the laser
- [ ] Pouring into a beaker held in the other hand (the pour-over now uses the game's neck point, 0.27 m above the
      pivot, instead of 0.13 m)
- [ ] Pouring with an apron bottle (the game's bottle-to-bottle pour; the test save has no apron yet)
- [ ] A stick pushed down hard enough to click neither ducks nor recenters
- [ ] The controls rework ([CONTROLS.md](CONTROLS.md#layout)): both lasers, the aim following the trigger hand
      (bright and faint laser), X / Y, undo on the stick, the skills board tap, duck on B, the laser pull into the
      hand (aim assist), set down and shelve with the trigger

### Controls rework: open

- [ ] Skills board zoom on the right stick up / down: the stick sends the game's zoom triggers on the board, but the
      test could not show a zoom change (its first screenshot is taken while the board fades in)
- [ ] Index controllers: left A / B as X / Y and the left trackpad press as pause are bound but untried (no Index here)
- [ ] A bottle pulled in with the laser appears in the hand at once; a short flight to the hand would read better
- [ ] `pointer_lab.txt` clicks "Resume" at a fixed angle; with the co-op mod's button at the top of the pause menu it
      hits that button instead. Aim it at the button by name, or start the test without the co-op mod

### Bugs and limits

- [ ] **Desktop spectator view** (`DesktopView = spectator`) renders only the background. Use `mirror` (the default).
- [ ] **No post-processing in VR.** URP post-processing renders black under OpenXR multi-pass in this build, so it is
      turned off. The scene is darker than on a monitor, with no bloom or colour grading.
- [ ] **Floor height is not calibrated.** The game's eye is at 1.82 m, so floor bottles need `DuckHeight` or a little
      bending.
- [ ] **Apron bottles** pour hand to hand only through the game's bottle-to-bottle pour (untested: the test save has no
      apron); tilting an apron bottle towards a vat or a shelved bottle does nothing.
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

### Fixed after the third real-headset session

- [x] Only one hand's laser highlighted a bottle (the game's own focus follows the aiming hand): each empty hand now
      outlines its grab target with the game's focus outline
- [x] Hand-to-hand pours missed: the mouth was taken 0.13 m above the bottle's pivot, the game's neck is at 0.27 m
- [x] Apron bottles could not be poured hand to hand (the game's hand-slot pour only knows the hand row)
- [x] Belt too high: 0.40 m below the eyes (was 0.28)
- [x] VR settings in the game: a VR entry in the main and pause menu (modelled on the co-op mod's menu entry)

### Controls rework

- [x] Every game action documented with its keyboard, gamepad and VR control, and a Quest 2 controller map
      ([CONTROLS.md](CONTROLS.md))
- [x] A laser on both hands; the hand whose trigger moved last aims, its trigger interacts or clicks menus there (the
      click waits two frames when the aim just changed hands)
- [x] An empty grip on nothing pulls the bottle its laser points at into that hand (up to 3.5 m, aim assist 5 cm or
      2.5°, the player's own body ignored)
- [x] A trigger with a bottle in that hand acts with that bottle: set down at a table or the floor (the game's Drop
      at the laser), shelved at a free slot; a trigger at nothing does nothing
- [x] X / Y: previous / next bottle; right stick down: undo; tap the right stick click: skills board (on release, not
      when held or pushed); B: duck (Cancel in menus)
- [x] Index: left B is Y now, the left trackpad press pauses
- [x] Test script `controls.txt`; harness `pointat`, `padtap`, `expect aimhand=` / `selected=`

### Physical grabbing

- [x] A closing hand takes the bottle it is on with the game's own grab (`HeroPotionPicker.Grab`), no aim: other
      bottles in between and the hero's reach no longer matter. Into the apron when the hand row is full.
- [x] Letting go next to a free slot shelves with the game's `ShelveInto`, also apron bottles
- [x] Letting go away from the belt (`BeltReturnRadius`) drops the bottle where the hand is, like the game's drop
      (out of the row, recorded as dropped, the same parent); slowly above a surface it floats onto it (`LetGo`)
- [x] Hand dots (`HandMarkers`) and a light buzz when a bottle comes into reach
- [x] `persist:` log of the game's bottle records (what the co-op mod syncs), with `DebugInput` and in tests
- [x] Test script `physical.txt`
