using System;
using RaggedBanner.Combat.Unity;
using RaggedBanner.Mercenaries;
using UnityEditor;
using UnityEngine;

namespace RaggedBanner.Combat.Tests
{
    static class ClassViewCatalogTestAssets
    {
        public static ClassViewCatalog Create(Action<ScriptableObject> track, params HexCharacterView[] viewsByClass)
        {
            ClassViewCatalog catalog = ScriptableObject.CreateInstance<ClassViewCatalog>();
            track(catalog);
            MercenaryClass[] classes = new MercenaryClass[viewsByClass.Length];

            for (int i = 0; i < classes.Length; i++)
            {
                classes[i] = (MercenaryClass)i;
            }

            SetViews(catalog, classes, viewsByClass);
            return catalog;
        }

        public static void SetViews(ClassViewCatalog catalog, MercenaryClass[] classes, HexCharacterView[] views)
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
