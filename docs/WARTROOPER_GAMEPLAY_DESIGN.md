# Wartroopers — Production Gameplay Design (T0–T2)

Status: agreed conceptual scope and initial tuning baseline, recorded after the December 2026 design discussions. This is a design specification, not a claim that production content or faction integration is implemented. Values below are starting values for playtesting, not immutable final balance. A dash or "TBD" denotes a detail not recovered/settled; do not silently fill it with a debug value or treat it as approved. Later explicit decisions override earlier concept drafts. The technical contracts in [ARCHITECTURE.md](ARCHITECTURE.md), [WARTROOPER_MODULES.md](WARTROOPER_MODULES.md), [WARTROOPER_DAMAGE_MODEL.md](WARTROOPER_DAMAGE_MODEL.md) and [WARTROOPER_SERVICE.md](WARTROOPER_SERVICE.md) remain authoritative for the current implementation.

## 1. Identity and intended campaign

- Official title: **WARTROOPERS: Manned Mecha Warfare**. Machine name: Wartrooper (WT). No Zenith Frame or Rimward universe, characters, chassis names, factions, or lore are carried into this mod.
- Standalone original RimWorld content: humanoid, pilot-operated combat machines. The goal is a planet where manned mecha warfare is normal, including on the enemy side. Conventional infantry, armor, powered armor, and anti-mecha weapons remain relevant.
- Private balance heuristic: Marine Armor < Warcasket < Wartrooper (general investment/combat potential, not an unconditional win in every matchup). Warcaskets and Rimsenal are internal cost, armor, and mobility references only. Do not advertise those comparisons or require those content mods. Support coexisting with Warcaskets, Warwalkers, other faction/content mods and vanilla.
- A Wartrooper is deliberately very expensive, but a recovered chassis can let a resource-poor colony begin mechanized warfare sooner and gradually build or replace its equipment.
- Harmony is the core runtime dependency. No DLC materials or prerequisite DLC research, including bioferrite. DLC-specific pilot abilities may work when installed, via existing optional bridges; T2 Psycast must have useful Core-only functionality.
- First full gameplay build is T0–T2. T3 is deferred until playtesting demonstrates the gameplay is fun. Later T3 machines are rare, noncraftable, world-discovered personalized variants with unusually effective specialized equipment; their events, rewards, appearances, exact stats, and content are not part of this milestone.

## 2. Chassis progression and economy

Research unlocks an Industrial Legacy platform, followed by Spacer T1 branches and more focused Spacer T2 alternatives. T0 is the foundational technology, not a disposable upgrade ingredient. Research dedicated to standalone parts and weapons complements chassis/standard-kit research. A player can manufacture a **bare chassis** and has to make, recover, or acquire and physically install each module separately. No free reactor, gun, armor kit, or other module may be regenerated on spawn/repair/load. Standard kits are recommended equipment and generated loadouts for NPCs, not mandatory equipment bundled with player-manufactured chassis.

### Chassis-only recipes (units)

S = Steel; P = Plasteel; U = Uranium; C = Component; A = Advanced Component; G = Gold; Si = Silver; J = Jade. Unlisted vanilla materials cost zero. No special invented crafting resources. The specialization-specific recipe table replaces the old uniform-per-tier recipe rule; Balanced is the reference anchor. Resource scarcity should encourage players to consider a different specialization without requiring DLC or a rare bespoke metal.

**Material progression (revised):** T0 recipes use only steel and industrial components, including all weapons, modules, the fabrication bench and docking bay. T1 adds uranium, plasteel and advanced components. A T1 Heavy Sniper chassis and its entire recommended kit use uranium as their sole direct spacer structural metal; Fast Melee uses plasteel instead; Balanced deliberately mixes both across the chassis and kit. Standalone armaments follow their own role: mass/armor/impact favor uranium, agility/precision/light structures favor plasteel. T2 extends that same material logic, allowing gold/silver in advanced control/electronic systems and jade in the psychic specialization; heavy and melee designs may combine metals where the design warrants it. These rules concern direct recipe ingredients, not the indirect resources used to craft vanilla advanced components. Recovered or purchased equipment remains installable irrespective of production tier.

Use approximate vanilla ingredient market values (steel 1.9, uranium 6, plasteel 9, component 32, silver 1 and gold 10) as a starting point for replacements, with rounded amounts and appropriate material types. The replacement of the Legacy's 40 uranium by 8 components is specifically agreed (240 versus 256 silver-equivalent). No guarantee of equal acquisition difficulty; the scarcity change is intentional. Do not use price-equivalence to erase genuine role/material differences.

| Tier | Chassis role | S | P | U | C | A | G | Si | J |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|
| T0 Industrial | Legacy | 600 | 0 | 0 | 28 | 0 | 0 | 0 | 0 |
| T1 Spacer | Balanced | 650 | 120 | 160 | 24 | 4 | 0 | 0 | 0 |
| T1 Spacer | Fast Melee | 500 | 230 | 0 | 35 | 4 | 0 | 0 | 0 |
| T1 Spacer | Heavy Sniper | 800 | 0 | 300 | 26 | 4 | 0 | 0 | 0 |
| T2 Spacer | Balanced | 1000 | 300 | 400 | 36 | 12 | 0 | 0 | 0 |
| T2 Spacer | Melee | 1000 | 400 | 220 | 40 | 10 | 0 | 350 | 0 |
| T2 Spacer | Fast | 600 | 650 | 0 | 36 | 10 | 0 | 300 | 0 |
| T2 Spacer | Heavy | 1500 | 200 | 600 | 32 | 6 | 0 | 0 | 0 |
| T2 Spacer | Sniper | 900 | 400 | 80 | 28 | 14 | 100 | 0 | 0 |
| T2 Spacer | Psycast | 750 | 350 | 0 | 28 | 14 | 80 | 0 | 300 |

The 600 S / 28 C Legacy baseline intentionally replaces the rejected 300 S / 12 C proposal and the interim 600 S / 40 U / 20 C recipe. The complete recommended Legacy (chassis plus six separately fabricated standard modules) costs 1295 S / 51 C, excluding buildings. Preserve the above material progression. Research names and initial costs are below; fabrication work, skill requirements and economy of recovery still need implementation tuning. Do not collapse the recipes into a uniform tier cost.

