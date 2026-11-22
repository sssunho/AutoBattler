namespace RaggedBanner.Combat
{
    public sealed partial class BattleSimulation
    {
        public uint VisibilityVersion => _visibilityVersion;

        void RefreshDetection()
        {
            InvalidateVisibility();

            foreach (HexCharacter unit in _board.Units)
            {
                if (unit.IsStealthed && !unit.IsInvisible && IsDetected(unit))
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
