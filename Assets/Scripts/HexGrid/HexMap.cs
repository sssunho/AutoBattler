using System;
using System.Collections.Generic;

namespace RaggedBanner.HexGrid
{
    public sealed class HexMap
    {
        readonly HexCell[] _cells;

        public int Width { get; }
        public int Height { get; }

        public HexCell this[HexCoordinate coordinate]
        {
            get
            {
                Validate(coordinate);
                return _cells[GetIndex(coordinate)];
            }
        }

        public HexMap(int width, int height)
            : this(width, height, null)
        {
        }

        public HexMap(int width, int height, IReadOnlyList<HexCoordinate> blockedCells)
        {
            if (width < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(width));
            }

            if (height < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(height));
            }

            Width = width;
            Height = height;
            _cells = new HexCell[checked(width * height)];

            for (int index = 0; index < _cells.Length; index++)
            {
                _cells[index] = new HexCell();
            }

            if (blockedCells == null)
            {
                return;
            }

            for (int i = 0; i < blockedCells.Count; i++)
            {
                HexCoordinate coordinate = blockedCells[i];

                if (!IsValid(coordinate))
                {
                    throw new ArgumentOutOfRangeException(nameof(blockedCells), coordinate, null);
                }

                _cells[GetIndex(coordinate)].IsBlocked = true;
            }
        }

        public bool IsValid(HexCoordinate coordinate)
        {
            return coordinate.Q >= 0
                && coordinate.Q < Width
                && coordinate.R >= 0
                && coordinate.R < Height;
        }

        public bool IsPassable(HexCoordinate coordinate)
        {
            return IsValid(coordinate) && !_cells[GetIndex(coordinate)].IsBlocked;
        }

        public bool TryGetCell(HexCoordinate coordinate, out HexCell cell)
        {
            if (!IsValid(coordinate))
            {
                cell = default;
                return false;
            }

            cell = _cells[GetIndex(coordinate)];
            return true;
        }

        int GetIndex(HexCoordinate coordinate)
        {
            return coordinate.Q + coordinate.R * Width;
        }

        void Validate(HexCoordinate coordinate)
        {
            if (!IsValid(coordinate))
            {
                throw new ArgumentOutOfRangeException(nameof(coordinate), coordinate, null);
            }
        }
    }
}
