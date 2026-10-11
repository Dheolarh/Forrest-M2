# Company Attached Image Fade

## Objective

Fade only the company logo's attached UI Image from alpha 0 to alpha 1 over three seconds.

## Step-by-Step Plan

1. In the Splash scene hierarchy, expand `Canvas > CompanyLogo > BackgroundLayer > MLP > Logo`.
2. Select its child named `Image` (the object assigned to `Company Attached Image Transform` on `SplashScreenController`).
3. Add the `CompanyAttachedImageFade` component to that same child. It requires the existing `Image` component.
4. Leave the component's Duration at `3` seconds.
5. Keep the parent `CompanyLogo` Canvas Group Alpha at `1` if the parent group should not add a second fade.
6. Save the scene.

## Verification Checklist

- On Play, the attached Image starts transparent and reaches its configured Image alpha after three seconds.
- Sibling objects such as `Games` do not receive this component and are not changed by it.
- UI Effect remains on the Image and can continue to apply its own visual effect.

## Troubleshooting

- If the Image stays hidden, confirm the component is enabled and is attached to the child with the `Image` component.
- If the fade runs more than once, confirm there is only one `CompanyAttachedImageFade` component on that object.
- If the parent logo still fades as a whole, inspect the `CompanyLogo` Canvas Group and the splash controller's `Company Logo Group` behavior.