### Research graph (initial costs)

| Research | Prerequisite path | Points | Unlocks |
|---|---|---:|---|
| Industrial Wartroopers | Machining | 1800 | Legacy and standard T0 kit |
| Industrial Armaments | Industrial Wartroopers | 800 | Additional T0 weapons and standalone modules |
| Spacer Wartroopers I | Fabrication + Industrial Wartroopers | 3200 | Three T1 chassis and standard kits |
| Specialized Armaments | Spacer Wartroopers I | 2000 | Additional T1 weapons and standalone modules |
| Spacer Wartroopers II | Spacer Wartroopers I | 6000 | Six T2 chassis and standard kits |
| Advanced Armaments | Spacer Wartroopers II | 3000 | Additional T2 weapons and standalone modules |

The research graph is a proposed implementation of the agreed tier/armament split. Preserve Machining → Industrial Wartroopers and Fabrication → Spacer Wartroopers I → Spacer Wartroopers II; Industrial as a prerequisite for Spacer I expresses the agreed foundational Legacy technology. The armament branches follow their respective chassis tier. No DLC research requirements, no T3 project. Standard role weapons are unlocked with their tier, while the extra weapons and standalone parts belong to the corresponding armaments branch; verify exact unlock mapping at Def authoring.

### Production workshop and roles

- **Wartrooper Fabricator:** dedicated crafting bench for all WT primary weapons and the five other physical module categories. Use ordinary recipes, bills and Crafting work; individual skill requirements, work amounts, building material costs and exact recipe timings are tuning values.
- **Chassis assembly:** use Construction on the map; the production build job creates the exact new empty WartrooperPawn upon completion, rather than a bundled, automatically equipped pawn. The first T0 implementation authors Construction-based Legacy assembly; runtime verification is pending.
- **Docking Bay:** retain the existing separate station for accelerated repair, reconstruction, module service and boarding. It is also the workshop point for packing/unpacking player-owned empty machines (Section 6).
- Crafting research gates fabrication, not lawful possession or operation of recovered or purchased higher-tier WT and compatible equipment. Preserve normal pilot, structural and module power conditions.

### Intrinsic properties (bare chassis)

MoveSpeed in cells/s. HP is the structural part-health multiplier relative to the common Wartrooper body baseline, not a separate health pool. Armor is Sharp / Blunt / Heat; additive equipment armor expressed in percentage points (pp) is separate. The armor/movement numbers incorporate the final Rimsenal-inspired revisions (Fast Melee 95 sharp, Fast 100 sharp, Melee 4.9 speed and 145 sharp, Sniper 115 sharp, Psycast 110 sharp). Raid power is the initial fully operational combat unit estimate including a pilot and standard equipment, not an extra infantry charge.

| Tier | Chassis | Speed | HP × | Sharp % | Blunt % | Heat % | Power threshold | Raid points |
|---|---|---:|---:|---:|---:|---:|---:|---:|
| T0 | Legacy | 3.7 | 1.6 | 95 | 55 | 65 | 4 | 240 |
| T1 | Balanced | 4.7 | 2.0 | 125 | 70 | 80 | 6 | 400 |
| T1 | Fast Melee | 5.5 | 1.8 | 95 | 65 | 70 | 5 | 420 |
| T1 | Heavy Sniper | 3.5 | 2.3 | 150 | 80 | 85 | 7 | 450 |
| T2 | Balanced | 4.9 | 2.4 | 145 | 80 | 90 | 8 | 650 |
| T2 | Melee | 4.9 | 2.5 | 145 | 105 | 95 | 7 | 700 |
| T2 | Fast | 6.0 | 1.9 | 100 | 60 | 75 | 6 | 620 |
| T2 | Heavy | 3.1 | 3.0 | 175 | 115 | 100 | 10 | 800 |
| T2 | Sniper | 4.3 | 2.1 | 115 | 70 | 85 | 8 | 730 |
| T2 | Psycast | 4.5 | 2.1 | 110 | 65 | 80 | 9 | 680 |

The machine determines its actual body, armor, mobility and durability. Pilot shooting/melee proficiency belongs to the real pilot and influences effectiveness through the existing bridge. The chassis's inherent abilities remain available without installing its recommended modules and do not consume reactor budget. No copied pilot abilities or artificial parallel HP. Heavy is better at remaining under fire, not at aiming faster than the sniper; Fast trades durability for speed, Sniper trades protection for long-range capability, Melee should survive close-range engagement, Balanced is adaptable, and Psycast is a specialized electronic/psychic platform with Core-only use.

### Chassis-owned active abilities

Times and cooldowns are seconds. Native abilities do not require addon power; they require a valid operational piloted chassis. Use vanilla stat and ability mechanisms and preserve native cooldown ownership. Listed effects apply only during their duration.

| Chassis | Ability | Effect | Duration | Cooldown |
|---|---|---|---:|---:|
| Legacy | None | Relies on equipment | — | — |
| T1 Balanced | Overdrive | +25% MoveSpeed | 6 | 50 |
| T1 Fast Melee | Boost Step | +50% MoveSpeed | 4 | 35 |
| T1 Heavy Sniper | Brace | +20pp Sharp, +15pp Blunt, half movement speed | 10 | 50 |
| T2 Balanced | Combat Synchronization | −20% aim time, −15% melee cooldown | 10 | 60 |
| T2 Melee | Assault Drive | +20% speed, −25% melee cooldown | 8 | 60 |
| T2 Fast | High Overdrive | +45% speed | 8 | 45 |
| T2 Heavy | Bastion | +20pp Sharp, +25pp Blunt, −75% movement speed | 10 | 60 |
| T2 Sniper | Target Solution | +15% Sight, −20% aim time | 10 | 50 |
| T2 Psycast | Psychic Pulse | Biological enemies −25% speed; radius 3, range 15; Core-only | 5 | 65 |

## 3. Static reactor soft cap

A more powerful reactor can benefit any compatible chassis, including Legacy. It must not be made pointless by a hard cap. Raw output R and chassis-specific efficiency threshold L produce the effective output:

```text
effectiveOutput = min(R, L) + floor(max(0, R - L) / 2)
```

