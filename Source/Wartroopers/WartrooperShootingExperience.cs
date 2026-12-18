using HarmonyLib;
using Verse;

namespace Wartroopers
{
    // Any ordinary shooting verb hosted by the physical Wartrooper trains its exact
    // pilot, including compatible externally-authored weapon verbs.
    [HarmonyPatch(typeof(Verb_Shoot), nameof(Verb_Shoot.WarmupComplete))]
    internal static class Patch_WartrooperShoot_PilotExperience
    {
        private static void Postfix(Verb_Shoot __instance) => WartrooperPilotCombatExperience.LearnShooting(__instance);
    }
}
