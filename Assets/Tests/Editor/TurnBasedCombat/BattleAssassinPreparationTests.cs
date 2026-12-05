using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using RaggedBanner.BattleMaps;
using RaggedBanner.Combat.Unity;
using RaggedBanner.HexGrid;
using RaggedBanner.HexGrid.Unity;
using RaggedBanner.Mercenaries;
using RaggedBanner.MercenaryData;
using UnityEditor;
using UnityEngine;

namespace RaggedBanner.Combat.Tests
{
    public sealed class BattleAssassinPreparationTests
    {
        readonly List<Object> _objects = new List<Object>();
        BattleMapDefinition _map;
        MercenaryDataList _classData;
        ClassDefinition _rogue;
        ClassViewCatalog _classViews;

        [SetUp]
        public void SetUp()
        {
            _map = CreateAsset<BattleMapDefinition>();
            SetField(_map, "_units", new[]
            {
                new BattleMapUnitPlacement(new HexCoordinate(3, 3), MercenaryClass.Rogue,
                    BattleTeam.Enemy, HexDirection.East)
            });
            SetField(_map, "_startPoints", new[]
            {
                new BattleMapStartPoint(new HexCoordinate(0, 0), 1, HexDirection.East),
                new BattleMapStartPoint(new HexCoordinate(1, 0), 2, HexDirection.East)
            });
            _classData = CreateAsset<MercenaryDataList>();
            HexCharacterView[] views = new HexCharacterView[3];
            SerializedObject serialized = new SerializedObject(_classData);
            SerializedProperty entries = serialized.FindProperty("_classes").FindPropertyRelative("_entries");
            entries.arraySize = 3;

            for (int i = 0; i < 3; i++)
            {
                ClassDefinition definition = CreateAsset<ClassDefinition>();
                SetField(definition, "_basicAttack", BattleSkillTestAssets.CreateBasicAttack(asset => _objects.Add(asset)));
                SetField(definition, "_displayName", ((MercenaryClass)i).ToString());
                SetNestedField(definition, "_baseStats", "_maxHP", 10);
                SetNestedField(definition, "_baseStats", "_movement", 2);
                SetNestedField(definition, "_basicAttack", "_damage", 3);
                SetNestedField(definition, "_basicAttack", "_maxRange", 1);

                if (i == (int)MercenaryClass.Rogue)
                {
                    _rogue = definition;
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
            _classViews = ClassViewCatalogTestAssets.Create(asset => _objects.Add(asset), views);
            BattleSkillTestAssets.SetCatalog(_classData, asset => _objects.Add(asset));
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
        public void OnlySelectedRogueReceivesAssassinAndItsSpecializationTrait()
        {
            MercenaryClass[] party = { MercenaryClass.Rogue, MercenaryClass.Rogue };
            BattlePartySpecialization[] choices = { new BattlePartySpecialization(1, MercenarySpecialization.Assassin) };
            Assert.That(Prepare(party, choices, out BattleSpawnInput[] inputs, out _, out string error), Is.True, error);
            Assert.That(inputs[0].Specialization, Is.EqualTo(MercenarySpecialization.None));
            Assert.That(inputs[0].Traits.Has(TraitType.BattleStartInvisibility), Is.False);
            Assert.That(inputs[1].Specialization, Is.EqualTo(MercenarySpecialization.Assassin));
            Assert.That(inputs[1].Traits.Has(TraitType.RearGuaranteedCritical), Is.True);
            Assert.That(inputs[1].Traits.GetCount(TraitType.BattleStartInvisibility), Is.EqualTo(1));
            Trait grant = inputs[1].Traits.Get(TraitType.BattleStartInvisibility, 0);
            Assert.That(grant.Source.Kind, Is.EqualTo(TraitSourceKind.Specialization));
            Assert.That(grant.Source.Id, Is.EqualTo((int)MercenarySpecialization.Assassin));
            Assert.That(inputs[2].Specialization, Is.EqualTo(MercenarySpecialization.None));
            Assert.That(inputs[2].Traits.Has(TraitType.BattleStartInvisibility), Is.False);
            Assert.That(_rogue.TraitCount, Is.EqualTo(1));
            Assert.That(_rogue.GetTrait(0), Is.EqualTo(TraitType.RearGuaranteedCritical));
        }

        [Test]
        public void ExistingPreparationCallsDefaultEveryParticipantToNoSpecialization()
        {
            Assert.That(BattleMapPreparation.TryPrepare(_map, new[] { MercenaryClass.Rogue }, _classData,
                _classViews, 4, 4, 4, out BattleSpawnInput[] inputs, out _, out string error), Is.True, error);

            for (int i = 0; i < inputs.Length; i++)
            {
                Assert.That(inputs[i].Specialization, Is.EqualTo(MercenarySpecialization.None));
                Assert.That(inputs[i].Traits.Has(TraitType.BattleStartInvisibility), Is.False);
            }
        }

        [Test]
        public void MixedSpecializationsGrantOnlyTheirOwnTraits()
        {
            MercenaryClass[] party = { MercenaryClass.Warrior, MercenaryClass.Rogue };
            BattlePartySpecialization[] choices =
            {
                new BattlePartySpecialization(0, MercenarySpecialization.Pioneer),
                new BattlePartySpecialization(1, MercenarySpecialization.Assassin)
            };
            Assert.That(Prepare(party, choices, out BattleSpawnInput[] inputs, out _, out string error), Is.True, error);
            Assert.That(inputs[0].Specialization, Is.EqualTo(MercenarySpecialization.Pioneer));
            Assert.That(inputs[0].Traits.Has(TraitType.SkillMovementRecovery), Is.True);
            Assert.That(inputs[0].Traits.Has(TraitType.BattleStartInvisibility), Is.False);
            Assert.That(inputs[1].Specialization, Is.EqualTo(MercenarySpecialization.Assassin));
            Assert.That(inputs[1].Traits.Has(TraitType.BattleStartInvisibility), Is.True);
            Assert.That(inputs[1].Traits.Has(TraitType.SkillMovementRecovery), Is.False);
        }

        [TestCase(-1, MercenarySpecialization.Assassin, MercenaryClass.Rogue)]
        [TestCase(1, MercenarySpecialization.Assassin, MercenaryClass.Rogue)]
        [TestCase(0, (MercenarySpecialization)99, MercenaryClass.Rogue)]
        [TestCase(0, (MercenarySpecialization)(-1), MercenaryClass.Rogue)]
        [TestCase(0, MercenarySpecialization.Assassin, MercenaryClass.Warrior)]
        [TestCase(0, MercenarySpecialization.Assassin, MercenaryClass.Archer)]
        public void InvalidSpecializationConfigurationsFailBeforePreparation(int index,
            MercenarySpecialization specialization, MercenaryClass unitClass)
        {
            MercenaryClass[] party = { unitClass };
            BattlePartySpecialization[] choices = { new BattlePartySpecialization(index, specialization) };
            Assert.That(BattleMapPreparation.TryValidateConfiguration(_map, party, _classData, _classViews,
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
                new BattlePartySpecialization(0, MercenarySpecialization.None),
                new BattlePartySpecialization(0, MercenarySpecialization.Assassin)
            };
            Assert.That(Prepare(new[] { MercenaryClass.Rogue }, choices, out _, out _, out _), Is.False);
        }

        [Test]
        public void InvalidSpecializationOnSkippedPartyMemberStillFails()
        {
            BattlePartySpecialization[] choices = { new BattlePartySpecialization(2, MercenarySpecialization.Assassin) };
            Assert.That(Prepare(new[] { MercenaryClass.Rogue, MercenaryClass.Rogue, MercenaryClass.Warrior },
                choices, out _, out _, out _), Is.False);
        }

        [Test]
        public void SkippedValidSpecializationDoesNotGrantAnotherParticipantItsTrait()
        {
            BattlePartySpecialization[] choices = { new BattlePartySpecialization(2, MercenarySpecialization.Assassin) };
            Assert.That(Prepare(new[] { MercenaryClass.Rogue, MercenaryClass.Rogue, MercenaryClass.Rogue },
                choices, out BattleSpawnInput[] inputs, out int skipped, out string error), Is.True, error);
            Assert.That(skipped, Is.EqualTo(1));

            for (int i = 0; i < inputs.Length; i++)
            {
                Assert.That(inputs[i].Specialization, Is.EqualTo(MercenarySpecialization.None));
                Assert.That(inputs[i].Traits.Has(TraitType.BattleStartInvisibility), Is.False);
            }
        }

        [Test]
        public void PreparedAndRestartInputsKeepSpecializationWhenTheSourceSelectionChanges()
        {
            BattlePartySpecialization[] choices = { new BattlePartySpecialization(0, MercenarySpecialization.Assassin) };
            Assert.That(Prepare(new[] { MercenaryClass.Rogue }, choices,
                out BattleSpawnInput[] inputs, out _, out string error), Is.True, error);
            GameObject mapObject = new GameObject("Map");
            _objects.Add(mapObject);
            HexMapView mapView = mapObject.AddComponent<HexMapView>();
            BattleRestartSnapshot snapshot = new BattleRestartSnapshot(mapView, inputs, new BattleRules(), 1, 0);
            BattleSpawnInput assassin = inputs[0];
            choices[0] = new BattlePartySpecialization(0, MercenarySpecialization.None);
            inputs[0] = inputs[1];
            Assert.That(snapshot.Inputs[0], Is.SameAs(assassin));
            Assert.That(snapshot.Inputs[0].Specialization, Is.EqualTo(MercenarySpecialization.Assassin));
            Assert.That(snapshot.Inputs[0].Traits.Has(TraitType.BattleStartInvisibility), Is.True);
        }

        [Test]
        public void TraitValidatorsAcceptStartInvisibilityAndRetainDistinctSources()
        {
            SetField(_rogue, "_traits", new[] { TraitType.BattleStartInvisibility });
            Assert.That(_rogue.Validate(out string error), Is.True, error);
            BattlePartySpecialization[] choices = { new BattlePartySpecialization(0, MercenarySpecialization.Assassin) };
            Assert.That(Prepare(new[] { MercenaryClass.Rogue }, choices,
                out BattleSpawnInput[] inputs, out _, out error), Is.True, error);
            Assert.That(inputs[0].Traits.GetCount(TraitType.BattleStartInvisibility), Is.EqualTo(2));
            Assert.That(inputs[0].Traits.Get(TraitType.BattleStartInvisibility, 0).Source.Kind, Is.EqualTo(TraitSourceKind.Class));
            Assert.That(inputs[0].Traits.Get(TraitType.BattleStartInvisibility, 1).Source.Kind, Is.EqualTo(TraitSourceKind.Specialization));
            SetField(_rogue, "_traits", new[] { TraitType.BattleStartInvisibility, TraitType.BattleStartInvisibility });
            Assert.That(_rogue.Validate(out _), Is.False);
        }

        bool Prepare(IReadOnlyList<MercenaryClass> party, IReadOnlyList<BattlePartySpecialization> specializations,
            out BattleSpawnInput[] inputs, out int skipped, out string error)
        {
            return BattleMapPreparation.TryPrepare(_map, party, _classData, _classViews, 4, 4, 4,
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