For Legacy (L=4), raw 4, 6, 8, 10, 12, 16 give effective 4, 5, 6, 7, 8, 10. No fuel, heat, charge, temporal energy consumption or budget priority micromanagement. Installed positive-draw non-Power modules compete for this static budget; preserve the existing global deficit behavior (powered effects all disabled together, passive effects persist while mounted). At budget deficit the chassis still moves and its native/pilot abilities still operate if otherwise valid. Power-dependent primary weapons must obey their powered attack gating; inspect the existing native verb integration rather than globally patching ordinary weapons. Base output alone does not ensure a complete standard kit is fully powered: explicitly check effective capacity against its total draw, and tune any unintended nonfunctional standard loadouts.

The first T0 production implementation derives the soft cap live from the exact installed Power and chassis definition, with no saved active flag or extra serialized pool. The original debug chassis remains uncapped. Runtime verification is pending.

## 4. Production content scope and visual customization

Production catalog: 10 chassis + 21 primary weapons (5/6/10) + 50 chassis-standard nonweapon pieces (5 per chassis) + 30 standalone nonweapon pieces (2 per category per tier) = **111 distinct production designs**, excluding debug fixtures and T3. Primary weapons already have a broader standalone catalog; no separate duplicate "two avulsas" quota for weapons beyond their arsenal.

All six physical slots remain one per chassis: Head (helmet), Shoulder, Primary Weapon, Offhand, Utility, Power. Weapons can be used outside their recommended role. Standard nonweapon pieces have distinct designs/identities per chassis, and standalone pieces are additional unique items. Do not reuse the same visible standard piece as a cheap palette/stat swap simply to reduce art work. Retain existing chassis livery, native layers and shared canvas conventions and plan distinct visual representation of the remaining slots without promising that those render paths already exist. Cross-chassis equipment is a core customization goal; existing allowedChassisFamilies for visual overlays must be treated as actual visual/mount compatibility, not an automatic restriction to the kit's originating chassis. Validate fit/authoring, and explicitly document genuine compatibility limits; do not silently lock interchangeable standard kits by tier/role. No hidden signature bonuses contingent on using a complete standardized kit.

Use ordinary RimWorld combat and health APIs. Head modules range from aiming sensors to offensive cephalic weapons, close defense, target marking, ECM, psychic disruption and localized armor. Avoid making all helmets Sight upgrades. Shoulder/Offhand effects can be armor, manual abilities, melee weapons, smoke or other tactical tools. Utility should meaningfully diverge (mobility, stabilization, structure, armor, maintenance, aiming, etc.); stacking defensive modules is a legitimate tank build with costs/tradeoffs. Armor bonuses for shields/helmets/shoulders apply only to covered parts unless explicitly global. Do not centralize a parallel HP or defense model.

### Primary weapons

Dmg shown per hit × burst count where applicable; AP is armor penetration; range in cells. Draw is static addon power. Recipes use material abbreviations from Section 2. Recommended standard weapons are marked with their role, but all are independently crafted. Aim time, cooldown, burst spacing, accuracy by range, exact damage defs and projectile behavior must be balanced together with the listed numbers; do not infer unsupported stats from name alone.

| Tier | Weapon | Role | Dmg | AP % | Range | Draw | Recipe |
|---|---|---|---:|---:|---|---:|---|
| T0 | Industrial Rifle | Legacy / general | 20×2 | 25 | 31 | 0 | 160S 4C |
| T0 | Heavy Pistol | general | 19 | 20 | 20 | 0 | 90S 2C |
| T0 | Combat Shotgun | general | 40 | 15 | 19 | 0 | 140S 3C |
| T0 | Autocannon | general | 18×3 | 30 | 29 | 0 | 200S 4C |
| T0 | Industrial Blade | melee | 30 | 40 | melee | 0 | 270S |
| T1 | Battle Rifle | Balanced | 24×3 | 45 | 34 | 0 | 240S 50P 7C |
| T1 | Beam Saber | Fast Melee | 36 | 55 | melee | 2 | 100S 100P 9C 2A |
| T1 | Anti-Materiel Rifle | Heavy Sniper | 58 | 80 | 46 | 1 | 300S 150U 8C 1A |
| T1 | Compact SMG | general | 15×5 | 25 | 23 | 0 | 140S 35P 6C |
| T1 | Machine Gun | general | 13×10 | 20 | 27 | 0 | 300S 90U 10C |
| T1 | Grenade Launcher | general | 40 | 25 | 30 | 0 | 220S 25P 40U 6C |
| T2 | Pulse Rifle | Balanced | 28×3 | 55 | 35 | 2 | 200S 120P 10C 3A 20G |
| T2 | Vibro Greatblade | Melee | 55 | 65 | melee | 2 | 120S 160P 80U 8C 2A |
| T2 | Pulse Carbine | Fast | 19×4 | 40 | 26 | 1 | 140S 100P 8C 2A 10G |
| T2 | Siege Cannon | Heavy | 65 | 45 | 42 | 2 | 400S 80P 190U 12C 3A |
| T2 | Rail Lance | Sniper | 85 | 95 | 49 | 3 | 280S 180P 80U 10C 4A 40G |
| T2 | Resonance Rifle | Psycast | 24×3 | 50 | 32 | 2 | 160S 120P 8C 2A 20G 40J |
| T2 | Charge Lance | general | 40×2 | 85 | 36 | 3 | 220S 150P 40U 10C 3A |
| T2 | Plasma Projector | general | 32 | 25 | 18 | 3 | 190S 110P 8C 3A 10G |
| T2 | Rotary Blaster | general | 13×20 | 20 | 31 | 3 | 300S 140P 10C 4A |
| T2 | Guard Cannon | general | 22×2 | 45 | 27 | 1 | 240S 100P 80U 8C |

The T0 arsenal is conventional industrial weaponry; its nonpowered draws are the intended baseline (verify during Def authoring). Weapons use manual target selection and normal drafted Fire At Will behavior, not autonomous auxiliary turrets. Auxiliary attacks below are manually triggered module abilities unless otherwise explicitly defined.

### Standard kits (five nonweapon parts per chassis)

Each entry is a distinct physical module. The recommended primary weapon is listed in the preceding arsenal. The effects tables below follow the same row order. Power output is raw; use the soft cap. A passive effect can coexist with a powered effect on the same item.

