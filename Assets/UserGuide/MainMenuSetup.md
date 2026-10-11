# Main Menu Setup & Wiring Guide

## Objective
Wire the `MainMenuController` component in `Assets/Scenes/Menu.unity` to manage:
1. First-time player onboarding (`PlayerInfoPanel` requires 3+ characters before closing).
2. Soft blur/fade backdrop blocker behind all modals.
3. Open/Close navigation for `SettingsPanel`.
4. Open/Close navigation for `MatchmakingPanel`.

---

## Step-by-Step Plan

### 1. Backdrop Blocker Setup
1. In `Menu.unity`, under `Canvas`, right-click $\rightarrow$ **UI** $\rightarrow$ **Image**.
2. Rename it to `Backdrop`.
3. Drag `Backdrop` in the Hierarchy so it sits **above** the modal panels (`PlayerInfoPanel`, `SettingsPanel`, `MatchmakingPanel`) but **below** them in rendering order (right above `PlayerInfoPanel` in the hierarchy list).
4. In RectTransform, hold `Alt + Shift` and click the bottom-right expand anchor to cover the entire screen.
5. Set its **Color** to `#000000` with **Alpha ~ 160** (`0.63`) for a dark blurred-glass effect.
6. Click **Add Component** $\rightarrow$ **Canvas Group**.

### 2. Add CanvasGroup to Modal Panels
Ensure each modal panel can animate its alpha and block raycasts:
1. Select **`PlayerInfoPanel`** $\rightarrow$ Add Component $\rightarrow$ **Canvas Group**.
2. Select **`SettingsPanel`** $\rightarrow$ Add Component $\rightarrow$ **Canvas Group**.
3. Select **`MatchmakingPanel`** $\rightarrow$ Add Component $\rightarrow$ **Canvas Group**.

### 3. Attach `MainMenuController`
1. Select **`Canvas`** (or create an empty GameObject named `MenuManager`).
2. Click **Add Component** $\rightarrow$ `MainMenuController` (from `Forest.UI.Menu`).
3. Wire the Inspector fields:
   - **Backdrop Group**: Drag `Backdrop` (CanvasGroup).
   - **Player Info Group**: Drag `PlayerInfoPanel` (CanvasGroup).
   - **Player Info Transform**: Drag `PlayerInfoPanel` (RectTransform).
   - **Name Input Field**: Drag `PlayerInfoPanel/InputField (TMP)`.
   - **Accept Button**: Drag `PlayerInfoPanel/Accept` (Button).
   - **Settings Group**: Drag `SettingsPanel` (CanvasGroup).
   - **Settings Transform**: Drag `SettingsPanel` (RectTransform).
   - **Open Settings Button**: Drag `UIPanel/Header/settings` (Button).
   - **Close Settings Button**: Drag `SettingsPanel/Header/Back` (Button).
   - **Matchmaking Group**: Drag `MatchmakingPanel` (CanvasGroup).
   - **Matchmaking Transform**: Drag `MatchmakingPanel` (RectTransform).
   - **Play Online Button**: Drag `UIPanel/Actions/Play Online` (Button).
   - **Close Matchmaking Button**: Drag `MatchmakingPanel/Header/Back` (Button).
   - **Modal Transition Duration**: `0.35`

---

## Verification Checklist
- [ ] On first launch (no name saved in `PlayerPrefs`), `PlayerInfoPanel` opens with a soft fade/pop over the blurred backdrop.
- [ ] Typing less than 3 characters and clicking "Accept" shakes the panel and keeps it open.
- [ ] Typing 3 or more characters and clicking "Accept" saves the name and smoothly closes `PlayerInfoPanel`.
- [ ] Restarting Play mode skips `PlayerInfoPanel` (name already saved).
- [ ] Clicking the Settings gear icon smoothly pops open `SettingsPanel` with backdrop blur; clicking Back smoothly closes it.
- [ ] Clicking "Play Online" smoothly pops open `MatchmakingPanel`; clicking Back smoothly closes it.

---

## Troubleshooting & Reset
- **Testing First Run Again:**
  - In Unity, you can clear `PlayerPrefs` at any time via menu: **Edit $\rightarrow$ Clear All PlayerPrefs**, or in code via `PlayerPrefs.DeleteKey("PlayerName")`.
