using System;
using System.Collections.Generic;
using NUnit.Framework;
using RaggedBanner.HexGrid;
using RaggedBanner.Mercenaries;

namespace RaggedBanner.Combat.Tests
{
    public sealed class BattleBlockedCellTests
    {
        [Test]
        public void HexMapReportsBlockedCellsAsImpassable()
        {
            HexMap map = new HexMap(3, 2, new[] { new HexCoordinate(1, 0) });

            Assert.That(map.IsPassable(new HexCoordinate(1, 0)), Is.False);
            Assert.That(map.IsValid(new HexCoordinate(1, 0)), Is.True);
            Assert.That(map[new HexCoordinate(1, 0)].IsBlocked, Is.True);
            Assert.That(map.IsPassable(new HexCoordinate(0, 0)), Is.True);
            Assert.That(map.IsPassable(new HexCoordinate(3, 0)), Is.False);
        }

        [Test]
        public void HexMapRejectsBlockedCellsOutsideTheMap()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new HexMap(2, 2, new[] { new HexCoordinate(2, 0) }));
        }

        [Test]
        public void PathfinderDetoursAroundBlockedCells()
        {
            BattleBoard board = new BattleBoard(5, 3, new[] { new HexCoordinate(2, 0), new HexCoordinate(2, 1) });
            List<HexCoordinate> path = new List<HexCoordinate>();

            Assert.That(new HexPathfinder().TryFindPath(board, new HexCoordinate(0, 1), new HexCoordinate(4, 1), path), Is.True);
            Assert.That(path, Has.No.Member(new HexCoordinate(2, 0)));
            Assert.That(path, Has.No.Member(new HexCoordinate(2, 1)));
            Assert.That(path[path.Count - 1], Is.EqualTo(new HexCoordinate(4, 1)));
        }

        [Test]
        public void PathfinderFailsWhenBlockedCellsCloseEveryRoute()
        {
            BattleBoard board = new BattleBoard(5, 1, new[] { new HexCoordinate(2, 0) });
            List<HexCoordinate> path = new List<HexCoordinate> { new HexCoordinate(1, 0) };

            Assert.That(new HexPathfinder().TryFindPath(board, new HexCoordinate(0, 0), new HexCoordinate(4, 0), path), Is.False);
            Assert.That(path, Is.Empty);
        }

        [Test]
        public void PathfinderRejectsBlockedDestination()
        {
            BattleBoard board = new BattleBoard(3, 1, new[] { new HexCoordinate(2, 0) });
            List<HexCoordinate> path = new List<HexCoordinate>();

            Assert.That(new HexPathfinder().TryFindPath(board, new HexCoordinate(0, 0), new HexCoordinate(2, 0), path), Is.False);
        }

        [Test]
        public void AttackPositionSearchNeverStandsOnBlockedCells()
        {
            BattleBoard board = new BattleBoard(5, 1, new[] { new HexCoordinate(3, 0) });
            List<HexCoordinate> path = new List<HexCoordinate>();

            Assert.That(new HexPathfinder().TryFindPathToAttackPosition(board, new HexCoordinate(0, 0),
                new HexCoordinate(4, 0), 1, path), Is.False);
            Assert.That(new HexPathfinder().TryFindPathToAttackPosition(board, new HexCoordinate(0, 0),
                new HexCoordinate(4, 0), 2, path), Is.True);
            Assert.That(path, Has.No.Member(new HexCoordinate(3, 0)));
        }

        [Test]
        public void UnitsCannotSpawnOnBlockedCells()
        {
            BattleSimulation battle = NewBattle(new HexCoordinate(2, 2));

            Assert.That(battle.TrySpawnUnit(BattleTeam.Player, new HexCoordinate(2, 2), Stats(BattleTeam.Player),
                HexDirection.East, out _), Is.False);
            Assert.That(battle.Board.IsOccupied(new HexCoordinate(2, 2)), Is.False);
        }

        [Test]
        public void MovementAvoidsBlockedCellsAndCannotEndOnThem()
        {
            HexCoordinate blocked = new HexCoordinate(3, 2);
            BattleSimulation battle = NewBattle(blocked);
            HexCharacter actor = Spawn(battle, BattleTeam.Player, new HexCoordinate(2, 2));
            Spawn(battle, BattleTeam.Enemy, new HexCoordinate(8, 8));
            BattleTestUtility.StartTurn(battle, actor.Id);
            List<HexCoordinate> path = new List<HexCoordinate>();

            Assert.That(battle.TryMove(actor.Id, blocked), Is.False);
            Assert.That(battle.TryMove(actor.Id, new HexCoordinate(4, 2), new[] { blocked, new HexCoordinate(4, 2) }), Is.False);
            Assert.That(battle.TryCopyMovementPath(actor.Id, new HexCoordinate(4, 2),
                new BattlePathLine(0d, 1d), path), Is.True);
            Assert.That(path, Has.No.Member(blocked));
            Assert.That(path.Count, Is.EqualTo(3));
        }

        [Test]
        public void EnvironmentEffectsCannotBeAppliedToBlockedCells()
        {
            HexCoordinate blocked = new HexCoordinate(3, 2);
            BattleSimulation battle = NewBattle(blocked);
            HexCharacter actor = Spawn(battle, BattleTeam.Player, new HexCoordinate(2, 2));
            Spawn(battle, BattleTeam.Enemy, new HexCoordinate(8, 8));
            BattleTestUtility.StartTurn(battle, actor.Id);

            Assert.That(battle.TryApplyGroundEffect(blocked, BattleGroundEffect.Burning, out _), Is.False);
            Assert.That(battle.TryApplyAirEffect(blocked, BattleAirEffect.Smoke, out _), Is.False);
            Assert.That(battle.Board.TryGetEnvironment(blocked, out BattleEnvironmentState state), Is.True);
            Assert.That(state.IsEmpty, Is.True);
            Assert.That(battle.TryApplyGroundEffect(new HexCoordinate(4, 2), BattleGroundEffect.Burning, out string error),
                Is.True, error);
        }

        static BattleSimulation NewBattle(params HexCoordinate[] blocked)
        {
            return new BattleSimulation(12, 12, randomSeed: 7, blockedCells: blocked);
        }

        static BattleTestUnit Stats(BattleTeam team)
        {
            return new BattleTestUnit(MercenaryClass.Warrior, 20, 3, 6, 1, 0,
                initiative: team == BattleTeam.Player ? 20 : 10);
        }

        static HexCharacter Spawn(BattleSimulation battle, BattleTeam team, HexCoordinate coordinate)
        {
            Assert.That(battle.TrySpawnUnit(team, coordinate, Stats(team), HexDirection.East, out HexCharacter unit), Is.True);
            return unit;
        }
    }
}
