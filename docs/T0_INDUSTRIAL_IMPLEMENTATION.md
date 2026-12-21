# T0 Industrial — first production slice

This milestone authors the player production loop from the approved
[gameplay design](WARTROOPER_GAMEPLAY_DESIGN.md). The original debug chassis
and its development tools remain separate from gameplay content. No DLC or
external mod is required.

## Production

- **Industrial Wartroopers** (1,800, Machining): Legacy assembly, Wartrooper
  Fabricator, Docking Bay, Industrial Rifle, Optical Visor, Industrial
  Pauldrons, Industrial Shield, Servo Bank and Industrial Reactor.
- **Industrial Armaments** (800, Industrial Wartroopers): the other four
  weapons and ten standalone modules.
- The Legacy is an ordinary Construction designation, not a bill. Pays
  600 steel and 28 industrial components; Construction 8,
  36,000 work. Completion exchanges the construction building for a new
  unpiloted Legacy Pawn with all six slots empty. No equipment is created.
- Fabricator: 200 steel, 8 industrial components, 350 W, Construction 5,
  4,500 work. The twenty physical items are separately craftable there,
  subject to their individual research requirements; Crafting 6 for primary
  weapons and 5 for equipment. The existing service work assigns exact items
  from valid storage; research is not an installation restriction.
- Docking is optional; the existing docking bay multiplies service speed by
  five. It is now gated by Industrial Wartroopers.

## Authored content

The T0 economy uses only steel and industrial components for all direct
production recipes. The complete Legacy with its recommended kit, excluding
buildings, costs 1,295 steel and 51 components. The revised recipes retain
approximately the previous total ingredient market value while removing
uranium and silver as early progression requirements.

All chassis stats, material costs, primary weapon damage/bursts/AP/range,
module draws and armor/speed/capacity effects follow the GDD. Raw power is
derived from the installed reactor; effective power is raw up to the chassis
threshold, then one further point per two raw points. The Legacy threshold is
4; output 2 / 4 / 6 becomes 2 / 4 / 5. The debug chassis retains its previous
uncapped behavior. The standard kit needs two effective points. Deficit
turns positive-draw effects off while passive modules remain functional.

Primary weapons use native weapon verbs and projectiles. Auxiliary Machine
Gun and Secondary Pistol emit real projectiles on manual cast, not automatic
turrets; for this iteration the burst is emitted together. Smoke Visor casts
a native smoke projectile at the chosen cell. Their vanilla ability state is
owned by their exact installed module as before. No AI autocast is enabled
for the new targeted module abilities yet.

The GDD left fabrication work, skill, mass, market value, exact warmups,
cooldowns, auxiliary range/accuracy and smoke radius open. The XML contains
initial provisional values, to be tuned by actual play. Smoke: range 5,
radius 3, cooldown 30 s. Auxiliary MG: range 23, 6 x 5 damage, cooldown 25 s.
Secondary Pistol: range 16, 2 x 16 damage, cooldown 18 s. The two burst
abilities use a base hit probability modified by the machine's shooting
accuracy and distance, with native projectile interception. Cargo Frame
modifies the native CarryingCapacity stat; packed cargo and caravan
integration are not authored here.

Art is temporary: Legacy uses the original debug torso/head layer set;
all three head modules share the helmet template and all three shoulder
modules share the shoulder template for now. The physical defs are distinct.
Weapons and item icons use temporary existing Core textures. The current
renderer has no dedicated offhand/utility/reactor overlay layer; final
artwork and any corresponding extra render layers remain separate tasks.

## Manual playtest handoff

Build with the existing script against an installed RimWorld 1.6, copy the
resulting artifacts/Wartroopers directory to Mods, enable Harmony and this
mod. No automated test or harness was run for this milestone; only source
review. Build and in-game behavior have not been verified in the development
environment.

1. Research the two projects in order. The Architect menu and Bills tab
   must unlock the correct chassis and recipes, with exact material totals.
2. Complete a normal Legacy construction: one pawn, no pilot and no items.
   Save/reload during construction and after completion. Check no duplicates.
3. Craft and stock the six standard-kit items. Install the exact stock items
   using the Wartrooper tab, with and without the docking bay. Check six
   mounted slots, power 2/4, and no free items on save/load or repair.
4. Board, draft, walk, fire, disembark and reboard; confirm pilot identity
   and mounted gear survive reload. Remove the reactor: the visor and
   servo bonus should switch off but unpowered weapons remain usable.
5. Install Compact Cell, then Oversized Reactor. Check effective vs raw
   output and movement penalty, replace the standard parts with alternatives
   and see localized armor/global plating, sight and carry-stat changes.
6. Fire the five primary weapons and three active module abilities. Try
   to activate smoke without power. Replace a module on cooldown and install
   it again. Check the same cooldown and real projectile/armor behavior.
7. Damage/destroy the chassis, verify safe pilot ejection and equipment
   recovery; repair and reconstruct parts, and check mount effect restoration.

## Outside this milestone

Production T1/T2, T3, natural faction loadouts and raid generation,
persistent enemy machine/pilot pairs, quest-site integration, Abandoned
Battlefield, Repair Until Movable, packing and trade are separate gameplay
milestones. The existing debug enemy incident remains a debug-only fixture.
