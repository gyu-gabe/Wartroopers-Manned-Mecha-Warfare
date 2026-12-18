using RimWorld;
using System.Linq;
using Verse;
using Verse.AI;

namespace Wartroopers
{
    // RimWorld 1.6 discovers FloatMenuOptionProvider subclasses automatically.
    // Boarding belongs to the pilot's ordinary right-click order flow.
    public sealed class FloatMenuOptionProvider_BoardWartrooper : FloatMenuOptionProvider
    {
        protected override bool Drafted => true;
        protected override bool Undrafted => true;
        protected override bool Multiselect => false;

        protected override FloatMenuOption GetSingleOptionFor(Pawn clickedPawn, FloatMenuContext context)
        {
            if (!(clickedPawn is WartrooperPawn wartrooper)) return null;

            Pawn pilot = context.FirstSelectedPawn;
            if (pilot == null || !wartrooper.Cockpit.CanBoard(pilot, false)) return null;

            if (!pilot.CanReach(wartrooper, PathEndMode.Touch, Danger.Deadly))
                return new FloatMenuOption("WT_BoardNoPath".Translate(), null);

            return new FloatMenuOption("WT_BoardWartrooper".Translate(), () =>
            {
                pilot.jobs.TryTakeOrderedJob(
                    JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed("WT_BoardWartrooper"), wartrooper));
            });
        }
    }

    public sealed class FloatMenuOptionProvider_WartrooperDisembark : FloatMenuOptionProvider, IWartrooperOrderProvider
    {
        protected override bool Drafted => true;
        protected override bool Undrafted => true;
        protected override bool Multiselect => false;
        protected override bool CanSelfTarget => true;

        protected override FloatMenuOption GetSingleOptionFor(Pawn clickedPawn, FloatMenuContext context)
        {
            if (!(context.FirstSelectedPawn is WartrooperPawn wartrooper) || !ReferenceEquals(clickedPawn, wartrooper) ||
                wartrooper.Faction != Faction.OfPlayer || !wartrooper.Spawned || !wartrooper.Cockpit.HasPilot ||
                wartrooper.Service?.IsServiceLocked == true) return null;
            return new FloatMenuOption("WT_Disembark".Translate(), () =>
            {
                if (!wartrooper.Cockpit.TryDisembark())
                    Messages.Message("WT_NoSafeExit".Translate(), MessageTypeDefOf.RejectInput, false);
            });
        }
    }

    public sealed class FloatMenuOptionProvider_WartrooperPilotSelfTend : FloatMenuOptionProvider, IWartrooperOrderProvider
    {
        protected override bool Drafted => true;
        protected override bool Undrafted => true;
        protected override bool Multiselect => false;
        protected override bool CanSelfTarget => true;

        protected override FloatMenuOption GetSingleOptionFor(Pawn clickedPawn, FloatMenuContext context)
        {
            if (!(context.FirstSelectedPawn is WartrooperPawn wartrooper) || !ReferenceEquals(wartrooper, clickedPawn) ||
                wartrooper.Faction != Faction.OfPlayer || !wartrooper.Spawned || !wartrooper.Cockpit.CanTakePlayerOrders)
                return null;
            Pawn pilot = wartrooper.Cockpit.Pilot;
            if (pilot?.health?.HasHediffsNeedingTend() != true) return null;
            Medicine medicine = CompPilotableWartrooper.BestPilotMedicine(pilot);
            return new FloatMenuOption("WT_PilotSelfTend".Translate(), () =>
                CompPilotableWartrooper.StartPilotSelfTend(wartrooper, pilot, medicine));
        }
    }

    public sealed class FloatMenuOptionProvider_DockWartrooper : FloatMenuOptionProvider, IWartrooperOrderProvider
    {
        protected override bool Drafted => true;
        protected override bool Undrafted => true;
        protected override bool Multiselect => false;

        protected override FloatMenuOption GetSingleOptionFor(Thing clickedThing, FloatMenuContext context)
        {
            if (!(clickedThing is Building bay) || bay.def.defName != DockingBayUtility.DockingBayDefName ||
                !(context.FirstSelectedPawn is WartrooperPawn wartrooper) || !wartrooper.Cockpit.CanTakePlayerOrders ||
                wartrooper.Faction != Faction.OfPlayer || !wartrooper.Spawned || wartrooper.Map != bay.Map ||
                DockingBayUtility.IsDocked(wartrooper)) return null;
            IntVec3 cell = bay.OccupiedRect().Cells.Where(candidate =>
                candidate.Standable(wartrooper.Map) && wartrooper.CanReach(candidate, PathEndMode.OnCell, Danger.Deadly))
                .DefaultIfEmpty(IntVec3.Invalid).First();
            if (!cell.IsValid) return new FloatMenuOption("WT_DockNoPath".Translate(), null);
            return new FloatMenuOption("WT_DockWartrooper".Translate(), () =>
            {
                if (!wartrooper.Cockpit.CanTakePlayerOrders || !bay.Spawned || bay.Map != wartrooper.Map ||
                    !cell.Standable(wartrooper.Map) || !wartrooper.CanReach(cell, PathEndMode.OnCell, Danger.Deadly)) return;
                Job job = JobMaker.MakeJob(JobDefOf.Goto, cell);
                job.playerForced = true;
                wartrooper.jobs.TryTakeOrderedJob(job);
            });
        }
    }

    // WorkGivers is deliberately NOT allowed for Wartroopers: it exposes every
    // colonist work order and requires a colonist work think tree. This provider
    // creates only an explicit vanilla storage-haul job for the clicked Thing.
    public sealed class FloatMenuOptionProvider_WartrooperHaul : FloatMenuOptionProvider, IWartrooperOrderProvider
    {
        protected override bool Drafted => true;
        protected override bool Undrafted => true;
        protected override bool Multiselect => false;

        protected override FloatMenuOption GetSingleOptionFor(Thing clickedThing, FloatMenuContext context)
        {
            if (!(context.FirstSelectedPawn is WartrooperPawn wartrooper) || !wartrooper.Cockpit.CanTakePlayerOrders ||
                clickedThing is Pawn || clickedThing is Corpse || clickedThing.def.category != ThingCategory.Item ||
                !clickedThing.def.EverHaulable || clickedThing.IsForbidden(wartrooper) ||
                !HaulAIUtility.PawnCanAutomaticallyHaulFast(wartrooper, clickedThing, true)) return null;
            Job candidate = HaulAIUtility.HaulToStorageJob(wartrooper, clickedThing, true);
            if (candidate == null) return null;
            return new FloatMenuOption("WT_HaulItem".Translate(clickedThing.LabelCap), () =>
            {
                if (!wartrooper.Cockpit.CanTakePlayerOrders || !clickedThing.Spawned) return;
                Job exact = HaulAIUtility.HaulToStorageJob(wartrooper, clickedThing, true);
                if (exact != null) { exact.playerForced = true; wartrooper.jobs.TryTakeOrderedJob(exact, JobTag.Misc); }
            });
        }
    }
}
