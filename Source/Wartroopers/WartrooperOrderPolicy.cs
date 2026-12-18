using System;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace Wartroopers
{
    public interface IWartrooperOrderProvider { }
    public enum WartrooperJobCapability { None, Movement, Combat, Carry, Ability, PilotCare }
    public sealed class WartrooperJobExtension : DefModExtension
    { public WartrooperJobCapability capability; }

    public static class WartrooperOrderPolicy
    {
        private static readonly Func<FloatMenuOptionProvider, bool> Drafted =
            AccessTools.MethodDelegate<Func<FloatMenuOptionProvider, bool>>(
                AccessTools.PropertyGetter(typeof(FloatMenuOptionProvider), "Drafted"));
        private static readonly Func<FloatMenuOptionProvider, bool> Undrafted =
            AccessTools.MethodDelegate<Func<FloatMenuOptionProvider, bool>>(
                AccessTools.PropertyGetter(typeof(FloatMenuOptionProvider), "Undrafted"));

        // The 1.6 provider API has no declared resulting JobDef. Generic
        // drafted-only providers are accepted, with job authority below.
        // Undrafted actions need an explicit machine capability contract.
        public static bool ProviderAllowed(FloatMenuOptionProvider provider) =>
            provider is IWartrooperOrderProvider || (Drafted(provider) && !Undrafted(provider)) ||
            provider is FloatMenuOptionProvider_RescuePawn || provider is FloatMenuOptionProvider_CapturePawn;

        public static bool JobAllowed(WartrooperPawn wartrooper, Job job)
        {
            if (job?.def == null) return false;
            JobDef def = job.def;
            if (def == WartrooperJobDefOf.WT_WartrooperIdleJob || def == JobDefOf.Wait_Downed ||
                def == JobDefOf.Wait_MaintainPosture) return true;
            if (wartrooper.Cockpit?.CanExecuteActions != true) return false;
            if (job.ability != null)
            {
                Pawn owner = job.ability.pawn;
                return (ReferenceEquals(owner, wartrooper) || ReferenceEquals(owner, wartrooper.Cockpit.Pilot)) &&
                    WartrooperPilotAbilitySupport.ExecutionAllowed(job.ability).Accepted;
            }
            WartrooperJobCapability declared = def.GetModExtension<WartrooperJobExtension>()?.capability ?? WartrooperJobCapability.None;
            if (declared != WartrooperJobCapability.None) return true;
            Type driver = def.driverClass;
            return def == JobDefOf.Wait_Combat || def == JobDefOf.Rescue || def == JobDefOf.Capture ||
                def == JobDefOf.HaulToCell || def == JobDefOf.HaulToContainer ||
                def == WartrooperJobDefOf.WT_WartrooperPilotSelfTend ||
                typeof(JobDriver_Goto).IsAssignableFrom(driver) ||
                typeof(JobDriver_AttackStatic).IsAssignableFrom(driver) ||
                typeof(JobDriver_AttackMelee).IsAssignableFrom(driver);
        }
    }

    [HarmonyPatch(typeof(Pawn_JobTracker), nameof(Pawn_JobTracker.TryTakeOrderedJob))]
    internal static class Patch_WartrooperOrderedJob_Authority
    {
        private static bool Prefix(Pawn ___pawn, Job job, ref bool __result)
        {
            if (!WartrooperIdentity.TryGet(___pawn, out WartrooperPawn wartrooper) || WartrooperOrderPolicy.JobAllowed(wartrooper, job)) return true;
            __result = false;
            return false;
        }
    }

    [HarmonyPatch(typeof(Pawn_JobTracker), nameof(Pawn_JobTracker.StartJob))]
    internal static class Patch_WartrooperStartJob_Authority
    {
        private static bool Prefix(Pawn ___pawn, Job newJob)
        {
            if (WartrooperIdentity.IsContainedPilot(___pawn)) return false;
            return !WartrooperIdentity.TryGet(___pawn, out WartrooperPawn wartrooper) || WartrooperOrderPolicy.JobAllowed(wartrooper, newJob);
        }
    }

    [HarmonyPatch(typeof(Verb), nameof(Verb.TryStartCastOn),
        new[] { typeof(LocalTargetInfo), typeof(LocalTargetInfo), typeof(bool), typeof(bool), typeof(bool), typeof(bool) })]
    internal static class Patch_WartrooperVerb_Authority
    {
        // Reject inactive machine execution before ordinary action-changing
        // prefixes consume a stopped job/stance or start their own cast.
        [HarmonyPriority(Priority.First)]
        private static bool Prefix(Verb __instance, ref bool __result)
        {
            if (!WartrooperIdentity.TryGet(__instance.CasterPawn, out WartrooperPawn wartrooper) || wartrooper.Cockpit.CanExecuteActions) return true;
            __result = false;
            return false;
        }
    }
}

