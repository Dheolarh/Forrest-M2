using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Forest.Board
{
    [DisallowMultipleComponent]
    public sealed class BoardView : MonoBehaviour
    {
        [Header("Board Identity")]
        [SerializeField] private BoardId boardId = BoardId.Board1;
        [SerializeField] private Transform gridTransform;
        [SerializeField] private Transform columnsTransform;
        [SerializeField] private Transform rowsTransform;

        [Header("10x10 Grid Slots")]
        [SerializeField] private GridCellSlot[] gridSlots = new GridCellSlot[100];

        [Header("Special Cells (Starter, Tree, Fox, Vine)")]
        [SerializeField] private List<UniqueCellSlot> specialCells = new();

        public BoardId BoardId => boardId;
        public Transform GridTransform => gridTransform;
        public Transform ColumnsTransform => columnsTransform;
        public Transform RowsTransform => rowsTransform;

        private readonly List<BoardCellView> _cellViews = new(100);
        public IReadOnlyList<BoardCellView> CellViews => _cellViews;

        public void ConfigureReferences(BoardId id, Transform grid, Transform columns, Transform rows)
        {
            boardId = id;
            gridTransform = grid;
            columnsTransform = columns;
            rowsTransform = rows;
        }

        public void PopulateFromGrid()
        {
            if (gridTransform == null)
            {
                gridTransform = FindChildByName(transform, "Grid");
            }
            if (columnsTransform == null)
            {
                columnsTransform = FindChildByName(transform, "Colums") ?? FindChildByName(transform, "Columns");
            }
            if (rowsTransform == null)
            {
                rowsTransform = FindChildByName(transform, "Rows");
            }

            if (gridSlots == null || gridSlots.Length != 100)
            {
                gridSlots = new GridCellSlot[100];
            }

            specialCells.Clear();
            _cellViews.Clear();

            if (gridTransform == null) return;

            int idInt = (int)boardId;
            BoardDefinition def = BoardDefinition.FromGridTransform(idInt, gridTransform, 8);
            int count = Mathf.Min(gridTransform.childCount, 100);

            for (int i = 0; i < count; i++)
            {
                int row = i / BoardGrid.Size;
                int col = i % BoardGrid.Size;
                string globalCoord = BoardCoordinates.ToGlobalCoordinate(idInt, col, row);

                Transform cellTf = gridTransform.GetChild(i);
                Image img = cellTf.GetComponent<Image>();
                gridSlots[i] = new GridCellSlot(globalCoord, img);

                if (!cellTf.TryGetComponent<BoardCellView>(out var cellView))
                {
                    cellView = cellTf.gameObject.AddComponent<BoardCellView>();
                }

                CellType cellType = def.GetCellType(col, row);
                int starterBonus = cellType == CellType.Starter ? def.StarterBonus : 0;
                cellView.Initialize(col, row, cellType, starterBonus);
                _cellViews.Add(cellView);

                if (cellType != CellType.Plain)
                {
                    specialCells.Add(new UniqueCellSlot(boardId, cellType, globalCoord, img));
                }
            }
        }

        public BoardDefinition BuildDefinition()
        {
            Transform target = gridTransform != null ? gridTransform : FindChildByName(transform, "Grid");
            int idInt = (int)boardId;
            return BoardDefinition.FromGridTransform(idInt, target, 8);
        }

        public IReadOnlyList<BoardCellView> CacheCellViews(BoardDefinition def, Action<BoardCellView> onClick)
        {
            _cellViews.Clear();
            Transform target = gridTransform != null ? gridTransform : FindChildByName(transform, "Grid");
            if (target == null) return _cellViews;

            int count = Mathf.Min(target.childCount, 100);
            for (int i = 0; i < count; i++)
            {
                Transform cellTf = target.GetChild(i);
                if (!cellTf.TryGetComponent<BoardCellView>(out var cellView))
                {
                    cellView = cellTf.gameObject.AddComponent<BoardCellView>();
                }

                int row = i / BoardGrid.Size;
                int col = i % BoardGrid.Size;
                CellType cellType = def.GetCellType(col, row);
                int starterBonus = cellType == CellType.Starter ? def.StarterBonus : 0;

                cellView.Initialize(col, row, cellType, starterBonus);
                if (onClick != null)
                {
                    cellView.Clicked -= onClick;
                    cellView.Clicked += onClick;
                }
                _cellViews.Add(cellView);
            }

            return _cellViews;
        }

        public static Transform FindChildByName(Transform parent, string targetName)
        {
            if (parent == null) return null;
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (string.Equals(child.name, targetName, StringComparison.OrdinalIgnoreCase))
                {
                    return child;
                }
                Transform nested = FindChildByName(child, targetName);
                if (nested != null) return nested;
            }
            return null;
        }
    }
}
