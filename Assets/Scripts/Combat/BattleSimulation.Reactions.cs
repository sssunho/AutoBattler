using RaggedBanner.Mercenaries;

namespace RaggedBanner.Combat
{
    public sealed partial class BattleSimulation
    {
        BattleMovementPermission EvaluateMovement(BattleMovementRequest request)
        {
            if (!_board.TryGetUnit(request.UnitId, out HexCharacter unit) || unit.Health <= 0
                || unit.Coordinate != request.From || request.From.DistanceTo(request.To) != 1
                || !_board.IsPassable(request.To) || _board.IsOccupied(request.To))
            {
                return BattleMovementPermission.Rejected;
            }

            _reactions.ClearPending();

            if (request.Kind == MovementKind.Normal)
            {
                for (int i = 0; i < _turnOrder.Count; i++)
                {
                    int reactorId = _turnOrder.GetUnitId(i);

                    if (CanUseOpportunityAttack(reactorId, request, out _, out _))
                    {
                        _reactions.Add(new BattleReactionRequest(BattleReactionType.OpportunityAttack,
                            reactorId, request.UnitId, i));
                    }

                    if (CanUseOverwatch(reactorId, request, out _, out _))
                    {
                        _reactions.Add(new BattleReactionRequest(BattleReactionType.Overwatch,
                            reactorId, request.UnitId, i));
                    }
                }
            }

            return _reactions.HasPending ? BattleMovementPermission.PendingReaction : BattleMovementPermission.Allowed;
        }

        bool CanUseOpportunityAttack(int reactorId, BattleMovementRequest request,
            out HexCharacter reactor, out HexCharacter target)
        {
            reactor = null;
            target = null;
            return request.Kind == MovementKind.Normal
                && _targeting.TryGetOpponents(reactorId, request.UnitId, out reactor, out target)
                && _targeting.IsVisibleTo(reactor.Team, target.Id)
                && target.Coordinate == request.From
                && reactor.Traits.Has(TraitType.OpportunityAttack)
                && reactor.Coordinate.DistanceTo(request.From) == 1
                && reactor.Coordinate.DistanceTo(request.To) > 1
                && reactor.Skills.IsInRange(SkillType.BasicAttack, reactor.Coordinate.DistanceTo(target.Coordinate))
                && _targeting.HasSkillLineOfSight(reactor, SkillType.BasicAttack, reactor.Coordinate, target.Coordinate)
                && !_reactions.HasUsedOpportunity(reactorId, target.Id);
        }

        bool TryBeginReaction(out HexAttackStep step)
        {
            step = default;

            while (_state == BattleState.Running && _reactions.TryTakeNext(out BattleReactionRequest reaction))
            {
                if (reaction.TargetId != _movementRequest.UnitId)
                {
                    continue;
                }

                HexCharacter reactor;
                HexCharacter target;

                switch (reaction.Type)
                {
                    case BattleReactionType.OpportunityAttack:
                        if (!CanUseOpportunityAttack(reaction.ReactorId, _movementRequest, out reactor, out target))
                        {
                            continue;
                        }

                        _reactions.RecordOpportunity(reactor.Id, target.Id);
                        break;
                    case BattleReactionType.Overwatch:
                        if (!CanUseOverwatch(reaction.ReactorId, _movementRequest, out reactor, out target))
                        {
                            continue;
                        }

                        reactor.ClearOverwatch();
                        break;
                    default:
                        continue;
                }

                step = IssueAttack(reactor, target, BattleAttackOrigin.Reaction);
                return true;
            }

            _phase = BattleActionPhase.Settling;
            return false;
        }

        bool CanUseOverwatch(int reactorId, BattleMovementRequest request,
            out HexCharacter reactor, out HexCharacter target)
        {
            reactor = null;
            target = null;
            if (request.Kind != MovementKind.Normal
                || !_targeting.TryGetOpponents(reactorId, request.UnitId, out reactor, out target)
                || !_targeting.IsVisibleTo(reactor.Team, target.Id)
                || target.Coordinate != request.From || !reactor.IsOverwatching
                || !reactor.Skills.Contains(SkillType.Overwatch))
            {
                return false;
            }

            reactor.Skills.GetRange(SkillType.Overwatch, out int minRange, out int maxRange);
            return reactor.Skills.IsInRange(SkillType.BasicAttack, reactor.Coordinate.DistanceTo(target.Coordinate))
                && _targeting.HasSkillLineOfSight(reactor, SkillType.BasicAttack, reactor.Coordinate, target.Coordinate)
                && _targeting.HasSkillLineOfSight(reactor, SkillType.Overwatch, reactor.Coordinate, target.Coordinate)
                && BattleOverwatchArea.Contains(reactor.Coordinate, reactor.OverwatchDirection,
                    maxRange, request.From, minRange);
        }
    }
}