| Tier/role | Head | Shoulder | Offhand | Utility | Power (raw output) |
|---|---|---|---|---|---|
| T0 Legacy | Optical Visor | Industrial Pauldrons | Industrial Shield | Servo Bank | Industrial Reactor (4) |
| T1 Balanced | Gun Visor | Maneuver Thrusters | Vibro Knife | Tactical Computer | Compact Reactor (6) |
| T1 Fast Melee | Predictive Helm | Dash Units | Parry Buckler | Assault Servos | Lightweight Reactor (6) |
| T1 Heavy Sniper | Telescopic Sensor | Recoil Stabilizers | Braced Shield | Recoil Frame | Reinforced Reactor (8) |
| T2 Balanced | Command Antenna | Missile Pods | Beam Knife | Adaptive Drive | Fusion Reactor (10) |
| T2 Melee | Assault Helm | Shock Pauldrons | Assault Shield | Torque Amplifier | Impact Reactor (8) |
| T2 Fast | ECM Head | Vector Thrusters | Light Beam Blade | Mobility Assist | Microfusion Reactor (8) |
| T2 Heavy | Armored Sensor | Barrage Pods | Tower Shield | Composite Plating | High Output Reactor (12) |
| T2 Sniper | Precision Array | Precision Stabilizers | Backup Pulse Pistol | Ballistic Computer | Precision Reactor (10) |
| T2 Psycast | Psychic Relay | Interference Emitters | Resonance Rod | Neural Interface | Resonance Reactor (10) |

#### Standard Head

| Module | Effect | Draw |
|---|---|---:|
| Optical Visor | +8% Sight | 1 |
| Gun Visor | Cephalic Guns, manual 5×6 damage, range 16, AP 15%, CD 25s | 1 |
| Predictive Helm | +15% relative melee hit chance | 1 |
| Telescopic Sensor | +20% Sight | 1 |
| Command Antenna | Target Designation: allies +10% relative hit chance against designated enemy for 8s, CD 45s | 2 |
| Assault Helm | +10pp Sharp/+25pp Blunt to head | 0 |
| ECM Head | ECM Burst: nearby enemies −15% relative hit chance for 5s, CD 35s | 1 |
| Armored Sensor | Head +25pp Sharp/+20pp Blunt/+10pp Heat, +10% powered Sight | 1 |
| Precision Array | +30% Sight | 2 |
| Psychic Relay | Neural Distortion: biological enemies −25% Sight for 6s | 2 |

#### Standard Shoulder

| Module | Effect | Draw |
|---|---|---:|
| Industrial Pauldrons | Localized +10pp Sharp/+8pp Blunt | 0 |
| Maneuver Thrusters | +20% speed for 5s, CD 35s | 1 |
| Dash Units | +0.35 speed | 1 |
| Recoil Stabilizers | −10% aim time | 1 |
| Missile Pods | 2 manual missiles, 30 damage each, explosion radius 1.5, range 25, CD 40s | 2 |
| Shock Pauldrons | Localized +15pp Sharp/+10pp Blunt; manual adjacent-area impact 20 Blunt, CD 45s | 2 |
| Vector Thrusters | +30% speed for 4s, CD 40s | 2 |
| Barrage Pods | 3 manual missiles, 28 damage each, radius 1.5, range 28 | 3 |
| Precision Stabilizers | −15% aim time | 1 |
| Interference Emitters | Area psychic Sight disruption | 2 |

#### Standard Offhand

| Module | Effect | Draw |
|---|---|---:|
| Industrial Shield | Localized +20pp Sharp/+15pp Blunt/+10pp Heat | 0 |
| Vibro Knife | 20 melee damage, 35% AP, CD 1.7s | 1 |
| Parry Buckler | Localized +15pp Sharp/+20pp Blunt, +10% melee dodge | 0 |
| Braced Shield | Localized +25pp Sharp/+20pp Blunt | 0 |
| Beam Knife | 28 melee damage, 45% AP, CD 1.8s | 1 |
| Assault Shield | Localized +30pp Sharp/+25pp Blunt/+15pp Heat | 0 |
| Light Beam Blade | 23 melee damage, 45% AP, CD 1.4s | 1 |
| Tower Shield | Localized +35pp Sharp/+30pp Blunt/+20pp Heat | 0 |
| Backup Pulse Pistol | Manual short-range secondary weapon | TBD |
| Resonance Rod | Emergency melee, 24 damage/35% AP | TBD |

#### Standard Utility (final revised effects)

| Module | Effect | Draw |
|---|---|---:|
| Servo Bank | +0.35 MoveSpeed | 1 |
| Tactical Computer | −8% aim time and melee cooldown | 2 |
| Assault Servos | −10% melee cooldown | 1 |
| Recoil Frame | Global +8pp Sharp/+10pp Blunt/+5pp Heat; −0.1 speed | 0 |
| Adaptive Drive | +0.3 speed/+10% Manipulation | 2 |
| Torque Amplifier | −15% melee cooldown | 2 |
| Mobility Assist | +0.65 speed | 2 |
| Composite Plating | Global +15pp Sharp/+20pp Blunt/+10pp Heat; −0.25 speed | 0 |
| Ballistic Computer | −15% aim time | 2 |
| Neural Interface | +10% Manipulation/−10% native ability cooldown | 2 |

The revision makes Recoil Frame passive defensive plating instead of an extra fast-aim utility, keeping sniper role specialization. Tune all equipped-kit totals including effective reactor outputs before deployment. In particular, do not deliver a psychic/fast kit that unintentionally overloads by default.

#### Standard Power

The raw outputs are given in the standard kit table. Other unrecovered secondary effects and some cooldown/range details are open fields. All standard parts are separate recipes; never substitute a standard chassis recipe for them. The final Psychic Relay concept is disruption rather than a generic Sight bonus; confirm whether the earlier +15% Sight was meant to remain. Names and effects are enough to begin original art and Def authoring, but do not label unresolved values as approved. If authored new values are introduced during gameplay implementation, clearly identify them as tuning proposals.

#### Standard-kit recipes (per individual item; not combined)

The revised material recipes are listed by item slot in each row. The Tactical Computer recipe and previously unrecovered Assault Helm, Backup Pulse Pistol and Resonance Rod recipes now have provisional initial tuning values consistent with the revised material policy. These are economy proposals for playtesting, not finalized combat statistics.

