using Verse;

namespace Wartroopers
{
    // The cockpit comp is the explicit machine marker. The subclass retains
    // lifecycle overrides; consumers identify machines through this contract.
    public static class WartrooperIdentity
    {
        public static CompPilotableWartrooper Cockpit(Pawn pawn) => pawn?.GetComp<CompPilotableWartrooper>();
        public static bool IsWartrooper(Pawn pawn) => Cockpit(pawn) != null;
        public static bool TryGet(Pawn pawn, out WartrooperPawn wartrooper)
        {
            wartrooper = Cockpit(pawn)?.Wartrooper as WartrooperPawn;
            return wartrooper != null;
        }
        public static bool IsContainedPilot(Pawn pawn) => pawn != null && !pawn.Spawned &&
            pawn.holdingOwner?.Owner is CompPilotableWartrooper cockpit && ReferenceEquals(cockpit.Pilot, pawn);
    }
}
