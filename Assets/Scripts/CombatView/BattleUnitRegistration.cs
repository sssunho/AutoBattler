using System;
using UnityEngine;
using RaggedBanner.Characters;

namespace RaggedBanner.Combat.Unity
{
    [Serializable]
    public sealed class BattleUnitRegistration
    {
        [SerializeField]
        HexCharacterView _view;

        [SerializeField]
        BattleTeam _team;

        [SerializeField]
        CharacterClass _unitClass;

        public HexCharacterView View => _view;
        public BattleTeam Team => _team;
        public CharacterClass UnitClass => _unitClass;
    }
}
