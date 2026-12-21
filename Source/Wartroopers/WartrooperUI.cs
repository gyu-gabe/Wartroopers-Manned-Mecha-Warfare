using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace Wartroopers
{
    public enum WartrooperOperationalState
    {
        Unpiloted,
        Operational,
        Drafted,
        HostileOperational,
        Disabled,
        Downed,
        Destroyed
    }

    public enum WartrooperUtilityState { None, Powered, Unpowered }

    // All presentation data is derived from the live chassis and its exact
    // owners. The tab never caches, copies or serializes pilot/loadout state.
    public sealed class WartrooperUiSnapshot
    {
        public WartrooperPawn Wartrooper { get; }
        public Pawn Pilot { get; }
        public Pawn PilotForInspection => Pilot;
        public ThingWithComps Weapon { get; }
        public Thing Head { get; }
        public Thing Shoulder { get; }
        public Thing Offhand { get; }
        public Thing Utility { get; }
        public Thing Power { get; }
        public int AvailablePower { get; }
        public int RawPower { get; }
        public int RequiredPower { get; }
        public WartrooperUtilityState UtilityState { get; }
        public WartrooperOperationalState OperationalState { get; }
        public float Integrity { get; }
        public float WartrooperMoving { get; }
        public float WartrooperManipulation { get; }
        public float WartrooperSight { get; }
        public float PilotHealth { get; }
        public float PilotConsciousness { get; }
        public float PilotBleedRate { get; }
        public int ShootingLevel { get; }
        public int MeleeLevel { get; }
        public int WartrooperAbilityCount { get; }
        public int PilotAbilityCount { get; }
        public bool IsReadOnly { get; }
        public bool CanRename { get; }
        public bool CanDisembark { get; }
        public bool CanInspectPilot => Pilot != null;
        public bool IsRecoverable { get; }
        public bool IsHackable { get; }
        public bool IsDocked { get; }
        public bool NeedsRepair { get; }
        public bool NeedsReconstruction { get; }
        public string PendingService { get; }
        public string ActiveService { get; }
        public float HackProgress { get; }

        private WartrooperUiSnapshot(WartrooperPawn wartrooper)
        {
            Wartrooper = wartrooper;
            Pilot = wartrooper?.Cockpit?.Pilot;
            CompWartrooperLoadout loadout = wartrooper?.Loadout;
            Weapon = loadout?.InstalledWeapon;
            Head = loadout?.InstalledHead;
            Shoulder = loadout?.InstalledShoulder;
            Offhand = loadout?.InstalledOffhand;
            Utility = loadout?.InstalledUtility;
            Power = loadout?.InstalledPower;
            AvailablePower = loadout?.AvailableAddonPower ?? 0;
            RawPower = loadout?.RawAddonPower ?? 0;
            RequiredPower = loadout?.RequiredAddonPower ?? 0;
            UtilityState = Utility == null ? WartrooperUtilityState.None :
                loadout.IsUtilityPowered ? WartrooperUtilityState.Powered : WartrooperUtilityState.Unpowered;
            OperationalState = ResolveOperationalState(wartrooper);
            Integrity = wartrooper?.health?.summaryHealth?.SummaryHealthPercent ?? 0f;
            WartrooperMoving = Capacity(wartrooper, PawnCapacityDefOf.Moving);
            WartrooperManipulation = Capacity(wartrooper, PawnCapacityDefOf.Manipulation);
            WartrooperSight = Capacity(wartrooper, PawnCapacityDefOf.Sight);
            PilotHealth = Pilot?.health?.summaryHealth?.SummaryHealthPercent ?? 0f;
            PilotConsciousness = Capacity(Pilot, PawnCapacityDefOf.Consciousness);
            PilotBleedRate = Pilot?.health?.hediffSet?.BleedRateTotal ?? 0f;
            ShootingLevel = SkillLevel(Pilot, SkillDefOf.Shooting);
            MeleeLevel = SkillLevel(Pilot, SkillDefOf.Melee);
            WartrooperAbilityCount = (wartrooper?.abilities?.AllAbilitiesForReading.Count() ?? 0) +
                (loadout?.ActiveModuleAbilities().Count() ?? 0);
            PilotAbilityCount = Pilot?.abilities?.AllAbilitiesForReading.Count() ?? 0;
            IsReadOnly = wartrooper?.Faction != Faction.OfPlayer;
            CanRename = wartrooper != null && !wartrooper.Destroyed && wartrooper.Faction == Faction.OfPlayer;
            CanDisembark = wartrooper?.Spawned == true && wartrooper.Faction == Faction.OfPlayer && Pilot != null;
            IsRecoverable = wartrooper?.Recovery?.IsRecoverablyDisabled == true;
            IsHackable = wartrooper?.Hacking?.IsHackableDisabledChassis == true;
            IsDocked = DockingBayUtility.IsDocked(wartrooper);
            NeedsRepair = WartrooperRepairUtility.NextRepairableInjury(wartrooper) != null;
            NeedsReconstruction = WartrooperRepairUtility.NextReconstructablePart(wartrooper) != null;
            PendingService = wartrooper?.Service?.PendingLabel;
            ActiveService = wartrooper?.Service?.ActiveWorker?.LabelShortCap;
            HackProgress = wartrooper?.Hacking?.ProgressFraction ?? 0f;
        }

        public static WartrooperUiSnapshot From(WartrooperPawn wartrooper) => new WartrooperUiSnapshot(wartrooper);

        private static int SkillLevel(Pawn pawn, SkillDef skill) => pawn?.skills?.GetSkill(skill)?.Level ?? -1;
        private static float Capacity(Pawn pawn, PawnCapacityDef capacity) =>
            pawn?.health?.capacities?.GetLevel(capacity) ?? 0f;

        private static WartrooperOperationalState ResolveOperationalState(WartrooperPawn wartrooper)
        {
            if (wartrooper == null || wartrooper.Destroyed || wartrooper.Dead) return WartrooperOperationalState.Destroyed;
            if (wartrooper.Recovery?.IsRecoverablyDisabled == true) return WartrooperOperationalState.Disabled;
            if (wartrooper.Downed) return WartrooperOperationalState.Downed;
            if (wartrooper.Cockpit?.HasPilot != true) return WartrooperOperationalState.Unpiloted;
            if (wartrooper.Cockpit.CanUseHostileCombatAI) return WartrooperOperationalState.HostileOperational;
            if (wartrooper.Drafted) return WartrooperOperationalState.Drafted;
            return WartrooperOperationalState.Operational;
        }
    }

    public static class WartrooperUiActions
    {
        public static bool IsValidName(string value)
        {
            string name = value?.Trim();
            return !name.NullOrEmpty() && name.Length <= 28 && CharacterCardUtility.ValidNameRegex.IsMatch(name);
        }

        public static bool TryRename(WartrooperPawn wartrooper, string value)
        {
            if (wartrooper == null || wartrooper.Destroyed || wartrooper.Faction != Faction.OfPlayer) return false;
            string name = value?.Trim();
            if (!IsValidName(name)) return false;
            wartrooper.Name = new NameSingle(name);
            return wartrooper.Name.ToStringFull == name;
        }
    }

    public sealed class Dialog_RenameWartrooper : Dialog_Rename<Dialog_RenameWartrooper.Target>
    {
        public sealed class Target : IRenameable
        {
            private readonly WartrooperPawn wartrooper;
            public Target(WartrooperPawn wartrooper) { this.wartrooper = wartrooper; }
            public string RenamableLabel { get => wartrooper.Name?.ToStringFull ?? wartrooper.LabelShort; set => WartrooperUiActions.TryRename(wartrooper, value); }
            public string BaseLabel => wartrooper.def.LabelCap;
            public string InspectLabel => wartrooper.LabelCap;
        }

        public Dialog_RenameWartrooper(WartrooperPawn wartrooper) : base(new Target(wartrooper)) { }

        protected override AcceptanceReport NameIsValid(string name) =>
            WartrooperUiActions.IsValidName(name) ? true : "NameIsInvalid".Translate();
    }

    public enum WartrooperInfoPage { Bio, Health, Gear }

    public sealed class Dialog_WartrooperPawnInfo : Window
    {
        private readonly Pawn pawn;
        private readonly bool characterAvailable;
        private WartrooperInfoPage page;
        private Vector2 gearScroll;

        public override Vector2 InitialSize => new Vector2(690f, 570f);

        public Dialog_WartrooperPawnInfo(Pawn pawn, bool characterAvailable,
            WartrooperInfoPage initialPage = WartrooperInfoPage.Bio)
        {
            this.pawn = pawn;
            this.characterAvailable = characterAvailable && pawn?.story != null;
            page = this.characterAvailable ? initialPage : WartrooperInfoPage.Health;
            doCloseX = true;
            closeOnClickedOutside = true;
            absorbInputAroundWindow = false;
        }

        protected override void SetInitialSizeAndPosition()
        {
            base.SetInitialSizeAndPosition();
            windowRect = WartrooperPopupPlacement.Beside(ITab_WartrooperVisual.CurrentScreenRect(), windowRect.size,
                UI.screenWidth, UI.screenHeight, 620f);
        }

        public bool SupportsPage(WartrooperInfoPage requested) =>
            requested == WartrooperInfoPage.Health || characterAvailable;

        public void ShowPage(WartrooperInfoPage requested)
        {
            if (SupportsPage(requested)) page = requested;
        }

        public override void DoWindowContents(Rect inRect)
        {
            if (pawn == null || pawn.Destroyed)
            {
                Widgets.Label(inRect, "WT_InformationUnavailable".Translate());
                return;
            }

            ClippedHeader(new Rect(0f, 0f, inRect.width, 32f), pawn.LabelCap);
            float x = 0f;
            if (characterAvailable)
            {
                if (Widgets.ButtonText(new Rect(x, 38f, 130f, 28f), "TabCharacter".Translate()))
                    ShowPage(WartrooperInfoPage.Bio);
                x += 136f;
            }
            if (Widgets.ButtonText(new Rect(x, 38f, 130f, 28f), "TabHealth".Translate()))
                ShowPage(WartrooperInfoPage.Health);
            x += 136f;
            if (characterAvailable && Widgets.ButtonText(new Rect(x, 38f, 170f, 28f), "WT_GearInventory".Translate()))
                ShowPage(WartrooperInfoPage.Gear);

            Rect content = new Rect(0f, 76f, inRect.width, inRect.height - 76f);
            if (page == WartrooperInfoPage.Health)
                HealthCardUtility.DrawPawnHealthCard(content, pawn, false, HealthCardUtility.ShowBloodLoss(pawn), pawn);
            else if (page == WartrooperInfoPage.Bio)
                CharacterCardUtility.DrawCharacterCard(content, pawn, showName: false);
            else
                DrawGear(content);
        }

        private void DrawGear(Rect content)
        {
            // The pilot stays in its real cockpit owner. This is an inspection
            // of the exact live trackers, without selecting or spawning it.
            List<Thing> equipment = pawn.equipment?.AllEquipmentListForReading?.Cast<Thing>().ToList() ?? new List<Thing>();
            List<Thing> apparel = pawn.apparel?.WornApparel?.Cast<Thing>().ToList() ?? new List<Thing>();
            List<Thing> inventory = pawn.inventory?.innerContainer?.Cast<Thing>().ToList() ?? new List<Thing>();
            float rows = equipment.Count + apparel.Count + inventory.Count;
            Rect view = new Rect(0f, 0f, content.width - 18f,
                Mathf.Max(content.height, 200f + rows * 31f));
            Widgets.BeginScrollView(content, ref gearScroll, view);
            float y = 0f;
            DrawGearSection(ref y, view.width, "Equipment".Translate(), equipment);
            DrawGearSection(ref y, view.width, "Apparel".Translate(), apparel);
            DrawGearSection(ref y, view.width, "Inventory".Translate(), inventory);
            Widgets.EndScrollView();
        }

        private static void DrawGearSection(ref float y, float width, string title, List<Thing> things)
        {
            Widgets.ListSeparator(ref y, width, title);
            if (things.Count == 0)
            {
                Widgets.Label(new Rect(12f, y, width - 12f, 27f), "WT_None".Translate());
                y += 31f;
                return;
            }
            foreach (Thing thing in things)
            {
                Rect row = new Rect(0f, y, width, 29f);
                Widgets.DrawHighlightIfMouseover(row);
                Widgets.Label(new Rect(12f, y + 3f, width - 48f, 24f), thing.LabelCap);
                Widgets.InfoCardButton(width - 29f, y + 2f, thing);
                y += 31f;
            }
        }

        private static void ClippedHeader(Rect rect, string value)
        {
            Text.Font = GameFont.Medium;
            Text.WordWrap = false;
            Widgets.Label(rect, value);
            if (Text.CalcSize(value).x > rect.width) TooltipHandler.TipRegion(rect, value);
            Text.WordWrap = true;
            Text.Font = GameFont.Small;
        }
    }
}
