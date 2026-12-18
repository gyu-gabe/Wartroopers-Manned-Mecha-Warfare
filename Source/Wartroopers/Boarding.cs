using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Wartroopers
{
    [DefOf]
    public static class WartrooperJobDefOf
    {
        public static JobDef WT_WartrooperIdleJob;
        public static JobDef WT_BoardWartrooper;
        public static JobDef WT_HackWartrooper;
        public static JobDef WT_WartrooperPilotSelfTend;
        public static JobDef WT_RepairWartrooper;
        public static JobDef WT_ReconstructWartrooperPart;
        public static JobDef WT_ServiceWartrooperModule;

        static WartrooperJobDefOf() { DefOfHelper.EnsureInitializedInCtor(typeof(WartrooperJobDefOf)); }
    }

    public sealed class JobDriver_BoardWartrooper : JobDriver
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed) => pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);
        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            this.FailOn(() => !(job.targetA.Thing is WartrooperPawn wartrooper) || !wartrooper.Cockpit.CanBoard(pawn, false));
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            Toil board = ToilMaker.MakeToil("BoardWartrooper");
            board.defaultDuration = DockingBayUtility.BoardingTicks((WartrooperPawn)job.targetA.Thing);
            board.tickAction = () =>
            {
                if (board.actor.jobs.curDriver.ticksLeftThisToil != 1) return;
                if (!((WartrooperPawn)job.targetA.Thing).Cockpit.TryBoard(pawn)) EndJobWith(JobCondition.Incompletable);
            };
            board.defaultCompleteMode = ToilCompleteMode.Delay;
            board.WithProgressBarToilDelay(TargetIndex.A);
            yield return board;
        }
    }

    public sealed class JobGiver_WartrooperIdle : ThinkNode_JobGiver
    {
        protected override Job TryGiveJob(Pawn pawn) => JobMaker.MakeJob(WartrooperJobDefOf.WT_WartrooperIdleJob);
    }

    public sealed class ThinkNode_Conditional_OperationalPlayerWartrooper : ThinkNode_Conditional
    {
        protected override bool Satisfied(Pawn pawn) =>
            pawn is WartrooperPawn wartrooper && wartrooper.Cockpit.CanTakePlayerOrders && wartrooper.Drafted;
    }

    public sealed class JobGiver_WartrooperPlayerCombatWait : ThinkNode_JobGiver
    {
        protected override Job TryGiveJob(Pawn pawn) =>
            JobMaker.MakeJob(JobDefOf.Wait_Combat, 180, checkOverrideOnExpiry: true);
    }

    public sealed class ThinkNode_Conditional_OperationalHostileWartrooper : ThinkNode_Conditional
    {
        protected override bool Satisfied(Pawn pawn) =>
            pawn is WartrooperPawn wartrooper && wartrooper.Cockpit.CanUseHostileCombatAI;
    }

    // Vanilla JobDriver_Wait scans for adjacent hostiles and may launch an
    // opportunistic melee attack. An empty Wartrooper needs a genuinely inert job:
    // no target scan, no verb use and no movement.
    public sealed class JobDriver_WartrooperIdle : JobDriver
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

        protected override IEnumerable<Toil> MakeNewToils()
        {
            Toil idle = ToilMaker.MakeToil("WartrooperIdle");
            idle.defaultCompleteMode = ToilCompleteMode.Delay;
            idle.defaultDuration = 120;
            yield return idle;
        }
    }
}
