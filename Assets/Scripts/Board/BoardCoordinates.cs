using System;
using UnityEngine;

namespace Forest.Board
{
    public enum CellType
    {
        Plain,
        Starter,
        Tree,
        Fox,
        Vine
    }

    public readonly struct BoardCoordinate : IEquatable<BoardCoordinate>
    {
        public readonly int Col;
        public readonly int Row;

        public BoardCoordinate(int col, int row)
        {
            Col = col;
            Row = row;
        }

        public bool IsValid => Col >= 0 && Col < 10 && Row >= 0 && Row < 10;

        public bool Equals(BoardCoordinate other) => Col == other.Col && Row == other.Row;
        public override bool Equals(object obj) => obj is BoardCoordinate other && Equals(other);
        public override int GetHashCode() => (Col * 397) ^ Row;
        public static bool operator ==(BoardCoordinate left, BoardCoordinate right) => left.Equals(right);
        public static bool operator !=(BoardCoordinate left, BoardCoordinate right) => !left.Equals(right);

        public override string ToString() => $"({Col}, {Row})";
    }

    public static class BoardCoordinates
    {
        public const int BoardSize = 10;
        public const int LayoutSize = BoardSize + 2;
        public const int LayoutHeaderOffset = 1;

        public static readonly string[] Board1And3Columns = { "A", "B", "C", "D", "E", "F", "G", "H", "I", "J" };
        public static readonly string[] Board2And4Columns = { "K", "L", "M", "N", "O", "P", "Q", "R", "S", "T" };

        public static readonly string[] Board1And2Rows = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "10" };
        public static readonly string[] Board3And4Rows = { "11", "12", "13", "14", "15", "16", "17", "18", "19", "20" };

        public static string[] GetColumnsForBoard(int boardId) => (boardId == 2 || boardId == 4) ? Board2And4Columns : Board1And3Columns;
        public static string[] GetRowsForBoard(int boardId) => (boardId == 3 || boardId == 4) ? Board3And4Rows : Board1And2Rows;

        public static string ToGlobalCoordinate(int boardId, int col, int row)
        {
            if (col < 0 || col >= BoardSize || row < 0 || row >= BoardSize) return string.Empty;
            string colStr = (boardId == 2 || boardId == 4) ? Board2And4Columns[col] : Board1And3Columns[col];
            string rowStr = (boardId == 3 || boardId == 4) ? Board3And4Rows[row] : Board1And2Rows[row];
            return $"{colStr}{rowStr}";
        }

        public static bool TryFromGlobalCoordinate(string globalCoord, out int boardId, out int localCol, out int localRow)
        {
            boardId = 1;
            localCol = 0;
            localRow = 0;

            if (string.IsNullOrEmpty(globalCoord) || globalCoord.Length < 2) return false;

            char colChar = char.ToUpperInvariant(globalCoord[0]);
            if (!int.TryParse(globalCoord.Substring(1), out int rowNum)) return false;

            int globalCol = colChar - 'A';
            if (globalCol < 0 || globalCol >= 20 || rowNum < 1 || rowNum > 20) return false;

            bool isRightHalf = globalCol >= 10;
            bool isBottomHalf = rowNum > 10;

            if (!isRightHalf && !isBottomHalf)
            {
                boardId = 1;
                localCol = globalCol;
                localRow = rowNum - 1;
            }
            else if (isRightHalf && !isBottomHalf)
            {
                boardId = 2;
                localCol = globalCol - 10;
                localRow = rowNum - 1;
            }
            else if (!isRightHalf && isBottomHalf)
            {
                boardId = 3;
                localCol = globalCol;
                localRow = rowNum - 11;
            }
            else
            {
                boardId = 4;
                localCol = globalCol - 10;
                localRow = rowNum - 11;
            }

            return true;
        }
    }
}
