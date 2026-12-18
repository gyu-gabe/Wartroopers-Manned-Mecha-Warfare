using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;
using Verse.AI.Group;
using System.Linq;

namespace Wartroopers
{
    public sealed class CompProperties_PilotableWartrooper : CompProperties
    {
        public CompProperties_PilotableWartrooper() { compClass = typeof(CompPilotableWartrooper); }
    }

    public sealed class CompPilotableWartrooper : ThingComp, IThingHolder
    {
        private ThingOwner<Pawn> pilots;
        private Lord operationalLord;
        public CompPilotableWartrooper() { pilots = new ThingOwner<Pawn>(this, oneStackOnly: true, contentsLookMode: LookMode.Deep); }
        public Pawn Wartrooper => (Pawn)parent;
        public Pawn Pilot => pilots.Count == 0 ? null : pilots[0];
        public bool HasPilot => pilots.Count != 0;
        internal Lord OperationalLord => operationalLord ?? Wartrooper.GetLord();
        public bool CanOperate => PilotRules.CanOperate(HasPilot,
            Wartrooper.Spawned && !Wartrooper.Dead && !Wartrooper.Downed && !Wartrooper.Destroyed && !Wartrooper.InMentalState,
            Pilot != null && !Pilot.Dead && !Pilot.Downed && !Pilot.InMentalState,
            Pilot != null && Wartrooper.Faction != null && Pilot.Faction == Wartrooper.Faction);
        // IsColonistPlayerControlled becomes false while the pilot is held in
        // the cockpit because that Pawn is no longer spawned. Colonist status
        // and faction remain stable across containment and save/load.
        public bool CanExecuteActions => PilotRules.CanExecuteActions(CanOperate,
            Wartrooper.GetComp<CompWartrooperService>()?.IsServiceLocked == true, Wartrooper.stances?.stunner.Stunned == true);
        public bool CanTakePlayerOrders => CanExecuteActions && Wartrooper.Faction == Faction.OfPlayer &&
            Pilot?.IsColonist == true && !Pilot.IsPrisoner && !Pilot.IsSlave;
        public bool CanUseHostileCombatAI => CanExecuteActions && Wartrooper.Faction != null &&
            Wartrooper.Faction.HostileTo(Faction.OfPlayer);
        public ThingOwner GetDirectlyHeldThings() => pilots;
        public void GetChildHolders(List<IThingHolder> children) => ThingOwnerUtility.AppendThingHoldersFromThings(children, pilots);

        public bool CanBoard(Pawn pawn, bool requireAdjacent = true)
        {
            return pawn != null && pawn != Wartrooper && !WartrooperIdentity.IsWartrooper(pawn) && PilotRules.CanBoard(HasPilot,
                Wartrooper.Spawned && !Wartrooper.Dead && !Wartrooper.Downed && !Wartrooper.Destroyed,
                pawn.Spawned && pawn.RaceProps.Humanlike && pawn.IsColonistPlayerControlled && !pawn.Dead && !pawn.Downed && !pawn.InMentalState && !pawn.IsPrisoner && !pawn.IsSlave && pawn.carryTracker.CarriedThing == null,
                pawn.Faction == Wartrooper.Faction && Wartrooper.Faction == Faction.OfPlayer,
                pawn.Map == Wartrooper.Map, pawn.holdingOwner != null && !(pawn.holdingOwner.Owner is Map),
                !requireAdjacent || pawn.Position.AdjacentTo8WayOrInside(Wartrooper.Position));
        }

        public bool TryBoard(Pawn pawn)
        {
            if (!CanBoard(pawn)) return false;
            return TryStorePilot(pawn);
        }

        internal bool CanInstallPilot(Pawn pawn, bool requireAdjacent = true)
        {
            return pawn != null && pawn != Wartrooper && !WartrooperIdentity.IsWartrooper(pawn) && PilotRules.CanBoard(HasPilot,
                Wartrooper.Spawned && !Wartrooper.Dead && !Wartrooper.Downed && !Wartrooper.Destroyed,
                pawn.Spawned && pawn.RaceProps.Humanlike && !pawn.Dead && !pawn.Downed && !pawn.InMentalState && pawn.carryTracker.CarriedThing == null,
                Wartrooper.Faction != null && pawn.Faction == Wartrooper.Faction,
                pawn.Map == Wartrooper.Map, pawn.holdingOwner != null && !(pawn.holdingOwner.Owner is Map),
                !requireAdjacent || pawn.Position.AdjacentTo8WayOrInside(Wartrooper.Position));
        }

