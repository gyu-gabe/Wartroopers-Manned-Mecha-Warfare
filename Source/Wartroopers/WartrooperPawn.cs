using Verse;
using UnityEngine;

namespace Wartroopers
{
    // Map/world ThingOwner traversal already visits every IThingHolder comp on a
    // ThingWithComps. Adding the same comps in Pawn.GetChildHolders visits the
    // contained pilot twice in MapPawns and the ColonistBar.
    public sealed partial class WartrooperPawn : Pawn
    {
        public CompPilotableWartrooper Cockpit => GetComp<CompPilotableWartrooper>();
        public CompWartrooperLoadout Loadout => GetComp<CompWartrooperLoadout>();
        public CompWartrooperRecovery Recovery => GetComp<CompWartrooperRecovery>();
        public CompWartrooperHacking Hacking => GetComp<CompWartrooperHacking>();
        public CompWartrooperService Service => GetComp<CompWartrooperService>();
        public CompWartrooperLivery Livery => GetComp<CompWartrooperLivery>();
        public override void Kill(DamageInfo? dinfo, Hediff exactCulprit = null)
        {
            Cockpit?.EmergencyEject();
            Loadout?.PrepareForWartrooperDestruction();
            base.Kill(dinfo, exactCulprit);
        }
        public override void Destroy(DestroyMode mode = DestroyMode.Vanish)
        {
            Cockpit?.EmergencyEject();
            Loadout?.PrepareForWartrooperDestruction();
            base.Destroy(mode);
        }
        public override void ExitMap(bool allowedToJoinOrCreateCaravan, Rot4 exitDir)
        {
            base.ExitMap(allowedToJoinOrCreateCaravan, exitDir);
            Pawn pilot = Cockpit?.Pilot;
            if (Find.WorldPawns.Contains(this) && pilot?.Faction == RimWorld.Faction.OfPlayer &&
                pilot.RaceProps.Humanlike && !pilot.IsPrisoner && !pilot.IsSlave)
                Find.WorldPawns.ForcefullyKeptPawns.Add(this);
            Cockpit?.Notify_ExitedMap();
        }
        public override void DrawGUIOverlay()
        {
            base.DrawGUIOverlay();
            if (!Spawned || Map.fogGrid.IsFogged(Position)) return;
            Vector2 position = GenMapUI.LabelDrawPosFor(this, -0.6f);
            GenMapUI.DrawThingLabel(position, LabelShort, GenMapUI.DefaultThingLabelColor);
        }
    }
}
