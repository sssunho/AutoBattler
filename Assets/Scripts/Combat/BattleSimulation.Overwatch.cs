using System.Collections.Generic;
using RaggedBanner.HexGrid;

namespace RaggedBanner.Combat
{
    public sealed partial class BattleSimulation
    {
        public bool CanPrepareOverwatch(int unitId)
        {
            return CanSelectSkill(unitId, SkillType.Overwatch).CanUse;
        }

        bool ExecutePrepareOverwatch(int unitId, HexDirection direction)
        {
            if ((uint)direction >= 6 || !CanPrepareOverwatch(unitId))
            {
                return false;
            }

            _board.TryGetUnit(unitId, out HexCharacter unit);
            SpendSkillCost(unit);
            unit.SetFacing(direction);
            RefreshDetection();
            unit.PrepareOverwatch(direction);
            Reveal(unit);
            _turnOrder.MoveToNextTurn(_board);
            BeginCurrentTurn();
            return true;
        }

        public void CopyOverwatchStates(List<BattleOverwatchState> destination)
        {
            destination?.Clear();

            if (destination == null || _state != BattleState.Running)
            {
                return;
            }

            foreach (HexCharacter unit in _board.Units)
            {
                if (unit.IsOverwatching)
                {
                    unit.Skills.GetRange(SkillType.Overwatch, out int minRange, out int maxRange);
                    destination.Add(new BattleOverwatchState(unit.Id, unit.Coordinate,
                        unit.OverwatchDirection, maxRange, minRange));
                }
            }
        }
    }
}
