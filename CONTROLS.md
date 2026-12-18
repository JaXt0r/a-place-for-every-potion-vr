# Controls

Every button of the VR controllers and what it does. The layout is right-handed; with `LeftHanded = true` in the
settings, left and right swap (the "main hand" is then the left one). The controllers drive a virtual gamepad, so the
last column names the game's own gamepad binding that each button triggers.

## Meta Quest (Touch) controllers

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

## Valve Index controllers

The same layout, with these differences (Index controllers have no X/Y/menu buttons):

| Button | Does what on Quest is |
|---|---|
| Left A | X (Undo) |
| Left B | Menu (Pause) |
| Right A / Right B | A (Jump, Submit) / B (Drop, Cancel) |
| Grip (squeeze) | Grip |
| Trigger, sticks, stick clicks | The same |

The left Y (Skills board) has no button on Index controllers.

## Other controllers

Runtimes that only offer the Khronos simple controller give a trigger (select), a menu button and the poses: the laser
pointer and menus work, gameplay buttons don't.

## Hands and gestures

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

## Details

- Sticks have a radial deadzone of 0.15.
- Snap turn and bottle selection fire once per push and re-arm when the stick returns near the centre.
- Triggers count as pressed above 60 % and released below 35 %, so a resting finger never clicks.
- A stick pushed hard enough to click never recenters: the click must be held 1 s with the stick centred.
- Aiming (grab, shelve, pour at a distance) follows the right controller's laser; walking follows your head.
