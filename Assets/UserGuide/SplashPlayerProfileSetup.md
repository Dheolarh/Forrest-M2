# Splash Player Profile & Age Routing Setup Guide

## Objective
Configure the Player Profile / Onboarding panel on a separate Canvas in `Splash.unity` so first-time players can input their name and select their age via a slider (1 to 100), automatically routing them to either `KidsMenu` or `Menu` based on whether their age is 8 or below.

---

## Step-by-Step Plan

### 1. Create the Separate Profile Canvas in `Splash.unity`
1. Open `Splash.unity`.
2. In the Hierarchy, right-click &rarr; **UI** &rarr; **Canvas**.
3. Name it **`ProfileCanvas`**.
4. Configure `Canvas Scaler`:
   - **UI Scale Mode**: `Scale With Screen Size`
   - **Reference Resolution**: `X: 720, Y: 1280` (or `Match Width Or Height` with `0.5`)

### 2. Create the Profile Panel & Hierarchy
Inside `ProfileCanvas`, create the following hierarchy:
```text
ProfileCanvas
└── ProfilePanel (Add CanvasGroup component)
    ├── TitleText (TextMeshPro - "Enter Your Profile")
    ├── NameInputField (TMP_InputField)
    │   └── Placeholder / Text
    ├── AgeSection
    │   ├── AgeLabel (TextMeshPro - "Age:")
    │   ├── AgeDisplay (TextMeshPro - e.g. "1")
    │   └── AgeSlider (UI Slider)
    └── AcceptButton (UI Button)
        └── Text (TextMeshPro - "Continue")
```

### 3. Attach & Wire `PlayerProfilePanelController`
1. Select **`ProfilePanel`**.
2. Click **Add Component** &rarr; search for **`Player Profile Panel Controller`**.
3. Wire the fields in the Inspector:
   - **Panel Group**: Drag `ProfilePanel` (its `CanvasGroup` component).
   - **Panel Transform**: Drag `ProfilePanel` (its `RectTransform`).
   - **Name Input Field**: Drag `NameInputField`.
   - **Age Slider**: Drag `AgeSlider`.
   - **Age Display**: Drag `AgeDisplay` (the TextMeshPro text displaying the age number).
   - **Accept Button**: Drag `AcceptButton`.
   - **Min Name Length**: `3`
   - **Min Age**: `1`
   - **Max Age**: `100`
   - **Default Age**: `1`
   - **Pop Duration**: `0.35`
   - **Accept Delay**: `0.1` (0.1s delay before loading game scene)

### 4. Wire into `SplashScreenController`
1. Select your original **`Canvas`** with `SplashScreenController`.
2. In the Inspector under **Player Onboarding Profile**:
   - **Profile Panel**: Drag `ProfilePanel` (the GameObject with `PlayerProfilePanelController`).
3. Under **Next Scenes (Age-Based Routing)**:
   - **Adult Menu Scene Name**: `Menu` (for returning adults)
   - **Kid Menu Scene Name**: `KidsMenu` (for returning kids)
   - **Adult Game Scene Name**: `Game` (for first-launch adults immediately after profile)
   - **Kid Game Scene Name**: `KidGame` (for first-launch kids immediately after profile)
   - **Route To Game On Profile Complete**: `True` (checked)
   - **Kid Age Threshold**: `8`

### 5. Build Settings Verification
Open **File** &rarr; **Build Settings**:
Ensure all five target scenes are listed in **Scenes In Build**:
- `Splash` (Index 0)
- `Menu`
- `KidsMenu`
- `Game`
- `KidGame`

---

## Verification Checklist
- [ ] On first launch, Company Logo and Game Logo play normally.
- [ ] After Game Logo fades out, `ProfilePanel` smoothly pops up with punchy scaling and fade-in.
- [ ] Age slider is initialized at `1` and clamped between `1` and `100`.
- [ ] Dragging the slider dynamically updates `AgeDisplay` in whole numbers.
- [ ] Entering fewer than 3 characters and clicking Accept triggers a shake animation without proceeding.
- [ ] Entering a valid name, setting Age $> 8$, and clicking Accept:
  - 0.1s delay occurs with tactile button punch.
  - Immediately loads **`Game`** scene without extra overlay delay.
- [ ] Entering a valid name, setting Age $\le 8$, and clicking Accept:
  - 0.1s delay occurs with tactile button punch.
  - Immediately loads **`KidGame`** scene without extra overlay delay.
- [ ] On subsequent launches (when profile already exists):
  - Profile modal is skipped entirely.
  - Loads **`Menu`** if saved age $> 8$, or **`KidsMenu`** if saved age $\le 8$.

---

## Troubleshooting
- **To test first-time onboarding repeatedly**: In the Inspector, right-click the **`Player Profile Panel Controller`** component header and click **"Clear Saved Profile (Test First Launch)"**.
- **Slider moves in fractions (e.g., 5.3)**: `PlayerProfilePanelController` automatically enforces `wholeNumbers = true` on `Awake()`.
- **Panel doesn't pop up**: Verify that `Profile Panel` is dragged into the `SplashScreenController` slot.
