using RimWorld;
using Verse;

namespace Wartroopers
{
    // The vanilla Ability object, tracker, cooldown and effect remain owned by
    // the Wartrooper Pawn. This subclass adds only Wartrooper's operator invariant.
    public sealed class Ability_WartrooperOverdrive : Ability
    {
        public Ability_WartrooperOverdrive() { }
        public Ability_WartrooperOverdrive(Pawn pawn) : base(pawn) { }
        public Ability_WartrooperOverdrive(Pawn pawn, AbilityDef def) : base(pawn, def) { }
        public Ability_WartrooperOverdrive(Pawn pawn, Precept sourcePrecept, AbilityDef def)
            : base(pawn, sourcePrecept, def) { }

        public override AcceptanceReport CanCast
        {
            get
            {
                AcceptanceReport vanilla = base.CanCast;
                if (!vanilla.Accepted) return vanilla;
                if (!WartrooperIdentity.TryGet(pawn, out WartrooperPawn wartrooper) || wartrooper.Cockpit?.CanExecuteActions != true)
                    return "WT_IntrinsicAbilityUnavailable".Translate();
                return true;
            }
        }
    }
}
