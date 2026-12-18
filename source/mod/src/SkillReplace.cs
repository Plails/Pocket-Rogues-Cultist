using System;
using HarmonyLib;

namespace FlagellantMod
{
    /// (the user, 2026-11-27) a weapon's own skill replaces a Martyr skill only when the weapon is of another class's
    /// kind: staves, wands and bows - like the Hunter, whom swords and axes never give a skill. Daggers, swords, axes,
    /// hammers, spears and the rest leave his skills alone (no auto replacement, no choice in the skill list, no
    /// "replaces a skill" line on the item). Armour, helmets and shields keep their skills as in the game.
    internal static class SkillReplace
    {
        public static bool Allowed(SO_ItemWeapon w)
        {
            if (w == null) return true;
            if (w.weaponType == WeaponTypes.stuffs) return true;
            var a = w.weaponTypeAdditional;
            return a == WeaponTypesAdditional.staff || a == WeaponTypesAdditional.wand || a == WeaponTypesAdditional.bow;
        }

        static bool Martyr(Character ch) => ch != null && Flag.Active && (int)ch.charClass == Flag.BaseClass;

        public struct Saved { public SO_ItemWeapon w; public CharacterSkill skill; public bool onlyOther; }

        /// takes the skill off the weapon for the duration of one game call
        public static Saved Hide(Character ch, SO_ItemWeapon w)
        {
            var s = new Saved();
            try
            {
                if (w == null || w.defaultSkill == null || !Martyr(ch) || Allowed(w)) return s;
                s.w = w; s.skill = w.defaultSkill; s.onlyOther = w.replaceSkillOnlyOtherClass;
                w.defaultSkill = null; w.replaceSkillOnlyOtherClass = true;
            }
            catch { }
            return s;
        }

        public static void Restore(Saved s)
        {
            if (s.w == null) return;
            s.w.defaultSkill = s.skill; s.w.replaceSkillOnlyOtherClass = s.onlyOther;
        }

        public static Character Of(PlayerController pc)
        {
            try { return Traverse.Create(pc).Field("_creature").GetValue<Creature>() as Character; } catch { return null; }
        }
    }

    [HarmonyPatch(typeof(PlayerController), "LoadSkillsFromEquip")]
    internal static class ReplaceLoadPatch
    {
        static void Prefix(PlayerController __instance, out SkillReplace.Saved __state)
        {
            var ch = SkillReplace.Of(__instance);
            __state = SkillReplace.Hide(ch, ch != null ? ch.Weapon : null);
        }
        static void Finalizer(SkillReplace.Saved __state) => SkillReplace.Restore(__state);
    }

    [HarmonyPatch(typeof(PlayerController), nameof(PlayerController.HasReplaceSkills))]
    internal static class ReplaceHasPatch
    {
        static void Prefix(PlayerController __instance, out SkillReplace.Saved __state)
        {
            var ch = SkillReplace.Of(__instance);
            __state = SkillReplace.Hide(ch, ch != null ? ch.Weapon : null);
        }
        static void Finalizer(SkillReplace.Saved __state) => SkillReplace.Restore(__state);
    }

    [HarmonyPatch(typeof(PlayerController), nameof(PlayerController.GetReplaceSkills))]
    internal static class ReplaceListPatch
    {
        static void Prefix(PlayerController __instance, out SkillReplace.Saved __state)
        {
            var ch = SkillReplace.Of(__instance);
            __state = SkillReplace.Hide(ch, ch != null ? ch.Weapon : null);
        }
        static void Finalizer(SkillReplace.Saved __state) => SkillReplace.Restore(__state);
    }

    /// the item's description: no "replaces a skill" / "can't use this weapon" for weapons that don't replace his skills
    [HarmonyPatch(typeof(InventoryManager), nameof(InventoryManager.DisplayItemDetails))]
    internal static class ReplaceTooltipPatch
    {
        static void Prefix(InventoryManager __instance, SO_Item item, out SkillReplace.Saved __state)
        {
            Character ch = null;
            try { ch = Traverse.Create(__instance).Field("character").GetValue<Character>(); } catch { }
            __state = SkillReplace.Hide(ch, item as SO_ItemWeapon);
        }
        static void Finalizer(SkillReplace.Saved __state) => SkillReplace.Restore(__state);
    }
}