| Tier/role | Head | Shoulder | Offhand | Utility | Power |
|---|---|---|---|---|---|
| T0 Legacy | 50S 2C | 140S 2C | 125S 2C | 60S 4C | 160S 9C |
| T1 Balanced | 75S 25P 4C | 60S 30P 6C | 60S 25P 3C | 30S 25P 7C 1A | 125S 60P 50U 6C 1A |
| T1 Fast Melee | 55S 25P 3C 1A | 50S 40P 6C | 60S 40P 2C | 70S 35P 5C | 75S 100P 9C 1A |
| T1 Heavy Sniper | 50S 55U 10C | 70S 55U 7C | 100S 80U 3C | 100S 100U 3C | 180S 200U 8C 2A |
| T2 Balanced | 40S 25P 4C 2A 10G | 100S 60P 6C 1A | 50S 60P 4C 1A | 45S 60P 5C 2A 20G | 200S 120P 90U 10C 3A |
| T2 Melee | 80S 70P 40U 4C | 110S 40P 60U 4C | 100S 50P 60U 4C | 90S 60P 35U 5C 1A | 180S 80P 140U 9C 2A |
| T2 Fast | 50S 60P 5C 2A 20G | 65S 65P 6C 1A 80Si | 40S 60P 4C 1A | 65S 55P 5C 1A 80Si | 100S 180P 10C 2A 20G |
| T2 Heavy | 70S 25P 75U 4C 1A | 160S 45P 60U 8C 2A | 160S 25P 130U 4C | 160S 40P 130U 4C | 300S 100P 250U 12C 4A |
| T2 Sniper | 45S 60P 5C 2A 35G | 70S 55P 5C 1A 20G | 80S 50P 5C 1A 10G | 50S 50P 5C 2A 30G | 160S 130P 75U 10C 3A 40G |
| T2 Psycast | 40S 35P 3C 2A 10G 60J | 70S 40P 5C 2A 10G 60J | 50S 60P 4C 1A 10G 20J | 45S 50P 5C 2A 10G 80J | 150S 110P 50U 10C 3A 30G 100J |

All standard kit recipes now have a starting material budget. The newly assigned T2 recipes remain provisional; resolve their outstanding gameplay effect fields before coding those modules.

### Standalone modules (additional, two per nonweapon slot per tier)

S/P/U/C/A/G/Si/J use the resource notation above. Draw column is power consumption except for Power rows (raw output). Partial rows preserve recovered figures, not complete recipes when explicitly marked TBD.

| Tier | Slot | Module | Effect | Draw/output | Recipe |
|---|---|---|---|---:|---|
| T0 | Head | Armored Hood | Head +18pp Sharp/+20pp Blunt/+10pp Heat, −10% Sight | 0 | 145S 2C |
| T0 | Head | Smoke Visor | Manual smoke cloud | 1 | 50S 4C |
| T0 | Shoulder | Spaced Pauldrons | Local +15pp Sharp/+15pp Blunt/+20pp Heat, −0.15 speed | 0 | 195S 2C |
| T0 | Shoulder | Auxiliary Machine Gun | Manual 6×5 burst | 0 | 100S 4C |
| T0 | Offhand | Impact Hammer | 25 Blunt, 40% AP | 0 | 195S |
| T0 | Offhand | Secondary Pistol | Manual 2×16 | 0 | 75S 2C |
| T0 | Utility | Riveted Plating | Global +6pp Sharp/+8pp Blunt/+5pp Heat; −0.15 speed | 0 | 215S 2C |
| T0 | Utility | Cargo Frame | +35% carrying capacity | 0 | 90S 2C |
| T0 | Power | Compact Cell | Light alternative | out 2 | 90S 5C |
| T0 | Power | Oversized Reactor | −0.25 speed | out 6 | 280S 16C |
| T1 | Head | Flash Array | Reduces nearby enemies' Sight | 1 | 50S 25P 4C |
| T1 | Head | Insulated Helm | Head +10pp Sharp/+35pp Heat | 0 | 55S 110U 3C |
| T1 | Shoulder | Rocket Rack | Manual rocket, 35 explosive damage | 2 | 120S 45P 6C |
| T1 | Shoulder | Deflection Pauldrons | Local +20pp Sharp/+15pp Blunt/+10pp Heat, −0.15 speed | 0 | 100S 130U 3C |
| T1 | Offhand | Parrying Blade | 30 melee damage, 45% AP, +10% dodge | 1 | 60S 70P 4C 1A |
| T1 | Offhand | Smoke Launcher | Manual smoke | 1 | 65S 25P 4C |
| T1 | Utility | Stabilizer Core | −30% stagger duration | 1 | 65S 45P 5C |
| T1 | Utility | Ceramic Lining | Global +10pp Sharp/+12pp Blunt/+20pp Heat, −0.2 speed | 0 | 100S 80P 30U 3C |
| T1 | Power | Lightweight Cell | +0.2 speed | out 4 | 60S 95P 5C 1A |
| T1 | Power | Armored Reactor | Torso armor bonus (amount TBD); −0.2 speed | out 8 | 200S 205U 8C 2A |
| T2 | Head | Hardened Electronics | −50% EMP stun duration | TBD | 50S 60P 5C 2A 20G |
| T2 | Head | Close Defense Array | Manual 6×8 burst | TBD | 100S 70P 8C 2A |
| T2 | Shoulder | Fortress Pauldrons | Local +25pp Sharp/+20pp Blunt/+15pp Heat, −0.3 speed | TBD | 180S 100P 120U 5C |
| T2 | Shoulder | Pulse Disruptor | Manual area EMP charge | 3 | 100S 90P 6C 3A 30G |
| T2 | Offhand | Energy Shield | Barrier absorbs up to 60 damage for 8s; blocks primary fire while active | 3 | 80S 100P 6C 3A |
| T2 | Offhand | Power Fist | 42 Blunt melee damage, 55% AP | 2 | 100S 100P 60U 6C 2A |
| T2 | Utility | Reinforced Skeleton | −10% post-armor structural damage, −0.25 speed | 0 | 160S 180P 80U 6C |
| T2 | Utility | Field Service Unit | +50% maintenance/reconstruction work speed | 1 | 80S 60P 8C 2A |
| T2 | Power | Overclocked Reactor | −0.4 speed | out 16 | 300S 200P 150U 16C 6A |
| T2 | Power | Fortified Reactor | Torso +8pp Sharp/+10pp Blunt/+10pp Heat, −0.2 speed | out 10 | 250S 140P 180U 10C 4A |

