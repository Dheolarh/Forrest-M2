# Letter Tile Setup

## Objective
Use the rulebook's 150-tile letter set. `LetterTileView` displays a letter and its point value on the prefab you create.

| Letter | Count | Points | Letter | Count | Points | Letter | Count | Points | Letter | Count | Points |
|---|---:|---:|---|---:|---:|---|---:|---:|---|---:|---:|
| A | 14 | 1 | B | 4 | 3 | C | 4 | 3 | D | 6 | 3 |
| E | 17 | 1 | F | 3 | 5 | G | 5 | 3 | H | 5 | 3 |
| I | 11 | 1 | J | 1 | 10 | K | 2 | 5 | L | 6 | 1 |
| M | 4 | 3 | N | 7 | 1 | O | 9 | 1 | P | 4 | 3 |
| Q | 1 | 15 | R | 9 | 1 | S | 10 | 1 | T | 10 | 1 |
| U | 7 | 1 | V | 2 | 5 | W | 4 | 5 | X | 1 | 10 |
| Y | 3 | 5 | Z | 1 | 15 |  |  |  |  |  |  |

## Steps
1. Create one tile prefab with two TextMeshPro components: letter and weight.
2. Add `LetterTileView` to the prefab root and assign its Letter Text and Weight Text fields.
3. Assign `Rack Content Transform` for the player, `Opponent Rack Content Transform`, and `Tile Prefab` on `TileRackController`. Empty racks spawn 8 tiles at runtime.

## Verify
- `TileBag` creates 150 logical tiles and both 8-tile racks draw from that shared shuffled bag. It does not instantiate 150 GameObjects.
- A and E (14 and 17), I (11), O (9), and U (7) total 58 of 150 tiles, about 4 in 10. This is a natural distribution; each rack is not forced to have exactly 3 vowels.
- Tile point value is separate from the number of copies in the sack. Opponent letters are hidden by default.
