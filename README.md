# WASD Scene Navigation for Unity

A tiny Unity Editor extension that lets you fly around the **Scene View** with
<kbd>W</kbd> <kbd>A</kbd> <kbd>S</kbd> <kbd>D</kbd> without holding the right
mouse button down. Click once to toggle navigation mode on, move around
freely, click again to toggle it off.

Unity's built-in Scene View flythrough (hold right-click + WASD) works, but
holding a mouse button down for the whole time you're navigating feels
awkward for long editing sessions. This package flips it into a toggle
instead.

## Features

- **Toggle, not hold** — a single right-click (not a drag) turns navigation
  mode on or off.
- **Click vs. drag detection** — dragging with the right mouse button still
  falls through to Unity's native orbit/flythrough controls, so nothing is
  broken.
- **Same key layout as native flythrough** — <kbd>W</kbd>/<kbd>A</kbd>/<kbd>S</kbd>/<kbd>D</kbd>
  to move, <kbd>Q</kbd>/<kbd>E</kbd> to go down/up.
- **Shift to boost** — hold <kbd>Shift</kbd> while moving to go faster, same
  as native flythrough.
- **On-screen indicator** — a small label in the bottom-left of the Scene
  View shows whether navigation mode is ON or OFF.
- **Zero project setup** — works as soon as the package is installed;
  everything is implemented as an Editor-only script and never ships in a
  build.

## Requirements

- Unity 2020.1 or newer. Developed and tested against Unity 6 (6000.5).
- Intended for a 3D, perspective Scene View. Orthographic and 2D-mode Scene
  Views are not specifically handled — the toggle still works, but moving
  along the camera's forward axis is not meaningful there.

## Installation

### Option A — Package Manager (Git URL)

1. In Unity, open **Window → Package Manager**.
2. Click the **+** button → **Add package from git URL...**
3. Paste:
   ```
   https://github.com/myfirnanda/unity-wasd-scene-nav.git
   ```
4. Click **Add**.

### Option B — Local package (for contributing or offline use)

1. Clone or download this repository somewhere on your disk.
2. In Unity, open **Window → Package Manager**.
3. Click the **+** button → **Add package from disk...**
4. Select the `package.json` file inside the cloned folder.

### Option C — Edit `Packages/manifest.json` directly

Add this line under `"dependencies"`:

```json
"com.firnanda.wasdscenenav": "https://github.com/myfirnanda/unity-wasd-scene-nav.git"
```

## Setup (optional)

Unity binds **W**, **E**, **Q** and friends to the transform tools
(`Tools/Move`, `Tools/Rotate`, `Tools/View`, …). While navigation mode is
**ON**, this package consumes those key events, so the tools do not switch
while you're flying around — no configuration is required for that.

The keys still switch tools normally while navigation mode is **OFF**, which
is usually what you want. If you'd rather keep the letters permanently free
for navigation:

1. Open **Edit → Shortcuts...**
2. Search for **"Tools"**.
3. Rebind `Tools/Move` away from **W** (for example, to **E**), and shift the
   other tool shortcuts (`Tools/Rotate`, `Tools/Scale`, `Tools/Rect Tool`,
   `Tools/Transform Tool`) one key over so nothing collides.

## Usage

1. Click once anywhere in the **Scene View** with the right mouse button
   (a plain click, not a drag) to turn navigation mode **ON**. The
   bottom-left label turns green and shows `WASD NAV: ON`.
2. Use **W / A / S / D** to move forward / left / back / right, relative to
   the direction the Scene View camera is currently facing, and **Q / E** to
   move down / up along the world Y axis. Hold **Shift** to move faster.
3. Right-click once more to turn navigation mode **OFF**.
4. Right-click **and drag** at any time to use Unity's native orbit /
   flythrough controls as usual — that's unaffected by this package.

## Customization

All movement logic lives in `Editor/SceneViewFreeLook.cs`, inside the
`ComputeMove` method. Two constants at the top of the class control feel:

```csharp
const float MoveSpeed = 10f;      // units per second
const float BoostMultiplier = 3f; // multiplier applied while Shift is held
```

