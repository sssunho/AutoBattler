using System;
using RaggedBanner.HexGrid;
using UnityEngine;

namespace RaggedBanner.BattleMaps
{
    [Serializable]
    public sealed class BattleMapBlockedCell
    {
        [SerializeField]
        int _q;

        [SerializeField]
        int _r;

        public HexCoordinate Coordinate => new HexCoordinate(_q, _r);

        public BattleMapBlockedCell(HexCoordinate coordinate)
        {
            _q = coordinate.Q;
            _r = coordinate.R;
        }
    }
}
