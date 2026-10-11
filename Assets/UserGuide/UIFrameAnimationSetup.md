# UI Frame Animation Setup & Wiring Guide

## Objective
Set up the 52-frame image sequence (`frame_001.jpg` .. `frame_052.jpg`) using [UIFrameAnimation.cs](file:///d:/Unity%20Games/Forest/Assets/Scripts/UI/Splash/UIFrameAnimation.cs) to play at a designated time during the splash screen sequence.

---

## Step-by-Step Plan

### 1. Create or Select the UI Image in Hierarchy
1. Open `Splash.unity`.
2. Under your `Canvas` (e.g. inside `CompanyLogo` or wherever you want the animation to appear):
   - Right-click &rarr; **UI** &rarr; **Image**.
   - Name it (e.g. `SplashFrameAnimation`).
   - Position and scale it to your preferred size in the Scene/Game view.

### 2. Attach `UIFrameAnimation` Component
1. Select the new `SplashFrameAnimation` GameObject.
2. In the Inspector, click **Add Component** &rarr; search for **`UI Frame Animation`**.
3. **Configure Settings:**
   - **Target Image:** Auto-assigned (or drag its own Image component).
   - **Frame Rate:** `30` (or `24` fps).
   - **Loop:** `false` (unchecked for one-shot splash animation).
   - **Play On Awake:** `false` (so it waits for `SplashScreenController` to trigger it).
   - **Hide Before Play:** `true` (keeps it invisible until playback begins).
   - **Hide On Complete:** Optional (check if you want it hidden after it finishes).

### 3. Assign the 52 Frames into the Array (Quick Drag-and-Drop)
1. In the Inspector, click the **Lock** icon at the top right of the Inspector window to lock the view to `SplashFrameAnimation`.
2. In the Project window, navigate to `Assets/Art/Video/SplashScreen/`.
3. Select **`frame_001.jpg`**, hold **Shift**, and click **`frame_052.jpg`** to select all 52 frames.
4. Drag all 52 selected sprites and drop them onto the **`Frames`** field header in the locked Inspector.
   *(Unity will automatically populate the entire array with all 52 frames).*
5. Click the **Lock** icon again to unlock the Inspector.

### 4. Wire into `SplashScreenController`
1. Select your **`Canvas`** GameObject in the Hierarchy.
2. In the Inspector under `Splash Screen Controller (Script)` &rarr; **Frame Sequence Animation**:
   - **Frame Animator**: Drag `SplashFrameAnimation` into this slot.
   - **Frame Animation Start Delay**: Set the delay in seconds from scene start when the animation should begin (e.g. `0.8`, `1.2`, `1.5`s).

---

## Verification Checklist
- [ ] At scene start, `SplashFrameAnimation` is hidden.
- [ ] After the configured `Frame Animation Start Delay` seconds, playback begins smoothly at the set frame rate.
- [ ] The animation completes its 52 frames and holds (or hides if configured).
- [ ] The splash screen cleanly crossfades to the Game Logo and transitions to Menu.

---

## Troubleshooting
- **All frames didn't drop into array**: Make sure you locked the Inspector first, then select all 52 sprites and drag onto the word **Frames** (the array name), not into a single element.
- **Image appears before playback starts**: Ensure **Hide Before Play** is checked on `UIFrameAnimation`.
- **Plays too fast or too slow**: Adjust **Frame Rate** (e.g. `24`, `30`, or `60` FPS) directly in the Inspector.
