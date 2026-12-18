using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using VEF.Abilities;
using Verse;
using Verse.AI;
using VEFAbility = VEF.Abilities.Ability;

namespace Wartroopers.VEFCompat
{
    [StaticConstructorOnStartup]
    public static class VEFBridgeBootstrap
    {
        static VEFBridgeBootstrap()
        {
            foreach (JobDef def in DefDatabase<JobDef>.AllDefsListForReading)
                if (typeof(JobDriver_CastAbilityOnce).IsAssignableFrom(def.driverClass))
                {
                    if (def.modExtensions == null) def.modExtensions = new List<DefModExtension>();
                    def.modExtensions.Add(new WartrooperJobExtension { capability = WartrooperJobCapability.Ability });
                }
            new Harmony("gyugaze.wartroopers.vef").PatchAll();
        }
    }

    public static class VEFWartrooperExecution
    {
        // The framework exposes a physical Caster separately from logical pawn.
        // Warmup extensions receive only Toil.actor; there is no separate owner
        // input. Such extensions cannot safely run on a Wartrooper without opting
        // into an explicit API, so they are not silently executed.
        public static bool Supported(VEFAbility ability) => ability?.def != null &&
            ability.def.warmupMote == null && ability.def.warmupSound == null &&
            (ability.def.jobDef == null ||
             typeof(JobDriver_CastAbilityOnce).IsAssignableFrom(ability.def.jobDef.driverClass)) &&
            ability.AbilityModExtensions.All(extension =>
                extension.GetType().GetMethod(nameof(AbilityExtension_AbilityMod.WarmupToil))?.DeclaringType
                    == typeof(AbilityExtension_AbilityMod));

        public static bool Allowed(VEFAbility ability, out string reason)
        {
            reason = null;
            if (!WartrooperAbilityContext.TryGetContainingWartrooper(ability?.pawn, out WartrooperPawn wartrooper)) return true;
            if (!wartrooper.Cockpit.CanExecuteActions) reason = "WT_ActionUnavailable".Translate();
            else if (!Supported(ability)) reason = "WT_VEFWarmupUnsupported".Translate();
            return reason == null;
        }

        public static void Bind(VEFAbility ability, WartrooperPawn wartrooper)
        { if (ability?.verb != null) ability.verb.caster = wartrooper; }

        internal static Job Prepare(VEFAbility ability, WartrooperPawn wartrooper, GlobalTargetInfo[] targets)
        {
            CompAbilities comp = ability.pawn.GetComp<CompAbilities>();
            if (comp == null || !Allowed(ability, out _) || !ability.IsEnabledForPawn(out _)) return null;
            Bind(ability, wartrooper);
            ability.ModifyTargets(ref targets);
            comp.currentlyCasting = ability;
            comp.currentlyCastingTargets = targets;
            LocalTargetInfo physicalTarget = wartrooper;
            if (targets.Length != 0 && targets[0].IsMapTarget &&
                !ReferenceEquals(targets[0].Thing, ability.pawn)) physicalTarget = (LocalTargetInfo)targets[0];
            return JobMaker.MakeJob(ability.def.jobDef ?? VFE_DefOf_Abilities.VFEA_UseAbility, physicalTarget);
        }
    }

