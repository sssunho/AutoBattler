using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using RaggedBanner.BattleMaps;
using RaggedBanner.Combat.Unity;
using RaggedBanner.HexGrid;
using RaggedBanner.HexGrid.Unity;
using RaggedBanner.Characters;
using RaggedBanner.CharacterData;
using UnityEditor;
using UnityEngine;

namespace RaggedBanner.Combat.Tests
{
    public sealed class BattleSpiritArcherPreparationTests
    {
        readonly List<Object> _objects = new List<Object>();
        BattleMapDefinition _map;
        CharacterDatabase _characterDatabase;
        ClassDefinition _archer;
        CharacterViewCatalog _characterViews;

        [SetUp]
        public void SetUp()
        {
            _map = CreateAsset<BattleMapDefinition>();
            SetField(_map, "_units", new[]
            {
                new BattleMapUnitPlacement(new HexCoordinate(3, 3), CharacterClass.Archer,
                    BattleTeam.Enemy, HexDirection.East)
            });
            SetField(_map, "_startPoints", new[]
            {
                new BattleMapStartPoint(new HexCoordinate(0, 0), 1, HexDirection.East),
                new BattleMapStartPoint(new HexCoordinate(1, 0), 2, HexDirection.East)
            });
            _characterDatabase = CreateAsset<CharacterDatabase>();
            HexCharacterView[] views = new HexCharacterView[3];
            SerializedObject serialized = new SerializedObject(_characterDatabase);
            SerializedProperty entries = serialized.FindProperty("_classes").FindPropertyRelative("_entries");
            entries.arraySize = 3;

            for (int i = 0; i < 3; i++)
            {
                ClassDefinition definition = CreateAsset<ClassDefinition>();
                SetField(definition, "_basicAttack", BattleSkillTestAssets.CreateBasicAttack(asset => _objects.Add(asset)));
                SetField(definition, "_displayName", ((CharacterClass)i).ToString());
                SetNestedField(definition, "_baseStats", "_maxHP", 10);
                SetNestedField(definition, "_baseStats", "_movement", 2);
                SetNestedField(definition, "_basicAttack", "_damage", 3);
                SetNestedField(definition, "_basicAttack", "_maxRange", 1);

                if (i == (int)CharacterClass.Archer)
                {
                    _archer = definition;
                    SetField(definition, "_traits", new[] { TraitType.RearGuaranteedCritical });
                }

                GameObject prefab = new GameObject("Class " + i);
                _objects.Add(prefab);
                views[i] = prefab.AddComponent<HexCharacterView>();
                SerializedProperty entry = entries.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("_key").intValue = i;
                entry.FindPropertyRelative("_value").objectReferenceValue = definition;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            _characterViews = CharacterViewCatalogTestAssets.Create(asset => _objects.Add(asset), views);
            BattleSkillTestAssets.SetCatalog(_characterDatabase, asset => _objects.Add(asset));
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = _objects.Count - 1; i >= 0; i--)
            {
                if (_objects[i] != null)
                {
                    Object.DestroyImmediate(_objects[i]);
                }
            }

            _objects.Clear();
        }

        [Test]
        public void OnlySelectedArcherReceivesSpiritArcherAndItsSpecializationTrait()
        {
            CharacterClass[] party = { CharacterClass.Archer, CharacterClass.Archer };
            BattlePartySpecialization[] choices = { new BattlePartySpecialization(1, CharacterSpecialization.SpiritArcher) };
            Assert.That(Prepare(party, choices, out BattleSpawnInput[] inputs, out _, out string error), Is.True, error);
            Assert.That(inputs[0].Specialization, Is.EqualTo(CharacterSpecialization.None));
            Assert.That(inputs[0].Traits.Has(TraitType.FourElementBasicAttack), Is.False);
            Assert.That(inputs[1].Specialization, Is.EqualTo(CharacterSpecialization.SpiritArcher));
            Assert.That(inputs[1].Traits.Has(TraitType.RearGuaranteedCritical), Is.True);
            Assert.That(inputs[1].Traits.GetCount(TraitType.FourElementBasicAttack), Is.EqualTo(1));
            Trait grant = inputs[1].Traits.Get(TraitType.FourElementBasicAttack, 0);
            Assert.That(grant.Source.Kind, Is.EqualTo(TraitSourceKind.Specialization));
            Assert.That(grant.Source.Id, Is.EqualTo((int)CharacterSpecialization.SpiritArcher));
            Assert.That(inputs[2].Specialization, Is.EqualTo(CharacterSpecialization.None));
            Assert.That(inputs[2].Traits.Has(TraitType.FourElementBasicAttack), Is.False);
            Assert.That(_archer.TraitCount, Is.EqualTo(1));
            Assert.That(_archer.GetTrait(0), Is.EqualTo(TraitType.RearGuaranteedCritical));
        }

