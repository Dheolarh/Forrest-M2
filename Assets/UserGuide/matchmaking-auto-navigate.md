# Matchmaking Auto-Navigate to Game Scene

## Objective
When the Matchmaking panel is shown in the **Menu** scene, wait `{x}` seconds, then load the **Game** scene.
Closing the panel (red X) before `{x}` elapses cancels the navigation.

## Step-by-Step Plan

1. Open `Assets/Scenes/Menu.unity`.
2. Select the GameObject holding **`MainMenuController`** (usually the Canvas root).
3. In the Inspector, find the new **Matchmaking Navigation** header.
4. Set values:

   | Field | Meaning | Default |
   |---|---|---|
   | `Matchmaking Duration` | `{x}` — seconds to wait after the panel shows | `3` |
   | `Game Scene Name` | Scene to load (must exist in Build Settings) | `Game` |

5. Verify the previous **Matchmaking Panel** references are still assigned
   (`Matchmaking Group`, `Matchmaking Transform`, `Play Online Button`, `Close Matchmaking Button`).
6. Open `File > Build Settings` (Unity 6: `File > Build Profiles`) and confirm scene order / inclusion:

   - `Splash` (index 0)
   - `Menu`
   - `Game`

   `Game` must be **in** the build, otherwise `LoadSceneAsync("Game")` fails.
7. Save the scene (`Ctrl+S`).

## Verification Checklist

- [ ] Enter Play Mode in the `Menu` scene.
- [ ] Press **Play Online** → Matchmaking panel opens.
- [ ] Wait `{x}` seconds → **Game** scene loads automatically.
- [ ] Press **Play Online**, then close via the red X **before** `{x}` seconds → no scene load occurs, and you stay in Menu.
- [ ] Press **Play Online** twice quickly → only one scene load happens.
- [ ] Leave Play Mode cleanly (no console errors about coroutines or missing scene).

## Troubleshooting

| Symptom | Cause | Fix |
|---|---|---|
| Nothing happens after `{x}` seconds | `Game` not in Build Settings | Add `Game` to the build scene list |
| Warning/error "Scene 'Game' couldn't be loaded" | Scene name mismatch (case-sensitive) | Match `Game Scene Name` to the exact asset filename |
| Loads immediately (no delay) | `Matchmaking Duration` is `0` or negative | Set it to a value above `0` |
| Still loads after closing panel | Coroutine not cancelled | Confirm `CloseMatchmaking` is wired to the red X button |
| Two loads / flicker | Double press fired two coroutines | Already guarded by `isLoadingScene`; check for duplicate controllers in scene |
