# Splash Screen Animation Setup & Wiring Guide

## Objective
Configure the entrance animation on the splash screen:
1. At scene launch, the Company Logo starts completely invisible and plays a slow fade-in.
2. Once the Company Logo finishes fading in, the attached secondary image (which was initially hidden) becomes active and slides smoothly upward into its authored resting position.
3. The company logo panel remains visible for the configured duration (`Company Logo Duration`).
4. Crossfade from the Company Logo panel to the Game Logo panel.
5. Reveal Game Logo, hold, and transition to the Menu scene.

---

## Step-by-Step Plan

### 1. Hierarchy Verification
Open `Splash.unity` in the Unity Editor and inspect your Canvas hierarchy:
```text
Canvas
├── CompanyLogo (contains CanvasGroup)
│   ├── CompanyLogoImage (UI Image with company logo sprite)
│   └── AttachedImage (UI Image with the attached image/text/badge)
├── GameLogo (contains CanvasGroup or SpriteRenderer)
│   └── ...
└── (Optional) TransitionOverlay (Black UI Image with CanvasGroup)
```
> **Note:** The `AttachedImage` can either be placed directly under `CompanyLogo` or alongside it. Having it under `CompanyLogo` ensures it automatically crossfades with the parent panel when transitioning to the Game Logo.

### 2. Configure the Attached Image Position
1. Position the `AttachedImage` in your scene view exactly where you want it to **rest** after sliding up.
2. The script will automatically record this authored position as its resting position, offset it downwards, hide it on launch, and animate it upward into this exact spot.

### 3. Inspector Wiring on `SplashScreenController`
Select the GameObject with [SplashScreenController](file:///d:/Unity%20Games/Forest/Assets/Scripts/UI/Splash/SplashScreenController.cs) (typically `Canvas`):

1. **UI Groups**:
   - **Company Logo Group**: Drag the `CompanyLogo` GameObject (must have a `CanvasGroup` component attached).
   - **Company Attached Image Transform**: Drag the `AttachedImage` `RectTransform`.
   - **Game Logo Group**: Drag `GameLogo` (with `CanvasGroup`).
   - **Game Logo Transform**: Drag the `GameLogo` `RectTransform` (or child logo).
   - **Transition Overlay Group**: Drag your black fade overlay (if present).

2. **Company Logo Entrance Animation**:
   - **Company Fade In Duration**: `1.5` to `2.0` seconds (adjust for desired fade speed).
   - **Company Fade In Ease**: `InOutSine` (or `InQuad`).
   - **Attached Image Slide Duration**: `0.8` seconds.
   - **Attached Image Slide Offset Y**: `-80` to `-120` (pixels below resting spot to start the slide from; negative moves it downwards).
   - **Attached Image Slide Ease**: `OutCubic` (smooth deceleration into place).

3. **Timing**:
   - **Company Logo Duration**: Set to how many seconds the company logo and attached image should stay visible *after* the entrance animations finish before transitioning to the game logo (e.g. `3.0` or `4.0` seconds).

---

## Verification Checklist
- [ ] At scene start, the company logo starts invisible and gently fades in.
- [ ] The attached image is not visible during the fade-in.
- [ ] Once the company logo reaches full opacity, the attached image appears and slides upward into its authored resting position.
- [ ] The screen holds for the configured `Company Logo Duration`.
- [ ] The company logo panel crossfades smoothly into the game logo panel.
- [ ] The game logo appears, holds, and transitions to the `Menu` scene.

---

## Troubleshooting
- **Attached image slides in the wrong direction**: Ensure `Attached Image Slide Offset Y` is a **negative** value (e.g., `-80f`), which starts it below its resting position.
- **Attached image does not slide or appears immediately**: Verify that `Company Attached Image Transform` is properly dragged into the Inspector slot.
- **Company logo does not fade**: Confirm that `CompanyLogo` has a `CanvasGroup` component attached and is assigned to `Company Logo Group`.
