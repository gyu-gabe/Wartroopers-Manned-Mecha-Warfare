using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Wartroopers
{
    // Logical state never leaves the owner. Only the existing Verb and Job use
    // the physical machine. No Pawn property is projected or globally faked.
    public static class WartrooperAbilityContext
    {
        private static Pawn targetingPilot;

        public static bool TryGetContainingWartrooper(Pawn pilot, out WartrooperPawn wartrooper)
        {
            wartrooper = null;
            if (!WartrooperIdentity.IsContainedPilot(pilot)) return false;
            wartrooper = ((CompPilotableWartrooper)pilot.holdingOwner.Owner).Wartrooper as WartrooperPawn;
            return wartrooper != null;
        }

        public static bool TryGetOperationalWartrooper(Pawn pilot, out WartrooperPawn wartrooper) =>
            TryGetContainingWartrooper(pilot, out wartrooper) && wartrooper.Cockpit.CanExecuteActions;

        public static bool BindVanillaAbility(Ability ability)
        {
            if (ability?.verb == null || !TryGetOperationalWartrooper(ability.pawn, out WartrooperPawn wartrooper)) return false;
            ability.verb.caster = wartrooper;
            return true;
        }

        public static void BeginTargeting(Pawn pilot)
        {
            if (TryGetOperationalWartrooper(pilot, out _)) targetingPilot = pilot;
        }

        public static void EndTargeting() => targetingPilot = null;
        public static bool IsTargeting(Pawn pilot) => ReferenceEquals(targetingPilot, pilot);
        public static bool IsCasting(Pawn pilot) => TryGetContainingWartrooper(pilot, out WartrooperPawn wartrooper) &&
            ReferenceEquals(wartrooper.CurJob?.ability?.pawn, pilot);

        public static void Cancel(Pawn pilot)
        {
            if (pilot == null) return;
            if (pilot.abilities != null)
                foreach (Ability ability in pilot.abilities.AllAbilitiesForReading)
                    if (ability?.verb != null && WartrooperIdentity.IsWartrooper(ability.verb.CasterPawn))
                        ability.verb.caster = pilot;
            if (ReferenceEquals(targetingPilot, pilot))
            {
                targetingPilot = null;
                if (Find.Targeter?.IsTargeting == true) Find.Targeter.StopTargeting();
            }
        }

        // Spatial presentation inside the two stable Psycast methods only.
        // Ordinary callers of pilot.Map still observe null.
        public static Map ExecutionMap(Thing owner) =>
            owner is Pawn pilot && TryGetContainingWartrooper(pilot, out WartrooperPawn wartrooper) ? wartrooper.Map : owner.Map;
    }

    public static class WartrooperPilotAbilitySupport
    {
        public static bool Supported(Ability ability) => ability?.def != null &&
            !ability.def.targetWorldCell && ability.def.warmupMote == null &&
            ability.def.WarmupMoteSocialSymbol == null && ability.def.emittedFleck == null &&
            !(ability.verb is Verb_CastAbilityJump) && !(ability.verb is Verb_CastAbilityConsumeLeap);

        public static AcceptanceReport ExecutionAllowed(Ability ability)
        {
            Pawn owner = ability?.pawn;
            if (ability is Ability_WartrooperModule module &&
                (!WartrooperIdentity.TryGet(owner, out WartrooperPawn moduleWartrooper) || module.Module == null || module.Module.Destroyed ||
                 moduleWartrooper.Loadout?.IsInstalled(module.Module) != true || !moduleWartrooper.Loadout.IsModulePowered(module.Module)))
                return "WT_ModuleAbilityUnavailable".Translate();
            if (WartrooperAbilityContext.TryGetContainingWartrooper(owner, out WartrooperPawn wartrooper))
            {
                if (!wartrooper.Cockpit.CanExecuteActions) return "WT_ActionUnavailable".Translate();
                if (!Supported(ability)) return "WT_AbilityUnsupportedEmbarked".Translate();
            }
            else if (WartrooperIdentity.IsWartrooper(owner) && WartrooperIdentity.Cockpit(owner).CanExecuteActions != true)
                return "WT_ActionUnavailable".Translate();
            return true;
        }

        internal static IEnumerable<LocalTargetInfo> AffectedTargets(Ability ability, WartrooperPawn wartrooper, LocalTargetInfo target)
        {
            if (!ability.def.HasAreaOfEffect || !ability.def.canUseAoeToGetTargets)
            { yield return target; yield break; }
            foreach (Thing thing in GenRadial.RadialDistinctThingsAround(target.Cell, wartrooper.Map,
                ability.def.EffectRadius, true))
                if (ValidAffected(ability, thing)) yield return thing;
        }

        internal static bool ValidAffected(Ability ability, Thing thing) =>
            ability.verb.targetParams.CanTarget(thing) && !thing.Fogged() &&
            ability.EffectComps.All(effect => effect.Valid(new LocalTargetInfo(thing), false));
    }

    internal static class PilotAbilityGizmos
    {
        internal static IEnumerable<Gizmo> VanillaFor(WartrooperPawn wartrooper)
        {
            Pawn pilot = wartrooper.Cockpit?.Pilot;
            if (pilot?.abilities == null || !wartrooper.Cockpit.CanTakePlayerOrders) yield break;
            foreach (Ability ability in pilot.abilities.AllAbilitiesForReading)
            {
                WartrooperAbilityContext.BindVanillaAbility(ability);
                if ((!wartrooper.Drafted && !ability.def.displayGizmoWhileUndrafted) ||
                    (wartrooper.Drafted && !ability.def.showWhenDrafted) || !ability.GizmosVisible()) continue;
                foreach (Command command in ability.GetGizmos()) yield return command;
                foreach (Gizmo extra in ability.GetGizmosExtra()) yield return extra;
            }
            if (pilot.HasPsylink && pilot.psychicEntropy != null) yield return pilot.psychicEntropy.GetGizmo();
        }
    }

    [HarmonyPatch(typeof(Ability), nameof(Ability.ConstantCaster), MethodType.Getter)]
    internal static class Patch_Ability_ConstantCaster_EmbarkedPilot
    {
        private static void Postfix(Ability __instance, ref Thing __result)
        {
            if (WartrooperAbilityContext.TryGetOperationalWartrooper(__instance?.pawn, out WartrooperPawn wartrooper)) __result = wartrooper;
        }
    }

    [HarmonyPatch(typeof(Ability), nameof(Ability.CanCast), MethodType.Getter)]
    internal static class Patch_Ability_CanCast_WartrooperExecution
    {
        private static void Postfix(Ability __instance, ref AcceptanceReport __result)
        {
            AcceptanceReport allowed = WartrooperPilotAbilitySupport.ExecutionAllowed(__instance);
            if (!allowed.Accepted) __result = allowed;
        }
    }

    [HarmonyPatch(typeof(Ability), nameof(Ability.CanCooldown), MethodType.Getter)]
    internal static class Patch_Ability_CooldownJobActor
    {
        private static void Postfix(Ability __instance, ref bool __result)
        {
            if (WartrooperAbilityContext.TryGetContainingWartrooper(__instance.pawn, out WartrooperPawn wartrooper))
                __result = __instance.HasCooldown && (!__instance.def.waitForJobEnd || wartrooper.CurJobDef != __instance.def.jobDef);
        }
    }

    [HarmonyPatch(typeof(Ability), nameof(Ability.CanQueueCast), MethodType.Getter)]
    internal static class Patch_Ability_QueueJobActor
    {
        private static bool Prefix(Ability __instance, ref bool __result)
        {
            if (!WartrooperAbilityContext.TryGetContainingWartrooper(__instance.pawn, out WartrooperPawn wartrooper)) return true;
            int queued = wartrooper.jobs.AllJobs().Count(job => ReferenceEquals(job.verbToUse, __instance.verb) ||
                (__instance.def.groupDef != null && job.ability?.def.groupDef == __instance.def.groupDef));
            __result = __instance.CanCast.Accepted &&
                (queued == 0 || (__instance.UsesCharges && queued < __instance.RemainingCharges));
            return false;
        }
    }

    [HarmonyPatch(typeof(Ability), nameof(Ability.QueueCastingJob), new[] { typeof(LocalTargetInfo), typeof(LocalTargetInfo) })]
    internal static class Patch_Ability_QueueCasting_PhysicalActor
    {
        private static bool Prefix(Ability __instance, LocalTargetInfo target, LocalTargetInfo destination)
        {
            if (!WartrooperAbilityContext.TryGetContainingWartrooper(__instance.pawn, out WartrooperPawn wartrooper)) return true;
            if (!__instance.CanQueueCast || !__instance.CanApplyOn(target) || !WartrooperAbilityContext.BindVanillaAbility(__instance)) return false;
            if (__instance.verb.verbProps.nonInterruptingSelfCast)
            { __instance.verb.TryStartCastOn(wartrooper); return false; }
            Action cast = () => wartrooper.jobs.TryTakeOrderedJob(__instance.GetJob(target, destination), JobTag.Misc);
            Window confirmation = __instance.ConfirmationDialog(target, cast);
            if (confirmation != null) Find.WindowStack.Add(confirmation); else cast();
            return false;
        }
    }

    [HarmonyPatch]
    internal static class Patch_Psycast_QueuedResourcesActor
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(PsycastUtility), nameof(PsycastUtility.TotalPsyfocusCostOfQueuedPsycasts));
            yield return AccessTools.Method(typeof(PsycastUtility), nameof(PsycastUtility.TotalEntropyFromQueuedPsycasts));
        }
        private static void Prefix(ref Pawn __0)
        { if (WartrooperAbilityContext.TryGetContainingWartrooper(__0, out WartrooperPawn wartrooper)) __0 = wartrooper; }
    }

    [HarmonyPatch(typeof(Ability), nameof(Ability.GizmoDisabled))]
    internal static class Patch_Ability_GizmoDisabled_EmbarkedPilot
    {
        private static bool Prefix(Ability __instance, ref bool __result, out string reason)
        {
            reason = null;
            if (!WartrooperAbilityContext.TryGetContainingWartrooper(__instance.pawn, out WartrooperPawn wartrooper)) return true;
            AcceptanceReport allowed = WartrooperPilotAbilitySupport.ExecutionAllowed(__instance);
            if (!allowed.Accepted) reason = allowed.Reason;
            else if (!__instance.CanCast.Accepted) reason = __instance.CanCast.Reason ?? "WT_ActionUnavailable".Translate();
            else if (__instance.EffectComps.Any(effect => effect.GizmoDisabled(out _)))
            {
                foreach (CompAbilityEffect effect in __instance.EffectComps)
                    if (effect.GizmoDisabled(out reason)) break;
            }
            else if (!wartrooper.Drafted && __instance.def.disableGizmoWhileUndrafted)
                reason = "AbilityDisabledUndrafted".Translate();
            else if (__instance.pawn.Downed || __instance.pawn.Deathresting || __instance.pawn.DevelopmentalStage.Baby())
                reason = "WT_ActionUnavailable".Translate();
            else if (__instance.def.casterMustBeCapableOfViolence && __instance.pawn.WorkTagIsDisabled(WorkTags.Violent))
                reason = "IsIncapableOfViolence".Translate(__instance.pawn.LabelShort, __instance.pawn);
            else if (!__instance.CanQueueCast)
                reason = "AbilityAlreadyQueued".Translate();
            else
            {
                AcceptanceReport lord = wartrooper.Cockpit.OperationalLord?.AbilityAllowed(__instance) ?? true;
                if (!lord.Accepted) reason = lord.Reason;
            }
            __result = reason != null;
            return false;
        }
    }

    [HarmonyPatch(typeof(Pawn_JobTracker), nameof(Pawn_JobTracker.TryTakeOrderedJob))]
    internal static class Patch_PawnJobTracker_TryTakeOrderedJob_PilotAbility
    {
        private static bool Prefix(Pawn ___pawn, Job job, JobTag? tag, bool requestQueueing, ref bool __result)
        {
            if (!WartrooperAbilityContext.TryGetContainingWartrooper(___pawn, out WartrooperPawn wartrooper)) return true;
            __result = false;
            if (job?.ability?.pawn == ___pawn && WartrooperPilotAbilitySupport.ExecutionAllowed(job.ability).Accepted &&
                WartrooperAbilityContext.BindVanillaAbility(job.ability))
                __result = wartrooper.jobs.TryTakeOrderedJob(job, tag, requestQueueing);
            return false;
        }
    }

    [HarmonyPatch(typeof(Ability), nameof(Ability.GetJob))]
    internal static class Patch_Ability_GetJob_EmbarkedSelfTarget
    {
        private static void Postfix(Ability __instance, LocalTargetInfo target, Job __result)
        {
            if (__result == null || !WartrooperAbilityContext.TryGetOperationalWartrooper(__instance.pawn, out WartrooperPawn wartrooper)) return;
            WartrooperAbilityContext.BindVanillaAbility(__instance);
            if (ReferenceEquals(target.Thing, __instance.pawn))
            { __result.targetA = wartrooper; __result.targetC = __instance.pawn; }
        }
    }

    [HarmonyPatch(typeof(Ability), nameof(Ability.Activate), new[] { typeof(LocalTargetInfo), typeof(LocalTargetInfo) })]
    internal static class Patch_Ability_Activate_WartrooperExecution
    {
        private static bool Prefix(Ability __instance, ref LocalTargetInfo target, ref bool __result)
        {
            if (!WartrooperPilotAbilitySupport.ExecutionAllowed(__instance).Accepted) { __result = false; return false; }
            if (WartrooperAbilityContext.TryGetOperationalWartrooper(__instance.pawn, out WartrooperPawn wartrooper) &&
                ReferenceEquals(target.Thing, wartrooper) &&
                (!__instance.def.targetRequired || (wartrooper.CurJob?.ability == __instance &&
                 ReferenceEquals(wartrooper.CurJob.targetC.Thing, __instance.pawn)))) target = __instance.pawn;
            return true;
        }
    }

    [HarmonyPatch(typeof(Verb_CastAbility), nameof(Verb_CastAbility.ValidateTarget))]
    internal static class Patch_VerbCastAbility_ValidateTarget_PhysicalWartrooper
    {
        private static bool Prefix(Verb_CastAbility __instance, LocalTargetInfo target, bool showMessages, ref bool __result)
        {
            Ability ability = __instance.ability;
            if (!WartrooperAbilityContext.TryGetContainingWartrooper(ability?.pawn, out WartrooperPawn wartrooper)) return true;
            __result = false;
            if (!WartrooperPilotAbilitySupport.ExecutionAllowed(ability).Accepted) return false;
            WartrooperAbilityContext.BindVanillaAbility(ability);
            bool self = ReferenceEquals(target.Thing, ability.pawn) && !ability.def.targetRequired;
            if (!self && (__instance.EffectiveRange > 0f ? !__instance.CanHitTarget(target) :
                !wartrooper.CanReach(target, PathEndMode.Touch, wartrooper.NormalMaxDanger()))) return false;
            __result = __instance.IsApplicableTo(target, showMessages) &&
                ability.EffectComps.All(effect => effect.Valid(target, showMessages));
            return false;
        }
    }

    [HarmonyPatch(typeof(Ability), nameof(Ability.GetAffectedTargets))]
    internal static class Patch_Ability_AffectedTargets_PhysicalWartrooper
    {
        private static void Postfix(Ability __instance, LocalTargetInfo target, ref IEnumerable<LocalTargetInfo> __result)
        {
            if (WartrooperAbilityContext.TryGetOperationalWartrooper(__instance.pawn, out WartrooperPawn wartrooper))
                __result = WartrooperPilotAbilitySupport.AffectedTargets(__instance, wartrooper, target);
        }
    }

    [HarmonyPatch(typeof(Ability), nameof(Ability.AIGetAOETarget))]
    internal static class Patch_Ability_AOETarget_PhysicalWartrooper
    {
        private static bool Prefix(Ability __instance, ref LocalTargetInfo __result)
        {
            if (!WartrooperAbilityContext.TryGetContainingWartrooper(__instance.pawn, out WartrooperPawn wartrooper)) return true;
            __result = LocalTargetInfo.Invalid;
            if (!wartrooper.Cockpit.CanExecuteActions || !__instance.def.ai_SearchAOEForTargets) return false;
            foreach (Thing thing in GenRadial.RadialDistinctThingsAround(wartrooper.Position, wartrooper.Map,
                __instance.verb.EffectiveRange, true))
                if (WartrooperPilotAbilitySupport.ValidAffected(__instance, thing) &&
                    __instance.EffectComps.All(effect => effect.AICanTargetNow(thing)))
                { __result = thing; break; }
            return false;
        }
    }

    [HarmonyPatch(typeof(Targeter), nameof(Targeter.BeginTargeting),
        new[] { typeof(ITargetingSource), typeof(ITargetingSource), typeof(bool),
            typeof(Func<LocalTargetInfo, ITargetingSource>), typeof(Action), typeof(bool) })]
    internal static class Patch_Targeter_BeginTargeting_PilotAbility
    {
        private static void Postfix(ITargetingSource source)
        {
            if (source is Verb_CastAbility verb) WartrooperAbilityContext.BeginTargeting(verb.ability?.pawn);
        }
    }
    [HarmonyPatch(typeof(Targeter), nameof(Targeter.StopTargeting))]
    internal static class Patch_Targeter_StopTargeting_PilotAbility
    { private static void Postfix() => WartrooperAbilityContext.EndTargeting(); }

    // The public Psycast implementation directly reads owner.Map for cast VFX.
    // Adapt those call sites to an explicit execution map; owner getters remain
    // truthful. No content-mod or compiler-generated method is targeted.
    [HarmonyPatch]
    internal static class Patch_Psycast_ExecutionMap
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(Psycast), nameof(Psycast.Activate),
                new[] { typeof(LocalTargetInfo), typeof(LocalTargetInfo) });
            yield return AccessTools.Method(typeof(Psycast), "ApplyEffects",
                new[] { typeof(IEnumerable<CompAbilityEffect>), typeof(LocalTargetInfo), typeof(LocalTargetInfo) });
        }
        private static bool Prefix(Psycast __instance) => WartrooperPilotAbilitySupport.ExecutionAllowed(__instance).Accepted;
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo map = AccessTools.PropertyGetter(typeof(Thing), nameof(Thing.Map));
            MethodInfo explicitMap = AccessTools.Method(typeof(WartrooperAbilityContext), nameof(WartrooperAbilityContext.ExecutionMap));
            foreach (CodeInstruction instruction in instructions)
            {
                if (instruction.Calls(map)) { instruction.opcode = OpCodes.Call; instruction.operand = explicitMap; }
                yield return instruction;
            }
        }
    }

    public sealed class JobGiver_WartrooperPilotAbility : ThinkNode_JobGiver
    {
        protected override Job TryGiveJob(Pawn pawn)
        {
            if (!WartrooperIdentity.TryGet(pawn, out WartrooperPawn wartrooper) || !wartrooper.Cockpit.CanUseHostileCombatAI) return null;
            foreach (Ability module in wartrooper.Loadout.ActiveModuleAbilities())
                if (module.def.aiCanUse && module.CanCast.Accepted && module.AICanTargetNow(wartrooper))
                    return module.GetJob(wartrooper, wartrooper);
            Pawn pilot = wartrooper.Cockpit.Pilot;
            if (pilot?.abilities == null || wartrooper.CurJob?.ability != null) return null;
            IAttackTarget enemy = AttackTargetFinder.BestAttackTarget(wartrooper,
                TargetScanFlags.NeedThreat | TargetScanFlags.NeedAutoTargetable, null, 0f, 65f);
            if (enemy?.Thing == null) return null;
            foreach (Ability ability in pilot.abilities.AllAbilitiesForReading)
            {
                WartrooperAbilityContext.BindVanillaAbility(ability);
                if (ability.def.aiCanUse && ability.CanCast.Accepted && ability.AICanTargetNow(enemy.Thing))
                    return ability.GetJob(enemy.Thing, enemy.Thing);
            }
            return null;
        }
    }
}
