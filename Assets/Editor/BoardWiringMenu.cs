using Forest.Board;
using Forest.UI.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Forest.Editor
{
    public static class BoardWiringMenu
    {
        [MenuItem("Forest/Wire Boards (03Game)")]
        public static void WireBoardsInScene()
        {
            BoardSwitcher switcher = Object.FindAnyObjectByType<BoardSwitcher>(FindObjectsInactive.Include);
            if (switcher == null)
            {
                Debug.LogError("BoardSwitcher not found in the active scene.");
                return;
            }

            if (!switcher.TryGetComponent<BoardManager>(out var manager))
            {
                manager = Undo.AddComponent<BoardManager>(switcher.gameObject);
            }

            Undo.RecordObject(manager, "Wire Boards");

            SerializedObject so = new SerializedObject(manager);
            so.FindProperty("boardSwitcher").objectReferenceValue = switcher;

            SerializedProperty rootsProp = so.FindProperty("boardRoots");
            rootsProp.arraySize = 4;

            SerializedProperty viewsProp = so.FindProperty("boardViews");
            viewsProp.arraySize = 4;

            Transform[] boardGrids = new Transform[4];
            int wiredCells = 0;

            for (int i = 0; i < 4; i++)
            {
                RectTransform boardRt = switcher.GetBoardTransform(i);
                rootsProp.GetArrayElementAtIndex(i).objectReferenceValue = boardRt != null ? boardRt.gameObject : null;
                if (boardRt == null) continue;

                Transform gridTf = BoardView.FindChildByName(boardRt, "Grid");
                Transform colsTf = BoardView.FindChildByName(boardRt, "Colums") ?? BoardView.FindChildByName(boardRt, "Columns");
                Transform rowsTf = BoardView.FindChildByName(boardRt, "Rows");
                boardGrids[i] = gridTf;

                if (!boardRt.TryGetComponent<BoardView>(out var boardView))
                {
                    boardView = Undo.AddComponent<BoardView>(boardRt.gameObject);
                }

                Undo.RecordObject(boardView, "Configure BoardView");
                boardView.ConfigureReferences((BoardId)(i + 1), gridTf, colsTf, rowsTf);
                boardView.PopulateFromGrid();
                EditorUtility.SetDirty(boardView);

                viewsProp.GetArrayElementAtIndex(i).objectReferenceValue = boardView;
                wiredCells += boardView.CellViews.Count;

                if (i == 0)
                {
                    so.FindProperty("gridTransform").objectReferenceValue = gridTf;
                    so.FindProperty("columnCountTransform").objectReferenceValue = colsTf;
                    so.FindProperty("rowsCountTransform").objectReferenceValue = rowsTf;
                }
            }

            // Populate 100 gridSlots from Board 1's Grid
            SerializedProperty gridSlotsProp = so.FindProperty("gridSlots");
            gridSlotsProp.arraySize = 100;
            if (boardGrids[0] != null)
            {
                int count = Mathf.Min(boardGrids[0].childCount, 100);
                for (int i = 0; i < count; i++)
                {
                    int row = i / BoardGrid.Size;
                    int col = i % BoardGrid.Size;
                    string label = $"{row + 1}{(char)('A' + col)}";
                    SerializedProperty elem = gridSlotsProp.GetArrayElementAtIndex(i);
                    elem.FindPropertyRelative("coordinate").stringValue = label;
                    elem.FindPropertyRelative("image").objectReferenceValue = boardGrids[0].GetChild(i).GetComponent<Image>();
                }
            }

            so.ApplyModifiedProperties();

            // Rebuild UniqueCellSlots from the actual scene grids and wire their Image references
            manager.ResetUniqueCellSlotsToDefault();
            so.Update();
            SerializedProperty uniqueProp = so.FindProperty("uniqueCellSlots");
            for (int i = 0; i < uniqueProp.arraySize; i++)
            {
                SerializedProperty elem = uniqueProp.GetArrayElementAtIndex(i);
                string coordStr = elem.FindPropertyRelative("coordinate").stringValue;
                if (BoardCoordinates.TryFromGlobalCoordinate(coordStr, out int boardId, out int localCol, out int localRow))
                {
                    Transform gridTf = boardGrids[boardId - 1];
                    int childIndex = localRow * BoardGrid.Size + localCol;
                    if (gridTf != null && childIndex >= 0 && childIndex < gridTf.childCount)
                    {
                        elem.FindPropertyRelative("image").objectReferenceValue = gridTf.GetChild(childIndex).GetComponent<Image>();
                    }
                }
            }

            so.ApplyModifiedProperties();

            Transform notifTf = switcher.transform.Find("Notification") ?? BoardView.FindChildByName(switcher.transform, "Notification");
            if (notifTf != null)
            {
                if (!notifTf.TryGetComponent<BoardNotifier>(out var notifier))
                {
                    notifier = Undo.AddComponent<BoardNotifier>(notifTf.gameObject);
                }
                so.Update();
                so.FindProperty("boardNotifier").objectReferenceValue = notifier;
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(notifier);
            }

            EditorUtility.SetDirty(manager);
            EditorSceneManager.MarkSceneDirty(switcher.gameObject.scene);
            Debug.Log($"Wired 4 BoardViews + BoardManager ({wiredCells} cells, 100 gridSlots, {uniqueProp.arraySize} uniqueCellSlots).");
        }

        [MenuItem("Forest/Wire Tile Rack (03Game)")]
        public static void WireTileRackInScene()
        {
            GameObject tileSection = GameObject.Find("Tile Section");
            if (tileSection == null)
            {
                Debug.LogError("Tile Section not found in the active scene.");
                return;
            }

            if (!tileSection.TryGetComponent<TileRackController>(out var rack))
            {
                rack = Undo.AddComponent<TileRackController>(tileSection);
            }

            Transform contentTf = tileSection.transform.Find("Frame/Tiles/Grid/Scroll View/Viewport/Content")
                ?? BoardView.FindChildByName(tileSection.transform, "Content");
            GameObject tilePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Tiles/Tiles.prefab");

            Undo.RecordObject(rack, "Wire Tile Rack");
            SerializedObject so = new SerializedObject(rack);
            so.FindProperty("rackContentTransform").objectReferenceValue = contentTf;
            so.FindProperty("tilePrefab").objectReferenceValue = tilePrefab;
            so.ApplyModifiedProperties();

            EditorUtility.SetDirty(rack);
            EditorSceneManager.MarkSceneDirty(tileSection.scene);
            Debug.Log($"Wired TileRackController on '{tileSection.name}' -> Content: {(contentTf != null ? contentTf.name : "None")}, Prefab: {(tilePrefab != null ? tilePrefab.name : "None")}.");
        }
    }
}
