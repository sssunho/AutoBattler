using RaggedBanner.HexGrid;

namespace RaggedBanner.Combat
{
    public sealed partial class BattleSimulation
    {
        public uint VisibilityVersion => _visibilityVersion;

        public bool HasSkillLineOfSight(HexCharacter actor, SkillType skill, HexCoordinate origin, HexCoordinate target)
        {
            return _targeting.HasSkillLineOfSight(actor, skill, origin, target);
        }

        void RefreshDetection()
        {
            InvalidateVisibility();

            foreach (HexCharacter unit in _board.Units)
            {
                if (unit.IsStealthed && !unit.IsInvisible && _targeting.IsDetected(unit))
                {
                    unit.ClearStealth();
                }
            }
        }

        void Reveal(HexCharacter unit)
        {
            if (unit.ClearStealth())
            {
                InvalidateVisibility();
            }
        }

        void InvalidateVisibility()
        {
            unchecked
            {
                _visibilityVersion++;
            }
        }
    }
}
