using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Wartroopers
{
    public sealed class WartrooperServiceExtension : DefModExtension
    {
        public ThingDef reconstructionMaterial;
        public float reconstructionMaterialPerPartHp = 0.1f;
        public float reconstructionWorkPerPartHp = 30f;
        public float repairWorkPerDamage = 60f;
        public float serviceWork = 600f;
        public float hackingDefence = 1200f;
        public int normalBoardingTicks = 300;
        public float dockingSpeedMultiplier = 5f;
        public int dockingStorageRadius = 12;
    }

    public enum WartrooperServiceOrderKind { None, Install, Remove }

    public sealed class WartrooperServiceOrder : IExposable
    {
        public int id;
        public WartrooperServiceOrderKind kind;
        public WartrooperAddonCategory category;
        public Thing incoming;
        public Thing expectedInstalled;

        public void ExposeData()
        {
            Scribe_Values.Look(ref id, "id");
            Scribe_Values.Look(ref kind, "kind");
            Scribe_Values.Look(ref category, "category");
            Scribe_References.Look(ref incoming, "incoming");
            Scribe_References.Look(ref expectedInstalled, "expectedInstalled");
        }
    }

    public sealed class CompProperties_WartrooperService : CompProperties
    {
        public CompProperties_WartrooperService() { compClass = typeof(CompWartrooperService); }
    }

    public sealed class CompWartrooperService : ThingComp
    {
        private List<WartrooperServiceOrder> orders = new List<WartrooperServiceOrder>();
        private int nextOrderId = 1;
        private int activeOrderId;
        private Pawn activeWorker;
        private int continuationOrderId;
        private Pawn continuationWorker;
        private int continuationUntilTick;
        private WartrooperServiceOrderKind legacyKind;
        private WartrooperAddonCategory legacyCategory;
        private Thing legacyModule;

        public WartrooperPawn Wartrooper => (WartrooperPawn)parent;
        public WartrooperServiceExtension Profile => Wartrooper.def.GetModExtension<WartrooperServiceExtension>();
        public IReadOnlyList<WartrooperServiceOrder> Orders => orders;
        public bool HasPendingOrder => orders.Count != 0;
        public WartrooperServiceOrderKind PendingKind => orders.FirstOrDefault()?.kind ?? WartrooperServiceOrderKind.None;
        public WartrooperAddonCategory PendingCategory => orders.FirstOrDefault()?.category ?? WartrooperAddonCategory.Weapon;
        public Thing PendingModule => orders.FirstOrDefault()?.incoming;
        public Pawn ActiveWorker => IsServiceLocked ? activeWorker : null;
        public WartrooperServiceOrder ActiveOrder => IsServiceLocked ? orders.FirstOrDefault(order => order.id == activeOrderId) : null;
        public bool IsServiceLocked => activeWorker != null && !activeWorker.Destroyed &&
            activeWorker.CurJob != null && IsWartrooperServiceJob(activeWorker.CurJob.def) &&
            ReferenceEquals(activeWorker.CurJob.targetA.Thing, Wartrooper);

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Collections.Look(ref orders, "wartrooperServiceOrders", LookMode.Deep);
            Scribe_Values.Look(ref nextOrderId, "wartrooperServiceNextOrderId", 1);
            Scribe_Values.Look(ref activeOrderId, "wartrooperServiceActiveOrderId");
            Scribe_References.Look(ref activeWorker, "wartrooperServiceWorker");
            Scribe_Values.Look(ref continuationOrderId, "wartrooperServiceContinuationOrderId");
            Scribe_References.Look(ref continuationWorker, "wartrooperServiceContinuationWorker");
            Scribe_Values.Look(ref continuationUntilTick, "wartrooperServiceContinuationUntilTick");
            // Old saves contained one order. Migrate it once without recreating Things.
            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                Scribe_Values.Look(ref legacyKind, "wartrooperServiceOrderKind", WartrooperServiceOrderKind.None);
                Scribe_Values.Look(ref legacyCategory, "wartrooperServiceOrderCategory", WartrooperAddonCategory.Weapon);
            }
            if (Scribe.mode == LoadSaveMode.LoadingVars || Scribe.mode == LoadSaveMode.ResolvingCrossRefs)
            {
                Scribe_References.Look(ref legacyModule, "wartrooperServiceExactModule");
            }
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (orders == null) orders = new List<WartrooperServiceOrder>();
                if (orders.Count == 0 && legacyKind != WartrooperServiceOrderKind.None)
                    orders.Add(new WartrooperServiceOrder { id = nextOrderId++, kind = legacyKind,
                        category = legacyCategory, incoming = legacyModule,
                        expectedInstalled = Installed(legacyCategory) });
                nextOrderId = Math.Max(nextOrderId, orders.Count == 0 ? 1 : orders.Max(order => order.id) + 1);
                legacyKind = WartrooperServiceOrderKind.None;
                legacyModule = null;
            }
        }

        public override void CompTick()
        {
            base.CompTick();
            if (activeWorker != null && !IsServiceLocked) { activeWorker = null; activeOrderId = 0; }
            if (continuationWorker != null && (continuationWorker.Destroyed || continuationWorker.Dead ||
                continuationWorker.Downed || Find.TickManager.TicksGame > continuationUntilTick ||
                !orders.Any(order => order.id == continuationOrderId))) ClearContinuation();
            foreach (WartrooperServiceOrder order in orders.ToList())
                if (!OrderStillValid(order, false)) CancelOrder(order.category);
        }

        private void ClearContinuation()
        {
            continuationOrderId = 0;
            continuationWorker = null;
            continuationUntilTick = 0;
        }

        public void PreferContinuation(Pawn worker, WartrooperServiceOrder order)
        {
            if (worker == null || order == null) { ClearContinuation(); return; }
            continuationWorker = worker;
            continuationOrderId = order.id;
            continuationUntilTick = Find.TickManager.TicksGame + 1200;
        }

        private bool ReservedForContinuation(WartrooperServiceOrder order, Pawn worker) =>
            order != null && continuationWorker != null && !ReferenceEquals(continuationWorker, worker) &&
            continuationOrderId == order.id && Find.TickManager.TicksGame <= continuationUntilTick;

        public bool CanBeServicedNow(out string reason)
        {
            reason = null;
            if (!Wartrooper.Spawned || Wartrooper.Dead || Wartrooper.Destroyed || Wartrooper.Faction != Faction.OfPlayer)
                reason = "WT_NotPlayerChassis".Translate();
            else if (Wartrooper.Drafted) reason = "WT_ServiceDrafted".Translate();
            else if (Wartrooper.pather?.Moving == true) reason = "WT_ServiceMoving".Translate();
            else if (Wartrooper.stances?.FullBodyBusy == true) reason = "WT_ServiceBusy".Translate();
            // Vanilla may replace our idle job with a passive wait while the Wartrooper is downed.
            else if (Wartrooper.CurJob != null && Wartrooper.CurJob.def != WartrooperJobDefOf.WT_WartrooperIdleJob &&
                !(Wartrooper.Downed && (Wartrooper.CurJob.def == JobDefOf.Wait_MaintainPosture ||
                    Wartrooper.CurJob.def == JobDefOf.Wait_Downed)))
                reason = "WT_ServiceNeedsIdle".Translate();
            else if (IsServiceLocked) reason = "WT_ServiceAlreadyActive".Translate();
            return reason == null;
        }

        public bool TryBeginService(Pawn worker)
        {
            if (worker == null || worker.Dead || worker.Downed || !CanBeServicedNow(out _)) return false;
            Wartrooper.Cockpit?.StopWartrooper();
            activeWorker = worker;
            return IsServiceLocked;
        }

        public void EndService(Pawn worker)
        {
            if (worker == null || ReferenceEquals(activeWorker, worker)) { activeWorker = null; activeOrderId = 0; }
        }

        public void EndModuleService(Pawn worker, int orderId)
        {
            if (ReferenceEquals(activeWorker, worker) && activeOrderId == orderId)
                EndService(worker);
        }

        public WartrooperServiceOrder OrderFor(WartrooperAddonCategory category) => orders.FirstOrDefault(order => order.category == category);

        private bool CanQueue(WartrooperAddonCategory category) => Wartrooper.Faction == Faction.OfPlayer &&
            Wartrooper.Spawned && !Wartrooper.Dead && !Wartrooper.Destroyed &&
            !(OrderFor(category)?.id == activeOrderId && IsServiceLocked);

        private bool PutOrder(WartrooperServiceOrderKind kind, WartrooperAddonCategory category, Thing incoming)
        {
            if (!CanQueue(category)) return false;
            WartrooperServiceOrder order = OrderFor(category);
            if (order == null)
            {
                if (orders.Count >= 6) return false;
                order = new WartrooperServiceOrder { id = nextOrderId++, category = category };
                orders.Add(order);
            }
            order.kind = kind;
            order.incoming = incoming;
            order.expectedInstalled = Installed(category);
            return true;
        }

        public bool QueueInstall(WartrooperAddonCategory category, Thing exact)
        {
            return IsStoredCandidate(exact, category) && PutOrder(WartrooperServiceOrderKind.Install, category, exact);
        }

        public bool QueueRemove(WartrooperAddonCategory category)
        {
            return Installed(category) != null && PutOrder(WartrooperServiceOrderKind.Remove, category, null);
        }

        public bool CancelOrder(WartrooperAddonCategory category)
        {
            WartrooperServiceOrder order = OrderFor(category);
            if (order == null) return false;
            if (order.id == continuationOrderId) ClearContinuation();
            bool active = order.id == activeOrderId && IsServiceLocked;
            orders.Remove(order);
            if (active)
            {
                Pawn worker = activeWorker;
                if (ReferenceEquals(worker.carryTracker?.CarriedThing, order.incoming))
                    worker.carryTracker.TryDropCarriedThing(worker.Position, ThingPlaceMode.Near, out _);
                EndService(worker);
                worker.jobs.EndCurrentJob(JobCondition.Incompletable);
            }
            return true;
        }

        public void ClearPendingOrder() { if (orders.Count != 0) CancelOrder(orders[0].category); }

        public bool PendingOrderStillValid(bool requireReachable, Pawn worker = null)
        {
            return orders.Count != 0 && OrderStillValid(orders[0], requireReachable, worker);
        }

        public bool OrderStillValid(WartrooperServiceOrder order, bool requireReachable, Pawn worker = null)
        {
            if (order == null || !orders.Contains(order) || Wartrooper.Dead || Wartrooper.Destroyed ||
                Wartrooper.Faction != Faction.OfPlayer || !ReferenceEquals(Installed(order.category), order.expectedInstalled)) return false;
            if (order.kind == WartrooperServiceOrderKind.Remove) return order.expectedInstalled != null;
            if (order.kind != WartrooperServiceOrderKind.Install) return false;
            bool stored = IsStoredCandidate(order.incoming, order.category);
            Pawn carrier = IncomingCarrier(order);
            if (carrier == null && order.id == activeOrderId && IsServiceLocked &&
                ReferenceEquals(activeWorker.carryTracker?.CarriedThing, order.incoming))
                carrier = activeWorker;
            bool carried = carrier != null;
            if (!stored && !carried) return false;
            if (!requireReachable) return true;
            if (worker == null) return false;
            if (carried) return ReferenceEquals(worker, carrier);
            return worker.CanReserveAndReach(order.incoming, PathEndMode.ClosestTouch, Danger.Some);
        }

        public WartrooperServiceOrder FirstAvailableOrder(Pawn worker)
        {
            if (worker == null || !worker.CanReserveAndReach(Wartrooper, PathEndMode.Touch, Danger.Some)) return null;
            return orders.FirstOrDefault(order => !ReservedForContinuation(order, worker) &&
                OrderStillValid(order, true, worker));
        }

        public bool IsBlocked(WartrooperServiceOrder order) => order != null && OrderStillValid(order, false) &&
            !Wartrooper.Map.mapPawns.FreeColonistsSpawned.Any(worker => !worker.Dead && !worker.Downed &&
                worker.CanReserveAndReach(Wartrooper, PathEndMode.Touch, Danger.Some) &&
                !ReservedForContinuation(order, worker) && OrderStillValid(order, true, worker));

        public Job JobFor(WartrooperServiceOrder order)
        {
            if (order == null || !orders.Contains(order)) return null;
            Job job = JobMaker.MakeJob(WartrooperJobDefOf.WT_ServiceWartrooperModule, Wartrooper);
            if (order.kind == WartrooperServiceOrderKind.Install) job.targetB = order.incoming;
            if (order.expectedInstalled != null) job.targetC = order.expectedInstalled;
            job.count = 1;
            return job;
        }

        public WartrooperServiceOrder OrderForJob(Job job) => orders.FirstOrDefault(order =>
            (order.kind == WartrooperServiceOrderKind.Install) == job.targetB.IsValid &&
            ReferenceEquals(order.incoming, job.targetB.Thing) &&
            ReferenceEquals(order.expectedInstalled, job.targetC.Thing));

        public bool ClaimModuleJob(Pawn worker, Job job, out int orderId)
        {
            orderId = 0;
            WartrooperServiceOrder order = OrderForJob(job);
            // Verse can request pre-toil reservations again for the same
            // running job after the first claim. That is not a new worker or
            // a competing operation, and CanBeServicedNow would see our own
            // lock and reject it.
            if (order != null && ReferenceEquals(activeWorker, worker) &&
                activeOrderId == order.id && IsServiceLocked)
            {
                orderId = order.id;
                return true;
            }
            if (order == null || ReservedForContinuation(order, worker) ||
                !OrderStillValid(order, false) || !CanBeServicedNow(out _)) return false;
            activeWorker = worker;
            activeOrderId = order.id;
            orderId = order.id;
            if (order.id == continuationOrderId) ClearContinuation();
            Wartrooper.Cockpit?.StopWartrooper();
            return true;
        }

        public bool OwnsModuleJob(Pawn worker, int orderId) =>
            ReferenceEquals(activeWorker, worker) && activeOrderId == orderId &&
            OrderStillValid(orders.FirstOrDefault(order => order.id == orderId), false);

        public IEnumerable<Thing> StoredCandidates(WartrooperAddonCategory category)
        {
            if (!Wartrooper.Spawned) yield break;
            foreach (Thing thing in Wartrooper.Map.listerThings.AllThings
                .Where(thing => IsStoredCandidate(thing, category))
                .OrderBy(thing => thing.LabelCap).ThenBy(thing => thing.thingIDNumber))
                yield return thing;
        }

        public bool CompleteOrder(Pawn worker, int orderId, out Thing outgoing)
        {
            outgoing = null;
            WartrooperServiceOrder order = orders.FirstOrDefault(entry => entry.id == orderId);
            if (!OwnsModuleJob(worker, orderId)) return false;
            WartrooperAddonCategory category = order.category;
            if (order.kind == WartrooperServiceOrderKind.Remove)
            {
                bool removed = TryRemove(category, out outgoing);
                if (removed && ReferenceEquals(outgoing, order.expectedInstalled)) orders.Remove(order);
                return removed;
            }

            Thing incoming = order.incoming;
            if (!ReferenceEquals(worker.carryTracker?.CarriedThing, incoming)) return false;
            Thing installed = order.expectedInstalled;
            if (installed != null && !TryRemove(category, out outgoing)) return false;
            bool completed = false;
            Map transferMap = worker.Map;
            IntVec3 transferPosition = worker.Position;
            try
            {
                if (!worker.carryTracker.TryDropCarriedThing(Wartrooper.Position, ThingPlaceMode.Near, out Thing dropped) ||
                    !ReferenceEquals(dropped, incoming) || !TryInstall(category, incoming)) return false;
                orders.Remove(order);
                completed = true;
                return true;
            }
            finally
            {
                if (!incoming.Destroyed && !incoming.Spawned && incoming.holdingOwner == null)
                    GenSpawn.Spawn(incoming, transferPosition, transferMap);
                if (!completed && Installed(category) == null && outgoing?.Spawned == true)
                    TryInstall(category, outgoing);
            }
        }

        public Thing Installed(WartrooperAddonCategory category) => Wartrooper.Loadout?.Installed(category);

        private bool TryInstall(WartrooperAddonCategory category, Thing thing) =>
            Wartrooper.Loadout?.TryInstall(category, thing) == true;

        private bool TryRemove(WartrooperAddonCategory category, out Thing removed)
        {
            removed = null;
            return Wartrooper.Loadout?.TryRemove(category, out removed) == true;
        }

        private bool IsStoredCandidate(Thing thing, WartrooperAddonCategory category)
        {
            if (thing == null || thing.Destroyed || !thing.Spawned || thing.Map != Wartrooper.Map || thing.IsForbidden(Faction.OfPlayer)) return false;
            if (thing.def.GetModExtension<WartrooperAddonExtension>()?.category != category || thing.stackCount != 1) return false;
            if (Wartrooper.Loadout?.AcceptsDefinition(thing.def, category, out _) != true) return false;
            return StoreUtility.IsInValidStorage(thing);
        }

        private Pawn IncomingCarrier(WartrooperServiceOrder order)
        {
            if (order.kind != WartrooperServiceOrderKind.Install || order.incoming == null || !Wartrooper.Spawned) return null;
            IEnumerable<Pawn> candidates = activeWorker != null
                ? new[] { activeWorker }.Concat(Wartrooper.Map.mapPawns.AllPawnsSpawned.Where(pawn => !ReferenceEquals(pawn, activeWorker)))
                : Wartrooper.Map.mapPawns.AllPawnsSpawned;
            return candidates.FirstOrDefault(worker => !worker.Destroyed &&
                ReferenceEquals(worker.carryTracker?.CarriedThing, order.incoming) &&
                worker.CurJob != null && IsWartrooperServiceJob(worker.CurJob.def) &&
                ReferenceEquals(worker.CurJob.targetA.Thing, Wartrooper) &&
                ReferenceEquals(worker.CurJob.targetB.Thing, order.incoming));
        }

        public string PendingLabel => orders.Count == 0 ? null : string.Join(", ", orders.Select(order =>
            order.kind == WartrooperServiceOrderKind.Remove ? "WT_RemoveCategory".Translate(WartrooperText.Category(order.category)).ToString() :
            "WT_PendingInstall".Translate(order.incoming?.LabelCap ?? "WT_InvalidModule".Translate()).ToString()));

        public override string CompInspectStringExtra()
        {
            string result = "WT_InspectDocking".Translate(DockingBayUtility.IsDocked(Wartrooper) ? "WT_Docked".Translate() : "WT_NotDocked".Translate());
            if (HasPendingOrder) result += "\n" + "WT_InspectPendingService".Translate(PendingLabel);
            if (IsServiceLocked) result += "\n" + "WT_InspectServiceWorker".Translate(activeWorker.LabelShortCap);
            return result;
        }

        public static bool IsWartrooperServiceJob(JobDef def) => def == WartrooperJobDefOf.WT_RepairWartrooper ||
            def == WartrooperJobDefOf.WT_ReconstructWartrooperPart || def == WartrooperJobDefOf.WT_ServiceWartrooperModule;
    }

    public static class DockingBayUtility
    {
        public const string DockingBayDefName = "WT_WartrooperDockingBay";

        public static Building DockingBayFor(WartrooperPawn wartrooper)
        {
            if (wartrooper?.Spawned != true) return null;
            return wartrooper.Position.GetThingList(wartrooper.Map).OfType<Building>()
                .FirstOrDefault(building => building.def.defName == DockingBayDefName);
        }

        public static bool IsDocked(WartrooperPawn wartrooper) => DockingBayFor(wartrooper) != null;

        public static float SpeedMultiplier(WartrooperPawn wartrooper) => IsDocked(wartrooper)
            ? wartrooper.def.GetModExtension<WartrooperServiceExtension>()?.dockingSpeedMultiplier ?? 5f : 1f;

        public static int BoardingTicks(WartrooperPawn wartrooper) => Mathf.Max(1, Mathf.RoundToInt(
            (wartrooper.def.GetModExtension<WartrooperServiceExtension>()?.normalBoardingTicks ?? 300) / SpeedMultiplier(wartrooper)));

        public static IntVec3 NearbyStorageCell(WartrooperPawn wartrooper, Thing thing)
        {
            int radius = wartrooper.def.GetModExtension<WartrooperServiceExtension>()?.dockingStorageRadius ?? 12;
            foreach (IntVec3 cell in GenRadial.RadialCellsAround(wartrooper.Position, radius, true))
            {
                if (!cell.InBounds(wartrooper.Map) || cell.GetSlotGroup(wartrooper.Map)?.Settings.AllowedToAccept(thing) != true) continue;
                if (cell.Standable(wartrooper.Map) && !cell.GetThingList(wartrooper.Map).Any(existing => existing.def.category == ThingCategory.Item)) return cell;
            }
            return IntVec3.Invalid;
        }
    }

    public static class WartrooperRepairUtility
    {
        public static Hediff_Injury NextRepairableInjury(WartrooperPawn wartrooper) => wartrooper?.health?.hediffSet?.hediffs
            .OfType<Hediff_Injury>().Where(injury => injury.Severity > 0f && injury.Part != null && !wartrooper.health.hediffSet.PartIsMissing(injury.Part))
            .OrderByDescending(injury => injury.Severity)
            .ThenBy(injury => wartrooper.RaceProps.body.AllParts.IndexOf(injury.Part)).FirstOrDefault();

        public static Hediff_MissingPart NextReconstructablePart(WartrooperPawn wartrooper) => wartrooper?.health?.hediffSet
            .GetMissingPartsCommonAncestors().Where(missing => WartrooperDamageRules.IsRecoverablePart(missing.Part))
            .OrderByDescending(missing => missing.Part.def.GetMaxHealth(wartrooper))
            .ThenBy(missing => wartrooper.RaceProps.body.AllParts.IndexOf(missing.Part)).FirstOrDefault();

        public static int ReconstructionCost(WartrooperPawn wartrooper, BodyPartRecord part)
        {
            float scale = wartrooper.def.GetModExtension<WartrooperServiceExtension>()?.reconstructionMaterialPerPartHp ?? 0.1f;
            return Math.Max(1, Mathf.CeilToInt(part.def.GetMaxHealth(wartrooper) * scale));
        }

        public static bool BaseEligible(WartrooperPawn wartrooper) => wartrooper?.Spawned == true && !wartrooper.Dead && !wartrooper.Destroyed &&
            wartrooper.Faction == Faction.OfPlayer && wartrooper.Service?.CanBeServicedNow(out _) == true;

        public static bool HomeAreaAllows(WartrooperPawn wartrooper, bool forced) => forced || wartrooper.Map.areaManager.Home[wartrooper.Position];
    }

    public abstract class WorkGiver_WartrooperServiceBase : WorkGiver_Scanner
    {
        public override PathEndMode PathEndMode => PathEndMode.Touch;
        public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.Pawn);
        public override bool ShouldSkip(Pawn pawn, bool forced = false) => !pawn.Map.mapPawns.AllPawnsSpawned.OfType<WartrooperPawn>().Any();
    }

    public sealed class WorkGiver_ReconstructWartrooper : WorkGiver_WartrooperServiceBase
    {
        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false) =>
            t is WartrooperPawn wartrooper && WartrooperRepairUtility.BaseEligible(wartrooper) && WartrooperRepairUtility.HomeAreaAllows(wartrooper, forced) &&
            WartrooperRepairUtility.NextReconstructablePart(wartrooper) != null && FindMaterial(pawn, wartrooper) != null && pawn.CanReserve(wartrooper);

        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            WartrooperPawn wartrooper = t as WartrooperPawn;
            Hediff_MissingPart missing = WartrooperRepairUtility.NextReconstructablePart(wartrooper);
            Thing material = FindMaterial(pawn, wartrooper, missing);
            if (missing == null || material == null) return null;
            Job job = JobMaker.MakeJob(WartrooperJobDefOf.WT_ReconstructWartrooperPart, wartrooper, material);
            job.count = WartrooperRepairUtility.ReconstructionCost(wartrooper, missing.Part);
            // BodyDef is immutable chassis identity. This job-specific countQueue
            // stores its exact AllParts index; count owns the corresponding cost.
            job.countQueue = new List<int> { wartrooper.RaceProps.body.AllParts.IndexOf(missing.Part) };
            job.playerForced = forced;
            return job;
        }

        private static Thing FindMaterial(Pawn worker, WartrooperPawn wartrooper, Hediff_MissingPart intended = null)
        {
            ThingDef material = wartrooper.Service.Profile?.reconstructionMaterial ?? ThingDefOf.Steel;
            Hediff_MissingPart missing = intended ?? WartrooperRepairUtility.NextReconstructablePart(wartrooper);
            if (missing == null) return null;
            int count = WartrooperRepairUtility.ReconstructionCost(wartrooper, missing.Part);
            return GenClosest.ClosestThingReachable(wartrooper.Position, wartrooper.Map, ThingRequest.ForDef(material),
                PathEndMode.ClosestTouch, TraverseParms.For(worker), 9999f,
                thing => thing.stackCount >= count && !thing.IsForbidden(worker) && worker.CanReserve(thing, 1, count));
        }
    }

    public sealed class WorkGiver_RepairWartrooper : WorkGiver_WartrooperServiceBase
    {
        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false) =>
            t is WartrooperPawn wartrooper && WartrooperRepairUtility.BaseEligible(wartrooper) && WartrooperRepairUtility.HomeAreaAllows(wartrooper, forced) &&
            WartrooperRepairUtility.NextRepairableInjury(wartrooper) != null && pawn.CanReserve(wartrooper);

        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            Job job = JobMaker.MakeJob(WartrooperJobDefOf.WT_RepairWartrooper, t);
            job.playerForced = forced;
            return job;
        }
    }

    public sealed class WorkGiver_ServiceWartrooperModule : WorkGiver_WartrooperServiceBase
    {
        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false) => t is WartrooperPawn wartrooper &&
            WartrooperRepairUtility.BaseEligible(wartrooper) && wartrooper.Service.FirstAvailableOrder(pawn) != null && pawn.CanReserve(wartrooper);

        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            WartrooperPawn wartrooper = (WartrooperPawn)t;
            Job job = wartrooper.Service.JobFor(wartrooper.Service.FirstAvailableOrder(pawn));
            if (job == null) return null;
            job.playerForced = forced;
            return job;
        }
    }

    public abstract class JobDriver_WartrooperServiceBase : JobDriver
    {
        protected WartrooperPawn Wartrooper => job.targetA.Thing as WartrooperPawn;
        protected float Speed => pawn.GetStatValue(StatDefOf.ConstructionSpeed) * DockingBayUtility.SpeedMultiplier(Wartrooper);
        public override bool TryMakePreToilReservations(bool errorOnFailed) => pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);
        protected void RegisterServiceFinish() => AddFinishAction(condition => Wartrooper?.Service?.EndService(pawn));
        protected bool BeginService() => Wartrooper?.Service?.TryBeginService(pawn) == true;
        protected void LearnConstruction(float amount = 0.11f) => pawn.skills?.Learn(SkillDefOf.Construction, amount);
    }

    public sealed class JobDriver_RepairWartrooper : JobDriver_WartrooperServiceBase
    {
        protected override IEnumerable<Toil> MakeNewToils()
        {
            RegisterServiceFinish();
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            this.FailOn(() => !WartrooperRepairUtility.BaseEligible(Wartrooper) && !ReferenceEquals(Wartrooper?.Service?.ActiveWorker, pawn));
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            Toil repair = ToilMaker.MakeToil("RepairWartrooper");
            repair.initAction = () => { if (!BeginService()) EndJobWith(JobCondition.Incompletable); };
            repair.tickAction = () =>
            {
                Hediff_Injury injury = WartrooperRepairUtility.NextRepairableInjury(Wartrooper);
                if (injury == null) { ReadyForNextToil(); return; }
                float workPerDamage = Wartrooper.Service.Profile?.repairWorkPerDamage ?? 60f;
                injury.Severity -= Speed / Math.Max(1f, workPerDamage);
                LearnConstruction();
            };
            repair.defaultCompleteMode = ToilCompleteMode.Never;
            repair.handlingFacing = true;
            repair.activeSkill = () => SkillDefOf.Construction;
            repair.WithEffect(EffecterDefOf.ConstructMetal, TargetIndex.A);
            yield return repair;
        }
    }

    public sealed class JobDriver_ReconstructWartrooperPart : JobDriver_WartrooperServiceBase
    {
        private int partIndex = -1;
        private float workLeft;
        private int materialCount;
        private BodyPartRecord Part => Wartrooper?.RaceProps?.body?.AllParts.ElementAtOrDefault(partIndex);

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref partIndex, "wartrooperReconstructionPartIndex", -1);
            Scribe_Values.Look(ref workLeft, "wartrooperReconstructionWorkLeft");
            Scribe_Values.Look(ref materialCount, "wartrooperReconstructionMaterialCount");
        }

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            if (job.countQueue == null || job.countQueue.Count != 1) return false;
            if (partIndex < 0) partIndex = job.countQueue[0];
            if (materialCount <= 0) materialCount = job.count;
            if (Part == null || !WartrooperDamageRules.IsRecoverablePart(Part) ||
                !Wartrooper.health.hediffSet.PartIsMissing(Part) || materialCount <= 0 ||
                materialCount != WartrooperRepairUtility.ReconstructionCost(Wartrooper, Part)) return false;
            return base.TryMakePreToilReservations(errorOnFailed) &&
                pawn.Reserve(job.targetB, job, 1, materialCount, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            RegisterServiceFinish();
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            this.FailOnDestroyedNullOrForbidden(TargetIndex.B);
            this.FailOn(() => !job.targetB.Thing.Destroyed && !ReferenceEquals(pawn.carryTracker?.CarriedThing, job.targetB.Thing) &&
                job.targetB.Thing.stackCount < materialCount);
            yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.ClosestTouch);
            yield return Toils_Haul.StartCarryThing(TargetIndex.B, false, true, false);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            Toil reconstruct = ToilMaker.MakeToil("ReconstructWartrooperPart");
            reconstruct.initAction = () =>
            {
                if (Part == null || !Wartrooper.health.hediffSet.PartIsMissing(Part) ||
                    materialCount != WartrooperRepairUtility.ReconstructionCost(Wartrooper, Part) || !BeginService())
                { EndJobWith(JobCondition.Incompletable); return; }
                if (workLeft <= 0f) workLeft = Part.def.GetMaxHealth(Wartrooper) *
                    (Wartrooper.Service.Profile?.reconstructionWorkPerPartHp ?? 30f);
            };
            reconstruct.tickAction = () => { workLeft -= Speed; LearnConstruction(); if (workLeft <= 0f) ReadyForNextToil(); };
            reconstruct.defaultCompleteMode = ToilCompleteMode.Never;
            yield return reconstruct;
            Toil complete = ToilMaker.MakeToil("CompleteWartrooperReconstruction");
            complete.initAction = () =>
            {
                Thing material = pawn.carryTracker?.CarriedThing;
                if (Part == null || !Wartrooper.health.hediffSet.PartIsMissing(Part) || material == null ||
                    material.def != (Wartrooper.Service.Profile?.reconstructionMaterial ?? ThingDefOf.Steel) || material.stackCount < materialCount)
                { EndJobWith(JobCondition.Incompletable); return; }
                if (material.stackCount == materialCount) material.Destroy(); else material.stackCount -= materialCount;
                Wartrooper.health.RestorePart(Part);
                Wartrooper.Loadout?.RefreshModuleEffects();
                Wartrooper.Loadout?.TryReclaimRememberedWeapon();
            };
            complete.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return complete;
        }
    }

    public sealed class JobDriver_ServiceWartrooperModule : JobDriver_WartrooperServiceBase
    {
        private float workLeft;
        private float totalWork;
        private int orderId;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref workLeft, "wartrooperModuleServiceWorkLeft");
            Scribe_Values.Look(ref totalWork, "wartrooperModuleServiceTotalWork");
            Scribe_Values.Look(ref orderId, "wartrooperModuleServiceOrderId");
        }
        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            if (!base.TryMakePreToilReservations(errorOnFailed) ||
                (job.targetB.IsValid && !pawn.Reserve(job.targetB, job, 1, 1, null, errorOnFailed))) return false;
            if (orderId != 0 && Wartrooper.Service.OwnsModuleJob(pawn, orderId)) return true;
            return Wartrooper.Service.ClaimModuleJob(pawn, job, out orderId);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            AddFinishAction(condition => Wartrooper?.Service?.EndModuleService(pawn, orderId));
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            this.FailOn(() => Wartrooper?.Service?.OwnsModuleJob(pawn, orderId) != true);
            if (job.targetB.IsValid)
            {
                this.FailOnDestroyedNullOrForbidden(TargetIndex.B);
                yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.ClosestTouch);
                yield return Toils_Haul.StartCarryThing(TargetIndex.B, false, true, false);
            }
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            Toil service = ToilMaker.MakeToil("ServiceWartrooperModule");
            service.initAction = () =>
            {
                if (!Wartrooper.Service.OwnsModuleJob(pawn, orderId)) { EndJobWith(JobCondition.Incompletable); return; }
                if (totalWork <= 0f) totalWork = Wartrooper.Service.Profile?.serviceWork ?? 600f;
                if (workLeft <= 0f) workLeft = totalWork;
            };
            service.tickAction = () => { workLeft -= Speed; LearnConstruction(); if (workLeft <= 0f) ReadyForNextToil(); };
            service.defaultCompleteMode = ToilCompleteMode.Never;
            service.WithProgressBar(TargetIndex.A, () => totalWork <= 0f ? 0f :
                Mathf.Clamp01(1f - workLeft / totalWork));
            yield return service;
            Toil complete = ToilMaker.MakeToil("CompleteWartrooperModuleService");
            complete.initAction = () =>
            {
                if (Wartrooper.Service.CompleteOrder(pawn, orderId, out Thing outgoing))
                {
                    // The completed order no longer owns the service lock. Release it
                    // before the next queued job tries its pre-toil claim; otherwise
                    // CanBeServicedNow rejects the same worker's continuation.
                    Wartrooper.Service.EndService(pawn);
                    WartrooperServiceOrder nextOrder = Wartrooper.Service.FirstAvailableOrder(pawn);
                    Wartrooper.Service.PreferContinuation(pawn, nextOrder);
                    Job next = Wartrooper.Service.JobFor(nextOrder);
                    if (next != null)
                    {
                        // Pawn_JobTracker keeps manually queued continuations only
                        // when they are ordered work, even if the first job came
                        // from a WorkGiver.
                        next.playerForced = true;
                        pawn.jobs.jobQueue.EnqueueFirst(next);
                    }
                    if (outgoing?.Spawned == true && DockingBayUtility.IsDocked(Wartrooper))
                    {
                        IntVec3 cell = DockingBayUtility.NearbyStorageCell(Wartrooper, outgoing);
                        if (cell.IsValid)
                        {
                            Job haul = HaulAIUtility.HaulToCellStorageJob(pawn, outgoing, cell, false);
                            haul.playerForced = true;
                            pawn.jobs.jobQueue.EnqueueFirst(haul);
                        }
                    }
                    return;
                }
                EndJobWith(JobCondition.Incompletable);
            };
            complete.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return complete;
        }
    }
}
