using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Wartroopers.Tests
{
    public interface IFrameworkProbe
    {
        void Give(Pawn pilot);
        bool Start(Pawn pilot, Pawn target);
        bool Applied(Pawn target);
        bool Owned(Pawn pilot, WartrooperPawn wartrooper);
        string Describe(Pawn pilot, WartrooperPawn wartrooper);
        bool Blocked(Pawn pilot);
    }

    public sealed class TemporalProbe : ThingComp
    {
        public int ticks, intervalTicks;
        public override void CompTick() => ticks++;
        public override void CompTickInterval(int delta) => intervalTicks += delta;
    }
    public sealed class TemporalProbeProps : CompProperties
    { public TemporalProbeProps() { compClass = typeof(TemporalProbe); } }
    public sealed class TemporalGene : Gene
    {
        public int ticks;
        public override void Tick() { base.Tick(); ticks++; }
    }
    public sealed class TransferProbeException : Exception { }
    public sealed class ThrowOnceOnDespawn : ThingComp
    {
        public bool armed = true;
        public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
        { if (armed) { armed = false; throw new TransferProbeException(); } }
    }
    public sealed class CompProperties_RecordOrigin : CompProperties_AbilityEffect
    { public CompProperties_RecordOrigin() { compClass = typeof(CompAbilityEffect_RecordOrigin); } }
    public sealed class CompAbilityEffect_RecordOrigin : CompAbilityEffect
    {
        public static Pawn owner, actor;
        public static IntVec3 origin, target;
        public override void Apply(LocalTargetInfo chosen, LocalTargetInfo dest)
        {
            owner = parent.pawn;
            actor = parent.verb.CasterPawn;
            origin = actor.Position;
            target = chosen.Cell;
        }
    }

    // One sequential, real-game architecture acceptance. No phase replay/matrix.
    public sealed class AcceptanceSuite : GameComponent
    {
        public static IFrameworkProbe Framework;
        private WartrooperPawn wartrooper, spare, hostile;
        private Pawn pilot, otherPilot, worker, enemy;
        private Map map;
        private Ability self, targeted, ground, moduleAbility;
        private Thing module, shield, sword, cancelled, blocked;
        private ThingWithComps removedWeapon;
        private float meleeBefore, wartrooperBefore, spareBefore;
        private Pawn movingTarget;
        private float movingTargetBefore;
        private bool movingShot;
        private int moveStarted;
        private WartrooperServiceOrder blockedOrder;
        private TemporalProbe pilotProbe, inventoryProbe;
        private TemporalGene gene;
        private int enteredAt;
        private float initialFood, initialEntropy, initialFocus, initialBloodLoss;
        private Func<bool> ready;
        private Action continuation, gui;
        private int deadline;
        private string phase;
        private bool started, finished;
        private int uiPhase, guiFrames;
        private Window popup;
        private bool closePopup;
        private bool Enabled => File.Exists(Path.Combine(GenFilePaths.SaveDataFolderPath, "acceptance-suite.txt"));
        private string Report => Path.Combine(GenFilePaths.SaveDataFolderPath, "acceptance.txt");
        public AcceptanceSuite(Game game) { }

        private void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message + " [" + phase + "]");
            File.AppendAllText(Report, "PASS " + message + Environment.NewLine);
        }
        private void Wait(string name, Func<bool> condition, Action next)
        {
            phase = name; ready = condition; continuation = next;
            deadline = Find.TickManager.TicksGame + 12000;
        }
        private WartrooperPawn NewWartrooper(IntVec3 cell) => (WartrooperPawn)GenSpawn.Spawn(
            PawnGenerator.GeneratePawn(DefDatabase<PawnKindDef>.GetNamed("WT_DebugWartrooper"), Faction.OfPlayer), cell, map);
        private Pawn NewColonist(IntVec3 cell) => (Pawn)GenSpawn.Spawn(PawnGenerator.GeneratePawn(
            new PawnGenerationRequest(PawnKindDefOf.Colonist, Faction.OfPlayer,
                canGeneratePawnRelations: false, mustBeCapableOfViolence: true)), cell, map);
        private Thing Item(string name, IntVec3 cell) => GenSpawn.Spawn(ThingMaker.MakeThing(
            DefDatabase<ThingDef>.GetNamed(name)), cell, map);
        private bool Has(Pawn pawn, string name) => pawn.health.hediffSet.HasHediff(DefDatabase<HediffDef>.GetNamed(name));
        private void Clear(Pawn pawn, string name)
        {
            foreach (Hediff hediff in pawn.health.hediffSet.hediffs.Where(h => h.def.defName == name).ToList())
                pawn.health.RemoveHediff(hediff);
        }
        private void Stop(WartrooperPawn machine)
        {
            machine.Cockpit.StopWartrooper();
            machine.jobs.StartJob(JobMaker.MakeJob(WartrooperJobDefOf.WT_WartrooperIdleJob), JobCondition.InterruptForced);
        }

        private void Start()
        {
            started = true;
            File.WriteAllText(Report, "WARTROOPERS compatibility-first architecture acceptance" + Environment.NewLine);
            foreach (ModContentPack pack in LoadedModManager.RunningModsListForReading
                .Where(pack => pack.PackageId == "gyugaze.wartroopers"))
            {
                File.AppendAllText(Report, "Wartrooper load folders: " + string.Join(", ", pack.foldersToLoadDescendingOrder) + Environment.NewLine);
                File.AppendAllText(Report, "Wartrooper loaded assemblies: " + string.Join(", ", pack.assemblies.loadedAssemblies.Select(a => a.FullName + " at " + a.Location)) + Environment.NewLine);
                ModMetaData metadata = ModLister.GetModWithIdentifier(pack.PackageId);
                File.AppendAllText(Report, "Wartrooper metadata folders: " + string.Join(", ",
                    metadata.LoadFoldersForVersion("1.6")?.Select(folder => folder.folderName + " shouldLoad=" + folder.ShouldLoad) ?? Enumerable.Empty<string>()) + Environment.NewLine);
                if (Framework != null)
                    Check(pack.assemblies.loadedAssemblies.Any(a => a.GetName().Name == "Wartroopers.VEF"),
                        "optional VEF adapter is actually loaded by native conditional folder policy");
            }
            map = Find.CurrentMap;
            IntVec3 center = map.Center;
            // Dispose only generated disposable arena obstacles, never user saves.
            foreach (IntVec3 cell in CellRect.CenteredOn(center, 27).Cells)
            {
                foreach (Thing thing in cell.GetThingList(map).ToList())
                    if (!(thing is Pawn) && thing.def.destroyable &&
                        (thing.def.category == ThingCategory.Building || thing is Plant))
                        thing.Destroy(DestroyMode.Vanish);
                map.terrainGrid.SetTerrain(cell, TerrainDefOf.Concrete);
                map.roofGrid.SetRoof(cell, null);
                map.fogGrid.Unfog(cell);
            }
            foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned.ToList())
                if (pawn.Position.InHorDistOf(center, 27f))
                {
                    pawn.jobs?.StopAll();
                    pawn.DeSpawn();
                    GenSpawn.Spawn(pawn, CellFinder.StandableCellNear(center + IntVec3.West * 45, map, 15), map);
                    if (pawn.drafter != null) { pawn.drafter.Drafted = true; pawn.drafter.FireAtWill = false; }
                }
            WartrooperChassisVisualExtension defaults = DefDatabase<ThingDef>.GetNamed("WT_DebugWartrooper")
                .GetModExtension<WartrooperChassisVisualExtension>();
            Color oldPrimary = defaults.defaultPrimary;
            try
            {
                defaults.defaultPrimary = new Color(0.2f, 0.4f, 0.6f);
                wartrooper = NewWartrooper(center);
                Check(((Color32)wartrooper.Livery.Primary).Equals((Color32)defaults.defaultPrimary),
                    "fresh chassis initializes non-white authored paint");
            }
            finally { defaults.defaultPrimary = oldPrimary; }
            Color customized = new Color(0.6f, 0.2f, 0.4f);
            wartrooper.Livery.SetColors(customized, Color.white, Color.cyan);
            wartrooper.Livery.PostSpawnSetup(true);
            Check(((Color32)wartrooper.Livery.Primary).Equals((Color32)customized), "spawn/load initialization preserves customized paint");
            File.AppendAllText(Report, "Physical Wartrooper comps: " + string.Join(", ", wartrooper.AllComps.Select(c => c.GetType().FullName)) + Environment.NewLine);
            spare = NewWartrooper(center + IntVec3.East * 5);
            pilot = NewColonist(center + IntVec3.South);
            otherPilot = NewColonist(spare.Position + IntVec3.South);
            worker = NewColonist(center + IntVec3.North * 3);
            worker.skills.GetSkill(SkillDefOf.Construction).Level = 12;
            foreach (WorkTypeDef type in DefDatabase<WorkTypeDef>.AllDefsListForReading)
                worker.workSettings.SetPriority(type, 0);
            foreach (BodyPartRecord part in pilot.health.hediffSet.GetNotMissingParts().Where(p => p.def == BodyPartDefOf.Arm).Take(1))
            {
                Hediff cut = HediffMaker.MakeHediff(DefDatabase<HediffDef>.GetNamed("Cut"), pilot, part);
                cut.Severity = 5f; pilot.health.AddHediff(cut, part);
            }
            Check(pilot.health.hediffSet.BleedRateTotal >= 0.1f,
                "health fixture exceeds vanilla BloodLoss bleeding threshold");
            pilotProbe = new TemporalProbe { parent = pilot, props = new TemporalProbeProps() };
            pilot.AllComps.Add(pilotProbe);
            Thing clock = ThingMaker.MakeThing(DefDatabase<ThingDef>.GetNamed("WT_TestTemporalItem"));
            Check(pilot.inventory.innerContainer.TryAdd(clock), "inventory temporal item has exact pilot owner");
            inventoryProbe = clock.TryGetComp<TemporalProbe>();
            if (ModsConfig.BiotechActive)
                gene = (TemporalGene)pilot.genes.AddGene(DefDatabase<GeneDef>.GetNamed("WT_TestTemporalGene"), false);
            if (ModsConfig.RoyaltyActive)
            {
                Hediff_Psylink link = (Hediff_Psylink)HediffMaker.MakeHediff(HediffDefOf.PsychicAmplifier, pilot);
                pilot.health.AddHediff(link, pilot.health.hediffSet.GetBrain());
                link.ChangeLevel(1);
                pilot.psychicEntropy.OffsetPsyfocusDirectly(0.5f - pilot.psychicEntropy.CurrentPsyfocus);
                Check(pilot.psychicEntropy.TryAddEntropy(10f), "pilot psychic entropy seeded through normal tracker");
            }
            self = Give(pilot, "WT_TestPilotSelf");
            targeted = Give(pilot, "WT_TestPilotTarget");
            ground = Give(pilot, "WT_TestPilotLocation");
            Framework?.Give(pilot);
            pilot.needs.food.CurLevel = 0.8f;
            Check(wartrooper.Cockpit.TryBoard(pilot) && spare.Cockpit.TryBoard(otherPilot), "two exact real pilots board physical Wartroopers");
            enteredAt = Find.TickManager.TicksGame;
            initialFood = pilot.needs.food.CurLevel;
            initialEntropy = pilot.psychicEntropy?.EntropyValue ?? 0f;
            initialFocus = pilot.psychicEntropy?.CurrentPsyfocus ?? 0f;
            initialBloodLoss = pilot.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.BloodLoss)?.Severity ?? 0f;
            Check(wartrooper.SetDrafted(true) && spare.SetDrafted(true), "ordinary Wartrooper drafter operates without drafting contained pilots");
            wartrooper.drafter.FireAtWill = false; spare.drafter.FireAtWill = false;
            self.QueueCastingJob(pilot, LocalTargetInfo.Invalid);
            Check(ReferenceEquals(wartrooper.CurJob?.ability, self) && ReferenceEquals(self.verb.CasterPawn, wartrooper),
                "original pilot Ability job and verb execute on Wartrooper");
            Wait("pilot first cast", () => Has(pilot, "WT_TestPilotSelfEffect"), PilotFirst);
        }
        private Ability Give(Pawn owner, string name)
        {
            if (owner.abilities == null) owner.abilities = new Pawn_AbilityTracker(owner);
            owner.abilities.GainAbility(DefDatabase<AbilityDef>.GetNamed(name));
            Ability ability = owner.abilities.GetAbility(DefDatabase<AbilityDef>.GetNamed(name));
            if (WartrooperAbilityContext.TryGetOperationalWartrooper(owner, out _)) WartrooperAbilityContext.BindVanillaAbility(ability);
            return ability;
        }
        private void PilotFirst()
        {
            Check(!Has(wartrooper, "WT_TestPilotSelfEffect") && self.CooldownTicksRemaining > 0, "self effect and cooldown belong only to exact pilot");
            Wait("pilot temporal simulation", () => Find.TickManager.TicksGame - enteredAt >= 450 &&
                self.CanCast.Accepted, PilotSecond);
        }
        private void PilotSecond()
        {
            int elapsed = Find.TickManager.TicksGame - enteredAt;
            Check(ReferenceEquals(wartrooper.Cockpit.Pilot, pilot) && !pilot.Spawned && pilot.Map == null &&
                pilot.CurJob == null && pilot.pather?.Moving != true && !pilot.Drafted &&
                !map.mapPawns.AllPawnsSpawned.Contains(pilot), "contained pilot remains unspawned, non-pathing, non-job-running and single-owned");
            Check(pilotProbe.ticks >= elapsed - 2 && pilotProbe.ticks <= elapsed + 2 && pilotProbe.intervalTicks > 0,
                "ordinary unknown Pawn comp ticks once and receives interval simulation while contained");
            Check(inventoryProbe.ticks > 0, "pilot inventory-held Thing receives normal ticking");
            Check(pilot.needs.food.CurLevel < initialFood, "ordinary pilot food need progresses while contained");
            Check((pilot.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.BloodLoss)?.Severity ?? 0f) > initialBloodLoss,
                "real pilot bleeding progresses through normal Pawn health");
            if (gene != null) Check(gene.ticks > 0, "pilot gene receives normal tick while contained");
            if (ModsConfig.RoyaltyActive)
            {
                Check(pilot.psychicEntropy.EntropyValue < initialEntropy, "psychic entropy recovers on exact contained pilot");
                Check(Mathf.Abs(pilot.psychicEntropy.CurrentPsyfocus - initialFocus) < 0.0001f &&
                    !pilot.psychicEntropy.NeedsPsyfocus, "psyfocus follows vanilla unspawned-container pause rule");
            }
            // The bleeding observation is complete. Do not let this deliberately
            // untreated fixture disable the pilot during later unrelated stages.
            Clear(pilot, "Cut");
            Clear(pilot, "WT_TestPilotSelfEffect");
            self.QueueCastingJob(pilot, LocalTargetInfo.Invalid);
            Wait("pilot second cast", () => Has(pilot, "WT_TestPilotSelfEffect"), () =>
            {
                Check(self.CooldownTicksRemaining > 0 && ReferenceEquals(self.pawn, pilot), "pilot cooldown actually expires and second cast executes");
                enemy = (Pawn)GenSpawn.Spawn(PawnGenerator.GeneratePawn(new PawnGenerationRequest(
                    PawnKindDefOf.Colonist, Faction.OfPlayer, canGeneratePawnRelations: false)),
                    wartrooper.Position + IntVec3.North * 8, map);
                enemy.drafter.Drafted = true;
                enemy.drafter.FireAtWill = false;
                WartrooperAbilityContext.BindVanillaAbility(targeted);
                targeted.QueueCastingJob(enemy, LocalTargetInfo.Invalid);
                Wait("targeted pilot cast", () => Has(enemy, "WT_TestPilotTargetEffect"), RoyaltyCast);
            });
        }
        private void RoyaltyCast()
        {
            if (!ModsConfig.RoyaltyActive) { Ground(); return; }
            Ability psycast = Give(pilot, "Stun");
            float entropy = pilot.psychicEntropy.EntropyValue;
            psycast.QueueCastingJob(enemy, LocalTargetInfo.Invalid);
            Wait("Royalty physical cast", () => enemy.stances.stunner.Stunned, () =>
            {
                Check(psycast is Psycast && ReferenceEquals(psycast.pawn, pilot) &&
                    ReferenceEquals(psycast.verb.CasterPawn, wartrooper) && pilot.Map == null &&
                    pilot.psychicEntropy.EntropyValue > entropy,
                    "real Royalty psycast originates at Wartrooper and charges exact contained pilot entropy");
                Ground();
            });
        }
        private void Ground()
        {
            Check(ReferenceEquals(targeted.pawn, pilot) && ReferenceEquals(targeted.verb.CasterPawn, wartrooper) &&
                !wartrooper.abilities.AllAbilitiesForReading.Contains(targeted), "targeted ability uses physical Wartrooper origin without copying pilot ability");
            WartrooperAbilityContext.BindVanillaAbility(ground);
            IntVec3 cell = wartrooper.Position + IntVec3.North * 4;
            ground.QueueCastingJob(cell, LocalTargetInfo.Invalid);
            Wait("ground pilot cast", () => CompAbilityEffect_RecordOrigin.owner != null, () =>
            {
                Check(ReferenceEquals(CompAbilityEffect_RecordOrigin.owner, pilot) &&
                    ReferenceEquals(CompAbilityEffect_RecordOrigin.actor, wartrooper) &&
                    CompAbilityEffect_RecordOrigin.origin == wartrooper.Position && CompAbilityEffect_RecordOrigin.target == cell,
                    "ground ability records exact logical owner and real Wartrooper origin");
                if (Framework != null)
                {
                    File.AppendAllText(Report, "VEF before start: " + Framework.Describe(pilot, wartrooper) + Environment.NewLine);
                    Check(Framework.Owned(pilot, wartrooper), "VEF framework ability keeps exact pilot owner, physical caster and ticking");
                    bool startedJob = Framework.Start(pilot, enemy);
                    File.AppendAllText(Report, "VEF after start: " + Framework.Describe(pilot, wartrooper) + Environment.NewLine);
                    Check(startedJob, "VEF framework ability starts original driver on Wartrooper");
                    Wait("VEF cast", () => Framework.Applied(enemy), () =>
                    {
                        File.AppendAllText(Report, "PASS original VEF framework cast applies real target effect" + Environment.NewLine);
                        Modules();
                    });
                }
                else Modules();
            });
        }
        private void Modules()
        {
            Stop(wartrooper); wartrooper.SetDrafted(true);
            module = Item("WT_DebugShoulderSystem", wartrooper.Position + IntVec3.West);
            Check(wartrooper.Loadout.TryInstallShoulder(module), "install exact ticking Shoulder module");
            wartrooper.SetDrafted(true);
            moduleAbility = module.TryGetComp<CompWartrooperModuleAbility>().Ability;
            moduleAbility.QueueCastingJob(wartrooper, LocalTargetInfo.Invalid);
            Wait("module first cast", () => Has(wartrooper, "WT_ShoulderBurstEffect"), () =>
            {
                int cooldown = moduleAbility.CooldownTicksRemaining;
                Check(cooldown > 0 && !wartrooper.abilities.AllAbilitiesForReading.Contains(moduleAbility),
                    "module owns exact Ability outside chassis tracker");
                Check(wartrooper.Loadout.TryRemoveShoulder(out Thing removed) && ReferenceEquals(removed, module) &&
                    spare.Loadout.TryInstallShoulder(module), "physical module transfer preserves exact Thing identity");
                spare.SetDrafted(true);
                Check(ReferenceEquals(module.TryGetComp<CompWartrooperModuleAbility>().Ability, moduleAbility) &&
                    moduleAbility.CooldownTicksRemaining <= cooldown, "module transfer retains original Ability and cooldown timestamp");
                Wait("module cooldown expiration", () => moduleAbility.CanCast.Accepted, () =>
                {
                    moduleAbility.QueueCastingJob(spare, LocalTargetInfo.Invalid);
                    Wait("module second cast", () => Has(spare, "WT_ShoulderBurstEffect"), Transactions);
                });
            });
        }
        private Zone_Stockpile Storage(IntVec3 cell)
        {
            Zone_Stockpile zone = new Zone_Stockpile(StorageSettingsPreset.DefaultStockpile, map.zoneManager);
            zone.settings.filter.SetAllowAll(null);
            map.zoneManager.RegisterZone(zone); zone.AddCell(cell);
            return zone;
        }
        private void BeginOrder()
        {
            WartrooperServiceOrder next = wartrooper.Service.FirstAvailableOrder(worker);
            Check(next != null, "service finds next executable exact queued order");
            worker.jobs.TryTakeOrderedJob(wartrooper.Service.JobFor(next));
        }
        private void Transactions()
        {
            Check(moduleAbility.CooldownTicksRemaining > 0 && ReferenceEquals(moduleAbility.pawn, spare), "module second cast really executes on new Wartrooper");
            Check(spare.Loadout.TryRemoveShoulder(out Thing removed) && ReferenceEquals(removed, module) &&
                wartrooper.Loadout.TryInstallShoulder(module), "exact module returns from transfer with its state");
            Stop(wartrooper);
            Thing faulty = Item("WT_DebugSensorHelmet", wartrooper.Position + IntVec3.West * 3);
            ((ThingWithComps)faulty).AllComps.Add(new ThrowOnceOnDespawn { parent = (ThingWithComps)faulty });
            bool threw = false;
            try { wartrooper.Loadout.TryInstallHead(faulty); }
            catch (TransferProbeException) { threw = true; }
            Check(threw && faulty.Spawned && faulty.Map == map && wartrooper.Loadout.InstalledHead == null,
                "external despawn exception restores exact module to map without swallowing exception");
            ThingWithComps humanWeapon = (ThingWithComps)ThingMaker.MakeThing(DefDatabase<ThingDef>.GetNamed("Gun_Autopistol"));
            bool rejected = false;
            try { wartrooper.equipment.AddEquipment(humanWeapon); }
            catch (InvalidOperationException) { rejected = true; }
            Check(rejected && humanWeapon.holdingOwner == null && wartrooper.equipment.Primary.def.defName != "Gun_Autopistol",
                "direct equipment API rejects unmarked human weapon before ownership mutation");
            humanWeapon.Destroy();
            IntVec3 sealedCell = wartrooper.Position + IntVec3.West * 15;
            Storage(sealedCell);
            blocked = Item("WT_DebugSensorHelmet", sealedCell);
            foreach (IntVec3 wallCell in CellRect.CenteredOn(sealedCell, 2).EdgeCells)
                GenSpawn.Spawn(ThingMaker.MakeThing(ThingDefOf.Wall, ThingDefOf.BlocksGranite), wallCell, map).SetFaction(Faction.OfPlayer);
            IntVec3 storageCell = wartrooper.Position + IntVec3.North * 5;
            Storage(storageCell);
            shield = Item("WT_DebugShieldOffhand", storageCell);
            Check(wartrooper.Service.QueueInstall(WartrooperAddonCategory.Head, blocked) &&
                wartrooper.Service.QueueInstall(WartrooperAddonCategory.Offhand, shield), "queue preserves two distinct exact module requests");
            blockedOrder = wartrooper.Service.OrderFor(WartrooperAddonCategory.Head);
            Wait("blocked queue geometry", () => Find.TickManager.TicksGame % 120 == 0, () =>
            {
                Check(!worker.CanReach(blocked, PathEndMode.ClosestTouch, Danger.Some) &&
                    wartrooper.Service.FirstAvailableOrder(worker)?.incoming == shield,
                    "inaccessible earlier order stays queued while later executable order is selected");
                BeginOrder();
                Wait("install service", () => wartrooper.Loadout.InstalledOffhand == shield, () =>
                {
                    Check(wartrooper.Service.Orders.Contains(blockedOrder) && ReferenceEquals(blockedOrder.incoming, blocked),
                        "completed later service preserves blocked order identity and enqueue preference");
                    sword = Item("WT_DebugBeamSwordOffhand", storageCell);
                    Check(wartrooper.Service.QueueInstall(WartrooperAddonCategory.Offhand, sword), "queue exact replacement module");
                    Wait("replacement readiness", () => wartrooper.Service.CanBeServicedNow(out _), () =>
                    {
                        BeginOrder(); Wait("replace service", () => wartrooper.Loadout.InstalledOffhand == sword, () =>
                        {
                            Check(!shield.Destroyed && (shield.Spawned || shield.holdingOwner != null),
                                "replacement preserves outgoing exact module in a physical owner");
                            Check(wartrooper.Service.QueueRemove(WartrooperAddonCategory.Offhand), "queue exact module removal");
                            Wait("remove readiness", () => wartrooper.Service.CanBeServicedNow(out _), () =>
                            {
                                BeginOrder(); Wait("remove service", () => wartrooper.Loadout.InstalledOffhand == null, CancelOrder);
                            });
                        });
                    });
                });
            });
        }
        private void CancelOrder()
        {
            Check(!sword.Destroyed && (sword.Spawned || sword.holdingOwner != null), "removal preserves exact physical module");
            IntVec3 cell = wartrooper.Position + IntVec3.North * 6; Storage(cell);
            cancelled = Item("WT_DebugMobilityBooster", cell);
            Check(wartrooper.Service.QueueInstall(WartrooperAddonCategory.Utility, cancelled), "queue cancellable exact module");
            Wait("cancel readiness", () => wartrooper.Service.CanBeServicedNow(out _), () =>
            {
                BeginOrder(); Wait("active cancellable service", () => wartrooper.Service.IsServiceLocked, () =>
                {
                    Check(wartrooper.Service.CancelOrder(WartrooperAddonCategory.Utility) &&
                        !cancelled.Destroyed && (cancelled.Spawned || cancelled.holdingOwner != null),
                        "active service cancellation preserves exact incoming Thing and releases lock");
                    wartrooper.Service.CancelOrder(WartrooperAddonCategory.Head);
                    ServiceLock();
                });
            });
        }
        private void ServiceLock()
        {
            Stop(wartrooper);
            ReconstructionBinding();
            Hediff injury = HediffMaker.MakeHediff(DefDatabase<HediffDef>.GetNamed("Bruise"), wartrooper,
                WartrooperDamageRules.FindPart(wartrooper, WartrooperBodyPartDefOf.WT_WartrooperTorso));
            injury.Severity = 10f; wartrooper.health.AddHediff(injury, injury.Part);
            worker.jobs.TryTakeOrderedJob(JobMaker.MakeJob(WartrooperJobDefOf.WT_RepairWartrooper, wartrooper));
            Wait("real repair lock", () => wartrooper.Service.IsServiceLocked, () =>
            {
                Check(wartrooper.Cockpit.CanOperate && !wartrooper.Cockpit.CanExecuteActions &&
                    ReferenceEquals(wartrooper.Cockpit.Pilot, pilot), "service separates lifecycle validity from action authority and preserves pilot");
                Check(!wartrooper.abilities.AllAbilitiesForReading.First().CanCast.Accepted &&
                    !moduleAbility.CanCast.Accepted && !self.CanCast.Accepted &&
                    !wartrooper.meleeVerbs.TryMeleeAttack(enemy) &&
                    !wartrooper.equipment.PrimaryEq.PrimaryVerb.TryStartCastOn(enemy) &&
                    !wartrooper.jobs.TryTakeOrderedJob(JobMaker.MakeJob(JobDefOf.Goto, wartrooper.Position + IntVec3.East)),
                    "service blocks intrinsic module pilot ability melee ranged and movement execution families");
                if (Framework != null) Check(Framework.Blocked(pilot), "service blocks framework ability without ejecting logical owner");
                worker.jobs.EndCurrentJob(JobCondition.InterruptForced);
                Wait("repair cancellation release", () => !wartrooper.Service.IsServiceLocked, SwapAndCombat);
            });
        }
        private void ReconstructionBinding()
        {
            ThingWithComps exactWeapon = wartrooper.equipment.Primary;
            Check(exactWeapon != null, "reconstruction starts with an exact physical primary weapon");
            BodyPartRecord[] parts = wartrooper.RaceProps.body.AllParts
                .Where(part => part.def.defName == "WT_WartrooperManipulator").Take(2).ToArray();
            Check(parts.Length == 2, "reconstruction fixture has two independent hand parts");
            foreach (BodyPartRecord part in parts) wartrooper.health.AddHediff(HediffDefOf.MissingBodyPart, part);
            Thing material = GenSpawn.Spawn(ThingMaker.MakeThing(ThingDefOf.Steel), wartrooper.Position + IntVec3.North * 4, map);
            material.stackCount = 100;
            Job reconstruction = new WorkGiver_ReconstructWartrooper().JobOnThing(worker, wartrooper, true);
            Check(reconstruction != null && reconstruction.countQueue.Count == 1,
                "reconstruction job binds exact target body index at material selection");
            BodyPartRecord intended = wartrooper.RaceProps.body.AllParts[reconstruction.countQueue[0]];
            Check(reconstruction.count == WartrooperRepairUtility.ReconstructionCost(wartrooper, intended),
                "bound reconstruction part owns the exact material cost");
            wartrooper.health.RestorePart(intended);
            Check(!reconstruction.GetCachedDriver(worker).TryMakePreToilReservations(false),
                "invalidated reconstruction target fails instead of choosing another missing part");
            foreach (BodyPartRecord part in parts) wartrooper.health.RestorePart(part);
            // Losing both manipulators naturally drops native equipment. Restore
            // that same surviving Thing for the following ranged service check.
            if (!ReferenceEquals(wartrooper.equipment.Primary, exactWeapon))
                Check(!exactWeapon.Destroyed && wartrooper.Loadout.TryInstallWeapon(exactWeapon),
                    "restored manipulators re-equip the exact dropped weapon without fabrication");
        }
        private void MovePilot(Pawn pawn, IntVec3 cell)
        {
            pawn.DeSpawn(); GenSpawn.Spawn(pawn, cell, map);
        }
        private void SwapAndCombat()
        {
            Check(wartrooper.Cockpit.CanExecuteActions && ReferenceEquals(wartrooper.Cockpit.Pilot, pilot) &&
                self.CanCast.Accepted && moduleAbility.CanCast.Accepted && wartrooper.abilities.AllAbilitiesForReading.First().CanCast.Accepted,
                "service completion releases shared action lock with original pilot intact");
            Check(!wartrooper.jobs.TryTakeOrderedJob(JobMaker.MakeJob(JobDefOf.Ingest, cancelled)),
                "ordinary survival/labor job remains rejected at authoritative boundary");
            gui = () =>
            {
                wartrooper.SetDrafted(true);
                wartrooper.GetGizmos().ToList();
                Find.Targeter.BeginTargeting(self.verb);
                Check(wartrooper.Cockpit.TryDisembark() && !Find.Targeter.IsTargeting &&
                    ReferenceEquals(self.verb.CasterPawn, pilot), "disembark safely cancels targeting and restores original ability caster");
                Check(spare.Cockpit.TryDisembark(), "second exact pilot disembarks for swap");
                MovePilot(otherPilot, wartrooper.Position + IntVec3.South);
                MovePilot(pilot, spare.Position + IntVec3.South);
                Check(wartrooper.Cockpit.TryBoard(otherPilot) && spare.Cockpit.TryBoard(pilot), "pilot swap preserves both original identities");
                wartrooper.SetDrafted(true); spare.SetDrafted(true);
                Check(!wartrooper.GetGizmos().OfType<Command_Ability>().Any(c => ReferenceEquals(c.Ability, self)) &&
                    spare.GetGizmos().OfType<Command_Ability>().Any(c => ReferenceEquals(c.Ability, self)),
                    "accessible pilot ability commands follow exact cockpit ownership immediately");
                Check(wartrooper.Loadout.TryRemoveWeapon(out removedWeapon) && wartrooper.equipment.Primary == null &&
                    wartrooper.meleeVerbs.TryGetMeleeVerb(enemy) != null, "unarmed Wartrooper retains ordinary native melee verb");
                wartrooper.SetDrafted(true);
                meleeBefore = enemy.health.summaryHealth.SummaryHealthPercent;
                Job attack = JobMaker.MakeJob(JobDefOf.AttackMelee, enemy);
                attack.playerForced = true;
                Check(wartrooper.jobs.TryTakeOrderedJob(attack), "unarmed Wartrooper accepts ordinary AttackMelee job");
                Wait("physical unarmed melee", () => enemy.health.summaryHealth.SummaryHealthPercent < meleeBefore, BeginHostile);
            };
        }
        private void BeginHostile()
        {
                Check(wartrooper.Loadout.TryInstallWeapon(removedWeapon), "unarmed melee deals damage and exact primary weapon reinstalls");
                wartrooper.SetDrafted(true);
                hostile = WartrooperDebugActions.SpawnHostilePilotedWartrooper(wartrooper.Position + IntVec3.South * 10, map);
                Give(hostile.Cockpit.Pilot, "WT_TestPilotTarget");
                IAttackTarget wartrooperTarget = AttackTargetFinder.BestAttackTarget(hostile,
                    TargetScanFlags.NeedThreat | TargetScanFlags.NeedAutoTargetable,
                    target => ReferenceEquals(target, wartrooper), 0f, 65f);
                IAttackTarget infantryTarget = AttackTargetFinder.BestAttackTarget(hostile,
                    TargetScanFlags.NeedThreat | TargetScanFlags.NeedAutoTargetable,
                    target => ReferenceEquals(target, worker), 0f, 65f);
                Check(wartrooperTarget?.Thing == wartrooper && infantryTarget?.Thing == worker,
                    "ordinary hostile target finder recognizes player Wartrooper and infantry");
                // Infantry acquisition is proven above. Keep the cast observation
                // specific to machine targets instead of letting a wandering
                // worker become the closer valid victim of ordinary hostile AI.
                foreach (Pawn infantry in map.mapPawns.AllPawnsSpawned
                    .Where(pawn => pawn.Faction == Faction.OfPlayer && !WartrooperIdentity.IsWartrooper(pawn)).ToList())
                {
                    infantry.jobs?.StopAll();
                    if (infantry.drafter != null) { infantry.drafter.Drafted = true; infantry.drafter.FireAtWill = false; }
                    MovePilot(infantry, CellFinder.StandableCellNear(new IntVec3(3, 0, 3), map, 4));
                }
                Wait("hostile pilot ability", () => Has(wartrooper, "WT_TestPilotTargetEffect") || Has(spare, "WT_TestPilotTargetEffect"), () =>
                {
                    Check(hostile.Cockpit.Pilot.abilities.GetAbility(DefDatabase<AbilityDef>.GetNamed("WT_TestPilotTarget")).CooldownTicksRemaining > 0,
                        "hostile AI executes exact pilot-owned ability against a physical player Wartrooper");
                    wartrooperBefore = wartrooper.health.summaryHealth.SummaryHealthPercent;
                    spareBefore = spare.health.summaryHealth.SummaryHealthPercent;
                    Wait("hostile physical ranged combat", () => wartrooper.health.summaryHealth.SummaryHealthPercent < wartrooperBefore ||
                        spare.health.summaryHealth.SummaryHealthPercent < spareBefore, BeginUI);
                });
        }
        private void BeginUI()
        {
            Check(hostile.Cockpit.CanUseHostileCombatAI && hostile.CurJob?.ability == null,
                "hostile Wartrooper enters ordinary physical combat job/verb pipeline");
            hostile.ExitMap(false, Rot4.South);
            if (File.Exists(Path.Combine(GenFilePaths.SaveDataFolderPath, "architecture-canary.txt")))
            {
                movingTarget = (Pawn)GenSpawn.Spawn(PawnGenerator.GeneratePawn(new PawnGenerationRequest(
                    PawnKindDefOf.Colonist, Faction.OfAncientsHostile, canGeneratePawnRelations: false)),
                    spare.Position + IntVec3.North * 8, map);
                movingTarget.stances.stunner.StunFor(20000, null, false, false);
                movingTargetBefore = movingTarget.health.summaryHealth.SummaryHealthPercent;
                spare.SetDrafted(true); spare.drafter.FireAtWill = true;
                Job move = JobMaker.MakeJob(JobDefOf.Goto, spare.Position + IntVec3.East * 20);
                move.playerForced = true;
                Check(spare.jobs.TryTakeOrderedJob(move), "external canary receives normal drafted Wartrooper Goto with ranged primary and FireAtWill");
                moveStarted = Find.TickManager.TicksGame;
                Wait("external moving-fire canary", () => Find.TickManager.TicksGame - moveStarted >= 30 &&
                    (movingShot || spare.CurJobDef != JobDefOf.Goto), () =>
                {
                    File.AppendAllText(Report, (movingShot ? "PASS " : "BOUNDARY ") +
                        "unmodified external canary moving fire; observed=" + movingShot +
                        " stance=" + spare.stances.curStance.GetType().FullName + Environment.NewLine);
                    Stop(spare); spare.drafter.FireAtWill = false;
                    OpenUI();
                });
                return;
            }
            OpenUI();
        }
        private void OpenUI()
        {
            // UI sees the original pilot now in spare. Core layout is unchanged.
            gui = () => { Find.Selector.ClearSelection(); Find.Selector.Select(spare);
                InspectPaneUtility.OpenTab(typeof(ITab_WartrooperVisual)); uiPhase = 1; };
            ready = null; continuation = null;
        }
        public override void GameComponentOnGUI()
        {
            if (!Enabled || finished) return;
            try
            {
                if (gui != null) { Action action = gui; gui = null; action(); }
                if (Event.current.type != EventType.Repaint || uiPhase == 0 || ++guiFrames < 5) return;
                guiFrames = 0;
                if (closePopup) { popup.Close(); popup = null; closePopup = false; }
                if (uiPhase == 9) { Complete(); return; }
                if (uiPhase == 1) popup = new Dialog_WartrooperColorPicker(spare, WartrooperColorChannel.Primary);
                else if (uiPhase == 3) popup = new Dialog_WartrooperPawnInfo(pilot, true);
                else if (uiPhase == 5) popup = new Dialog_WartrooperPawnInfo(spare, false);
                else if (uiPhase == 7) popup = new Dialog_WartrooperPawnInfo(pilot, true, WartrooperInfoPage.Health);
                else
                {
                    ScreenCapture.CaptureScreenshot(Path.Combine(GenFilePaths.SaveDataFolderPath, "architecture-popup-" + uiPhase + ".png"));
                    closePopup = true; uiPhase++; return;
                }
                Find.WindowStack.Add(popup);
                Rect tab = ITab_WartrooperVisual.CurrentScreenRect();
                Check(popup.windowRect.x >= tab.xMax + WartrooperPopupPlacement.Gap &&
                    popup.windowRect.xMax <= UI.screenWidth - 8f && popup.windowRect.yMax <= UI.screenHeight - 8f,
                    "popup " + uiPhase + " anchors beside actual rendered Wartrooper tab within screen");
                uiPhase++;
            }
            catch (Exception ex) { Fail(ex); }
        }
        private void Complete()
        {
            string[] errors;
            using (Log.LockMessages())
                errors = Log.Messages.Where(message => message.type == LogMessageType.Error)
                    .Select(message => message.text).ToArray();
            Check(errors.Length == 0, "native game log contains zero Error messages");
            File.AppendAllText(Report, "PASS acceptance complete" + Environment.NewLine);
            finished = true; Application.Quit(0);
        }
        public override void GameComponentUpdate()
        {
            if (!Enabled || finished || Current.ProgramState != ProgramState.Playing ||
                Find.CurrentMap == null || LongEventHandler.ShouldWaitForEvent || Find.TickManager.TicksGame < 1000) return;
            try
            {
                Find.TickManager.CurTimeSpeed = TimeSpeed.Superfast;
                if (!started) { Start(); return; }
                if (movingTarget != null && spare.CurJobDef == JobDefOf.Goto && spare.pather?.Moving == true &&
                    movingTarget.health.summaryHealth.SummaryHealthPercent < movingTargetBefore) movingShot = true;
                if (ready != null && Find.TickManager.TicksGame > deadline)
                    throw new TimeoutException(phase + "; job=" + wartrooper.CurJob + "; worker=" + worker.CurJob +
                        "; hostile=" + hostile?.CurJob + "; hostile pilot cooldown=" +
                        hostile?.Cockpit.Pilot?.abilities?.GetAbility(DefDatabase<AbilityDef>.GetNamed("WT_TestPilotTarget"))?.CooldownTicksRemaining);
                if (ready?.Invoke() == true)
                { Action next = continuation; ready = null; continuation = null; next(); }
            }
            catch (Exception ex) { Fail(ex); }
        }
        private void Fail(Exception ex)
        {
            File.AppendAllText(Report, "FAIL " + ex + Environment.NewLine);
            Log.Error("WARTROOPERS ACCEPTANCE FAILURE " + ex);
            finished = true; Application.Quit(1);
        }
    }
}