Adjust these to taste, or extend `ComputeMove` to change how movement is
derived — for example locking forward motion to the horizontal plane
(ignoring the camera's pitch), adding gamepad support, or exposing the speed
as a setting under **Preferences**.

Each toggle also writes a single line to the Console
(`[WasdSceneNav] Navigation mode ON` / `OFF`). If you'd rather keep the
Console quiet, delete that one `Debug.Log` call in `OnSceneGUI` — the
on-screen indicator already conveys the same state.

## How it works

- `SceneView.duringSceneGui` is used to read raw `Event.current` input while
  the Scene View is focused, without needing a custom `EditorWindow`.
- A right-click is distinguished from a right-drag by comparing the mouse
  position at `MouseDown` and `MouseUp`; anything past a small pixel
  threshold is treated as a drag and ignored.
- Movement itself runs on `EditorApplication.update` (not inside the GUI
  event callback) so it advances smoothly every editor tick using measured
  delta time, rather than being tied to sporadic `KeyDown`/`KeyUp` events.
- Everything lives under an `Editor/` folder with its own `.asmdef` scoped to
  `"includePlatforms": ["Editor"]`, so none of this code is ever included in
  a player build.

### Why the right-click release is never consumed

This is worth knowing if you plan to fork or extend this package.

Unity's own flythrough is implemented as a `ClutchShortcut` bound to
`KeyCode.Mouse1` (see `SceneViewMotion.cs` in the Unity C# reference source).
Pressing the right mouse button activates `CameraFlyModeContext`, which in turn
enables the `W`/`A`/`S`/`D`/`Q`/`E` clutch shortcuts; releasing it is what ends
that clutch and deactivates the context.

The shortcut system filters incoming events like this:

```csharp
static readonly List<EventType> k_ShortcutEventFilter = new List<EventType>
{
    EventType.KeyDown, EventType.KeyUp, EventType.MouseDown,
    EventType.MouseUp, EventType.MouseDrag, EventType.ScrollWheel
};
// ...
if (!k_ShortcutEventFilter.Contains(evt.type))
    return;
```

`EventType.Used` is not in that list. So calling `Event.Use()` on the right
mouse `MouseUp` inside `duringSceneGui` makes the shortcut system skip it
entirely — the clutch never receives its `ShortcutStage.End`,
`CameraFlyModeContext` stays active indefinitely, and Unity's built-in
WASD + QE navigation keeps responding even though no mouse button is held.

That is why this package suppresses the follow-up `ContextClick` event instead
of the `MouseUp` itself: it stops the context menu from appearing without
stranding Unity's clutch in an active state.

## Troubleshooting

**Nothing happens when I right-click.**
Make sure the pointer is over the Scene View and that the click is a plain
click — if the mouse moves more than a few pixels between press and release,
it is treated as a drag and handed to Unity's native controls instead. The
Console prints `[WasdSceneNav] Navigation mode ON` on a successful toggle.

**WASD switches tools instead of moving the camera.**
That means navigation mode is OFF. Check the bottom-left indicator; it must
read `WASD NAV: ON` in green. See [Setup](#setup-optional) if you want the
keys reserved permanently.

**WASD and QE keep moving the camera even with navigation mode OFF.**
This was a bug in v1.0.0, fixed in v1.0.1 — update the package. It left
Unity's built-in fly mode stuck in an active state; see
[Why the right-click release is never consumed](#why-the-right-click-release-is-never-consumed)
for the full explanation.

**The camera jumps a long distance the moment I enable navigation mode.**
Also a v1.0.0 bug, fixed in v1.0.1. The frame-time accumulator was not reset
when the mode was switched on, so the first frame applied a very large delta.

## Changelog

### 1.0.2

- Removed the per-keystroke diagnostic logging added while tracking down the
  v1.0.0 bugs. Toggling navigation mode still logs a single line.

### 1.0.1

- Fixed Unity's built-in fly mode staying active indefinitely after toggling
  navigation mode off, which left WASD + QE moving the camera with no mouse
  button held.
- Fixed a large camera jump on the first frame after enabling navigation mode.
- Added <kbd>Q</kbd>/<kbd>E</kbd> for downward/upward movement.
- Added Unity `.meta` files so asset GUIDs stay stable across installs.

### 1.0.0

- Initial release.

## Contributing

Issues and pull requests are welcome. This is a small, single-purpose tool —
please keep contributions focused on Scene View navigation rather than
unrelated editor features.

## License

[MIT](LICENSE) © 2026 Mochammad Yoga Firnanda
