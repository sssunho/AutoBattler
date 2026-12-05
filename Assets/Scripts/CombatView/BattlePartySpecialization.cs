using System;
using RaggedBanner.Characters;
using UnityEngine;

namespace RaggedBanner.Combat.Unity
{
    [Serializable]
    public struct BattlePartySpecialization
    {
        [SerializeField, Min(0)]
        int _partyIndex;

        [SerializeField]
        CharacterSpecialization _specialization;

        public int PartyIndex => _partyIndex;
        public CharacterSpecialization Specialization => _specialization;

        public BattlePartySpecialization(int partyIndex, CharacterSpecialization specialization)
        {
            _partyIndex = partyIndex;
            _specialization = specialization;
        }
    }
}