    [HarmonyPatch(typeof(WartrooperPawn), nameof(WartrooperPawn.GetGizmos))]
    internal static class Patch_WartrooperPawn_GetGizmos_VEF
    {
        private static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> values, WartrooperPawn __instance)
        {
            foreach (Gizmo value in values) yield return value;
            Pawn pilot = __instance.Cockpit?.Pilot;
            if (__instance.Cockpit?.CanTakePlayerOrders != true || pilot == null) yield break;
            CompAbilities comp = pilot.GetComp<CompAbilities>();
            if (comp == null) yield break;
            foreach (VEFAbility ability in comp.LearnedAbilities)
            {
                VEFWartrooperExecution.Bind(ability, __instance);
                if (ability.ShowGizmoOnPawn()) yield return ability.GetGizmo();
            }
        }
    }

    [HarmonyPatch(typeof(VEFAbility), nameof(VEFAbility.ShowGizmoOnPawn))]
    internal static class Patch_VEFAbility_ShowGizmo_EmbarkedPilot
    {
        private static void Postfix(VEFAbility __instance, ref bool __result)
        {
            if (WartrooperAbilityContext.TryGetContainingWartrooper(__instance.pawn, out WartrooperPawn wartrooper))
                __result = wartrooper.Cockpit.CanTakePlayerOrders && (wartrooper.Drafted || __instance.def.showUndrafted) &&
                    __instance.AbilityModExtensions.All(extension => extension.ShowGizmoOnPawn(__instance.pawn));
        }
    }

    [HarmonyPatch(typeof(VEFAbility), nameof(VEFAbility.IsEnabledForPawn))]
    internal static class Patch_VEFAbility_Enabled_EmbarkedPilot
    {
        private static void Postfix(VEFAbility __instance, ref bool __result, ref string reason)
        { if (!VEFWartrooperExecution.Allowed(__instance, out string blocked)) { __result = false; reason = blocked; } }
    }

    [HarmonyPatch(typeof(VEFAbility), nameof(VEFAbility.Caster), MethodType.Getter)]
    internal static class Patch_VEFAbility_Caster_EmbarkedPilot
    {
        private static void Postfix(VEFAbility __instance, ref Thing __result)
        {
            if (WartrooperAbilityContext.TryGetOperationalWartrooper(__instance.pawn, out WartrooperPawn wartrooper)) __result = wartrooper;
        }
    }
    [HarmonyPatch(typeof(VEFAbility), nameof(VEFAbility.CasterPawn), MethodType.Getter)]
    internal static class Patch_VEFAbility_CasterPawn_EmbarkedPilot
    {
        private static void Postfix(VEFAbility __instance, ref Pawn __result)
        {
            if (WartrooperAbilityContext.TryGetOperationalWartrooper(__instance.pawn, out WartrooperPawn wartrooper)) __result = wartrooper;
        }
    }

    [HarmonyPatch(typeof(VEFAbility), nameof(VEFAbility.DoAction))]
    internal static class Patch_VEFAbility_DoAction_EmbarkedPilot
    {
        private static bool Prefix(VEFAbility __instance)
        {
            if (!VEFWartrooperExecution.Allowed(__instance, out _)) return false;
            WartrooperAbilityContext.BeginTargeting(__instance.pawn);
            return true;
        }
    }

    [HarmonyPatch(typeof(VEFAbility), nameof(VEFAbility.StartAbilityJob), new[] { typeof(GlobalTargetInfo[]) })]
    internal static class Patch_VEFAbility_StartAbilityJob_EmbarkedPilot
    {
        private static bool Prefix(VEFAbility __instance, GlobalTargetInfo[] targets)
        {
            if (!WartrooperAbilityContext.TryGetContainingWartrooper(__instance.pawn, out WartrooperPawn wartrooper)) return true;
            Job job = VEFWartrooperExecution.Prepare(__instance, wartrooper, targets);
            if (job != null) wartrooper.jobs.StartJob(job, JobCondition.InterruptForced);
            return false;
        }
    }

    [HarmonyPatch(typeof(VEFAbility), nameof(VEFAbility.Cast), new[] { typeof(GlobalTargetInfo[]) })]
    internal static class Patch_VEFAbility_Cast_ActionLock
    { private static bool Prefix(VEFAbility __instance) => VEFWartrooperExecution.Allowed(__instance, out _); }

    [HarmonyPatch(typeof(JobDriver_CastAbilityOnce), nameof(JobDriver_CastAbilityOnce.CompAbilities), MethodType.Getter)]
    internal static class Patch_VEFJobDriver_CompAbilities_EmbarkedPilot
    {
        private static void Postfix(JobDriver_CastAbilityOnce __instance, ref CompAbilities __result)
        {
            if (__result != null || !WartrooperIdentity.TryGet(__instance.GetActor(), out WartrooperPawn wartrooper)) return;
            Pawn pilot = wartrooper.Cockpit?.Pilot;
            CompAbilities logical = pilot?.GetComp<CompAbilities>();
            if (logical?.currentlyCasting != null && VEFWartrooperExecution.Allowed(logical.currentlyCasting, out _))
                __result = logical;
        }
    }

    [HarmonyPatch(typeof(JobGiver_WartrooperPilotAbility), "TryGiveJob")]
    internal static class Patch_WartrooperPilotAbility_VEFHostileAI
    {
        private static void Postfix(Pawn pawn, ref Job __result)
        {
            if (__result != null || !WartrooperIdentity.TryGet(pawn, out WartrooperPawn wartrooper) ||
                !wartrooper.Cockpit.CanUseHostileCombatAI) return;
            CompAbilities comp = wartrooper.Cockpit.Pilot?.GetComp<CompAbilities>();
            if (comp == null || comp.currentlyCasting != null) return;
            foreach (VEFAbility ability in comp.LearnedAbilities)
            {
                VEFWartrooperExecution.Bind(ability, wartrooper);
                if (!ability.CanAutoCast || !VEFWartrooperExecution.Allowed(ability, out _) ||
                    !ability.IsEnabledForPawn(out _)) continue;
                IAttackTarget target = AttackTargetFinder.BestAttackTarget(wartrooper,
                    TargetScanFlags.NeedThreat | TargetScanFlags.NeedAutoTargetable,
                    candidate => ability.AICanUseOn(candidate) &&
                        ability.ValidateTarget(new LocalTargetInfo(candidate), false), 0f, ability.GetRangeForPawn());
                if (target?.Thing != null)
                {
                    __result = VEFWartrooperExecution.Prepare(ability, wartrooper, new[] { new GlobalTargetInfo(target.Thing) });
                    if (__result != null) return;
                }
            }
        }
    }

    [HarmonyPatch(typeof(CompPilotableWartrooper), nameof(CompPilotableWartrooper.StopWartrooper))]
    internal static class Patch_Cockpit_StopWartrooper_VEFCleanup
    {
        private static void Postfix(CompPilotableWartrooper __instance)
        {
            CompAbilities comp = __instance.Pilot?.GetComp<CompAbilities>();
            if (comp == null) return;
            comp.currentlyCasting = null;
            comp.currentlyCastingTargets = null;
            foreach (VEFAbility ability in comp.LearnedAbilities)
                if (ability.verb != null) ability.verb.caster = ability.pawn;
        }
    }
}