Where a new effect (EMP duration, post-armor damage, manual secondary fire, temporary shield, designation, etc.) does not fit an existing safe vanilla pathway, add only the smallest Wartrooper-specific implementation. Preserve ordinary Pawn, weapon, shielding and healing behavior. A module-granted ability and cooldown belong to the exact physical module; pilot abilities remain pilot-owned, and chassis-native ability state remains machine-owned.


## 5. Faction warfare and world integration

### Generated military groups

Wartroopers should be a major feature of raids, without replacing all infantry, Warcaskets, Warwalkers or custom modded fighters. Use a shared internal faction-combat composition policy with explicit encounter context, rather than giving every PawnGenerator invocation a chance to spawn a Wartrooper. Start with standard vanilla combat group selection (investigate the targeted use of PawnGroupMakerUtility and appropriate generation context against current game assemblies). A dedicated WT PawnKind per production chassis can describe cost/eligibility; generating a WT must also create or restore its actual pilot and fitted physical equipment. Do not make a new human pilot appear as an unrelated extra fighter or duplicate budget. Preserve native faction group and Lord behavior and count each machine–pilot pair as one operational combatant.

Initial proposed raid distribution for eligible factions with enough points (not for all incidents universally):

| Raid composition | Weight | Share of existing threat budget reserved for WT |
|---|---:|---:|
| Conventional | 25% | 0% |
| Mechanized | 50% | 40–60% |
| Armored | 25% | 60–80% |

The numbers are initial tuning targets pending real campaign balance, not a promise of exact percentage at small point budgets. Pick affordable eligible WT in the reserved share, charge them at the cost in Section 2, and let the standard faction generator spend remaining points on ordinary composition; return unused WT points to the original generator. Never simply add machines on top of the existing storyteller budget. If no appropriate machine can fit, keep the raid conventional. Account for machine, pilot and module loadout once. Do not remove vanilla/custom infantry options or overwrite whole faction defs. Faction technology and group capability govern what can appear:

- Tribal and mechanoid combat groups: no default Wartroopers.
- Industrial human factions: T0 common, T1 occasional, T2 rare if appropriate.
- Pirates: T0/T1 common, T2 rare.
- Spacer human factions: T0 rare, T1/T2 common.
- Modded human factions: infer from actual faction tech/combat capability when context is known; skip groups that cannot sensibly field pilots. No hard dependency on another content mod. Do not generate WT in unrelated trader, visitor, prisoner, refugee, animal, or civilian groups just because the faction exists.

The faction distinctions are initial distribution guidance; exact per-tier weights are not finalized. Revisit availability thresholds and budget estimates during playtests. No T3 in first-build raid pools.

### Generated enemy loadouts

Initial per-unit kit policy, independent of raid composition weights:

| Faction profile | Standard role kit | Randomized loadout |
|---|---:|---:|
| Organized military | 90% | 10% |
| Conventional industrial / unidentified eligible faction | 80% | 20% |
| Pirates and scavenger/raider groups | 60% | 40% |

Generate standard loadouts from the chassis's actual recommended kit. In the randomized branch, select compatible physical parts from the faction's available technology, resources and role; preserve functional power budgets and a meaningful combat loadout. Avoid uniformly sampling every item regardless of role or tier. Evaluate combat cost within the original encounter budget; do not equip a cheap WT with uncharged high-tier equipment. Allocate the actual module Things once. Later recurrence restores the exact original machine, including any custom loadout, rather than rerolling it.

Recognize faction context from explicit semantic data (e.g. vanilla pirate identity / faction definition backstory filters containing Pirate where applicable) and technology level, with a conservative fallback for unknown factions. Vanilla Factions Expanded Pirates' Junkers definition is an example that has Industrial techLevel and a Pirate backstory filter. Do not use permanentEnemy alone, or rely on arbitrary localized label substrings, and do not require another mod-specific patch for the default classifier. Exact inference and optional explicit override data are implementation details; factions lacking meaningful metadata fall back to the conventional profile, without a false compatibility guarantee. Research/material availability for NPC selection is an inferred tech/capability profile, not a simulated faction inventory.

### Persistent enemy pilot–machine identity

An enemy that escapes while piloting a Wartrooper can later reappear piloting **that exact machine**, not a freshly generated replacement sharing the same name/Def. Preserve exact pilot Pawn, exact WartrooperPawn, physical installed things, damage and other relevant owned state through world transition and save/load. Track the actual relationship, which is not permanent gear or a copied visual profile. If an existing pilot is selected for an eligible later encounter, try to return their surviving WT as a valid affordable unit; do not create a second copy or teleport it out of another map/caravan/owner. Respect faction changes, death, capture, ejection, independent travel and destroyed chassis; a pilot who lost the old machine is not guaranteed a replacement. Conversely, a captured machine does not suddenly return to its former faction. Keep retention narrowly scoped to eligible escaped WT/pilots, bounded per faction as needed, and release stale reservations/retention when invalid. Exact history capacity and recurrence chance are tuning/implementation decisions, not a global pawn persistence overhaul.

Current debug implementation already creates a piloted hostile WT in a mixed Lord group; production generation is not implemented. Current world retention is player-focused. Inspect world-pawn GC and nested holders, ensure one direct owner for each exact Pawn/Thing, and expose an explicit restoration path. Existing ordinary-pawn recurrence mechanisms must remain intact.

### Natural integration into maps and quests

Prefer enriching existing RimWorld military content before adding standalone incidents.

| Context | Target behavior |
|---|---|
| Raids and hostile military reinforcements | Already embarked and deployed |
| Enemy settlements and hostile camps | Some deployed/patrolling; some parked in standby |
| Bandit Camp and other guarded quest sites | WT defenders if the faction and threat budget allow |
| Item/resource stash, precious mineral site or other guarded resource location | Mechanized defense where the existing hostile guard group allows it; leave unguarded/animal/mechanoid sites unchanged |
| Caravan ambushes | Piloted mechanized interceptors, when the ordinary encounter can afford them |
| Allied military reinforcements | Piloted support when the underlying faction/quest supports it |

