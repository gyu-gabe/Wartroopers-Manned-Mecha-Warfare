using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;
using Verse.Sound;

namespace Wartroopers
{
    public sealed class CompProperties_WartrooperHacking : CompProperties
    {
        public CompProperties_WartrooperHacking() { compClass = typeof(CompWartrooperHacking); }
    }

    public sealed class CompWartrooperHacking : ThingComp
    {
        private float hackProgress;
        private bool completionApplied;

        public WartrooperPawn Wartrooper => (WartrooperPawn)parent;
        public float HackDefence => Wartrooper.def.GetModExtension<WartrooperServiceExtension>()?.hackingDefence ?? 1200f;
        public float HackProgress => hackProgress;
        public float ProgressFraction => HackDefence <= 0f ? 1f : Mathf.Clamp01(hackProgress / HackDefence);
        public bool IsHackableDisabledChassis => Wartrooper.Spawned && !Wartrooper.Dead && !Wartrooper.Destroyed &&
            Wartrooper.Cockpit != null && !Wartrooper.Cockpit.HasPilot && Wartrooper.Faction != Faction.OfPlayer &&
            (Wartrooper.Faction == null || Wartrooper.Faction.HostileTo(Faction.OfPlayer));

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref hackProgress, "wartrooperHackProgress");
            Scribe_Values.Look(ref completionApplied, "wartrooperHackCompletionApplied");
        }

        public static float SpeedFor(Pawn hacker)
        {
            return hacker?.GetStatValue(StatDefOf.HackingSpeed) ?? 0f;
        }

        public bool CanHack(Pawn hacker, bool requireReachAndReserve)
        {
            if (!IsHackableDisabledChassis || hacker == null || hacker == Wartrooper) return false;
            bool eligibleColonist = hacker.Spawned && hacker.Map == Wartrooper.Map &&
                hacker.Faction == Faction.OfPlayer && hacker.RaceProps.Humanlike &&
                hacker.IsColonistPlayerControlled && !hacker.Dead && !hacker.Downed &&
                !hacker.InMentalState && !hacker.IsPrisoner && !hacker.IsSlave;
            if (!eligibleColonist) return false;
            return !requireReachAndReserve || hacker.CanReserveAndReach(Wartrooper, PathEndMode.Touch, Danger.Deadly);
        }

        public bool ApplyHackWork(Pawn hacker)
        {
            if (!CanHack(hacker, false) || completionApplied) return false;
            hackProgress = Mathf.Min(HackDefence, hackProgress + SpeedFor(hacker));
            hacker.skills?.Learn(SkillDefOf.Intellectual, 0.08f);
            return true;
        }

        public bool TryCompleteHack(Pawn hacker)
        {
            if (completionApplied || hackProgress < HackDefence || !CanHack(hacker, false)) return false;
            completionApplied = true;
            Wartrooper.Cockpit.StopWartrooper();
            Lord hostileLord = Wartrooper.GetLord();
            if (hostileLord != null) hostileLord.RemovePawn(Wartrooper);
            Wartrooper.SetFaction(Faction.OfPlayer);
            Wartrooper.Cockpit.StopWartrooper();
            return Wartrooper.Faction == Faction.OfPlayer && !Wartrooper.Cockpit.HasPilot && !Wartrooper.Drafted;
        }

        public override string CompInspectStringExtra() => IsHackableDisabledChassis
            ? "WT_HackProgress".Translate(ProgressFraction.ToStringPercent()) : null;
    }

    public sealed class JobDriver_HackWartrooper : JobDriver
    {
        private WartrooperPawn TargetWartrooper => job.targetA.Thing as WartrooperPawn;
        public override bool TryMakePreToilReservations(bool errorOnFailed) =>
            pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            this.FailOn(() => TargetWartrooper?.Hacking?.CanHack(pawn, false) != true);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            Toil hack = ToilMaker.MakeToil("HackWartrooper");
            hack.initAction = () => SoundDefOf.Hacking_Started.PlayOneShot(new TargetInfo(TargetWartrooper.Position, TargetWartrooper.Map));
            hack.tickAction = () =>
            {
                if (TargetWartrooper?.Hacking?.ApplyHackWork(pawn) != true)
                { EndJobWith(JobCondition.Incompletable); return; }
                if (TargetWartrooper.Hacking.ProgressFraction >= 1f) ReadyForNextToil();
            };
            hack.defaultCompleteMode = ToilCompleteMode.Never;
            hack.WithProgressBar(TargetIndex.A, () => TargetWartrooper?.Hacking?.ProgressFraction ?? 0f);
            hack.WithEffect(EffecterDefOf.Hacking, TargetIndex.A);
            hack.PlaySustainerOrSound(SoundDefOf.Hacking_InProgress);
            AddFinishAction(condition =>
            {
                if (condition != JobCondition.Succeeded && TargetWartrooper?.Hacking?.IsHackableDisabledChassis == true)
                    SoundDefOf.Hacking_Suspended.PlayOneShot(new TargetInfo(TargetWartrooper.Position, TargetWartrooper.Map));
            });
            yield return hack;
            Toil complete = ToilMaker.MakeToil("CompleteHackWartrooper");
            complete.initAction = () =>
            {
                if (TargetWartrooper?.Hacking?.TryCompleteHack(pawn) != true) EndJobWith(JobCondition.Incompletable);
                else SoundDefOf.Hacking_Completed.PlayOneShot(new TargetInfo(TargetWartrooper.Position, TargetWartrooper.Map));
            };
            complete.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return complete;
        }
    }

    public sealed class FloatMenuOptionProvider_HackWartrooper : FloatMenuOptionProvider
    {
        protected override bool Drafted => true;
        protected override bool Undrafted => true;
        protected override bool Multiselect => false;
        protected override FloatMenuOption GetSingleOptionFor(Pawn clickedPawn, FloatMenuContext context)
        {
            if (!(clickedPawn is WartrooperPawn wartrooper)) return null;
            Pawn hacker = context.FirstSelectedPawn;
            if (wartrooper.Hacking?.CanHack(hacker, true) != true) return null;
            return new FloatMenuOption("WT_HackWartrooper".Translate(), () => hacker.jobs.TryTakeOrderedJob(JobMaker.MakeJob(WartrooperJobDefOf.WT_HackWartrooper, wartrooper)));
        }
    }
}
