using RaggedBanner.HexGrid;

namespace RaggedBanner.Combat
{
    sealed class BattleTargeting
    {
        readonly BattleBoard _board;
        readonly BattleSmokeLine _smokeLine = new BattleSmokeLine();

        public BattleTargeting(BattleBoard board)
        {
            _board = board;
        }

        public bool IsVisibleTo(BattleTeam team, int targetId)
        {
            return _board.TryGetUnit(targetId, out HexCharacter target) && target.Health > 0
                && (target.Team == team || !target.IsStealthed);
        }

        public bool TryGetOpponents(int attackerId, int targetId, out HexCharacter attacker, out HexCharacter target)
        {
            attacker = null;
            target = null;
            return attackerId != targetId
                && _board.TryGetUnit(attackerId, out attacker)
                && _board.TryGetUnit(targetId, out target)
                && attacker.Health > 0 && target.Health > 0
                && attacker.Team != target.Team;
        }

        public bool HasSkillLineOfSight(HexCharacter actor, SkillType skill, HexCoordinate origin, HexCoordinate target)
        {
            if (actor == null || !actor.Skills.Contains(skill))
            {
                return false;
            }

            actor.Skills.GetRange(skill, out _, out int maximumRange);
            return _smokeLine.IsClear(_board, origin, target, maximumRange);
        }

        public bool IsDetected(HexCharacter target)
        {
            foreach (HexCharacter observer in _board.Units)
            {
                if (observer.Team != target.Team && observer.Health > 0
                    && BattleDetectionArea.Contains(observer.Coordinate, observer.Facing, target.Coordinate))
                {
                    return true;
                }
            }

            return false;
        }

        public bool IsAmbushTarget(HexCharacter attacker, HexCharacter target)
        {
            return IsVisibleTo(attacker.Team, target.Id)
                && attacker.Skills.IsInRange(SkillType.Ambush, attacker.Coordinate.DistanceTo(target.Coordinate))
                && HasSkillLineOfSight(attacker, SkillType.Ambush, attacker.Coordinate, target.Coordinate)
                && BattleFacing.Classify(target.Facing, target.Coordinate, attacker.Coordinate)
                    == BattleRelativeDirection.Rear;
        }
    }
}