        internal bool TryInstallPilot(Pawn pawn)
        {
            if (!CanInstallPilot(pawn)) return false;
            return TryStorePilot(pawn);
        }

        internal bool TryInstallGeneratedPilot(Pawn pawn)
        {
            if (pawn == null || pawn == Wartrooper || WartrooperIdentity.IsWartrooper(pawn) || HasPilot ||
                Wartrooper.Spawned || pawn.Spawned || Wartrooper.Destroyed || pawn.Destroyed ||
                pawn.holdingOwner != null || !pawn.RaceProps.Humanlike || pawn.Dead ||
                Wartrooper.Faction == null || pawn.Faction != Wartrooper.Faction)
                return false;

            return pilots.TryAdd(pawn, false);
        }

        internal void RememberOperationalLord(Lord lord)
        {
            bool ownedAssaultWartrooper = Wartrooper.GetLord() == lord;
            bool compatibleExitControl = lord?.LordJob is LordJob_ExitMapBest && Wartrooper.Spawned &&
                Wartrooper.Map == lord.Map && Wartrooper.Faction == lord.faction;
            if (lord == null || !HasPilot || (!ownedAssaultWartrooper && !compatibleExitControl))
                throw new System.InvalidOperationException("WARTROOPERS: cannot remember an incompatible operational Lord.");
            operationalLord = lord;
        }

        internal void Notify_ExitedMap() { operationalLord = null; }

        private bool TryStorePilot(Pawn pawn)
        {
            Map map = pawn.Map;
            IntVec3 position = pawn.Position;
            Rot4 rotation = pawn.Rotation;
            if (pawn.drafter != null) pawn.drafter.Drafted = false;
            pawn.jobs?.StopAll();
            pawn.pather.StopDead();
            pawn.DeSpawn();
            try
            {
                return pilots.TryAdd(pawn, false);
            }
            finally
            {
                // A rejected insertion or an exception must leave a reachable owner.
                // Exceptions still propagate; there is no silent catch-and-continue.
                if (!pawn.Spawned && pawn.holdingOwner == null && !pawn.Destroyed)
                    GenSpawn.Spawn(pawn, position, map, rotation);
            }
        }

        public bool TryDisembark()
        {
            if (!HasPilot || !Wartrooper.Spawned) return false;
            StopWartrooper();
            if (!pilots.TryDrop(Pilot, Wartrooper.Position, Wartrooper.Map, ThingPlaceMode.Near, out Pawn _)) return false;
            return true;
        }

        public void StopWartrooper()
        {
            WartrooperAbilityContext.Cancel(Pilot);
            if (Wartrooper.drafter != null) Wartrooper.drafter.Drafted = false;
            Wartrooper.pather?.StopDead();
            Wartrooper.jobs?.StopAll();
            Wartrooper.stances?.CancelBusyStanceHard();
            if (Wartrooper.equipment?.PrimaryEq != null)
                foreach (Verb verb in Wartrooper.equipment.PrimaryEq.AllVerbs)
                    verb.Reset();
        }

        public void EmergencyEject()
        {
            if (!HasPilot) return;
            if (Find.WorldPawns?.IsBeingDiscarded(Wartrooper) == true && Wartrooper.Faction != Faction.OfPlayer)
            {
                DiscardEscapedHostilePilot();
                return;
            }
            Lord raidLord = OperationalLord;
            Pawn exactPilot = Pilot;
            StopWartrooper();
            if (TryDisembark())
            {
                TransferRaidControlToEjectedPilot(raidLord, exactPilot);
                return;
            }
            // Off-map destruction has no spawn destination. Transfer to an independent,
            // deep-scribed game owner BEFORE the Wartrooper's destruction is allowed to proceed.
            var recovery = Current.Game?.GetComponent<PilotRecovery>();
            if (recovery == null || !recovery.Accept(Pilot))
                throw new System.InvalidOperationException("WARTROOPERS: cannot detach pilot safely; aborting Wartrooper destruction.");
        }

