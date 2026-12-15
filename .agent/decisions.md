Board logic architecture: 4 boards (10x10 each), quadrant coordinate mapping (A1..T20), starter slots (C4, M6, A13, L20), special square rules, dictionary lookup from CSV, scoring calculation with rulebook letter points.
Separated board logic into plain C# models (BoardCoordinates, BoardDefinition, TileValues, WordDictionary, BoardGrid, BoardScoreCalculator) and thin MonoBehaviours (BoardCellView, BoardManager, TileRackController).
Configured 150-tile letter quantities and Appendix F point values from the supplied Forrest M2 Interactive Rulebook; both normal and kids racks use 8 tiles.
TileBag is shared by player and opponent racks; both draw randomly from the rulebook's 150-tile distribution, which yields about 4 vowels in 10 tiles without forcing a fixed vowel count per rack.
TileRackController supports separate player and opponent rack parents and instantiates the assigned tile prefab to fill each rack at runtime.
Added 100 Image grid slots (1A..1J, 2A..2J...) and duplicate UniqueCellSlot list with BoardId enum to BoardManager.
Added boardRoots[4] to BoardManager to enable toggling between 4 separate board prefabs.
Fixed Info Canvas activation: prevented HideInstant from disabling root canvas on Awake, added alwaysShowProfile toggle and parent Canvas activation.
Fixed UIElementAnimator state drift: serialized authored resting pose, removed destructive scale overwrite in Play(), and protected startDelay for out/transient presets.
Configured UIElementAnimator PlayTrigger.WhenEnabled to trigger from panel SetActive(true) and parent Canvas.enabled state changes.
Added startDelay, PlayTrigger (WhenEnabled/WhenSceneStarts/Manual), and Canvas hierarchy detection to UIFrameAnimation.
Added Age button group (8, 9, 10, 11, +) with +0.2 scale bonus animation and TrueShadow toggle to PlayerProfilePanelController.
Configured scene routing so only '+' button (12+) loads Menu and Game; 8, 9, 10, 11 load KidsMenu and KidGame.
Created IntroductionPanelController to display player's first name and hold for configurable duration before scene transition.
14: Made age selection mandatory with button-shake validation in PlayerProfilePanelController; kept Curtain fully active and opaque during async scene loading in IntroductionPanelController to prevent background flash.
15: Fixed kid scene routing so age 11 and below strictly routes to KidsMenu/KidGame via kidAgeThreshold, with plusAgeValue clamped to >= 12.
Built the Kids game screen under AICanvas with UGUI, a shared sliced UI sprite, shared Jua TMP font, and a runtime light/dark theme toggle.
Added a self-contained Unity Editor Reference Viewer under Assets/Tools with a dockable UI Toolkit window, PDFium Windows x64 backend, and unitypackage export menu.
Added MpImageTrueShadowCaster adapter so True Shadow renders MP Image procedural corner masks in its caster pass.
Converted the supplied Scrabble PVP HTML match panel into a Unity UI Toolkit screen with its 15×15 reference preview.
12/1: BoardManager maps the inner 10x10 of a 12x12 GridLayoutGroup to board coordinates; outer headers show the board-specific global columns and rows.
TrueShadow detects MPUIKit.MPImage casters and uses their materialForRendering so procedural shapes, including rounded corners, define the shadow without per-object adapters.