Use the vanilla group/guard generation and map encounter layers, not one independent Wartrooper incident for every existing quest. Do not add a bonus defender group above its existing budget. Site-specific storage placement and pilot AI will need the relevant map/Lord context, not only a PawnKind. Do not modify the quest's reward or success rules just to accommodate WT.

### Deployed and standby states

A deployed unit is a normally piloted, operational Wartrooper. In standby the real chassis is physically parked, unpiloted, in a reachable existing cleared room/yard or suitable area, and its assigned real pilot walks or performs normal guard activities. Do not require a newly generated hangar building for the initial slice. The assigned machine and pilot are a single budgeted combat unit.

When the owning guard group detects danger/enters combat, the assigned pilot reserves and walks to the exact available Wartrooper, completes normal timed boarding, and engages using the group's existing combat objectives. Transfer native combat group/Lord membership at the boarding transition (pilot → machine; machine → pilot upon valid ejection) without counting both or accidentally triggering flee/quest-completion conditions. Do not teleport the pilot or create a substitute if the path is blocked, the pilot is incapacitated, or the WT is gone; use sensible infantry fallback. No autonomous combat from an empty machine. An empty machine can be disabled, captured, hacked, repaired and later operated in accordance with existing ownership rules; eliminating the pilot before boarding is a legitimate tactical opportunity.

Quest completion, hostility, flee logic, reward triggers, guard counts, map exit and recovery may refer to exact human defenders. Explicitly test those references across boarding, ejection and death. Do not make an inert parked machine count as an independently active defender. Persist assignments correctly through save/load and clean up failed/invalid assignments locally. Reuse native detection/alert behavior, not a separate universal stealth/alert simulation.

### Mod integration principle

RimContractors is an example of a mod whose generated military contract maps should be able to gain Wartroopers if it invokes a compatible native combat group/site guard pipeline. General compatibility is conditional: mods that use that pipeline can potentially receive our units with no Wartroopers dependency or mod-specific edits; custom handpicked PawnKinds, bespoke generation, or off-map auto-resolved combat will need an explicit optional adapter or remain unchanged. Verify RimContractors's actual code/path before claiming support. Do not intercept every PawnGenerator call or advertise blanket compatibility. Do not require partners (or VE/Rimsenal). Keep a small internal WT selection/creation API and narrow optional adapters only where needed.

## 6. Logistics, field repair and trade

### Field recovery: Repair until movable

For an incapacitated recoverable WT, prioritize restoring its minimum functional physical state rather than immediately restoring every part. Add a contextual Construction order named **Repair until movable**. Use the exact existing health tracker and current mechanical disable rules: surviving Torso and Core are required; restore the Head Assembly and Cockpit where disabled, then the parts/injuries affecting Moving until the real mechanical disable gates clear. Recompute after each real repair/reconstruction; do not assume an intact leg alone guarantees a mobile WT. Prioritize required repairs and reconstruction across both Construction job pathways, not just highest HP or largest wound. Keep exact target and material binding, and normal work and physical reconstruction costs. If the necessary material is unavailable or work becomes unsafe/unreachable, leave the order blocked/cancelable and show the reason rather than performing free repairs or prioritizing unrelated minor damage.

Once the chassis is structurally able to operate/move again, stop the targeted order even if secondary damage remains; normal maintenance can resume later under the player's normal work settings. The machine still requires a real pilot to move; the order must not wait forever for an empty cockpit to gain a pilot or fabricate a pilot. Enemy ownership must be converted via normal hacking where applicable. No missing Torso/Core resurrection. No ordinary WT-to-WT pickup or generic manual carrying of disabled machines in field sites in the initial release. Bring an engineer, reconstruction materials and sufficient pilots to return recovered WT. Return via the native caravan/world route while piloted; preserve exact machine, pilot and physical modules.

### Packed Wartrooper: workshop storage and cargo

An empty WT may be packed into a physical traded/haulable item, **Packed Wartrooper**, from a usable player-owned Docking Bay. The dock requirement represents workshop equipment for handling a machine and keeps ordinary field salvage from bypassing repair; no instant arbitrary-location pack command or generic pickup. A WT that is already positioned on a valid bay can conceptually be packed even if mechanically incapacitated, because it need not walk out of the bay. This is a workshop handling allowance, not a way for one WT to carry a downed WT from a battlefield. Do not make it a free field evacuation shortcut (temporary-map construction/placement loopholes should be reviewed in playtesting). If a field wreck cannot get to the facility, repair it until movable first. No occupied cockpit may be packed, sold or treated as cargo; disembark explicitly before packing. A Packed WT can represent a fully kitted, partially kitted or bare chassis in any preserved repairable condition.

A packed item owns the **actual original WartrooperPawn**, including its exact body condition, equipment, nonweapon ThingOwners, module-owned abilities/cooldowns, name, livery and identity. It must not snapshot its loadout then replace it with a generated copy. One direct owner at every step; do not leave the unspawned machine registered as a second world/map pawn or create a second copy when unpacking. Trade, forced destruction, save/load, haul, drop, caravan loading/unloading and site exit must preserve or dispose of that exact existing state safely. No active combat, boarding, or service on a packed machine. Unpacking on a safe valid space returns the exact WT, without resetting health or forcibly spawning an operator. NPC stock may be generated directly as packed cargo; after purchase, the package is player-owned and the machine is empty and lawfully operable after deployment (no hacking requirement for legitimate sale). Validate the native ThingHolder path before promising this feature is compatible with all cargo/trade mods.

The package is non-stackable, mass equals the physical machine plus its installed modules and relevant packing mass, and capacity follows actual caravan payload rules; never assign the capacity of an unpacked WT to the same caravan while it is cargo. Use standard item transfer and cargo interfaces where practical so ordinary pack animals/caravans and vehicle cargo systems may handle it. Vanilla Vehicles Expanded compatibility is an intended consequence if its actual cargo pipeline accepts this item and mass; test loading, travel, unloading and deploy from cargo before claiming support. No VVE dependency or bespoke vehicle framework.

### Trade and inspection

