using System;
using RaggedBanner.Characters;
using RaggedBanner.Serialization;
using UnityEngine;

namespace RaggedBanner.Combat.Unity
{
    [CreateAssetMenu(menuName = "RaggedBanner/Character View Catalog", fileName = "CharacterViewCatalog")]
    public sealed class CharacterViewCatalog : ScriptableObject
    {
        static readonly CharacterClass[] _requiredClasses = (CharacterClass[])Enum.GetValues(typeof(CharacterClass));

        [SerializeField]
        SerializableDictionary<CharacterClass, HexCharacterView> _views =
            new SerializableDictionary<CharacterClass, HexCharacterView>();

        [NonSerialized]
        bool _isValid;

        public bool Validate(out string error)
        {
            Invalidate();

            if (_views == null)
            {
                return FailValidation("Views must not be null.", out error);
            }

            if (!_views.Validate(out string dictionaryError))
            {
                return FailValidation($"Views: {dictionaryError}", out error);
            }

            for (int i = 0; i < _views.EntryCount; i++)
            {
                CharacterClass unitClass = _views.GetKey(i);

                if (!Enum.IsDefined(typeof(CharacterClass), unitClass))
                {
                    return FailValidation($"Views[{i}].Key contains undefined value {(int)unitClass}.", out error);
                }

                if (_views.GetValue(i) == null)
                {
                    return FailValidation($"Views[{i}] ({unitClass}) must reference a HexCharacterView prefab.", out error);
                }
            }

            for (int i = 0; i < _requiredClasses.Length; i++)
            {
                if (!_views.TryGetValue(_requiredClasses[i], out _))
                {
                    return FailValidation($"Views is missing a prefab for {_requiredClasses[i]}.", out error);
                }
            }

            _isValid = true;
            error = null;
            return true;
        }

        public bool TryGetPrefab(CharacterClass unitClass, out HexCharacterView prefab)
        {
            if (!_isValid || _views == null || !_views.TryGetValue(unitClass, out prefab) || prefab == null)
            {
                prefab = null;
                return false;
            }

            return true;
        }

        void OnEnable()
        {
            Invalidate();
        }

        void OnValidate()
        {
            Invalidate();
        }

        void Invalidate()
        {
            _isValid = false;

            if (_views != null)
            {
                _views.Invalidate();
            }
        }

        bool FailValidation(string reason, out string error)
        {
            Invalidate();
            error = $"CharacterViewCatalog '{name}': {reason}";
            return false;
        }
    }
}