23: Added Forest.Core.PlayerProfile static entry point (player_name, player_age, player_points) backed by PlayerPrefs with legacy key migration and change events; routed SplashScreenController and PlayerProfilePanelController through it.
24: Added GameSystem (GameMode Standard/Family, non-visual GameLevel 1/2/3, MatchSession, GameManager) and AISystem (AIAvatarCatalog, AIProfileGenerator with 8-11 Standard / 12-25 Family ages, AIMatchmaker, AIPlayerController); wired prototype AI matchmaking into MainMenuController.
25: Added GameHudController (PlayerHudSlot for local player & AI opponent avatars, names, zero-start match points, plus zero-alloc TMP countdown timer for Standard mode / disabled in Family mode).
26: Added PictureCardCatalog, PictureCardDeck (shared non-repeating sack, Level 1 deals 4 easy cards each to player and AI without duplicates), PlayerCardHand, PictureCardSlotView (MPImage green outline + 1.15x scale on selected/active card), and PauseCardsController (8-slot Card Grid with pooled active + AddCard empty slots).
27: Added targetWords (string[] + case-insensitive IsTargetWord) alongside pointValue (card weight 3-5) on PictureCardDefinition in PictureCardCatalog.cs.
28: Added CardTrickinessLevel (Seedling 3-4, Sapling 5-7, Tree 8+) and uncapped card weight (3-10, Joker 20) in PictureCardCatalog and PictureCardDeck.
29: Scanned all 60 Picture Card PNGs in Assets/Art/Images/Picture Cards and populated RulebookTargetWords (3 exact Target Words per card, plus Joker detection for both Forrest.png and Joker.png) in PictureCardCatalog.cs.
30: Added drag-and-drop card promotion from Grid B to slot 0 (Grid A) via PictureCardSlotView + PlayerCardHand.MoveToFront, and level-gated level3OnlyButtons (SetActive false in Level 1 & 2) in PauseCardsController.
31: Added DOTween scale/outline selection transitions and position-swap animations (`AnimateMoveFrom`) for card switching in PictureCardSlotView and PauseCardsController.
32: Added SelectedCardPanelController and tap-already-selected-card inspection in PauseCardsController with close/backdrop button dismissal and DOTween pop-in/out.
33: Added OpenPauseFrame, ClosePauseFrame, and openOnGameStart (default true) to PauseCardsController with DOTween fade/scale transitions.
34: Created reusable BoardSwitcher.cs for swipe/button board switching among active MatchSession players with DOTween slide+fade transitions and temporary VerticalLayoutGroup pause.
35: Wired Board A-D authored grids to BoardManager via BoardDefinition.FromGridTransform using only the 4 new-rulebook special CellTypes (Starter, Tree, Fox, Vine), removing legacy Water/Air/Fire/Earth types.
36: Added per-board BoardView.cs component on Board A-D (each holding its own 10x10 Grid, Colums, Rows, 100 gridSlots, and specialCells) and updated BoardManager/BoardWiringMenu to resolve "Grid" by name instead of GetComponentInChildren<GridLayoutGroup>.
37: Replaced old specs with forrest-m2-ai-builder-spec.md from Forrest_M2_Illustrated_Interactive_Rulebook.pdf + Forrest_Revised_Flow_Chart.pdf; updated Booster Cell rules (all 4 Starters +8 once, Vine 2x tile points, Tree +5 coins once/word, Fox optional 1-tile rack swap, each special cell scores once).
38: Removed legacy GameMode (Normal/Kids) and separate opponentRackContentTransform from TileRackController; shared rackContentTransform now swaps between tilePrefab and opponentTilePrefab via ShowRackForPlayer(playerIndex).
39: Added RackTileDragHandler (Y-offset above fingertip, letter-only scaled drop onto BoardCellView), BoardNotifier (DOTween fade/scale on Board Section/Notification), and Board A / Starter-first enforcement in BoardManager.TryStageTileFromRack.

41: 40: Exported Forrest_Dictionary_Spreadsheet_1.xlsx (3,351 Master words, 20 Tiny Words, 60 Cards with Target Words & Card Link lists) to Assets/Resources/forrest_dictionary.json; updated TileValues, WordDictionary, BoardPlacement, BoardGrid, BoardScoreCalculator, and BoardManager so any Master/Tiny word is playable, Target Word/Card Link rewards apply once per card, and Target Word does not end card use.

42: 41: Reverted Target Word retention per designer confirmation: playing a Target Word finishes the active Picture Card (BoardManager.CardFinished -> PlayerCardHand.FinishActiveCard moves it to UsedCards and advances to the next card).

43: 42: Enforced rulebook face-down non-active cards in PauseCardsController and PictureCardSlotView: added cardBackSprite on PauseCardsController, blocked inspection/clicking/dragging on face-down cards, and added flip animation when a card becomes active.

47: Added AIStuckHelper (CardLink-first then MasterWord search using AI starter tile + player tiles + board fit) and StuckHelpController (Level 1 Stuck vs Help gating, Help Notifications Frame pop-in/out, AI starter tile placement on Board A, and Response Prefab spawning).

48: Added AIWordSolver and AIPlayController so AI opponents play valid words on their own boards (Board B..D) at human-like intervals, refill from the shared TileBag, advance their Picture Cards, update HUD scores, and update the Notification Section banner.

49: Added Level 2+ 5-then-3 card batching and Shelter tracking: PlayerCardHand tracks HasReceivedSecondBatch, GameManager.FinishActiveCardForPlayer deals 3 more cards from PictureCardDeck when the first 5 finish (firing OnSecondCardBatchDealt) and exposes IsPlayerInShelter(boardIndex).

50: Implemented Level 3 Card Actions: Hold (20s face-down cooldown), Discard (moves active card to UsedCards without auto-draw, leaving an empty '+' slot; 1-word or 30s cooldown), and Buy via CardMarketController (tapping '+' opens Card Market, pays card weight in coins, max 1 in Shelter + 1 after Shelter, not right after Hold).

51: Implemented Level 3 Rescue! via RescueController and TileRackController.SwapLocalTiles: Level 3 only, 1 Rescue in first 5 cards + 1 in last 3, opens Rescue Frame to select 2 rack tiles and swap them with the TileBag.

52: Added MatchmakingPanelController (orbiting search icon, green ring wave pulse, 3-dot wave, 2s prototype search, opponent background color transition + avatar swap animation), paired AvatarEntry (name + sprite) in AIAvatarCatalog, and excludeAvatar filtering in AIProfileGenerator/AIMatchmaker.