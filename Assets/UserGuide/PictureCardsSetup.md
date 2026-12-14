# Picture Cards & Pause Grid Setup

## Objective
Wire the 60-card `PictureCardCatalog`, `GameManager`, and `PauseCardsController` so Level 1 deals 4 unique cards each to player and AI and highlights the active card in `Pause Frame`.

## Steps
1. **Create Catalog**: Right-click in Project > **Create > Forest > Cards > Picture Card Catalog**. Click the asset's `⋮` menu > **Populate From Picture Cards Folder** (loads all 60 sprites). Set 4-pt and 5-pt `pointValue` entries if needed.
2. **Wire GameManager**: On your `GameManager` object in `03Game`, assign the `PictureCardCatalog` asset to **Picture Card Catalog**.
3. **Wire Card Prefab**: Open your `Card` prefab, add **PictureCardSlotView**, and assign its `MPImage` to **Card Image** and `Button` to **Button**.
4. **Wire PauseCardsController**: Add **PauseCardsController** to `Pause Frame/Frame/Container/Cards` (or `Pause Frame`). Assign:
   - **Card Grid Parent**: `Card Grid` transform
   - **Card Slot Prefab**: `Card` prefab (with `PictureCardSlotView`)
   - **Add Card Slot Prefab**: `AddCard` prefab (with `Button`)

## Verify
- Enter Play Mode in `03Game`, open `Pause Frame`, and confirm `Card Grid` shows 4 active cards + 4 `AddCard` slots, with slot 0 scaled to `1.15` and outlined in green.
- Click another active card and confirm the green outline and `1.15` scale move to the clicked card.
