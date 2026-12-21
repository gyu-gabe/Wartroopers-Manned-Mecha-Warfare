using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace Wartroopers
{
    public sealed class WartrooperAssemblyExtension : DefModExtension
    {
        public PawnKindDef pawnKind;
    }

    // The ordinary frame consumes the construction cost and work. Only after
    // it has finished spawning do we exchange the completed building for a pawn.
    public sealed class Building_WartrooperAssembly : Building
    {
        private bool assemblyAttempted;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref assemblyAttempted, "wartrooperAssemblyAttempted", false);
        }

        protected override void Tick()
        {
            base.Tick();
            if (Spawned && Faction == Faction.OfPlayer && !assemblyAttempted)
                CompleteAssembly();
        }

        private void CompleteAssembly()
        {
            if (assemblyAttempted || !Spawned || Faction != Faction.OfPlayer) return;
            assemblyAttempted = true;
            Map map = Map;
            IntVec3 cell = Position;
            Rot4 rotation = Rotation;
            Pawn chassis = null;
            try
            {
                PawnKindDef kind = def.GetModExtension<WartrooperAssemblyExtension>()?.pawnKind;
                if (kind == null) throw new InvalidOperationException("Assembly has no pawn kind: " + def.defName);
                chassis = PawnGenerator.GeneratePawn(kind, Faction.OfPlayer);
                if (!(chassis is WartrooperPawn wartrooper) || wartrooper.Loadout.InstalledModules.Any())
                    throw new InvalidOperationException("Assembly must generate an empty Wartrooper: " + kind.defName);

                DeSpawn();
                GenSpawn.Spawn(chassis, cell, map, rotation);
                Destroy(DestroyMode.Vanish);
            }
            catch (Exception exception)
            {
                Log.Error("WARTROOPERS: Failed to complete " + def.defName + ": " + exception);
                // If spawning completed before an exception, the machine is the
                // result. Never restore the paid frame alongside that pawn.
                if (chassis?.Spawned == true)
                {
                    if (!Destroyed) Destroy(DestroyMode.Vanish);
                    return;
                }
                if (chassis != null && !chassis.Destroyed) chassis.Destroy(DestroyMode.Vanish);
                if (!Destroyed && !Spawned) GenSpawn.Spawn(this, cell, map, rotation);
            }
        }

        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (Gizmo gizmo in base.GetGizmos()) yield return gizmo;
            if (Spawned && Faction == Faction.OfPlayer && assemblyAttempted)
                yield return new Command_Action
                {
                    defaultLabel = "WT_RetryAssembly".Translate(),
                    defaultDesc = "WT_RetryAssemblyDesc".Translate(),
                    action = () => { assemblyAttempted = false; CompleteAssembly(); }
                };
        }
    }
}
