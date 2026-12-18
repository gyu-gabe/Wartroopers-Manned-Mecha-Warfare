using System;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Wartroopers
{
    public sealed class CompProperties_WartrooperModuleAbility : CompProperties
    {
        public AbilityDef ability;
        public CompProperties_WartrooperModuleAbility() { compClass = typeof(CompWartrooperModuleAbility); }
    }

    // The physical module deep-owns the vanilla Ability object. The current
    // installed Wartrooper is only a rebound execution host and is never its owner.
    public sealed class CompWartrooperModuleAbility : ThingComp
    {
        private Ability_WartrooperModule ability;

        public CompProperties_WartrooperModuleAbility Props => (CompProperties_WartrooperModuleAbility)props;
        public Ability_WartrooperModule Ability
        {
            get
            {
                EnsureAbility(InstalledWartrooper());
                return ability;
            }
        }

        public override void PostPostMake()
        {
            base.PostPostMake();
            EnsureAbility(null);
        }

        public override void CompTick()
        {
            base.CompTick();
            // Unbound modules retain their saved timestamp. Binding runs the
            // same vanilla tick before offering a command, clearing expired
            // cooldown state without manufacturing another Ability.
            if (InstalledWartrooper() != null) ability?.AbilityTick();
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Deep.Look(ref ability, "wartrooperModuleAbility");
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                EnsureAbility(InstalledWartrooper());
                Bind(InstalledWartrooper());
            }
        }

        public override void PostDestroy(DestroyMode mode, Map previousMap)
        {
            WartrooperPawn wartrooper = InstalledWartrooper();
            if (wartrooper?.CurJob?.ability == ability)
                wartrooper.jobs.EndCurrentJob(Verse.AI.JobCondition.InterruptForced);
            if (Find.Targeter?.IsTargeting == true && ability?.pawn == wartrooper)
                Find.Targeter.StopTargeting();
            Bind(null);
            base.PostDestroy(mode, previousMap);
        }

        public void Bind(WartrooperPawn wartrooper)
        {
            EnsureAbility(wartrooper);
            bool changedHost = !ReferenceEquals(ability.pawn, wartrooper);
            ability.Module = parent;
            ability.pawn = wartrooper;
            if (ability.verb != null) ability.verb.caster = wartrooper;
            if (wartrooper != null && changedHost) ability.AbilityTick();
        }

        private void EnsureAbility(WartrooperPawn wartrooper)
        {
            if (ability == null)
            {
                if (Props.ability == null) return;
                ability = new Ability_WartrooperModule(wartrooper, Props.ability);
            }
            ability.Module = parent;
        }

        private WartrooperPawn InstalledWartrooper()
        {
            if (parent?.holdingOwner?.Owner is CompWartrooperLoadout loadout &&
                ReferenceEquals(loadout.InstalledUtility, parent)) return loadout.Wartrooper;
            if (parent?.holdingOwner?.Owner is CompWartrooperLoadout.SlotHolder holder &&
                ReferenceEquals(holder.loadout.Installed(holder.category), parent))
                return holder.loadout.Wartrooper;
            return null;
        }
    }

    public sealed class Ability_WartrooperModule : Ability
    {
        public Thing Module;

        public Ability_WartrooperModule() { }
        public Ability_WartrooperModule(Pawn pawn) : base(pawn) { }
        public Ability_WartrooperModule(Pawn pawn, AbilityDef def) : base(pawn, def) { }
        public Ability_WartrooperModule(Pawn pawn, Precept sourcePrecept, AbilityDef def) : base(pawn, sourcePrecept, def) { }

        public override AcceptanceReport CanCast
        {
            get
            {
                AcceptanceReport allowed = WartrooperPilotAbilitySupport.ExecutionAllowed(this);
                if (!allowed.Accepted) return allowed;
                return base.CanCast;
            }
        }

    }

    public static class WartrooperModuleArmorContext
    {
        [ThreadStatic] private static WartrooperPawn wartrooper;
        [ThreadStatic] private static BodyPartRecord part;

        public static bool TryGet(WartrooperPawn candidate, out BodyPartRecord hitPart)
        {
            hitPart = part;
            return candidate != null && ReferenceEquals(candidate, wartrooper) && hitPart != null;
        }

        internal static State Enter(Pawn pawn, BodyPartRecord hitPart)
        {
            State state = new State(wartrooper, part);
            wartrooper = pawn as WartrooperPawn;
            part = wartrooper == null ? null : hitPart;
            return state;
        }

        internal static void Exit(State state)
        {
            wartrooper = state.Wartrooper;
            part = state.Part;
        }

        internal struct State
        {
            internal readonly WartrooperPawn Wartrooper;
            internal readonly BodyPartRecord Part;
            internal State(WartrooperPawn wartrooper, BodyPartRecord part) { Wartrooper = wartrooper; Part = part; }
        }
    }

    // ArmorUtility still performs the one and only random armor roll. This
    // StatPart contributes only while vanilla is evaluating a covered Wartrooper hit.
    public sealed class StatPart_WartrooperModuleArmor : StatPart
    {
        public override void TransformValue(StatRequest req, ref float val)
        {
            if (!(req.Thing is WartrooperPawn wartrooper) ||
                !WartrooperModuleArmorContext.TryGet(wartrooper, out BodyPartRecord part) || wartrooper.Loadout == null)
                return;
            val += WartrooperModuleArmorUtility.Contribution(wartrooper, part, parentStat);
        }

        public override string ExplanationPart(StatRequest req)
        {
            if (!(req.Thing is WartrooperPawn wartrooper) ||
                !WartrooperModuleArmorContext.TryGet(wartrooper, out BodyPartRecord part) || wartrooper.Loadout == null)
                return null;
            float offset = WartrooperModuleArmorUtility.Contribution(wartrooper, part, parentStat);
            return offset == 0f ? null : "WT_ModuleArmorExplanation".Translate(part.Label, offset.ToStringPercent());
        }
    }

    public static class WartrooperModuleArmorUtility
    {
        public static float Contribution(WartrooperPawn wartrooper, BodyPartRecord part, StatDef armorStat)
        {
            if (wartrooper?.Loadout == null || part == null || armorStat == null) return 0f;
            float result = 0f;
            foreach (Thing module in wartrooper.Loadout.InstalledModules)
                if (wartrooper.Loadout.CoversArmorPart(module, part))
                    result += wartrooper.Loadout.ArmorOffset(module, armorStat);
            return result;
        }
    }

    [HarmonyPatch(typeof(ArmorUtility), nameof(ArmorUtility.GetPostArmorDamage))]
    internal static class Patch_ArmorUtility_GetPostArmorDamage_WartrooperModule
    {
        private static void Prefix(Pawn pawn, BodyPartRecord part, out WartrooperModuleArmorContext.State __state) =>
            __state = WartrooperModuleArmorContext.Enter(pawn, part);

        private static Exception Finalizer(Exception __exception, WartrooperModuleArmorContext.State __state)
        {
            WartrooperModuleArmorContext.Exit(__state);
            return __exception;
        }
    }

    internal static class WartrooperWeaponRestriction
    {
        internal static void Apply(Thing thing, Pawn pawn, ref bool result, ref string reason)
        {
            WartrooperAddonExtension extension = thing?.def?.GetModExtension<WartrooperAddonExtension>();
            if (extension?.category == WartrooperAddonCategory.Weapon && !WartrooperIdentity.IsWartrooper(pawn))
            {
                result = false;
                reason = "WT_WartrooperWeaponRequiresChassis".Translate();
            }
            else if (WartrooperIdentity.TryGet(pawn, out WartrooperPawn wartrooper))
            {
                if (thing == null || thing.Destroyed || thing.stackCount != 1 || wartrooper.Dead || wartrooper.Destroyed ||
                    wartrooper.Loadout?.AcceptsDefinition(thing.def, WartrooperAddonCategory.Weapon, out reason) != true)
                {
                    result = false;
                    if (reason == null) reason = "WT_InvalidWartrooperWeapon".Translate();
                }
            }
        }
    }

    [HarmonyPatch(typeof(Pawn_EquipmentTracker), nameof(Pawn_EquipmentTracker.AddEquipment))]
    internal static class Patch_WartrooperEquipment_AuthoritativeGuard
    {
        private static void Prefix(Pawn ___pawn, ThingWithComps newEq)
        {
            bool allowed = true;
            string reason = null;
            WartrooperWeaponRestriction.Apply(newEq, ___pawn, ref allowed, ref reason);
            if (!allowed) throw new InvalidOperationException(reason);
        }
    }

    [HarmonyPatch(typeof(EquipmentUtility), nameof(EquipmentUtility.CanEquip), new[] { typeof(Thing), typeof(Pawn) })]
    internal static class Patch_EquipmentUtility_CanEquipSimple_WartrooperWeapon
    {
        private static void Postfix(Thing thing, Pawn pawn, ref bool __result)
        {
            string reason = null;
            WartrooperWeaponRestriction.Apply(thing, pawn, ref __result, ref reason);
        }
    }

    [HarmonyPatch(typeof(EquipmentUtility), nameof(EquipmentUtility.CanEquip),
        new[] { typeof(Thing), typeof(Pawn), typeof(string), typeof(bool) },
        new[] { ArgumentType.Normal, ArgumentType.Normal, ArgumentType.Ref, ArgumentType.Normal })]
    internal static class Patch_EquipmentUtility_CanEquipReason_WartrooperWeapon
    {
        private static void Postfix(Thing thing, Pawn pawn, ref string cantReason, ref bool __result) =>
            WartrooperWeaponRestriction.Apply(thing, pawn, ref __result, ref cantReason);
    }
}
