namespace Wartroopers
{
    // Pure eligibility policy; ownership changes remain in the game-facing component.
    public static class PilotRules
    {
        public static bool CanBoard(bool occupied, bool wartrooperReady, bool pilotReady,
            bool sameFaction, bool sameMap, bool alreadyOwned, bool adjacent)
            => !occupied && wartrooperReady && pilotReady && sameFaction && sameMap && !alreadyOwned && adjacent;

        public static bool CanOperate(bool hasPilot, bool wartrooperReady, bool pilotReady, bool sameFaction)
            => hasPilot && wartrooperReady && pilotReady && sameFaction;

        public static bool CanExecuteActions(bool canOperate, bool serviceLocked, bool stunned)
            => canOperate && !serviceLocked && !stunned;
    }
}