Sell/buy individual compatible parts and primary weapons, bare packed chassis, partially equipped or fully equipped packed machines. Availability and stock rarity depend on trader kind and faction technology/capability (Industrial mainly T0, Spacer T1/T2), not arbitrary storyteller-imposed access; apply suitable trader-kind fallback when there is no faction, and keep T3 absent. Combat/equipment traders and relevant settlements/ships are the natural initial stock sources. A merchant does not have to bring a pilot or walk an inert WT around the map. Normal trading eligibility, prices, negotiation and cargo limits apply. Packed chassis market price should reflect the actual chassis, structural condition and installed physical modules (including quality/condition as applicable), without double-counting components or encouraging packing/unpacking price exploits. Exact stock weights, valuation adjustment, mass, packing work and costs are balancing values.

Expose the six actual module slots, chassis, condition and relevant total cargo mass/value in the trade item's inspection, including visible empty slots; reuse the existing WT information interface in a read-only presentation where practical. Do not allow loadout edits or direct machine orders inside a trader's stock. Selling a packed machine uses ordinary item transfer rather than directly invoking ordinary pawn trade logic that may strip carried equipment. It must transfer only the exact unpiloted machine and installed parts. Buying and unpacking a full machine enables use even if the buyer has not researched fabrication, as with recovered equipment.

## 7. Abandoned Battlefield — first-build standalone incident

The only new bespoke incident/quest planned for the first playable build. Make it rare across the campaign but with a substantially elevated probability in the early-to-mid game and near the player's colony on the world map. The idea is a genuine chance to obtain a first WT before native manufacturing research, not guaranteed progression or a free combat-ready unit. Use a nearby map site with abandoned, damaged/disabled, unpiloted recoverable Wartroopers (primarily T0/T1), with missing or incomplete equipment and scattered parts/armaments as possible salvage. No T3. T2 should not dominate this early-mid reward; if used later, keep it rare. No mandatory additional threat or recurring bespoke patrol event is defined.

The event creates exact persistent physical machines and parts, not abstract loot tokens subsequently replaced by fresh perfect WT. Require normal hacking/ownership and recovery/repair/service as applicable. Support actual off-map retrieval and caravan/world transfer without duplication/loss. Exact occurrence weights/cooldowns, site distance, number of units, damage distributions, salvage chance and timeout are intentionally unspecified pending implementation and campaign tuning. Aim for rarity overall and meaningful early-mid opportunity; do not force an encounter at a fixed date.

Other earlier proposed stand-alone events (Armored Patrol, Military Contract, Emergency Landing) are not first-build requirements. Their gameplay is better expressed through vanilla-/mod-generated encounters or revisited with the T3 reward/event design later.

## 8. Implementation order and acceptance

1. Validate the current RimWorld 1.6 baseline on its own before extending it. The rename is already integrated; no implementation is implied by this document.
2. Implement the first production vertical slice (Legacy chassis assembled empty by Construction, separately craft its kit at the Wartrooper Fabricator and install it, research, pilot, combat, recover/hack, service, save/load). Use placeholder original debug art until the planned art is authored. Exercise the soft cap, powered primary gating, native pilot/chassis remains operational on a deficit, exact item/ability state, structural mounts and category/visual eligibility.
3. Author production chassis, individual recipes, stats, native abilities, modular content, and research in manageable batches. Use the same core APIs; test complete kit power, balance of armor stacking, hard counters, cross-specialization loadouts and progression. No T3 yet.
4. Integrate mixed generated raids within point budget, then persistent returning pilot + exact WT, then deployed/standby site guards and timed hostile boarding. Verify Quest/Lord accounting and compatibility. Include allied and vanilla site types using applicable native paths.
5. Implement Repair until movable, packed-machine workshop storage/trade/transport and the rare Abandoned Battlefield; verify recovery and retrieval via caravan/world ownership. Test with the user's actual mod list, including optional content mods that generate military encounters, before claiming compatibility.
6. Play a real campaign, review wealth/raid progression and costs, role diversity, encounter frequency, combat viability of ordinary infantry/Warcaskets, pilot survival/ejection, and recovery economics. Tune the initial numbers; reserve rare T3 content for after that.

Regression/acceptance scenarios beyond the existing core checklist:
- Empty player-crafted WT has no free modules; each installed thing is the same crafted/recovered Thing, and its cooldown stays with it. T0 reactor replacement example 4 → 10 raw increases effective output from 4 → 7.
- Test each recommended kit at sufficient budget and deliberate deficit, passive effects, shield/armor coverage, powered attacks and actual damage resolution; verify HP multiplier uses body health, not a parallel HP pool.
- Eligible raids with low and high threat points, within the original budget, retaining other mods' non-WT pawns, and no WT in ineligible factions/groups.
- Real hostile pilot escapes, save/reload, reappears with the identical functioning WT and loadout; destroy/capture/eject/separate as counterexamples. No duplicated or leaked world pawns.
- Standby pilot approaches/boards assigned WT on alert; interrupt with path failure, pilot incapacitation or capture/destroy the chassis; save/load before and during boarding. Check Lord membership, enemy counts, flee/quest success, ejection, hacking and map cleanup.
- Guarded base, Bandit Camp, guarded Item Stash, caravan encounter, reinforcements, conventional encounter with no WT, and optional mod-generated site where compatible. Quest rewards and original event logic remain correct.
- Repair until movable with critical damage and noncritical damage together: stop at movement-ready condition, no invented pilot, no material bypass; test a blocked reconstruction and normal further workshop repairs.
- Pack/unpack a bare and fully equipped WT, including an already docked incapacitated machine; reject an occupied cockpit or arbitrary field packing. Verify exact identity, condition, cooldown, inventory ownership and cargo mass across save/load, trading and caravans. Reject overcapacity cargo; test VVE optionally.
- Generated randomized kits stay role-, tech- and budget-appropriate, and pirate/unknown faction profiles use their respective probabilities. Recurring machines never reroll gear.
- Abandoned Battlefield near colony: no auto-equipping or resurrection, recover exact items and chassis, return to colony and restore functionality. Confirm it is suitably rare yet comparatively favored early-mid.
- Review visuals on actual mod list and art across all layers. Maintain native controls rather than replacing the basic RimWorld combat UI.

No code was altered by recording the design. These are required gameplay milestones, not completed tests. Follow repository QA and Git guidance for implementation.
