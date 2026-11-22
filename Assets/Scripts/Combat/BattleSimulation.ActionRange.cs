using System.Collections.Generic;
using RaggedBanner.HexGrid;

namespace RaggedBanner.Combat
{
    public sealed partial class BattleSimulation
    {
        public bool TryGetActionRange(int unitId, List<HexCoordinate> movementDestinations,
            List<BattleAttackTarget> attackTargets)
        {
            movementDestinations?.Clear();
            attackTargets?.Clear();

            if (movementDestinations == null || attackTargets == null
                || _state != BattleState.Running || IsBusy || CurrentUnitId != unitId
                || !_board.TryGetUnit(unitId, out HexCharacter unit))
            {
                return false;
            }

            _rangePathfinder.FindReachablePositions(_board, unit.Coordinate, unit.MovementRemaining, _rangePositions);

            for (int i = 1; i < _rangePositions.Count; i++)
            {
                movementDestinations.Add(_rangePositions[i].Coordinate);
            }

            if (unit.ActionPoints < unit.Skills.BasicAttack.ActionPointCost)
            {
                return true;
            }

            foreach (HexCharacter candidate in _board.Units)
            {
                if (!CanStartAttack(unitId, candidate.Id, out _, out HexCharacter target))
                {
                    continue;
                }

                if (unit.Skills.IsInRange(SkillType.BasicAttack, unit.Coordinate.DistanceTo(target.Coordinate))
                    && _targeting.HasSkillLineOfSight(unit, SkillType.BasicAttack, unit.Coordinate, target.Coordinate))
                {
                    attackTargets.Add(new BattleAttackTarget(target.Id, false));
                    continue;
                }

                for (int i = 1; i < _rangePositions.Count; i++)
                {
                    if (unit.Skills.IsInRange(SkillType.BasicAttack, _rangePositions[i].Coordinate.DistanceTo(target.Coordinate))
                        && _targeting.HasSkillLineOfSight(unit, SkillType.BasicAttack, _rangePositions[i].Coordinate, target.Coordinate))
                    {
                        attackTargets.Add(new BattleAttackTarget(target.Id, true));
                        break;
                    }
                }
            }

            return true;
        }
    }
}
