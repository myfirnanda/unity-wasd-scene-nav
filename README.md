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

- Unity 2020.1 or newer.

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

## Setup (one-time, recommended)

By default, Unity binds the letter **W** to the **Move Tool** shortcut. If you
don't free it up, the first `W` press after opening a scene may switch tools
instead of moving the camera (subsequent presses while navigation mode is on
work fine, since the script consumes the key event, but it's worth avoiding
the initial mix-up):

1. Open **Edit → Shortcuts...**
2. Search for **"Tools"**.
3. Rebind `Tools/Move` away from **W** (for example, to **E**), and shift the
   other tool shortcuts (`Tools/Rotate`, `Tools/Scale`, `Tools/Rect Tool`,
   `Tools/Transform Tool`) one key over so nothing collides.

This step is optional but makes the two systems coexist cleanly.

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

Adjust these to taste, or extend `ComputeMove` to add vertical movement
(<kbd>Q</kbd>/<kbd>E</kbd>), gamepad support, or a configurable speed exposed
through **Preferences**.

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

## Contributing

Issues and pull requests are welcome. This is a small, single-purpose tool —
please keep contributions focused on Scene View navigation rather than
unrelated editor features.

## License

[MIT](LICENSE) © 2026 Mochammad Yoga Firnanda
