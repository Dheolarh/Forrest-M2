# Board Wiring (03Game)

## Objective
Connect `Board A`–`Board D` in `03Game` to `BoardManager` and `BoardSwitcher` with rulebook special-cell detection.

## Steps
1. Open `Assets/Scenes/03Game.unity`.
2. Click **Forest > Wire Boards (03Game)** in the top menu bar.
3. On `Board Section`, assign `Total Coin Text` and `Feedback Text` in `BoardManager` if desired.
4. Save the scene (`Ctrl+S`).

## Verify
1. Enter Play Mode and swipe between active boards; confirm `BoardManager.ActiveBoardId` updates (`1`–`4`) without altering authored cell icons.
2. Inspect any `Tree`, `Fox`, `Vine`, or `Starter Cell` in `Board 1–4/Grid` and confirm its `BoardCellView` `Cell Type` matches its name.
