using System;
using System.Collections.Generic;
using UnityEngine;

namespace Forest.Board
{
    public sealed class BoardDefinition
    {
        public int BoardId { get; }
        public BoardCoordinate StarterCoordinate { get; }
        public int StarterBonus { get; }
        public IReadOnlyDictionary<BoardCoordinate, CellType> SpecialCells { get; }

        public BoardDefinition(int boardId, BoardCoordinate starterCoord, int starterBonus, Dictionary<BoardCoordinate, CellType> specialCells)
        {
            BoardId = boardId;
            StarterCoordinate = starterCoord;
            StarterBonus = starterBonus;
            SpecialCells = specialCells;
        }

        public CellType GetCellType(int col, int row)
        {
            var coord = new BoardCoordinate(col, row);
            if (coord == StarterCoordinate) return CellType.Starter;
            return SpecialCells.TryGetValue(coord, out var type) ? type : CellType.Plain;
        }

        public static BoardDefinition FromGridTransform(int boardId, Transform gridTransform, int fallbackStarterBonus = 8)
        {
            BoardDefinition fallback = GetDefinition(boardId);
            if (gridTransform == null || gridTransform.childCount < BoardGrid.Size * BoardGrid.Size)
            {
                return fallback;
            }

            var special = new Dictionary<BoardCoordinate, CellType>();
            BoardCoordinate starterCoord = fallback.StarterCoordinate;
            int starterBonus = fallbackStarterBonus;
            bool foundStarter = false;

            int count = Mathf.Min(gridTransform.childCount, BoardGrid.Size * BoardGrid.Size);
            for (int i = 0; i < count; i++)
            {
                string childName = gridTransform.GetChild(i).name;
                int row = i / BoardGrid.Size;
                int col = i % BoardGrid.Size;
                var coord = new BoardCoordinate(col, row);

                if (childName.IndexOf("Starter", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    starterCoord = coord;
                    foundStarter = true;
                    if (childName.IndexOf("+8", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        starterBonus = 8;
                    }
                    continue;
                }

                CellType parsed = ParseCellTypeFromName(childName);
                if (parsed != CellType.Plain)
                {
                    special[coord] = parsed;
                }
            }

            if (!foundStarter)
            {
                starterCoord = fallback.StarterCoordinate;
                starterBonus = fallback.StarterBonus;
            }

            return new BoardDefinition(boardId, starterCoord, starterBonus, special);
        }

        public static CellType ParseCellTypeFromName(string objectName)
        {
            if (string.IsNullOrEmpty(objectName)) return CellType.Plain;
            if (objectName.IndexOf("Tree", StringComparison.OrdinalIgnoreCase) >= 0) return CellType.Tree;
            if (objectName.IndexOf("Fox", StringComparison.OrdinalIgnoreCase) >= 0) return CellType.Fox;
            if (objectName.IndexOf("Vine", StringComparison.OrdinalIgnoreCase) >= 0) return CellType.Vine;
            if (objectName.IndexOf("Starter", StringComparison.OrdinalIgnoreCase) >= 0) return CellType.Starter;
            return CellType.Plain;
        }

        public static BoardDefinition CreateBoard1()
        {
            var special = new Dictionary<BoardCoordinate, CellType>
            {
                { new BoardCoordinate(0, 0), CellType.Tree },
                { new BoardCoordinate(9, 0), CellType.Tree },
                { new BoardCoordinate(0, 9), CellType.Tree },
                { new BoardCoordinate(9, 9), CellType.Tree },
                { new BoardCoordinate(0, 3), CellType.Fox },
                { new BoardCoordinate(5, 3), CellType.Fox },
                { new BoardCoordinate(2, 2), CellType.Vine },
                { new BoardCoordinate(3, 2), CellType.Vine },
                { new BoardCoordinate(5, 2), CellType.Vine },
                { new BoardCoordinate(7, 2), CellType.Vine },
                { new BoardCoordinate(8, 2), CellType.Vine },
                { new BoardCoordinate(2, 4), CellType.Vine }
            };
            return new BoardDefinition(1, new BoardCoordinate(2, 3), 8, special);
        }

        public static BoardDefinition CreateBoard2()
        {
            var special = new Dictionary<BoardCoordinate, CellType>
            {
                { new BoardCoordinate(0, 0), CellType.Tree },
                { new BoardCoordinate(9, 0), CellType.Tree },
                { new BoardCoordinate(0, 9), CellType.Tree },
                { new BoardCoordinate(9, 9), CellType.Tree },
                { new BoardCoordinate(6, 0), CellType.Fox },
                { new BoardCoordinate(6, 5), CellType.Fox },
                { new BoardCoordinate(5, 2), CellType.Vine },
                { new BoardCoordinate(7, 2), CellType.Vine },
                { new BoardCoordinate(7, 3), CellType.Vine },
                { new BoardCoordinate(7, 5), CellType.Vine },
                { new BoardCoordinate(7, 7), CellType.Vine },
                { new BoardCoordinate(7, 8), CellType.Vine }
            };
            return new BoardDefinition(2, new BoardCoordinate(6, 2), 8, special);
        }

        public static BoardDefinition CreateBoard3()
        {
            var special = new Dictionary<BoardCoordinate, CellType>
            {
                { new BoardCoordinate(0, 0), CellType.Tree },
                { new BoardCoordinate(9, 0), CellType.Tree },
                { new BoardCoordinate(0, 9), CellType.Tree },
                { new BoardCoordinate(9, 9), CellType.Tree },
                { new BoardCoordinate(4, 6), CellType.Fox },
                { new BoardCoordinate(9, 6), CellType.Fox },
                { new BoardCoordinate(7, 5), CellType.Vine },
                { new BoardCoordinate(1, 7), CellType.Vine },
                { new BoardCoordinate(2, 7), CellType.Vine },
                { new BoardCoordinate(4, 7), CellType.Vine },
                { new BoardCoordinate(6, 7), CellType.Vine },
                { new BoardCoordinate(7, 7), CellType.Vine }
            };
            return new BoardDefinition(3, new BoardCoordinate(7, 6), 8, special);
        }

        public static BoardDefinition CreateBoard4()
        {
            var special = new Dictionary<BoardCoordinate, CellType>
            {
                { new BoardCoordinate(0, 0), CellType.Tree },
                { new BoardCoordinate(9, 0), CellType.Tree },
                { new BoardCoordinate(0, 9), CellType.Tree },
                { new BoardCoordinate(9, 9), CellType.Tree },
                { new BoardCoordinate(3, 4), CellType.Fox },
                { new BoardCoordinate(3, 9), CellType.Fox },
                { new BoardCoordinate(2, 1), CellType.Vine },
                { new BoardCoordinate(2, 2), CellType.Vine },
                { new BoardCoordinate(2, 4), CellType.Vine },
                { new BoardCoordinate(2, 6), CellType.Vine },
                { new BoardCoordinate(2, 7), CellType.Vine },
                { new BoardCoordinate(4, 7), CellType.Vine }
            };
            return new BoardDefinition(4, new BoardCoordinate(3, 7), 8, special);
        }

        public static BoardDefinition GetDefinition(int boardId)
        {
            return boardId switch
            {
                1 => CreateBoard1(),
                2 => CreateBoard2(),
                3 => CreateBoard3(),
                4 => CreateBoard4(),
                _ => CreateBoard1()
            };
        }
    }
}
