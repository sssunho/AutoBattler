using System;
using RaggedBanner.Combat.Unity;
using RaggedBanner.Characters;
using UnityEditor;
using UnityEngine;

namespace RaggedBanner.Combat.Tests
{
    static class CharacterViewCatalogTestAssets
    {
        public static CharacterViewCatalog Create(Action<ScriptableObject> track, params HexCharacterView[] viewsByClass)
        {
            CharacterViewCatalog catalog = ScriptableObject.CreateInstance<CharacterViewCatalog>();
            track(catalog);
            CharacterClass[] classes = new CharacterClass[viewsByClass.Length];

            for (int i = 0; i < classes.Length; i++)
            {
                classes[i] = (CharacterClass)i;
            }

            SetViews(catalog, classes, viewsByClass);
            return catalog;
        }

        public static void SetViews(CharacterViewCatalog catalog, CharacterClass[] classes, HexCharacterView[] views)
        {
            SerializedObject serialized = new SerializedObject(catalog);
            SerializedProperty entries = serialized.FindProperty("_views").FindPropertyRelative("_entries");
            entries.arraySize = classes.Length;

            for (int i = 0; i < classes.Length; i++)
            {
                SerializedProperty entry = entries.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("_key").intValue = (int)classes[i];
                entry.FindPropertyRelative("_value").objectReferenceValue = views[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
