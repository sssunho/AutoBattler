namespace RaggedBanner.Combat
{
    public sealed partial class BattleSimulation
    {
        public bool CanEnterStealth(int unitId)
        {
            return CanSelectSkill(unitId, SkillType.Stealth).CanUse;
        }

        bool ExecuteEnterStealth(int unitId)
        {
            if (!CanEnterStealth(unitId))
            {
                return false;
            }

            _board.TryGetUnit(unitId, out HexCharacter unit);
            SpendSkillCost(unit);
            unit.EnterStealth();
            InvalidateVisibility();
            return true;
        }

        public bool CanSelectAmbush(int unitId)
        {
            return CanSelectSkill(unitId, SkillType.Ambush).CanUse;
        }

        public bool CanAmbush(int attackerId, int targetId)
        {
            return CanSelectAmbush(attackerId)
                && _targeting.TryGetOpponents(attackerId, targetId, out HexCharacter attacker, out HexCharacter target)
                && _targeting.IsAmbushTarget(attacker, target);
        }

        bool ExecuteAmbush(int attackerId, int targetId)
        {
            if (!CanAmbush(attackerId, targetId))
            {
                return false;
            }

            _movement.DiscardRemainingPath();
            _actingUnitId = attackerId;
            _targetUnitId = targetId;
            _phase = BattleActionPhase.ReadyToAttack;
            return true;
        }

        bool CanUseAmbush(HexCharacter unit)
        {
            return unit.Health > 0 && unit.IsStealthed && !unit.HasUsedAmbush
                && HasSkillResources(unit, SkillType.Ambush);
        }
    }
}
