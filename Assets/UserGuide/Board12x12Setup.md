# Board 12x12 Setup

## Objective
Connect each board's 12x12 GridLayoutGroup to BoardManager. The first row and column are coordinate labels; the inner 10x10 children are playable cells.

## Steps
1. Create four board roots, each with one 12x12 GridLayoutGroup and 144 direct children ordered left-to-right, top-to-bottom.
2. Leave the top-left, top-right, and bottom-left corner cells blank. Put TMP labels in the top row's inner 10 cells and left column's inner 10 cells.
3. Add BoardManager and assign the four roots to Board Roots in Board 1–4 order. If using one board only, assign its GridLayoutGroup to Grid Transform.
4. Add a Graphic or Image to each inner playable cell. BoardManager adds BoardCellView and assigns coordinates and special cells automatically.

## Verify
- Board 1 labels A–J / 1–10; Board 2 K–T / 1–10; Board 3 A–J / 11–20; Board 4 K–T / 11–20.
- Special labels appear at C4 (+8), A4 Fox, G9 Water; M6 Starter, N3 Tree, K10 Air; A13 Starter, F15 Fire; L20 Starter, L16 Earth.
- Rules: each board's starter is required for its first word; Water adds +1 per word letter; Earth triples letter plus card points; Fox exchanges its card for a blind draw; Tree protects its card; Air shields until a plain-square word; Fire transfers 5 points per invaded-word letter.
- Current board code applies Starter, Water, and Earth scoring. Fox, Tree, Air, and Fire labels are set up; their actions need the card, defense, and invasion systems to resolve them.
