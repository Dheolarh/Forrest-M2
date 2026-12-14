# Board Logic Setup

## Objective
Wire BoardManager and TileRackController to the 100-cell grid, headers, rack, and coin score text in Game.unity.

## Steps
1. Open `Assets/Scenes/Game.unity`.
2. Add `BoardManager` to `GameCanvas/Board Section`.
3. In `BoardManager`:
   - `Board Roots`: Drag your 4 board prefabs/GameObjects into Elements 0–3 (Board 1 to 4).
   - `Grid Slots`: Right-click header -> "Populate 100 Grid Slots From Children", or drag cell Images into 1A..1J, 2A..2J ... 10A..10J slots.
   - `Unique Cell Slots`: Drag unique cell Images into the Starter, Fox, Water, Tree, Air, Fire, Earth slots.
   - Assign `Total Coin Text`: `GameCanvas/Players Section/Player/ScoreText/Text (TMP)`.
4. Add `TileRackController` to `GameCanvas/Rack` (assign `Rack/Tiles/Viewport/Content`).
5. Enter Play Mode.

## Verify
- Board 1 starts active with starter `C4` and special cells styled.
- Slotted cell Images reflect their respective grid and unique cell assignments.
- Selecting board via `Selected Board` enum updates unique cells and headers.
