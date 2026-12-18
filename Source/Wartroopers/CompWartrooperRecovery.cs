using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace Wartroopers
{
    public sealed class CompProperties_WartrooperRecovery : CompProperties
    {
        public CompProperties_WartrooperRecovery() { compClass = typeof(CompWartrooperRecovery); }
    }

    // This component proves the disabled-chassis lifecycle. It deliberately has
    // no repair cost or persistent recovery flag: the real Pawn health state is
    // authoritative, and the command is available in development mode only.
    public sealed class CompWartrooperRecovery : ThingComp
    {
        public WartrooperPawn Wartrooper => (WartrooperPawn)parent;

        public bool IsRecoverablyDisabled =>
            Wartrooper.Spawned && Wartrooper.Downed && !Wartrooper.Dead && !Wartrooper.Destroyed &&
            Wartrooper.Cockpit != null && !Wartrooper.Cockpit.HasPilot;

        public bool CanRecover => IsRecoverablyDisabled;

        public bool TryRecover()
        {
            if (!CanRecover) return false;

            Wartrooper.Cockpit.StopWartrooper();

            // This development recovery path may clear ordinary damage but it
            // never reconstructs destroyed mechanical structure. The service
            // milestone owns material-based part reconstruction.
            var partOrder = Wartrooper.RaceProps.body.AllParts;
            if (Wartrooper.Downed)
            {
                List<Hediff_Injury> injuries = Wartrooper.health.hediffSet.hediffs
                    .OfType<Hediff_Injury>()
                    .OrderByDescending(injury => injury.Severity)
                    .ThenBy(injury => injury.Part == null ? int.MaxValue : partOrder.IndexOf(injury.Part))
                    .ToList();
                foreach (Hediff_Injury injury in injuries)
                {
                    Wartrooper.health.RemoveHediff(injury);
                    if (!Wartrooper.Downed) break;
                }
            }

            Wartrooper.Loadout?.TryReclaimRememberedWeapon();
            Wartrooper.Cockpit.StopWartrooper();
            return !Wartrooper.Downed && !Wartrooper.Dead && !Wartrooper.Destroyed;
        }

        public override string CompInspectStringExtra()
        {
            return IsRecoverablyDisabled ? "WT_DisabledRecoverable".Translate() : null;
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            if (!Prefs.DevMode || Wartrooper.Faction != Faction.OfPlayer || Wartrooper.Dead || Wartrooper.Destroyed)
                yield break;

            yield return new Command_Action
            {
                defaultLabel = "DEV: Damage Wartrooper part",
                defaultDesc = "Apply deterministic non-propagating damage to one exact Wartrooper mechanical body part.",
                icon = TexCommand.Attack,
                action = () => Find.WindowStack.Add(new FloatMenu(WartrooperDamageRules.DevelopmentTargets(Wartrooper)
                    .Where(part => !Wartrooper.health.hediffSet.PartIsMissing(part))
                    .Select(part => new FloatMenuOption(part.LabelCap, () =>
                        WartrooperDamageRules.ApplyDeterministicDamage(Wartrooper, part, part.def.GetMaxHealth(Wartrooper) + 1f)))
                    .ToList()))
            };

            if (!IsRecoverablyDisabled) yield break;

            yield return new Command_Action
            {
                defaultLabel = "DEV: Recover disabled chassis",
                defaultDesc = "Development-only lifecycle proof. Repairs only enough damage to restore mobility; no final repair economy is implemented.",
                icon = TexCommand.Install,
                action = () =>
                {
                    if (TryRecover())
                        Messages.Message("WT_RecoveryComplete".Translate(), Wartrooper, MessageTypeDefOf.PositiveEvent, false);
                    else
                        Messages.Message("WT_RecoveryUnavailable".Translate(), Wartrooper, MessageTypeDefOf.RejectInput, false);
                }
            };
        }
    }
}
