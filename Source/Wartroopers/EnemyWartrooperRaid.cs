using System.Collections.Generic;
using System.Linq;
using LudeonTK;
using RimWorld;
using Verse;
using Verse.AI.Group;

namespace Wartroopers
{
    [DefOf]
    public static class WartrooperIncidentDefOf
    {
        public static IncidentDef WT_DevelopmentEnemyWartrooperRaid;

        static WartrooperIncidentDefOf() { DefOfHelper.EnsureInitializedInCtor(typeof(WartrooperIncidentDefOf)); }
    }

    public sealed class IncidentWorker_DevelopmentEnemyWartrooperRaid : IncidentWorker_RaidEnemy
    {
        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            Map map = parms.target as Map;
            if (map == null) return false;

            Faction faction = parms.faction ?? Faction.OfAncientsHostile ?? Find.FactionManager.AllFactions
                .FirstOrDefault(candidate => candidate != null && !candidate.defeated && candidate.HostileTo(Faction.OfPlayer));
            if (faction == null) return false;

            WartrooperPawn wartrooper = (WartrooperPawn)PawnGenerator.GeneratePawn(
                DefDatabase<PawnKindDef>.GetNamed("WT_DebugWartrooper"), faction);
            Pawn pilot = GenerateHumanRaider(faction);
            Pawn infantry = GenerateHumanRaider(faction);
            if (!wartrooper.Cockpit.TryInstallGeneratedPilot(pilot))
                throw new System.InvalidOperationException("WARTROOPERS: generated raid pilot could not enter the Wartrooper.");

            var raiders = new List<Pawn> { infantry, wartrooper };
            parms.faction = faction;
            parms.raidStrategy = RaidStrategyDefOf.ImmediateAttack;
            parms.raidArrivalMode = PawnsArrivalModeDefOf.EdgeWalkIn;
            parms.canTimeoutOrFlee = true;
            parms.canKidnap = false;
            parms.canSteal = false;

            if (!parms.raidArrivalMode.Worker.TryResolveRaidSpawnCenter(parms))
                return false;

            parms.raidArrivalMode.Worker.Arrive(raiders, parms);
            if (raiders.Any(pawn => !pawn.Spawned || pawn.Map != map))
                throw new System.InvalidOperationException("WARTROOPERS: development raid arrival did not spawn every raider.");

            parms.raidStrategy.Worker.MakeLords(parms, raiders);
            if (wartrooper.GetLord() == null || infantry.GetLord() != wartrooper.GetLord())
                throw new System.InvalidOperationException("WARTROOPERS: development raid did not create one shared assault Lord.");
            wartrooper.Cockpit.RememberOperationalLord(wartrooper.GetLord());

            if (parms.sendLetter && !parms.silent)
                SendStandardLetter(parms, raiders);
            return true;
        }

        private static Pawn GenerateHumanRaider(Faction faction)
        {
            Pawn pawn = PawnGenerator.GeneratePawn(new PawnGenerationRequest(
                PawnKindDefOf.Colonist, faction, canGeneratePawnRelations: false,
                mustBeCapableOfViolence: true));
            pawn.relations.ClearAllRelations();
            return pawn;
        }
    }

    public static class EnemyWartrooperRaidDebugActions
    {
        [DebugAction("WARTROOPERS", "Start mixed enemy Wartrooper raid", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void StartMixedEnemyWartrooperRaid()
        {
            IncidentParms parms = StorytellerUtility.DefaultParmsNow(IncidentCategoryDefOf.ThreatBig, Find.CurrentMap);
            parms.forced = true;
            if (!WartrooperIncidentDefOf.WT_DevelopmentEnemyWartrooperRaid.Worker.TryExecute(parms))
                Messages.Message("WARTROOPERS: development Wartrooper raid could not start.", MessageTypeDefOf.RejectInput, false);
        }
    }
}
