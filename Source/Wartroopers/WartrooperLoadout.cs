using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace Wartroopers
{
    // Existing numeric values are save data. Append only.
    public enum WartrooperAddonCategory
    {
        Weapon = 0,
        Utility = 1,
        Power = 2,
        Head = 3,
        Shoulder = 4,
        Offhand = 5
    }

    public sealed class WartrooperAddonExtension : DefModExtension
    {
        public WartrooperAddonCategory category;
        public int powerOutput;
        public int powerDraw;
        public float moveSpeedOffset;
        public HediffDef installedHediff;
        public HediffDef poweredHediff;
        public AbilityDef moduleAbility;
        public BodyPartGroupDef mountGroup;
        public BodyPartGroupDef armorCoverageGroup;
        public float armorSharp;
        public float armorBlunt;
        public float armorHeat;
        public List<string> allowedChassisFamilies;
    }

    public sealed class CompProperties_WartrooperLoadout : CompProperties
    {
        public int weaponCapacity = 1;
        public int utilityCapacity = 1;
        public int powerCapacity = 1;
        public int headCapacity = 1;
        public int shoulderCapacity = 1;
        public int offhandCapacity = 1;
        // Debug/legacy definitions without a threshold retain full raw output.
        public int powerEfficiencyThreshold = int.MaxValue;
        public ThingDef defaultWeapon;
        public ThingDef defaultUtility;
        public ThingDef defaultPower;
        public ThingDef defaultHead;
        public ThingDef defaultShoulder;
        public ThingDef defaultOffhand;
        public List<ThingDef> developmentWeapons = new List<ThingDef>();
        public List<ThingDef> developmentUtilities = new List<ThingDef>();
        public List<ThingDef> developmentPowerSources = new List<ThingDef>();
        public List<ThingDef> developmentHeads = new List<ThingDef>();
        public List<ThingDef> developmentShoulders = new List<ThingDef>();
        public List<ThingDef> developmentOffhands = new List<ThingDef>();
        public CompProperties_WartrooperLoadout() { compClass = typeof(CompWartrooperLoadout); }

        public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
        {
            foreach (string error in base.ConfigErrors(parentDef)) yield return error;
            foreach (string error in WartrooperAuthoringContract.Errors(parentDef)) yield return error;
        }
    }

    public sealed class CompWartrooperLoadout : ThingComp, IThingHolder
    {
        private ThingOwner<Thing> utilities;
        private ThingOwner<Thing> powerSources;
        private ThingOwner<Thing> heads;
        private ThingOwner<Thing> shoulders;
        private ThingOwner<Thing> offhands;
        private SlotHolder powerHolder;
        private SlotHolder headHolder;
        private SlotHolder shoulderHolder;
        private SlotHolder offhandHolder;
        private bool weaponDefaultInitialized;
        private bool utilityDefaultInitialized;
        private bool powerDefaultInitialized;
        private bool headDefaultInitialized;
        private bool shoulderDefaultInitialized;
        private bool offhandDefaultInitialized;
        private ThingWithComps rememberedDroppedWeapon;

        public CompWartrooperLoadout()
        {
            utilities = new ThingOwner<Thing>(this, true, LookMode.Deep);
            RecreateHolders();
        }

        private void RecreateHolders()
        {
            powerHolder = new SlotHolder(this, WartrooperAddonCategory.Power);
            headHolder = new SlotHolder(this, WartrooperAddonCategory.Head);
            shoulderHolder = new SlotHolder(this, WartrooperAddonCategory.Shoulder);
            offhandHolder = new SlotHolder(this, WartrooperAddonCategory.Offhand);
            EnsureOwners();
        }

        private void EnsureOwners()
        {
            if (utilities == null) utilities = new ThingOwner<Thing>(this, true, LookMode.Deep);
            if (powerSources == null) powerSources = new ThingOwner<Thing>(powerHolder, true, LookMode.Deep);
            if (heads == null) heads = new ThingOwner<Thing>(headHolder, true, LookMode.Deep);
            if (shoulders == null) shoulders = new ThingOwner<Thing>(shoulderHolder, true, LookMode.Deep);
            if (offhands == null) offhands = new ThingOwner<Thing>(offhandHolder, true, LookMode.Deep);
        }

        public WartrooperPawn Wartrooper => (WartrooperPawn)parent;
        public override void PostPostMake()
        {
            base.PostPostMake();
            string error = WartrooperAuthoringContract.Errors(parent.def).FirstOrDefault();
            if (error != null) throw new InvalidOperationException(error);
        }
        public CompProperties_WartrooperLoadout Props => (CompProperties_WartrooperLoadout)props;
        public ThingWithComps InstalledWeapon => Wartrooper.equipment?.Primary;
        public Thing InstalledUtility => First(utilities);
        public Thing InstalledPower => First(powerSources);
        public Thing InstalledHead => First(heads);
        public Thing InstalledShoulder => First(shoulders);
        public Thing InstalledOffhand => First(offhands);
        public ThingWithComps RememberedDroppedWeapon => Wartrooper.mindState?.droppedWeapon as ThingWithComps ?? rememberedDroppedWeapon;
        public int RawAddonPower => Math.Max(0, Extension(InstalledPower)?.powerOutput ?? 0);
        public int AvailableAddonPower
        {
            get
            {
                int raw = RawAddonPower;
                int threshold = Math.Max(0, Props.powerEfficiencyThreshold);
                return raw <= threshold ? raw : threshold + (raw - threshold) / 2;
            }
        }
        public int RequiredAddonPower => InstalledModules
            .Where(module => Extension(module)?.category != WartrooperAddonCategory.Power)
            .Sum(module => Math.Max(0, Extension(module)?.powerDraw ?? 0));
        public bool HasSufficientAddonPower => AvailableAddonPower >= RequiredAddonPower;
        public bool IsUtilityPowered => IsModulePowered(InstalledUtility);
        public IEnumerable<Thing> InstalledModules
        {
            get
            {
                if (InstalledWeapon != null) yield return InstalledWeapon;
                foreach (Thing thing in utilities) yield return thing;
                foreach (Thing thing in powerSources) yield return thing;
                foreach (Thing thing in heads) yield return thing;
                foreach (Thing thing in shoulders) yield return thing;
                foreach (Thing thing in offhands) yield return thing;
            }
        }

        public ThingOwner GetDirectlyHeldThings() => utilities;
        public void GetChildHolders(List<IThingHolder> children)
        {
            children.Add(powerHolder);
            children.Add(headHolder);
            children.Add(shoulderHolder);
            children.Add(offhandHolder);
            ThingOwnerUtility.AppendThingHoldersFromThings(children, utilities);
        }

        internal sealed class SlotHolder : IThingHolder
        {
            internal readonly CompWartrooperLoadout loadout;
            internal readonly WartrooperAddonCategory category;
            internal SlotHolder(CompWartrooperLoadout loadout, WartrooperAddonCategory category)
            {
                this.loadout = loadout;
                this.category = category;
            }
            public IThingHolder ParentHolder => loadout;
            public ThingOwner GetDirectlyHeldThings() => loadout.OwnerFor(category);
            public void GetChildHolders(List<IThingHolder> children) =>
                ThingOwnerUtility.AppendThingHoldersFromThings(children, loadout.OwnerFor(category));
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            bool legacyWeaponInitialized = false;
            Scribe_Values.Look(ref legacyWeaponInitialized, "defaultLoadoutInitialized");
            Scribe_Values.Look(ref weaponDefaultInitialized, "weaponDefaultInitialized");
            Scribe_Values.Look(ref utilityDefaultInitialized, "utilityDefaultInitialized");
            Scribe_Values.Look(ref powerDefaultInitialized, "powerDefaultInitialized");
            Scribe_Values.Look(ref headDefaultInitialized, "headDefaultInitialized");
            Scribe_Values.Look(ref shoulderDefaultInitialized, "shoulderDefaultInitialized");
            Scribe_Values.Look(ref offhandDefaultInitialized, "offhandDefaultInitialized");
            if (powerHolder == null || headHolder == null || shoulderHolder == null || offhandHolder == null) RecreateHolders();
            Scribe_Deep.Look(ref utilities, "installedWartrooperUtility", this);
            Scribe_Deep.Look(ref powerSources, "installedWartrooperPower", powerHolder);
            Scribe_Deep.Look(ref heads, "installedWartrooperHead", headHolder);
            Scribe_Deep.Look(ref shoulders, "installedWartrooperShoulder", shoulderHolder);
            Scribe_Deep.Look(ref offhands, "installedWartrooperOffhand", offhandHolder);
            Scribe_References.Look(ref rememberedDroppedWeapon, "rememberedDroppedWartrooperWeapon");
            EnsureOwners();
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (legacyWeaponInitialized) weaponDefaultInitialized = true;
                RebindModuleAbilities();
                RefreshModuleEffects();
            }
        }

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            InitializeDefaults(respawningAfterLoad);
            RebindModuleAbilities();
            RefreshModuleEffects();
        }

        public override void CompTick()
        {
            base.CompTick();
            foreach (ThingOwner<Thing> owner in ContainedOwners()) owner.DoTick();
            if (Wartrooper.IsHashIntervalTick(60))
            {
                RebindModuleAbilities();
                RefreshModuleEffects();
            }
        }

        public override void PostPostApplyDamage(DamageInfo dinfo, float totalDamageDealt)
        {
            base.PostPostApplyDamage(dinfo, totalDamageDealt);
            RefreshModuleEffects();
        }

        private void InitializeDefaults(bool loading)
        {
            InitializeDefault(ref weaponDefaultInitialized, Props.defaultWeapon, WartrooperAddonCategory.Weapon, loading);
            InitializeDefault(ref utilityDefaultInitialized, Props.defaultUtility, WartrooperAddonCategory.Utility, loading);
            InitializeDefault(ref powerDefaultInitialized, Props.defaultPower, WartrooperAddonCategory.Power, loading);
            InitializeDefault(ref headDefaultInitialized, Props.defaultHead, WartrooperAddonCategory.Head, loading);
            InitializeDefault(ref shoulderDefaultInitialized, Props.defaultShoulder, WartrooperAddonCategory.Shoulder, loading);
            InitializeDefault(ref offhandDefaultInitialized, Props.defaultOffhand, WartrooperAddonCategory.Offhand, loading);
        }

        private void InitializeDefault(ref bool initialized, ThingDef def, WartrooperAddonCategory category, bool loading)
        {
            if (initialized) return;
            initialized = true;
            if (!loading && Installed(category) == null && def != null) InstallDefault(def, category);
        }

        private void InstallDefault(ThingDef def, WartrooperAddonCategory category)
        {
            Thing item = ThingMaker.MakeThing(def);
            if (TryInstall(category, item)) return;
            if (!item.Destroyed) item.Destroy();
            Log.Error("WARTROOPERS: Wartrooper default " + category + " failed loadout installation.");
        }

        public Thing Installed(WartrooperAddonCategory category)
        {
            switch (category)
            {
                case WartrooperAddonCategory.Weapon: return InstalledWeapon;
                case WartrooperAddonCategory.Utility: return InstalledUtility;
                case WartrooperAddonCategory.Power: return InstalledPower;
                case WartrooperAddonCategory.Head: return InstalledHead;
                case WartrooperAddonCategory.Shoulder: return InstalledShoulder;
                case WartrooperAddonCategory.Offhand: return InstalledOffhand;
                default: return null;
            }
        }

        public bool IsInstalled(Thing module) => module != null && InstalledModules.Any(exact => ReferenceEquals(exact, module));

        public bool CanInstall(WartrooperAddonCategory category, Thing item, out string reason)
        {
            reason = null;
            if (Wartrooper == null || Wartrooper.Dead || Wartrooper.Destroyed) reason = "WT_ChassisUnavailable".Translate();
            else if (category == WartrooperAddonCategory.Weapon && Wartrooper.equipment == null) reason = "WT_NoEquipmentTracker".Translate();
            else if (Capacity(category) < 1) reason = "WT_SlotNoCapacity".Translate(WartrooperText.Category(category));
            else if (Installed(category) != null) reason = "WT_SlotOccupied".Translate(WartrooperText.Category(category));
            else if (item == null || item.Destroyed || item.stackCount != 1) reason = "WT_InvalidSlotItem".Translate(WartrooperText.Category(category));
            else if (Extension(item)?.category != category) reason = "WT_WrongAddonCategory".Translate(WartrooperText.Category(category));
            else if (!AcceptsDefinition(item.def, category, out reason)) { }
            else if (!item.Spawned && item.holdingOwner != null) reason = "WT_ItemAlreadyOwned".Translate(WartrooperText.Category(category));
            else if (item.Spawned && (!Wartrooper.Spawned || item.Map != Wartrooper.Map)) reason = "WT_ItemWrongMap".Translate(WartrooperText.Category(category));
            return reason == null;
        }

        public bool AcceptsDefinition(ThingDef def, WartrooperAddonCategory category, out string reason)
        {
            reason = null;
            WartrooperAddonExtension module = def?.GetModExtension<WartrooperAddonExtension>();
            if (module?.category != category || Capacity(category) < 1)
                reason = "WT_ModuleCategoryUnavailable".Translate(category.ToString());
            else if (!WartrooperAuthoringPolicy.AllowsFamily(Wartrooper.Livery?.Defaults?.visualFamily,
                module.allowedChassisFamilies, def.GetModExtension<WartrooperModuleVisualExtension>() != null))
                reason = "WT_ModuleFamilyMismatch".Translate();
            else if (module.mountGroup != null && !Wartrooper.RaceProps.body.AllParts.Any(part => part.groups.Contains(module.mountGroup)))
                reason = "WT_ModuleMountUnavailable".Translate();
            return reason == null;
        }

        public bool CanInstallWeapon(ThingWithComps item, out string reason) => CanInstall(WartrooperAddonCategory.Weapon, item, out reason);
        public bool CanInstallUtility(Thing item, out string reason) => CanInstall(WartrooperAddonCategory.Utility, item, out reason);
        public bool CanInstallPower(Thing item, out string reason) => CanInstall(WartrooperAddonCategory.Power, item, out reason);
        public bool CanInstallHead(Thing item, out string reason) => CanInstall(WartrooperAddonCategory.Head, item, out reason);
        public bool CanInstallShoulder(Thing item, out string reason) => CanInstall(WartrooperAddonCategory.Shoulder, item, out reason);
        public bool CanInstallOffhand(Thing item, out string reason) => CanInstall(WartrooperAddonCategory.Offhand, item, out reason);

        public bool TryInstall(WartrooperAddonCategory category, Thing item)
        {
            if (!CanInstall(category, item, out _)) return false;
            Map map = item.Spawned ? item.Map : null;
            IntVec3 position = item.Spawned ? item.Position : IntVec3.Invalid;
            bool committed = false;
            try
            {
                Wartrooper.Cockpit?.StopWartrooper();
                if (item.Spawned) item.DeSpawn();
                if (category == WartrooperAddonCategory.Weapon)
                {
                    if (!(item is ThingWithComps weapon)) return false;
                    Wartrooper.equipment.AddEquipment(weapon);
                    committed = ReferenceEquals(InstalledWeapon, item);
                    if (ReferenceEquals(rememberedDroppedWeapon, item)) rememberedDroppedWeapon = null;
                }
                else committed = OwnerFor(category).TryAdd(item, false);
                if (committed) RefreshAfterMutation(item);
                return committed;
            }
            finally
            {
                if (!committed) RestoreUnowned(item, map, position);
            }
        }

        public bool TryInstallWeapon(ThingWithComps item) => TryInstall(WartrooperAddonCategory.Weapon, item);
        public bool TryInstallUtility(Thing item) => TryInstall(WartrooperAddonCategory.Utility, item);
        public bool TryInstallPower(Thing item) => TryInstall(WartrooperAddonCategory.Power, item);
        public bool TryInstallHead(Thing item) => TryInstall(WartrooperAddonCategory.Head, item);
        public bool TryInstallShoulder(Thing item) => TryInstall(WartrooperAddonCategory.Shoulder, item);
        public bool TryInstallOffhand(Thing item) => TryInstall(WartrooperAddonCategory.Offhand, item);

        private void RestoreUnowned(Thing item, Map map, IntVec3 position)
        {
            if (item.Destroyed || item.Spawned || item.holdingOwner != null) return;
            if (map != null && position.IsValid) GenSpawn.Spawn(item, position, map);
            else if (Wartrooper.Spawned) GenSpawn.Spawn(item, Wartrooper.Position, Wartrooper.Map);
            else if (Wartrooper.inventory?.innerContainer.TryAdd(item, false) != true)
                throw new InvalidOperationException("WARTROOPERS: failed transfer has no recoverable physical owner.");
        }

        public bool CanRemove(WartrooperAddonCategory category, out string reason)
        {
            reason = null;
            if (Wartrooper == null || Wartrooper.Dead || Wartrooper.Destroyed) reason = "WT_ChassisUnavailable".Translate();
            else if (!Wartrooper.Spawned) reason = "WT_RemoveNeedsMap".Translate();
            else if (Installed(category) == null) reason = "WT_SlotEmpty".Translate(WartrooperText.Category(category));
            return reason == null;
        }

        public bool CanRemoveWeapon(out string reason) => CanRemove(WartrooperAddonCategory.Weapon, out reason);
        public bool CanRemoveUtility(out string reason) => CanRemove(WartrooperAddonCategory.Utility, out reason);
        public bool CanRemovePower(out string reason) => CanRemove(WartrooperAddonCategory.Power, out reason);
        public bool CanRemoveHead(out string reason) => CanRemove(WartrooperAddonCategory.Head, out reason);
        public bool CanRemoveShoulder(out string reason) => CanRemove(WartrooperAddonCategory.Shoulder, out reason);
        public bool CanRemoveOffhand(out string reason) => CanRemove(WartrooperAddonCategory.Offhand, out reason);

        public bool TryRemove(WartrooperAddonCategory category, out Thing removed)
        {
            removed = null;
            if (!CanRemove(category, out _)) return false;
            Thing exact = Installed(category);
            Map originalMap = Wartrooper.Map;
            IntVec3 originalPosition = Wartrooper.Position;
            try
            {
                CancelModuleCast(exact);
                Wartrooper.Cockpit?.StopWartrooper();
                if (category == WartrooperAddonCategory.Weapon)
                {
                    if (!Wartrooper.equipment.TryDropEquipment((ThingWithComps)exact, out ThingWithComps weapon, Wartrooper.Position, false)) return false;
                    removed = weapon;
                }
                else if (!OwnerFor(category).TryDrop(exact, Wartrooper.Position, Wartrooper.Map, ThingPlaceMode.Near, out removed))
                    return false;
                bool result = ReferenceEquals(removed, exact) && removed.Spawned && Installed(category) == null;
                if (result) RefreshAfterMutation(removed);
                return result;
            }
            finally { RestoreUnowned(exact, originalMap, originalPosition); }
        }

        public bool TryRemoveWeapon(out ThingWithComps removed)
        {
            bool result = TryRemove(WartrooperAddonCategory.Weapon, out Thing thing);
            removed = thing as ThingWithComps;
            return result;
        }
        public bool TryRemoveUtility(out Thing removed) => TryRemove(WartrooperAddonCategory.Utility, out removed);
        public bool TryRemovePower(out Thing removed) => TryRemove(WartrooperAddonCategory.Power, out removed);
        public bool TryRemoveHead(out Thing removed) => TryRemove(WartrooperAddonCategory.Head, out removed);
        public bool TryRemoveShoulder(out Thing removed) => TryRemove(WartrooperAddonCategory.Shoulder, out removed);
        public bool TryRemoveOffhand(out Thing removed) => TryRemove(WartrooperAddonCategory.Offhand, out removed);

        public bool TryReclaimRememberedWeapon()
        {
            if (Wartrooper.Downed || InstalledWeapon != null || !Wartrooper.Spawned) return false;
            ThingWithComps exact = RememberedDroppedWeapon;
            if (exact == null || exact.Destroyed || !exact.Spawned || exact.Map != Wartrooper.Map ||
                !exact.Position.InHorDistOf(Wartrooper.Position, 2f) || !TryInstallWeapon(exact)) return false;
            if (ReferenceEquals(Wartrooper.mindState.droppedWeapon, exact)) Wartrooper.mindState.droppedWeapon = null;
            if (ReferenceEquals(rememberedDroppedWeapon, exact)) rememberedDroppedWeapon = null;
            return true;
        }

        internal void RememberDroppedWeapon(ThingWithComps exact)
        {
            if (exact != null && !exact.Destroyed && !ReferenceEquals(InstalledWeapon, exact)) rememberedDroppedWeapon = exact;
        }

        internal void PrepareForWartrooperDestruction()
        {
            foreach (ThingOwner<Thing> owner in ContainedOwners()) FinalizeAddon(owner);
            RefreshModuleEffects();
        }

        private void FinalizeAddon(ThingOwner<Thing> owner)
        {
            foreach (Thing exact in owner.ToList())
            {
                CancelModuleCast(exact);
                if (Wartrooper.Spawned && owner.TryDrop(exact, Wartrooper.Position, Wartrooper.Map, ThingPlaceMode.Near, out Thing _)) continue;
                if (owner.Remove(exact) && !exact.Destroyed) exact.Destroy();
            }
        }

        public bool IsModuleActive(Thing module) => IsInstalled(module) && IsMountValid(module);

        public bool IsModulePowered(Thing module)
        {
            if (!IsModuleActive(module)) return false;
            int draw = Extension(module)?.powerDraw ?? 0;
            return draw <= 0 || HasSufficientAddonPower;
        }

        public bool IsMountValid(Thing module)
        {
            WartrooperAddonExtension extension = Extension(module);
            if (extension?.mountGroup == null) return true;
            return Wartrooper.RaceProps.body.AllParts.Any(part => part.groups.Contains(extension.mountGroup) &&
                !Wartrooper.health.hediffSet.PartIsMissing(part) && Wartrooper.health.hediffSet.GetPartHealth(part) > 0.0001f);
        }

        public BodyPartRecord MountFor(Thing module)
        {
            BodyPartGroupDef group = Extension(module)?.mountGroup;
            if (group == null) return null;
            return Wartrooper.RaceProps.body.AllParts.FirstOrDefault(part => part.groups.Contains(group));
        }

        public bool CoversArmorPart(Thing module, BodyPartRecord part)
        {
            WartrooperAddonExtension extension = Extension(module);
            return IsModuleActive(module) && part != null && extension?.armorCoverageGroup != null &&
                part.groups.Contains(extension.armorCoverageGroup);
        }

        public float ArmorOffset(Thing module, StatDef stat)
        {
            WartrooperAddonExtension extension = Extension(module);
            if (extension == null) return 0f;
            if (stat == StatDefOf.ArmorRating_Sharp) return extension.armorSharp;
            if (stat == StatDefOf.ArmorRating_Blunt) return extension.armorBlunt;
            if (stat == StatDefOf.ArmorRating_Heat) return extension.armorHeat;
            return 0f;
        }

        public override float GetStatOffset(StatDef stat)
        {
            if (stat != StatDefOf.MoveSpeed) return 0f;
            return InstalledModules.Where(IsModulePowered).Sum(module => Extension(module)?.moveSpeedOffset ?? 0f);
        }

        public void RefreshModuleEffects()
        {
            if (Wartrooper?.health?.hediffSet == null) return;
            List<Projection> expected = new List<Projection>();
            foreach (Thing module in InstalledModules)
            {
                WartrooperAddonExtension extension = Extension(module);
                BodyPartRecord mount = MountFor(module);
                if (!IsModuleActive(module)) continue;
                if (extension?.installedHediff != null) expected.Add(new Projection(extension.installedHediff, mount));
                if (extension?.poweredHediff != null && IsModulePowered(module)) expected.Add(new Projection(extension.poweredHediff, mount));
            }

            HashSet<HediffDef> moduleDefs = new HashSet<HediffDef>(DefDatabase<ThingDef>.AllDefsListForReading
                .Select(def => def.GetModExtension<WartrooperAddonExtension>())
                .Where(extension => extension != null)
                .SelectMany(extension => new[] { extension.installedHediff, extension.poweredHediff })
                .Where(def => def != null));
            foreach (Hediff hediff in Wartrooper.health.hediffSet.hediffs.ToList())
                if (moduleDefs.Contains(hediff.def) && !expected.Any(projection => projection.Matches(hediff)))
                    Wartrooper.health.RemoveHediff(hediff);
            foreach (Projection projection in expected)
                if (!Wartrooper.health.hediffSet.hediffs.Any(projection.Matches))
                    Wartrooper.health.AddHediff(projection.Def, projection.Part);
        }

        public void RebindModuleAbilities()
        {
            foreach (Thing module in InstalledModules)
            {
                CompWartrooperModuleAbility comp = module.TryGetComp<CompWartrooperModuleAbility>();
                comp?.Bind(Wartrooper);
                if (comp?.Ability != null && Wartrooper.CurJob?.ability == comp.Ability && !IsModulePowered(module))
                    Wartrooper.jobs.EndCurrentJob(Verse.AI.JobCondition.InterruptForced);
            }
        }

        public IEnumerable<Ability> ActiveModuleAbilities()
        {
            foreach (Thing module in InstalledModules)
            {
                CompWartrooperModuleAbility comp = module.TryGetComp<CompWartrooperModuleAbility>();
                if (comp?.Ability == null || !IsModulePowered(module)) continue;
                comp.Bind(Wartrooper);
                yield return comp.Ability;
            }
        }

        private void RefreshAfterMutation(Thing module)
        {
            module?.TryGetComp<CompWartrooperModuleAbility>()?.Bind(IsInstalled(module) ? Wartrooper : null);
            RebindModuleAbilities();
            RefreshModuleEffects();
            Wartrooper?.Drawer?.renderer?.SetAllGraphicsDirty();
        }

        private void CancelModuleCast(Thing module)
        {
            CompWartrooperModuleAbility comp = module?.TryGetComp<CompWartrooperModuleAbility>();
            if (comp?.Ability == null) return;
            if (Wartrooper.CurJob?.ability == comp.Ability) Wartrooper.jobs.EndCurrentJob(Verse.AI.JobCondition.InterruptForced);
            if (Find.Targeter?.IsTargeting == true) Find.Targeter.StopTargeting();
            comp.Bind(null);
        }

        public override string CompInspectStringExtra()
        {
            return string.Join("\n", new[]
            {
                "WT_InspectSlot".Translate(WartrooperText.Category(WartrooperAddonCategory.Head), ModuleLabel(InstalledHead)).ToString(),
                "WT_InspectSlot".Translate(WartrooperText.Category(WartrooperAddonCategory.Shoulder), ModuleLabel(InstalledShoulder)).ToString(),
                "WT_InspectSlot".Translate(WartrooperText.Category(WartrooperAddonCategory.Weapon), ModuleLabel(InstalledWeapon)).ToString(),
                "WT_InspectSlot".Translate(WartrooperText.Category(WartrooperAddonCategory.Offhand), ModuleLabel(InstalledOffhand)).ToString(),
                "WT_InspectSlot".Translate(WartrooperText.Category(WartrooperAddonCategory.Utility), ModuleLabel(InstalledUtility)).ToString(),
                "WT_InspectSlot".Translate(WartrooperText.Category(WartrooperAddonCategory.Power), ModuleLabel(InstalledPower)).ToString(),
                (RawAddonPower == AvailableAddonPower ? "WT_InspectPower".Translate(RequiredAddonPower, AvailableAddonPower) :
                    "WT_InspectPowerCapped".Translate(RequiredAddonPower, AvailableAddonPower, RawAddonPower)).ToString()
            });
        }

        private string ModuleLabel(Thing module)
        {
            if (module == null) return "WT_None".Translate();
            WartrooperAddonExtension extension = Extension(module);
            if (!IsMountValid(module)) return "WT_ModuleMountDamaged".Translate(module.LabelCap);
            if ((extension?.powerDraw ?? 0) > 0) return (IsModulePowered(module) ? "WT_ModulePowered" : "WT_ModuleUnpowered").Translate(module.LabelCap);
            return "WT_ModulePassive".Translate(module.LabelCap);
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            if (!Prefs.DevMode || Wartrooper.Faction != Faction.OfPlayer || !Wartrooper.Spawned) yield break;
            foreach (WartrooperAddonCategory category in AllCategories)
            {
                WartrooperAddonCategory captured = category;
                yield return RemoveCommand(category.ToString(), () => TryRemove(captured, out _),
                    (out string reason) => CanRemove(captured, out reason));
                foreach (ThingDef def in DevelopmentDefs(category)) yield return InstallCommand(def, category);
            }
        }

        private delegate bool RemoveEligibility(out string reason);
        private Command_Action RemoveCommand(string label, Action action, RemoveEligibility eligibility)
        {
            var command = new Command_Action { defaultLabel = "DEV: Remove " + label, defaultDesc = "Remove the exact installed Wartrooper addon through the physical loadout API.", icon = TexCommand.Install, action = action };
            if (!eligibility(out string reason)) command.Disable(reason);
            return command;
        }

        private Command_Action InstallCommand(ThingDef def, WartrooperAddonCategory category)
        {
            var command = new Command_Action
            {
                defaultLabel = "DEV: Install " + def.label,
                defaultDesc = "Create one development item and install it through the physical loadout API.",
                icon = TexCommand.Install,
                action = () =>
                {
                    Thing item = ThingMaker.MakeThing(def);
                    if (TryInstall(category, item)) return;
                    if (!item.Destroyed) item.Destroy();
                    Messages.Message(category + " could not be installed.", Wartrooper, MessageTypeDefOf.RejectInput, false);
                }
            };
            if (Installed(category) != null) command.Disable(category + " slot is occupied.");
            return command;
        }

        private IEnumerable<ThingDef> DevelopmentDefs(WartrooperAddonCategory category)
        {
            switch (category)
            {
                case WartrooperAddonCategory.Weapon: return Props.developmentWeapons;
                case WartrooperAddonCategory.Utility: return Props.developmentUtilities;
                case WartrooperAddonCategory.Power: return Props.developmentPowerSources;
                case WartrooperAddonCategory.Head: return Props.developmentHeads;
                case WartrooperAddonCategory.Shoulder: return Props.developmentShoulders;
                case WartrooperAddonCategory.Offhand: return Props.developmentOffhands;
                default: return Enumerable.Empty<ThingDef>();
            }
        }

        private int Capacity(WartrooperAddonCategory category)
        {
            switch (category)
            {
                case WartrooperAddonCategory.Weapon: return Props.weaponCapacity;
                case WartrooperAddonCategory.Utility: return Props.utilityCapacity;
                case WartrooperAddonCategory.Power: return Props.powerCapacity;
                case WartrooperAddonCategory.Head: return Props.headCapacity;
                case WartrooperAddonCategory.Shoulder: return Props.shoulderCapacity;
                case WartrooperAddonCategory.Offhand: return Props.offhandCapacity;
                default: return 0;
            }
        }

        private ThingOwner<Thing> OwnerFor(WartrooperAddonCategory category)
        {
            switch (category)
            {
                case WartrooperAddonCategory.Utility: return utilities;
                case WartrooperAddonCategory.Power: return powerSources;
                case WartrooperAddonCategory.Head: return heads;
                case WartrooperAddonCategory.Shoulder: return shoulders;
                case WartrooperAddonCategory.Offhand: return offhands;
                default: return null;
            }
        }

        private IEnumerable<ThingOwner<Thing>> ContainedOwners()
        {
            yield return utilities;
            yield return powerSources;
            yield return heads;
            yield return shoulders;
            yield return offhands;
        }

        private static Thing First(ThingOwner<Thing> owner) => owner != null && owner.Count > 0 ? owner[0] : null;
        public static WartrooperAddonExtension Extension(Thing item) => item?.def?.GetModExtension<WartrooperAddonExtension>();
        public static readonly WartrooperAddonCategory[] AllCategories =
        {
            WartrooperAddonCategory.Weapon, WartrooperAddonCategory.Utility, WartrooperAddonCategory.Power,
            WartrooperAddonCategory.Head, WartrooperAddonCategory.Shoulder, WartrooperAddonCategory.Offhand
        };

        private sealed class Projection
        {
            internal readonly HediffDef Def;
            internal readonly BodyPartRecord Part;
            internal Projection(HediffDef def, BodyPartRecord part) { Def = def; Part = part; }
            internal bool Matches(Hediff hediff) => hediff.def == Def && ReferenceEquals(hediff.Part, Part);
        }
    }

    [HarmonyPatch(typeof(Pawn_HealthTracker), "MakeDowned")]
    internal static class Patch_PawnHealthTracker_MakeDowned_WartrooperWeapon
    {
        private static void Prefix(Pawn ___pawn, ref ThingWithComps __state)
        {
            if (___pawn is WartrooperPawn wartrooper) __state = wartrooper.Loadout?.InstalledWeapon;
        }

        private static void Postfix(Pawn ___pawn, ThingWithComps __state)
        {
            if (___pawn is WartrooperPawn wartrooper && __state != null && !ReferenceEquals(wartrooper.Loadout?.InstalledWeapon, __state))
                wartrooper.Loadout?.RememberDroppedWeapon(__state);
            if (___pawn?.holdingOwner?.Owner is CompPilotableWartrooper cockpit && ReferenceEquals(cockpit.Pilot, ___pawn))
                cockpit.EmergencyEject();
        }
    }
}
