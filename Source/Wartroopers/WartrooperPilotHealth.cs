using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace Wartroopers
{
    public sealed class JobDriver_WartrooperPilotSelfTend : JobDriver
    {
        private WartrooperPawn Wartrooper => job.targetA.Thing as WartrooperPawn;
        private Medicine Medicine => job.targetB.Thing as Medicine;
        private Pawn ExactPilot => job.targetC.Thing as Pawn;

        public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

        protected override IEnumerable<Toil> MakeNewToils()
        {
            AddEndCondition(() => IsValid() ? JobCondition.Ongoing : JobCondition.Incompletable);

            Toil tend = ToilMaker.MakeToil("WartrooperPilotSelfTend");
            tend.initAction = () =>
            {
                Pawn pilot = ExactPilot;
                if (pilot == null)
                {
                    EndJobWith(JobCondition.Incompletable);
                    return;
                }
                float speed = pilot.GetStatValue(StatDefOf.MedicalTendSpeed);
                tend.actor.jobs.curDriver.ticksLeftThisToil = (int)(600f / speed);
            };
            tend.defaultCompleteMode = ToilCompleteMode.Delay;
            tend.WithProgressBarToilDelay(TargetIndex.A);
            yield return tend;

            Toil finish = ToilMaker.MakeToil("FinishWartrooperPilotSelfTend");
            finish.initAction = () =>
            {
                if (!IsValid())
                {
                    EndJobWith(JobCondition.Incompletable);
                    return;
                }
                ExactPilot.skills?.Learn(SkillDefOf.Medicine, 60f, direct: true, ignoreLearnRate: true);
                TendUtility.DoTend(ExactPilot, ExactPilot, Medicine);
            };
            finish.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return finish;
        }

        private bool IsValid()
        {
            WartrooperPawn wartrooper = Wartrooper;
            Pawn pilot = ExactPilot;
            Medicine medicine = Medicine;
            return wartrooper != null && ReferenceEquals(pawn, wartrooper) && wartrooper.Spawned && !wartrooper.Dead &&
                !wartrooper.Downed && wartrooper.Cockpit != null && ReferenceEquals(wartrooper.Cockpit.Pilot, pilot) &&
                pilot != null && !pilot.Dead && !pilot.Downed && pilot.health.HasHediffsNeedingTend() &&
                (medicine == null || (!medicine.Destroyed && pilot.inventory?.innerContainer.Contains(medicine) == true));
        }
    }
}
