using System.Linq;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Wartroopers
{
    public sealed class WartrooperDamageExtension : DefModExtension
    {
        public float pilotTraumaFraction = 0.5f;
    }

    [DefOf]
    public static class WartrooperBodyPartDefOf
    {
        public static BodyPartDef WT_WartrooperTorso;
        public static BodyPartDef WT_WartrooperCore;
        public static BodyPartDef WT_WartrooperCockpit;
        public static BodyPartDef WT_WartrooperHeadAssembly;

        static WartrooperBodyPartDefOf() { DefOfHelper.EnsureInitializedInCtor(typeof(WartrooperBodyPartDefOf)); }
    }

    public static class WartrooperDamageRules
    {
        public static BodyPartRecord FindPart(WartrooperPawn wartrooper, BodyPartDef def) =>
            wartrooper?.RaceProps?.body?.AllParts.FirstOrDefault(part => part.def == def);

        public static bool IsPartDestroyed(WartrooperPawn wartrooper, BodyPartDef def)
        {
            BodyPartRecord part = FindPart(wartrooper, def);
            return part == null || wartrooper.health.hediffSet.PartIsMissing(part) ||
                wartrooper.health.hediffSet.GetPartHealth(part) <= 0.0001f;
        }

        public static bool IsStructurallyDestroyed(WartrooperPawn wartrooper) =>
            wartrooper == null || IsPartDestroyed(wartrooper, WartrooperBodyPartDefOf.WT_WartrooperTorso) ||
            IsPartDestroyed(wartrooper, WartrooperBodyPartDefOf.WT_WartrooperCore);

        public static bool IsRecoverablePart(BodyPartRecord part) => part != null &&
            part.def != WartrooperBodyPartDefOf.WT_WartrooperTorso && part.def != WartrooperBodyPartDefOf.WT_WartrooperCore;

        public static bool IsMechanicallyDisabled(WartrooperPawn wartrooper) =>
            wartrooper != null && (IsPartDestroyed(wartrooper, WartrooperBodyPartDefOf.WT_WartrooperHeadAssembly) ||
            IsPartDestroyed(wartrooper, WartrooperBodyPartDefOf.WT_WartrooperCockpit) ||
            !wartrooper.health.capacities.CapableOf(PawnCapacityDefOf.Moving));

        public static bool ApplyDeterministicDamage(WartrooperPawn wartrooper, BodyPartRecord part, float amount)
        {
            if (wartrooper == null || part == null || amount <= 0f || wartrooper.Dead || wartrooper.Destroyed) return false;
            var damage = new DamageInfo(DamageDefOf.Blunt, amount, 999f, hitPart: part);
            damage.SetAllowDamagePropagation(false);
            wartrooper.TakeDamage(damage);
            return true;
        }

        public static IEnumerable<BodyPartRecord> DevelopmentTargets(WartrooperPawn wartrooper) =>
            wartrooper?.RaceProps?.body?.AllParts.Where(part => part.def.defName.StartsWith("WT_Wartrooper")) ??
            Enumerable.Empty<BodyPartRecord>();
    }

    [HarmonyPatch(typeof(Pawn_HealthTracker), nameof(Pawn_HealthTracker.ShouldBeDeadFromLethalDamageThreshold))]
    internal static class Patch_PawnHealthTracker_LethalDamageThreshold_Wartrooper
    {
        private static bool Prefix(Pawn ___pawn, ref bool __result)
        {
            if (!(___pawn is WartrooperPawn)) return true;
            __result = false;
            return false;
        }
    }

    [HarmonyPatch(typeof(Pawn_HealthTracker), nameof(Pawn_HealthTracker.ShouldBeDeadFromRequiredCapacity))]
    internal static class Patch_PawnHealthTracker_RequiredCapacity_Wartrooper
    {
        private static bool Prefix(Pawn ___pawn, ref PawnCapacityDef __result)
        {
            if (!(___pawn is WartrooperPawn)) return true;
            __result = null;
            return false;
        }
    }

    [HarmonyPatch(typeof(Pawn_HealthTracker), nameof(Pawn_HealthTracker.ShouldBeDead))]
    internal static class Patch_PawnHealthTracker_ShouldBeDead_Wartrooper
    {
        private static void Postfix(Pawn ___pawn, ref bool __result)
        {
            if (___pawn is WartrooperPawn wartrooper && WartrooperDamageRules.IsStructurallyDestroyed(wartrooper))
                __result = true;
        }
    }

    [HarmonyPatch(typeof(Pawn_HealthTracker), nameof(Pawn_HealthTracker.ShouldBeDowned))]
    internal static class Patch_PawnHealthTracker_ShouldBeDowned_Wartrooper
    {
        private static bool Prefix(Pawn ___pawn, ref bool __result)
        {
            if (!(___pawn is WartrooperPawn wartrooper)) return true;
            __result = WartrooperDamageRules.IsMechanicallyDisabled(wartrooper);
            return false;
        }
    }

    [HarmonyPatch(typeof(Thing), nameof(Thing.TakeDamage))]
    internal static class Patch_Thing_TakeDamage_WartrooperCockpitTrauma
    {
        private struct TraumaState
        {
            internal Pawn Pilot;
            internal BodyPartRecord Cockpit;
            internal float Fraction;
        }

        private static void Prefix(Thing __instance, ref TraumaState __state)
        {
            if (!(__instance is WartrooperPawn wartrooper) || wartrooper.Cockpit?.Pilot == null) return;
            __state.Pilot = wartrooper.Cockpit.Pilot;
            __state.Cockpit = WartrooperDamageRules.FindPart(wartrooper, WartrooperBodyPartDefOf.WT_WartrooperCockpit);
            __state.Fraction = wartrooper.def.GetModExtension<WartrooperDamageExtension>()?.pilotTraumaFraction ?? 0f;
        }

        private static void Postfix(DamageInfo dinfo, DamageWorker.DamageResult __result, TraumaState __state)
        {
            if (__state.Pilot == null || __state.Pilot.Dead || __state.Cockpit == null ||
                __state.Fraction <= 0f || __result?.hediffs == null)
                return;

            float cockpitDamage = __result.hediffs
                .OfType<Hediff_Injury>()
                .Where(injury => ReferenceEquals(injury.Part, __state.Cockpit))
                .Sum(injury => injury.Severity);
            float transfer = cockpitDamage * __state.Fraction;
            if (transfer <= 0f) return;

            var pilotDamage = new DamageInfo(dinfo.Def, transfer, dinfo.ArmorPenetrationInt,
                dinfo.Angle, dinfo.Instigator, null, dinfo.Weapon, dinfo.Category,
                __state.Pilot, dinfo.InstigatorGuilty, dinfo.SpawnFilth,
                dinfo.WeaponQuality, dinfo.CheckForJobOverride, dinfo.PreventCascade);
            __state.Pilot.TakeDamage(pilotDamage);
        }
    }

    [HarmonyPatch(typeof(Pawn), nameof(Pawn.Kill))]
    internal static class Patch_Pawn_Kill_ContainedWartrooperPilot
    {
        private static void Prefix(Pawn __instance)
        {
            if (__instance?.holdingOwner?.Owner is CompPilotableWartrooper cockpit &&
                ReferenceEquals(cockpit.Pilot, __instance))
                cockpit.EmergencyEject();
        }
    }
}
