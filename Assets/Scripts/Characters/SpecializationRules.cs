namespace RaggedBanner.Characters
{
    public static class SpecializationRules
    {
        public static bool IsCompatible(CharacterClass unitClass, CharacterSpecialization specialization)
        {
            if ((uint)unitClass > (uint)CharacterClass.Archer)
            {
                return false;
            }

            return specialization == CharacterSpecialization.None
                || TryGetClass(specialization, out CharacterClass requiredClass) && requiredClass == unitClass;
        }

        public static bool TryGetClass(CharacterSpecialization specialization, out CharacterClass unitClass)
        {
            switch (specialization)
            {
                case CharacterSpecialization.Pioneer:
                    unitClass = CharacterClass.Warrior;
                    return true;
                case CharacterSpecialization.Assassin:
                    unitClass = CharacterClass.Rogue;
                    return true;
                case CharacterSpecialization.SpiritArcher:
                    unitClass = CharacterClass.Archer;
                    return true;
                default:
                    unitClass = default;
                    return false;
            }
        }
    }
}
