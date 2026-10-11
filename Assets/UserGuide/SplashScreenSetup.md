# Splash Screen Setup & Wiring Guide

## Objective
Coordinate the sequential splash flow:
1. Company logo/video plays on default when the scene starts.
2. Wait `{companyLogoDuration}` seconds.
3. Crossfade to Game Logo animation using DOTween.
4. Hold Game Logo for `{gameLogoHoldDuration}` seconds.
5. Smoothly fade out and transition to `Menu.unity`.

---

## Step-by-Step Plan

### 1. Canvas Hierarchy
Ensure your `Splash.unity` Canvas has:
```
Splash
├── Main Camera
├── Global Light 2D
├── Canvas
│   ├── CompanyLogo (contains your RawImage with VideoPlayer)
│   ├── GameLogo
│   │   ├── BackgroundLayer
│   │   └── Logo
│   └── (Optional) TransitionOverlay (Black Image covering full screen)
└── EventSystem
```

### 2. Fade Components
1. Add a **Canvas Group** to `CompanyLogo` so the controller can fade the company logo UI.
2. If the game logo uses a UI `Image`, add a **Canvas Group** to `GameLogo`.
3. If the game logo uses a **SpriteRenderer**, assign its Transform in **Game Logo Transform**. The controller finds and fades the SpriteRenderer on that same object, and uses its authored scale for the reveal animation.
4. (Optional) Add a **Canvas Group** to a black `TransitionOverlay` image covering the full screen (Alpha = 0).

### 3. Attach & Wire `SplashScreenController`
1. Select **`Canvas`** in the Hierarchy.
2. Ensure **`SplashScreenController`** is attached.
3. Wire the fields in the Inspector:
   - **Company Logo Group**: Drag `CompanyLogo`
   - **Game Logo Group**: Drag `GameLogo` when the game logo uses a UI `Image`; leave empty for a `SpriteRenderer` logo.
   - **Game Logo Transform**: Drag the object with the game logo graphic (for a `SpriteRenderer`, drag the `Logo` child itself).
   - **Transition Overlay Group**: Drag `TransitionOverlay` (if you have one, or leave empty)
   - **Company Logo Duration**: Set the exact seconds the company video plays (e.g. `4.0` or `5.0`)
   - **Cross Fade Duration**: `0.6`
   - **Game Logo Hold Duration**: `2.0`
   - **Next Scene Name**: `Menu`

---

## Verification
- Press **Play** in Unity.
- Company logo video plays normally.
- After the exact seconds you configured, it smoothly crossfades to Game Logo.
- Game logo displays and then transitions cleanly to the Menu scene.