        internal void PrepareForMapRemoval()
        {
            if (!HasPilot) return;
            Pawn exactPilot = Pilot;
            StopWartrooper();
            operationalLord = null;
            if (Wartrooper.Faction == Faction.OfPlayer && exactPilot.Faction == Faction.OfPlayer && exactPilot.RaceProps.Humanlike &&
                !exactPilot.IsPrisoner && !exactPilot.IsSlave)
            {
                var recovery = Current.Game?.GetComponent<PilotRecovery>();
                if (recovery == null || !recovery.Accept(exactPilot))
                    throw new System.InvalidOperationException("WARTROOPERS: map removal could not transfer the player pilot to recovery ownership.");
                return;
            }

            if (!pilots.Remove(exactPilot))
                throw new System.InvalidOperationException("WARTROOPERS: map removal could not detach the non-player pilot.");
            Find.WorldPawns.PassToWorld(exactPilot);
        }

        private void DiscardEscapedHostilePilot()
        {
            Pawn exactPilot = Pilot;
            operationalLord = null;
            if (!pilots.Remove(exactPilot))
                throw new System.InvalidOperationException("WARTROOPERS: hostile world cleanup could not detach its contained pilot.");
            if (!exactPilot.Destroyed) exactPilot.Destroy();
            if (Find.WorldPawns.Contains(exactPilot)) Find.WorldPawns.RemovePawn(exactPilot);
            if (!exactPilot.Discarded) exactPilot.Discard(silentlyRemoveReferences: true);
        }

        private void TransferRaidControlToEjectedPilot(Lord lord, Pawn pilot)
        {
            if (lord != null)
            {
                if (Wartrooper.GetLord() == lord) lord.RemovePawn(Wartrooper);
                if (pilot?.Spawned == true && !pilot.Downed && !pilot.Dead && pilot.Map == lord.Map && pilot.Faction == Wartrooper.Faction && lord.CanAddPawn(pilot))
                    lord.AddPawn(pilot);
            }
            operationalLord = null;
        }

        public override void CompTick()
        {
            base.CompTick();
            // RimWorld 1.6.4871 renamed ThingOwnerTick to DoTick. Pawn's own
            // holder traversal excludes ThingComp holders, so this owner needs
            // one explicit tick here. Pawn.DoTick owns all temporal trackers.
            pilots.DoTick();
            Lord currentLord = Wartrooper.GetLord();
            bool preservingExplicitExitControl = operationalLord?.LordJob is LordJob_ExitMapBest &&
                currentLord != operationalLord;
            if (HasPilot && currentLord != null && !preservingExplicitExitControl)
                operationalLord = currentLord;
        }

        internal static Medicine BestPilotMedicine(Pawn pilot) => pilot?.inventory?.innerContainer
            .OfType<Medicine>().Where(item => !item.Destroyed && item.stackCount > 0)
            .OrderByDescending(item => item.def.GetStatValueAbstract(StatDefOf.MedicalPotency)).FirstOrDefault();

        internal static void StartPilotSelfTend(WartrooperPawn wartrooper, Pawn exactPilot, Medicine medicine)
        {
            if (!ReferenceEquals(wartrooper.Cockpit?.Pilot, exactPilot) || !wartrooper.Cockpit.CanTakePlayerOrders ||
                exactPilot.health?.HasHediffsNeedingTend() != true ||
                (medicine != null && (medicine.Destroyed || exactPilot.inventory?.innerContainer.Contains(medicine) != true)))
                return;
            wartrooper.Cockpit.StopWartrooper();
            Job job = JobMaker.MakeJob(WartrooperJobDefOf.WT_WartrooperPilotSelfTend, wartrooper);
            job.targetC = exactPilot;
            if (medicine != null) job.targetB = medicine;
            job.playerForced = true;
            wartrooper.jobs.TryTakeOrderedJob(job);
        }

        public override void Notify_Downed() { EmergencyEject(); }
        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Deep.Look(ref pilots, "wartrooperPilot", this);
            Scribe_References.Look(ref operationalLord, "wartrooperOperationalLord");
        }
        public override string CompInspectStringExtra() => HasPilot ? "WT_PilotInspect".Translate(Pilot.LabelShortCap) : "WT_NoPilotInactive".Translate();
    }
}
