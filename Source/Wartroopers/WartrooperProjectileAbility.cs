using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace Wartroopers
{
    public sealed class CompProperties_WartrooperProjectileBurst : CompProperties_AbilityEffect
    {
        public ThingDef projectile;
        public int shots = 1;
        public float hitChance = 1f;
        public bool targetCellOnly;
        public SoundDef sound;

        public CompProperties_WartrooperProjectileBurst() { compClass = typeof(CompAbilityEffect_WartrooperProjectileBurst); }
    }

    // The physical module owns the ability/cooldown. A cast emits native
    // projectiles; RimWorld still resolves interception, damage and armor.
    public sealed class CompAbilityEffect_WartrooperProjectileBurst : CompAbilityEffect
    {
        private new CompProperties_WartrooperProjectileBurst Props => (CompProperties_WartrooperProjectileBurst)props;

        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            base.Apply(target, dest);
            if (!(parent is Ability_WartrooperModule) ||
                !(parent.pawn is WartrooperPawn caster) || !caster.Spawned ||
                !WartrooperPilotAbilitySupport.ExecutionAllowed(parent).Accepted ||
                !target.IsValid || !target.Cell.InBounds(caster.Map) || Props.projectile == null)
                return;
            Map map = caster.Map;
            float accuracy = Props.targetCellOnly ? 1f :
                Mathf.Clamp01(Props.hitChance * Mathf.Pow(
                    Mathf.Clamp01(caster.GetStatValue(DefDatabase<StatDef>.GetNamed("ShootingAccuracyPawn"))),
                    caster.Position.DistanceTo(target.Cell)));
            for (int i = 0; i < Props.shots; i++)
            {
                LocalTargetInfo destination = target;
                ProjectileHitFlags flags = ProjectileHitFlags.IntendedTarget | ProjectileHitFlags.NonTargetWorld |
                    ProjectileHitFlags.NonTargetPawns;
                if (Props.targetCellOnly)
                {
                    destination = new LocalTargetInfo(target.Cell);
                    flags = ProjectileHitFlags.None;
                }
                else if (!Rand.Chance(accuracy))
                {
                    var nearby = GenRadial.RadialCellsAround(target.Cell, 1.5f, false)
                        .Where(cell => cell.InBounds(map) && cell != caster.Position).ToList();
                    if (nearby.Count == 0) continue;
                    destination = new LocalTargetInfo(nearby[Rand.Range(0, nearby.Count)]);
                    flags = ProjectileHitFlags.NonTargetWorld | ProjectileHitFlags.NonTargetPawns;
                }
                if (GenSpawn.Spawn(Props.projectile, caster.Position, map) is Projectile projectile)
                    projectile.Launch(caster, caster.DrawPos, destination, target, flags, false, null, null);
            }
            Props.sound?.PlayOneShot(new TargetInfo(caster.Position, map));
        }
    }
}
