# Static Splash Logo Images

## Objective
Display the company and game logos as static uGUI Images, crossfade between them, and remove the company logo Animator and SpriteRenderer.

## Step-by-Step Plan
1. Open `Assets/Scenes/Splash.unity` in Unity 6.4.
2. Under `CompanyLogo`, remove the animated `SplashScreen` child that has the Animator and SpriteRenderer. Create a UI Image under `CompanyLogo` and assign the static company logo sprite.
3. Under `GameLogo`, remove the `SpriteRenderer` from `Logo`. Add a UI Image to the logo object (or create a UI Image child if required to retain its RectTransform) and assign the game logo sprite.
4. Ensure `CompanyLogo` and `GameLogo` each have a Canvas Group. Keep both groups assigned in the Canvas `SplashScreenController` fields.
5. Leave the optional `TransitionOverlay` Canvas Group assigned with alpha 0 if the splash should fade to black before loading the menu.
6. Save `Splash.unity`.

## Verification Checklist
- Both logo graphics are UI Images with assigned sprites.
- Neither logo uses a SpriteRenderer; the company logo has no Animator.
- The company logo is visible at scene start.
- After the configured company duration, the company logo fades out and the game logo fades in.
- The game logo remains visible for its configured hold duration and the splash then transitions to the menu.

## Troubleshooting
- If a logo is missing, select its Image and confirm its Source Image is assigned and its color alpha is 1.
- If both logos remain visible, verify the corresponding Canvas Groups are assigned to the controller and that `GameLogo` starts with alpha 0.
- If the company logo is not centered or sized correctly, adjust the Image RectTransform anchors and dimensions under the Canvas.