        [Test]
        public void ExistingPreparationCallsDefaultEveryParticipantToNoSpecialization()
        {
            Assert.That(BattleMapPreparation.TryPrepare(_map, new[] { CharacterClass.Archer }, _characterDatabase,
                _characterViews, 4, 4, 4, out BattleSpawnInput[] inputs, out _, out string error), Is.True, error);

            for (int i = 0; i < inputs.Length; i++)
            {
                Assert.That(inputs[i].Specialization, Is.EqualTo(CharacterSpecialization.None));
                Assert.That(inputs[i].Traits.Has(TraitType.FourElementBasicAttack), Is.False);
            }
        }

        [Test]
        public void MixedSpecializationsGrantOnlyTheirOwnTraits()
        {
            CharacterClass[] party = { CharacterClass.Warrior, CharacterClass.Archer };
            BattlePartySpecialization[] choices =
            {
                new BattlePartySpecialization(0, CharacterSpecialization.Pioneer),
                new BattlePartySpecialization(1, CharacterSpecialization.SpiritArcher)
            };
            Assert.That(Prepare(party, choices, out BattleSpawnInput[] inputs, out _, out string error), Is.True, error);
            Assert.That(inputs[0].Specialization, Is.EqualTo(CharacterSpecialization.Pioneer));
            Assert.That(inputs[0].Traits.Has(TraitType.SkillMovementRecovery), Is.True);
            Assert.That(inputs[0].Traits.Has(TraitType.FourElementBasicAttack), Is.False);
            Assert.That(inputs[1].Specialization, Is.EqualTo(CharacterSpecialization.SpiritArcher));
            Assert.That(inputs[1].Traits.Has(TraitType.FourElementBasicAttack), Is.True);
            Assert.That(inputs[1].Traits.Has(TraitType.SkillMovementRecovery), Is.False);
        }

        [TestCase(-1, CharacterSpecialization.SpiritArcher, CharacterClass.Archer)]
        [TestCase(1, CharacterSpecialization.SpiritArcher, CharacterClass.Archer)]
        [TestCase(0, (CharacterSpecialization)99, CharacterClass.Archer)]
        [TestCase(0, (CharacterSpecialization)(-1), CharacterClass.Archer)]
        [TestCase(0, CharacterSpecialization.SpiritArcher, CharacterClass.Warrior)]
        [TestCase(0, CharacterSpecialization.SpiritArcher, CharacterClass.Rogue)]
        public void InvalidSpecializationConfigurationsFailBeforePreparation(int index,
            CharacterSpecialization specialization, CharacterClass unitClass)
        {
            CharacterClass[] party = { unitClass };
            BattlePartySpecialization[] choices = { new BattlePartySpecialization(index, specialization) };
            Assert.That(BattleMapPreparation.TryValidateConfiguration(_map, party, _characterDatabase, _characterViews,
                4, out string error, choices), Is.False);
            Assert.That(error, Is.Not.Empty);
            Assert.That(Prepare(party, choices, out BattleSpawnInput[] inputs, out int skipped, out error), Is.False);
            Assert.That(inputs, Is.Empty);
            Assert.That(skipped, Is.Zero);
        }

        [Test]
        public void DuplicateIndicesAreRejectedEvenWhenOneEntryIsNone()
        {
            BattlePartySpecialization[] choices =
            {
                new BattlePartySpecialization(0, CharacterSpecialization.None),
                new BattlePartySpecialization(0, CharacterSpecialization.SpiritArcher)
            };
            Assert.That(Prepare(new[] { CharacterClass.Archer }, choices, out _, out _, out _), Is.False);
        }

        [Test]
        public void InvalidSpecializationOnSkippedPartyMemberStillFails()
        {
            BattlePartySpecialization[] choices = { new BattlePartySpecialization(2, CharacterSpecialization.SpiritArcher) };
            Assert.That(Prepare(new[] { CharacterClass.Archer, CharacterClass.Archer, CharacterClass.Warrior },
                choices, out _, out _, out _), Is.False);
        }

