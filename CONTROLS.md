# Controls

Every game action, its keyboard, gamepad and VR binding, and what each controller button does. The layout is
right-handed; with `LeftHanded = true` in the settings, left and right swap (the "main hand" is then the left one).
The controllers drive a virtual gamepad, so the game's own gamepad bindings do the work.

This file has three parts:

1. [Game actions](#game-actions): the complete list of what the game can do, with the planned VR control for each.
2. [Planned layout](#planned-layout): the target button layout, with a controller map. Not built yet; tracked in
   [TODO.md](TODO.md).
3. [Current layout](#current-layout-implemented): what the mod does today.

## Game actions

All actions of the game's input asset (`MainInputConfig`), with their keyboard/mouse and gamepad bindings as the game
ships them. "Planned VR" is the target; "Now" says whether the mod does that today.

### Lab (gameplay)

| Action | Keyboard / mouse | Gamepad | Planned VR (right-handed) | Now |
|---|---|---|---|---|
| Move | WASD, arrow keys | Left stick, d-pad | Left stick | yes |
| Look | Mouse | Right stick | Head; right stick left/right snap-turns (or smooth turn) | yes |
| Sprint | Left Shift | Left stick press | Left stick click | yes |
| Jump | Space | South (A) | A | yes |
| Interact: grab a bottle into the inventory, shelve, vats, pet the cat | Left mouse, E | West (X) | **Either trigger**, at that hand's laser | right trigger only |
| Grab into the hand | – | – | **Either grip**: the bottle the hand touches, or (new) the one its laser points at flies into the hand | touch only |
| Drop the selected bottle | R | East (B) | Let go of it with the hand; or trigger at a table / floor; see [Decisions](#decisions) | B |
| Undo | Z | North (Y) | Right stick down | X |
| Previous / next bottle | Scroll wheel, `[` / `]` | Left / right shoulder | X / Y | right stick down / up |
| Select hand slot 1 to 10 | 1 … 9, 0 (also numpad) | – | Grab the bottle off the belt with the grip | yes (belt) |
| Raise / pour (PotionConfirm) | Middle mouse, F | Right trigger | Tilt the bottle in the hand | yes (tilt) |
| Skills board | Tab | Select (View) | Right stick click (tap) | Y |
| Zoom | Right mouse | Left trigger | – (disabled in VR, it narrows the view) | disabled |
| Crouch / duck | – (not a game action) | – | B, toggle (VR only) | left trigger |
| Recenter | – | – | Right stick click held 1 s, stick centred (VR only) | yes |
| Pause | Esc (as Cancel) | Start (Menu) | Menu button (left controller) | yes |

### Menus and skills board

| Action | Keyboard / mouse | Gamepad | Planned VR | Now |
|---|---|---|---|---|
| Point / click | Mouse | – | Either hand's laser, either trigger | right only |
| Navigate | WASD, arrow keys | Sticks, d-pad | Either stick | yes |
| Submit | Enter | South (A) | A | yes |
| Cancel / back | Esc, Backspace | East (B) | B | yes |
| Pause / resume | Esc | Start | Menu button | yes |
| Skills board zoom in / out | – (no binding in the asset) | Right / left trigger | Right stick up / down while the board is open | right grip zooms in, no zoom out |

### Debug (developer keys, not mapped in VR)

| Action | Keyboard |
|---|---|
| ToggleTime | T |
| ToggleOverlay | F12 |

## Planned layout

![Quest 2 controllers with the planned button layout](docs/controls-quest2.svg)

The target layout. Left-handed mode mirrors it, except the menu button (it exists on the left Quest controller only).

**Left controller**

| Button | In the lab | In menus |
|---|---|---|
| Stick | Move | Navigate |
| Stick click | Sprint | – |
| Trigger | Interact at the left laser: grab into the inventory, shelve, vats, cat | Click with the left laser |
| Grip | Grab into the left hand (touched bottle, else the one the laser points at) | – |
| X | Previous bottle | – |
| Y | Next bottle | – |
| Menu (≡) | Pause | Pause / resume |

**Right controller**

| Button | In the lab | In menus |
|---|---|---|
| Stick left / right | Snap turn (or smooth turn) | Navigate |
| Stick down | Undo | Navigate (skills board: zoom out) |
| Stick up | Free | Navigate (skills board: zoom in) |
| Stick click, tap | Skills board | – |
| Stick click, held 1 s with the stick centred | Recenter | Recenter |
| Trigger | Interact at the right laser | Click with the right laser |
| Grip | Grab into the right hand | – |
| A | Jump | Submit |
| B | Duck (toggle) | Cancel / back |

Both hands get a laser. The trigger of a hand acts where its own laser points, so either hand can grab into the
inventory (the belt) or, with the grip, into the hand. A bottle in a hand is in the game's inventory too: it is the
selected bottle, shown in the hand instead of on the belt.

### Index controllers (planned)

Index controllers have no X/Y and no menu button. Left A / B take X / Y (previous / next bottle), the left trackpad
click pauses, the right trackpad is free. Everything else is the same.

### Decisions

Recommended settings, taken as the plan:

- **Undo: right stick down**, one step per push and re-armed at the centre, like bottle selection today. Right stick
  up stays free.
- **Drop: no trigger-into-nothing drop**, because a missed aim would drop the selected bottle. Instead:
  - let go of the bottle in the hand (already works: it falls, or floats onto the table or floor right below);
  - a trigger aimed at a table or the floor, with a bottle in that hand, sets it down there;
  - a trigger aimed at nothing does nothing.
- **Bottle selection: X = previous, Y = next** (left-handed: A / B).
- **Trigger on a free slot**: shelves the bottle in that hand if it holds one, otherwise the game's selected bottle.
- **Right stick click**: a tap (released within 0.5 s) opens the skills board, so it fires on release. Held 1 s with
  the stick centred, it recenters and the skills board does not open.
- **Skills board zoom**: right stick up / down while the board is open (the triggers click there).
- **Index controllers**: left A / B are previous / next bottle; the **left trackpad click pauses**. The right
  trackpad is free.
- **Row mode** (`HandMode = row`) keeps the current grip (raise and pour, analog); everything else follows the new
  layout. It is a fallback until belt mode is confirmed on a headset.

## Current layout (implemented)

### Meta Quest (Touch) controllers

| Button | In the lab | In menus | Game action (gamepad binding) |
|---|---|---|---|
| **Left stick** | Move | Navigate | Move (left stick) / Navigate |
| **Left stick click** | Sprint | – | Sprint (left stick press) |
| **Left trigger** | Duck: pull once to go down 0.7 m, pull again to stand up (`DuckToggle = false`: duck while held) | – | – (VR only) |
| **Left grip** | Belt mode: hold a bottle. Row mode: hold, swing and let go to throw | – | – (VR only) |
| **X** | Undo | – | Undo (North) |
| **Y** | Skills board | – | SkillsBoard (Select) |
| **Menu (≡)** | Pause | Pause / resume | Pause (Start) |
| **Right stick left/right** | Turn (snap 30° or smooth) | Navigate | – (VR turn) / Navigate (right stick) |
| **Right stick up** | Next bottle (one step per push) | Navigate | PotionSelectNext (right shoulder) |
| **Right stick down** | Previous bottle (one step per push) | Navigate | PotionSelectPrevious (left shoulder) |
| **Right stick click**, held 1 s with the stick centred | Recenter | Recenter | – (VR only) |
| **Right trigger** | Grab / place where the laser points | Click with the laser pointer | Interact (West) |
| **Right grip** | Belt mode: hold a bottle. Row mode: raise / pour (analog) | – | – / PotionConfirm (right trigger) |
| **A** | Jump | Submit | Jump / Submit (South) |
| **B** | Drop | Cancel / back | Drop / Cancel (East) |
| **Oculus/Meta button** | The headset's own menu (not passed to the game) | | |

The game's Zoom (left trigger on a gamepad) is not mapped and is disabled in VR.

### Valve Index controllers

The same layout, with these differences (Index controllers have no X/Y/menu buttons):

| Button | Does what on Quest is |
|---|---|
| Left A | X (Undo) |
| Left B | Menu (Pause) |
| Right A / Right B | A (Jump, Submit) / B (Drop, Cancel) |
| Grip (squeeze) | Grip |
| Trigger, sticks, stick clicks | The same |

The left Y (Skills board) has no button on Index controllers.

### Other controllers

Runtimes that only offer the Khronos simple controller give a trigger (select), a menu button and the poses: the laser
pointer and menus work, gameplay buttons don't.

### Hands and gestures

These work with any controller.

**Belt mode** (default, `HandMode = belt`):

| Gesture | Effect |
|---|---|
| Close the grip on a belt bottle | That hand holds it (it becomes the game's selected bottle). |
| Open the grip near the belt (within 25 cm) | The bottle hangs back on the belt. |
| Open the grip next to a free shelf slot | The bottle is shelved there (also apron bottles). |
| Open the grip during a fast swing (> 1.8 m/s) | The bottle is thrown with the hand's velocity. |
| Open the grip slowly, bottle upright, just above a table or the floor | The bottle floats down onto that spot (like the game's drop). |
| Open the grip anywhere else | The bottle falls from your hand. (`LetGo = belt`: it goes back to the belt instead.) |
| Tilt a held bottle (> 100°) over the other hand's bottle | Pour into it; straighten to stop. |
| Tilt a held bottle towards a vat or a shelved bottle | Pour there (aimed with that hand). |
| Close an empty hand on a bottle in the world (shelf, table, floor, pile) | Grab it: whatever the hand is on, no aiming needed. Into the hand row, or the apron when the hand row is full. |
| Left trigger | Duck to reach the floor without bending (pull again to stand up). |

A small dot shows where each empty hand grabs; it lights up, with a light buzz, when a bottle is in reach
(`HandMarkers`).

The belt follows your body, not your gaze: it turns with you once your head turns more than 30° away. Apron rows
(once unlocked in the game) hang below the hand row; apron bottles can be taken out and looked at, but pouring and
shelving work with the hand row only.

**Row mode** (`HandMode = row`): the game's bottle row follows the left hand. Tilt the left hand to pour, swing it
with the grip closed and let go to throw.

### Details

- Sticks have a radial deadzone of 0.15.
- Snap turn and bottle selection fire once per push and re-arm when the stick returns near the centre.
- Triggers count as pressed above 60 % and released below 35 %, so a resting finger never clicks.
- A stick pushed hard enough to click never recenters: the click must be held 1 s with the stick centred.
- Aiming (grab, shelve, pour at a distance) follows the right controller's laser; walking follows your head.