        [Test]
        public void SkippedValidSpecializationDoesNotGrantAnotherParticipantItsTrait()
        {
            BattlePartySpecialization[] choices = { new BattlePartySpecialization(2, CharacterSpecialization.SpiritArcher) };
            Assert.That(Prepare(new[] { CharacterClass.Archer, CharacterClass.Archer, CharacterClass.Archer },
                choices, out BattleSpawnInput[] inputs, out int skipped, out string error), Is.True, error);
            Assert.That(skipped, Is.EqualTo(1));

            for (int i = 0; i < inputs.Length; i++)
            {
                Assert.That(inputs[i].Specialization, Is.EqualTo(CharacterSpecialization.None));
                Assert.That(inputs[i].Traits.Has(TraitType.FourElementBasicAttack), Is.False);
            }
        }

        [Test]
        public void PreparedAndRestartInputsKeepSpecializationWhenTheSourceSelectionChanges()
        {
            BattlePartySpecialization[] choices = { new BattlePartySpecialization(0, CharacterSpecialization.SpiritArcher) };
            Assert.That(Prepare(new[] { CharacterClass.Archer }, choices,
                out BattleSpawnInput[] inputs, out _, out string error), Is.True, error);
            GameObject mapObject = new GameObject("Map");
            _objects.Add(mapObject);
            HexMapView mapView = mapObject.AddComponent<HexMapView>();
            BattleRestartSnapshot snapshot = new BattleRestartSnapshot(mapView, inputs, new BattleRules(), 1, 0);
            BattleSpawnInput spiritArcher = inputs[0];
            choices[0] = new BattlePartySpecialization(0, CharacterSpecialization.None);
            inputs[0] = inputs[1];
            Assert.That(snapshot.Inputs[0], Is.SameAs(spiritArcher));
            Assert.That(snapshot.Inputs[0].Specialization, Is.EqualTo(CharacterSpecialization.SpiritArcher));
            Assert.That(snapshot.Inputs[0].Traits.Has(TraitType.FourElementBasicAttack), Is.True);
        }

        [Test]
        public void TraitValidatorsAcceptFourElementBasicAttackAndRetainDistinctSources()
        {
            SetField(_archer, "_traits", new[] { TraitType.FourElementBasicAttack });
            Assert.That(_archer.Validate(out string error), Is.True, error);
            BattlePartySpecialization[] choices = { new BattlePartySpecialization(0, CharacterSpecialization.SpiritArcher) };
            Assert.That(Prepare(new[] { CharacterClass.Archer }, choices,
                out BattleSpawnInput[] inputs, out _, out error), Is.True, error);
            Assert.That(inputs[0].Traits.GetCount(TraitType.FourElementBasicAttack), Is.EqualTo(2));
            Assert.That(inputs[0].Traits.Get(TraitType.FourElementBasicAttack, 0).Source.Kind, Is.EqualTo(TraitSourceKind.Class));
            Assert.That(inputs[0].Traits.Get(TraitType.FourElementBasicAttack, 1).Source.Kind, Is.EqualTo(TraitSourceKind.Specialization));
            SetField(_archer, "_traits", new[] { TraitType.FourElementBasicAttack, TraitType.FourElementBasicAttack });
            Assert.That(_archer.Validate(out _), Is.False);
        }

        bool Prepare(IReadOnlyList<CharacterClass> party, IReadOnlyList<BattlePartySpecialization> specializations,
            out BattleSpawnInput[] inputs, out int skipped, out string error)
        {
            return BattleMapPreparation.TryPrepare(_map, party, _characterDatabase, _characterViews, 4, 4, 4,
                out inputs, out skipped, out error, specializations);
        }

        T CreateAsset<T>() where T : ScriptableObject
        {
            T asset = ScriptableObject.CreateInstance<T>();
            _objects.Add(asset);
            return asset;
        }

        static void SetField(object target, string name, object value)
        {
            target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
        }

        static void SetNestedField(object target, string group, string name, object value)
        {
            FieldInfo field = target.GetType().GetField(group, BindingFlags.Instance | BindingFlags.NonPublic);
            object nested = field.GetValue(target);
            SetField(nested, name, value);
            field.SetValue(target, nested);
        }
    }
}
