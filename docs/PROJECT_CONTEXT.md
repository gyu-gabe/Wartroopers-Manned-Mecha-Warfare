# WARTROOPERS: Manned Mecha Warfare

## Project / Repository Identity

**Official title:** `WARTROOPERS: Manned Mecha Warfare`

**Canonical repository:** [https://github.com/gyu-gabe/Wartroopers-Manned-Mecha-Warfare](https://github.com/gyu-gabe/Wartroopers-Manned-Mecha-Warfare)

**Machine terminology:** Wartrooper (singular), Wartroopers (plural), WT (abbreviation).

Wartroopers are an original category of humanoid, manned combat machines within the
RimWorld setting. Their distinct chassis, pilot and physical equipment define
their combat roles. This name is a mod-authored extension of RimWorld's military
technology; it is not a claim that this category exists in the game's canon.
The mod has no separate original-universe lore or inherited fictional chassis,
technology grades, factions, manufacturers or story. Design its content to feel
native to RimWorld without requiring or advertising another content mod.

The development baseline already implements the debug Wartrooper lifecycle,
native controls, hostile combat and recovery, pilot and machine abilities,
modular equipment, workshop service, anatomy, visual layers, livery and inspect UI.
The agreed T0–T2 production design, tuning baseline, equipment catalog, faction integration, recurring enemy pilots and Abandoned Battlefield are now recorded in [WARTROOPER_GAMEPLAY_DESIGN.md](WARTROOPER_GAMEPLAY_DESIGN.md). The next phase is regression QA and first production content. T3 is explicitly deferred until after campaign playtesting.
Use dedicated branches from main for development.

The new identity includes the package ID `gyugaze.wartroopers`, the
`Wartroopers` C# namespace and assembly, `WT_` DefNames and translation keys;
old prototype saves are not migrated. Art, systems and historical Git evidence
are preserved. Target version remains RimWorld 1.6 pending a separate migration.

The mod is not a general vehicle framework or total overhaul. Wartroopers
reshape warfare without requiring the player to use them, and conventional
infantry and purpose-built anti-mecha tactics remain viable.

---

## 0.5. Terminology: Mecha / Wartroopers Are Not Biotech Mechs

This distinction is architectural, not cosmetic.

A Wartrooper is a custom humanoid pilotable **mecha / Wartrooper** implemented by this mod. It is not a RimWorld Biotech controllable mech.

Normal Wartrooper operation must not depend on Mechanitors, Overseers, command range, bandwidth, mech control groups or other Biotech controllable-mech semantics.

If vanilla routes a Wartrooper through those systems, treat that as a classification/integration bug. Fix the Wartrooper classification or bridge it into ordinary Pawn control rather than accepting the behavior or recreating Pawn controls as custom buttons.

The intended model is:

```text
Wartrooper = custom Pawn-based humanoid mecha
Pilot = Pawn stored inside it
Control = ordinary Pawn control semantics wherever practical
```

Biotech may coexist with this mod, but it is not the architectural basis of Wartroopers.

---

## 1. Project Goal

This project is a **RimWorld mod centered around humanoid mecha warfare and pilotable humanoid mechs**.

The intended fantasy is much closer to **Super Robot Wars Original Generations** than to a generic vehicle framework.

Reference points for the kind of design language intended:

- Gespenst
- Huckebein
- Wildraubtier
- Guarlion
- other humanoid military/mecha platforms with distinct combat roles and specializations

The goal is **not** to create a public generic vehicle framework.

The internal framework only needs to support this mod and its own content.

Do not design for third-party modders unless a future gameplay requirement explicitly demands it.

The long-term intention is for mechs to become a major new pillar of RimWorld combat without making them mandatory:

- player-controlled combatants frequently use humanoid mechs
- hostile factions can field pilots inside mechs
- enemy mechs can be disabled, recovered and potentially hacked
- different chassis fill different battlefield roles
- loadouts allow specialization
- pilots remain meaningful characters rather than being replaced by the machine
- a destroyed or disabled mech is a physical object/unit with strategic value
- infantry and non-mech combat should remain strategically relevant
- specialized anti-mecha squads should be able to threaten or defeat mechs with the right preparation
- the presence of mechs should change battlefield priorities without turning every non-mech pawn into obsolete filler

The mod should eventually make battles feel closer to a tactical mecha setting than normal RimWorld infantry combat.

Balance, progression, research, faction composition and production content are now specified for the first playable T0–T2 build in [WARTROOPER_GAMEPLAY_DESIGN.md](WARTROOPER_GAMEPLAY_DESIGN.md). These remain development work, not implemented features.

The technical foundation is implemented as a development proof; the next priority is validating it and defining production content.

---

## 2. Core Design Principle

The fundamental model should be:

```text
WARTROOPER / MECHA = PAWN
PILOT = PAWN STORED INSIDE THE WARTROOPER
```

The mech should be a real RimWorld `Pawn`, not apparel worn by another pawn.

The pilot remains a separate real pawn and should be stored internally while embarked.

Conceptually:

```text
Pawn Mech
    |
    +-- Chassis identity / base stats
    |
    +-- CompPilotableWartrooper
    |       |
    |       +-- Pilot Pawn
    |
    +-- CompMechLoadout
            |
            +-- Weapons
            +-- Utility / secondary equipment
            +-- Power source
```

The exact implementation may differ if RimWorld APIs make another representation cleaner, but this gameplay model should remain intact.

### Pawn-first control rule

`Wartrooper = Pawn` also applies to input.

A piloted Wartrooper should feel like controlling a normal drafted pawn:

```text
select pilot -> right-click Wartrooper -> Board Wartrooper

select piloted Wartrooper -> R / normal draft command
right-click ground -> move
right-click hostile target -> attack
```

Multiple selected Wartroopers should accept ordinary group movement and attack orders.

Wartrooper-specific gizmos remain for chassis abilities. Disembark uses self right-click; six physical addon slots are controlled in the visual Wartrooper tab. Do not recreate basic Pawn controls as custom `Draft Wartrooper`, `Move` or `Fire` buttons.

---

## 3. Chassis

The **chassis is the core identity of the mech**.

A chassis should define things that belong intrinsically to the machine itself, such as:

- structural durability / health
- armor
- movement speed
- body size
- base mass / carrying capability
- power requirements
- available loadout capacity / hardpoints
- inherent abilities if appropriate
- sprite / rendering identity
- chassis-specific restrictions or traits

The design should support multiple humanoid chassis with different battlefield identities.

Examples of future specialization:

- general-purpose wartrooper
- scout / high-mobility wartrooper
- heavy assault wartrooper
- melee-focused wartrooper
- artillery/support wartrooper
- electronic warfare wartrooper
- high-end prototype wartrooper

Do **not** generalize the system for tanks, helicopters, cars, animals, ships, etc.

Those are outside the intended scope.

---

## 4. Add-ons / Loadout

The original illustrative slot model below is historical. The production design uses the current six physical categories, one each, with distinct kit/standalone modules and the reactor efficiency soft cap specified in [WARTROOPER_GAMEPLAY_DESIGN.md](WARTROOPER_GAMEPLAY_DESIGN.md). Read Section 23 and the modules contract for implemented behavior.

The loadout system should stay intentionally small and readable.

Avoid Coventech-style slot explosion and giant UI layouts.

Do not create highly granular physical slots unless gameplay later proves they are necessary.

A simple logical model is preferable, for example:

```text
Weapon
Utility
Power
```

Potentially another category can be added later if there is a strong gameplay reason, but avoid speculative architecture.

A chassis may define capacities such as:

```text
Weapon slots: 2
Utility slots: 1
Power slots: 1
```

A heavier chassis may have more.

The purpose is to allow meaningful specialization without turning mech configuration into inventory-management hell.

### Current physical loadout foundation

The debug Wartrooper has one physical slot in each of six categories: `Head`, `Shoulder`, `Weapon`, `Offhand`, `Utility`, and `Power`. The compact visual tab displays the exact installed Things and derived power state, and queues physical installation, replacement, or removal through Construction jobs. One ordered intent per category persists across save/load; no UI action directly transfers a Thing.

Installed weapons are physical RimWorld Things. The Wartrooper's normal equipment tracker is their sole authoritative owner, while `CompWartrooperLoadout` owns capacity, explicit category eligibility and safe mutation. A compatible item must opt in through `WartrooperAddonExtension` as `Weapon`; being an ordinary equippable RimWorld weapon is insufficient.

The default weapon is definition-driven and initialized once. Removing, losing or destroying it never causes a replacement to appear on respawn, recovery or reload. Installation, removal, downing, recovery, hacking, world transfer and destruction preserve the exact object identity. Recovery reclaims only the remembered weapon that vanilla actually dropped near the chassis; it never searches by definition or steals an identical neighbor.

Utility and Power use separate physical ThingOwners inside the Wartrooper loadout. Power provides a static capacity budget and Utility consumes it. Insufficient power is a valid installed configuration whose Utility effect remains inactive. Power never replaces the pilot and currently powers neither the chassis core nor abilities.

The first Utility is a +1 MoveSpeed Mobility Booster drawing two points. The Reactor provides two points and the weak cell one. These are deterministic development values without batteries, fuel, heat, recharge or temporal drain. Player-facing service is implemented; production content and broader balance remain later work.

---

## 5. Weapon Philosophy

Weapons should behave primarily like **weapons**, not autonomous turrets.

This is an important departure from Coventech.

Default expected interaction should follow ordinary drafted-Pawn combat:

```text
select drafted Wartrooper
right-click hostile target / issue normal attack order
Wartrooper attacks that target until the ordered job ends or is cancelled
```

"Manually controlled" means the player chooses the target. It does not mean issuing a new fire command for every burst.

Where practical, use RimWorld's normal combat concepts such as:

- `Verb`
- `VerbProperties`
- projectiles
- range
- cooldown
- line of sight
- targeting
- armor penetration
- accuracy systems

The mech's weapons should feel like manually controlled pawn weapons.

### Fire At Will

A drafted player Wartrooper uses RimWorld's ordinary **Fire At Will** toggle. With a valid pilot and Fire At Will enabled it may acquire nearby hostile targets through vanilla drafted-pawn combat behavior. Turning it off suppresses automatic ranged acquisition while preserving explicit right-click and **B** attack orders. An empty Wartrooper remains completely inert in either state.

Future autonomous fire-control equipment may add behavior beyond this ordinary drafted-pawn toggle, such as independent weapon systems or operation without direct pilot control. It is not required for vanilla Fire At Will semantics.

---

## 6. Pilot Role

The mech and pilot must remain distinct entities.

The chassis should determine the physical capabilities of the machine.

The weapon should determine the physical capabilities of the weapon.

The pilot should influence how effectively the machine is used.

Possible future pilot influence:

- accuracy
- aim time
- melee effectiveness
- evasion
- ability cooldowns
- energy efficiency
- specialized piloting bonuses

Do not prematurely design a full custom pilot skill system.

Normal RimWorld skills can be bridged first where useful.

An excellent pilot in a mediocre chassis should still be meaningfully different from a poor pilot using the same chassis.

Likewise, capturing an enemy ace's mech should not automatically mean capturing the ace's combat proficiency.

---

## 7. Default Mech State

Normal mechs should require a pilot.

Default expectation:

```text
No pilot -> mech cannot move or fight, regardless of faction
Pilot present -> mech can be controlled
```

Autonomous mechs or drone control can become a future specialization through explicit equipment or special chassis behavior.

Do not make autonomous operation part of the initial foundation.

---

## 8. Recovery, Disablement and Hacking

Battlefield recovery is intended to become an important part of the gameplay loop.

A hostile mech should not simply be equivalent to a normal corpse or dropped weapon.

Desired future loop:

```text
fight enemy mech
    ->
disable / down it
    ->
enemy pilot may be killed, incapacitated or ejected
    ->
mech remains on battlefield
    ->
player may attempt recovery / hacking
    ->
captured chassis can potentially be repaired and reused
```

This creates a meaningful distinction between:

- destroying a mech
- disabling a mech
- killing or incapacitating its pilot
- recovering the chassis

### Current recovery and hacking foundation

The first player-owned disabled-chassis vertical slice is implemented with Pawn health as the source of truth. A recoverable disabled chassis is the same spawned `WartrooperPawn` while downed, alive, not destroyed and empty after pilot ejection. Do not add a parallel saved disabled Boolean.

The current recovery operation is a Dev Mode-only technical proof: it repairs only until normal Pawn health evaluation clears downing, preserves the same Wartrooper identity, leaves it empty/inactive and requires normal reboarding. It is not a final repair economy.

Ownership conversion begins with an explicit **Hack Wartrooper** job. A free player colonist must reserve and reach a living, empty Wartrooper that is either hostile or factionless, advance persistent Intellectual-scaled progress and remain eligible throughout. The chassis may be mechanically disabled or healthy-but-abandoned. Player-owned and neutral/friendly faction-owned Wartroopers are never acquisition targets. Completion changes the faction of that exact `WartrooperPawn` through the normal faction API. The chassis remains disabled and must still pass through recovery and boarding. Hacking defence, costs and presentation remain provisional; persistent progress, Intellectual scaling, identity preservation, acquisition eligibility and the post-hack state are durable.

The hostile-pilot and first enemy-raid vertical slices are implemented. Machine operation is faction-agnostic but requires a real same-faction functional pilot in the cockpit; player order eligibility and hostile AI eligibility are separate gates. One development action creates an isolated hostile Wartrooper fixture. A second development-only incident creates a deterministic mixed raid containing ordinary infantry and one piloted Wartrooper through vanilla edge arrival, immediate-attack strategy and assault Lord machinery. The contained pilot is never a parallel spawned raider.

The active raid and retreat states survive fresh-process save/load. Downing removes the empty chassis from hostile Lord control and transfers the exact ejected pilot into the same raid Lord. Hacking removes stale hostile Lord control before converting the same Wartrooper; recovery and player boarding reuse that chassis. An operational piloted Wartrooper follows a vanilla exit-map job during retreat and retains exclusive cockpit ownership when it becomes a world pawn. This remains a focused development fixture: general faction composition, raid frequency and production spawning are later work.

---

## 9. The Attached Legacy `.rar`

A file named approximately:

```text
Test Mech.rar
```

will be attached to this Work task.

This archive is an **old vibecoded RimWorld mod/add-on** created earlier in the year with Gemini.

Its code quality is expected to be inconsistent.

Treat it as:

```text
BEHAVIORAL REFERENCE
EDGE-CASE DOCUMENTATION
OLD EXPERIMENTAL IMPLEMENTATION
```

Do **not** treat it as the architecture for the new project.

Do **not** blindly port or preserve its code structure.

### What the old project contains

The old project appears to include:

- hacking of hostile mechs
- emergency ejection when a mech dies or becomes downed
- protection against pilots/passengers disappearing when the mech dies
- pilot psycasts usable while inside a mech
- support for mech-owned abilities
- skill forwarding / inheritance from pilot to mech
- work around `Map` / `Position` assumptions for embarked pawns
- protection against game-over logic when the last living colonist is inside a mech
- protection against temporary-map cleanup while living pawns remain inside mechs
- mech repair behavior
- enemy mech pilot/passenger configuration
- a custom mech UI
- various Harmony patches and utility code

### Important legacy finding

The actual DLL packaged in the old mod corresponds to the older source project.

There is also another source directory/version in the archive that appears to be a later or abandoned experiment and was not the code actually shipped in the DLL.

When studying behavior, prioritize the source corresponding to the packaged DLL.

### Known ugly legacy patterns

The archive contains several hacks that should **not** automatically survive into the new implementation, such as:

- reflection-based discovery of internal Coventech containers
- global Harmony patches used to fake `Map` and `Position`
- targeting behavior discovered through overload/parameter inspection
- UI code with hardcoded physical slots
- text matching in float menus to identify Coventech actions
- swallowed exceptions
- code tightly coupled to Coventech internals
- potentially free repair behavior in the actually compiled version
- other vibecoded shortcuts

These are useful because they expose the edge cases we must account for.

They are not requirements for the new architecture.

---

## 10. Coventech Relationship

The new mod must be **independent of Coventech Mechsuit Framework**.

Do not make Coventech a dependency.

Do not reference Coventech assemblies in the new core.

Do not require Coventech XML definitions.

Do not design new code around Coventech classes such as its mech suit component, component tracker, boarding jobs, mech parts, or generation systems.

The previous archive depended heavily on Coventech and therefore contains calls to Coventech classes.

Those calls are evidence of desired behavior, not reusable architecture.

### Clean implementation rule

Implement the new system from scratch using RimWorld / Verse / Harmony APIs and the author's own gameplay requirements.

Do not copy Coventech internal source code into this project.

Studying observable behavior and using the author's own legacy add-on as reference is fine.

The new implementation should be structurally independent.

---

## 11. What the Old Add-on Already Taught Us

The old project already exposed several RimWorld edge cases that the new implementation must eventually handle.

Examples:

### Embarked pawn existence

A pawn stored inside another pawn may no longer be spawned on the map.

Some systems still need to understand that this pawn exists and is alive.

This affects things such as:

- game-over detection
- map cleanup
- abilities
- psycasts
- skill access
- faction logic
- world-pawn handling

### Mech death

The pilot must never silently disappear because the mech was destroyed.

Expected behavior:

```text
mech is downed or killed
    ->
pilot is safely removed from internal container
    ->
pilot is spawned/ejected onto the map when possible
    ->
appropriate damage/consequences may be applied
```

Passengers may be supported later only if actually needed.

The first version should focus on a single pilot.

### Psycasts / abilities

The old mod demonstrated that pawn abilities frequently assume:

- caster is spawned
- caster has a map
- caster has a position
- targeting begins from caster position

A proper bridge will be needed if embarked pilots are allowed to use abilities through the mech.

Do not begin with the most complex ability bridge.

This should come after the basic mech lifecycle is reliable.

### Enemy raids

Enemy pilots inside mechs introduce interactions with:

- faction
- AI
- Lords
- raid behavior
- death/downed state
- target selection
- map exit
- recovery

This should be implemented deliberately rather than assumed to work automatically.

---

## 12. Internal Components — Suggested Direction

Names are provisional.

A clean internal API could look conceptually like this:

```text
CompPilotableWartrooper

Pilot
HasPilot

CanBePilotedBy(Pawn pawn)
TryBoard(Pawn pawn)
TryDisembark()
EmergencyEject()
```

And:

```text
CompWartrooperLoadout

InstalledWeapon
RememberedDroppedWeapon

CanInstallWeapon(...)
TryInstallWeapon(...)
CanRemoveWeapon(...)
TryRemoveWeapon(...)
```

Avoid reflection where our own explicit API can solve the problem.

Because the framework only supports this mod, simplicity is more valuable than abstract extensibility.

---

## 13. Original MVP contract and regression checklist

The original debug machine established this vertical slice. Revalidate these behaviors before expanding production content:

1. spawn Wartrooper
2. select pilot -> right-click Wartrooper -> Board Wartrooper
3. pilot walks over and is stored correctly
4. piloted Wartrooper becomes normally draftable
5. `R` drafts/undrafts
6. normal right-click movement works
7. normal right-click attack works
8. the chosen attack continues beyond one burst until normal job completion/cancellation
9. group movement/attack works for multiple selected Wartroopers
10. save and reload while embarked
11. same pilot still exists correctly inside
12. disembark restores the pawn
13. downed Wartrooper safely ejects pilot
14. dead/destroyed Wartrooper safely ejects pilot
15. unpiloted Wartrooper cannot operate

### First candidate manual result

The first lifecycle candidate successfully proved boarding, explicit pilot ownership, save/load, multiple simultaneous embarked pilots, disembarking, no-game-over while all colonists were embarked, unpiloted inactivity and death ejection.

Human testing rejected its temporary control layer because:

- boarding was initiated backwards from a Wartrooper gizmo
- `R` did not draft normally
- ordinary movement produced `Out of command range`
- custom Move/Fire buttons were required
- fire stopped after one forced burst
- group attack behavior did not match ordinary Pawn control

Those are implementation failures, not intended UX.

Before extending production content, the baseline must still pass ordinary Pawn-style control with **no Mechanitor/Overseer/command-range requirement** while preserving the already working pilot ownership/save/ejection lifecycle.

---

## 14. Recommended Development Order

The original milestone order was incremental; already integrated systems remain part of the baseline.

Suggested order:

```text
1. Core Wartrooper pawn
2. Pilot container
3. Boarding / disembarking
4. Ordinary Pawn-style draft/control integration
5. One manually targeted weapon using normal ordered combat
6. Group movement/attack semantics
7. Save/load reliability
8. Downed/death emergency ejection
9. Recovery of disabled chassis
10. Hacking
11. Enemy pilots / hostile Wartroopers
12. Game-over and map-retention edge cases
13. Pilot skill bridging
14. Wartrooper abilities
15. Pilot abilities / psycasts
16. Physical single-Weapon loadout foundation (implemented)
17. Power / utility add-ons
18. Proper UI (implemented)
19. Additional chassis/content
20. Progression/research
21. Balance
22. Faction-wide Wartrooper integration
```

Do not rigidly obey this order if implementation realities require small changes, but preserve the principle:

```text
prove lifecycle first
then gameplay systems
then content
then polish
```

---

## 14.25. Proven Map and World Lifecycle

The map-retention milestone establishes a strict ownership rule for every living pilot. At any moment the pilot is owned directly by exactly one of: a map, a spawned Wartrooper cockpit, a world-owned Wartrooper cockpit, `WorldPawns` or `PilotRecovery`.

Map removal detaches nested pilots before vanilla recursively enumerates map pawns. Free player colonists move to `PilotRecovery`; other pilots move to direct world-pawn ownership; the empty chassis continues through vanilla cleanup. A player pilot that exits the map inside a Wartrooper keeps the outer world pawn alive. Destroying that off-map Wartrooper moves the same pilot to recovery. Vanilla may still garbage-collect escaped hostile Wartroopers, and that transaction intentionally discards the nested hostile pilot with the chassis.

Automated tests cover the core of abandonment and temporary-map removal on a legitimate vanilla-generated secondary map. Full caravan boarding, gravship integration and transport-pod UI remain later gameplay work.

## 14.3. Proven Pilot Combat Skill Bridge

Shooting and Melee now matter through the real Pawn stored in the cockpit. The live pilot's vanilla Shooting contribution feeds `ShootingAccuracyPawn`; the live Melee contribution feeds `MeleeHitChance`. Wartrooper combat awards the corresponding vanilla-formula experience to that exact pilot for player and hostile operation.

The chassis owns no skills and stores no copied progression. Swapping pilots changes effectiveness immediately, save/load preserves the pilot's original records, ejection removes the contribution, and recovery alone cannot restore it. Pilot capacities, traits, genes, ideology, apparel and hediffs are deliberately excluded. Dodge, aim time, cooldown, movement, abilities and any custom Piloting system remain deferred.

## 14.4. Proven Machine-Owned Wartrooper Ability

`WT_DebugWartrooperOverdrive` proves an intrinsic ability whose owner, caster, cooldown and temporary effect are the Wartrooper Pawn. A valid pilot enables operation but never receives or copies the ability state. The normal Core ability tracker, `Command_Ability`, casting job, cooldown and temporary hediff remain responsible for the complete lifecycle.

Fresh-process tests preserve the same ability instance and remaining effect/cooldown through loading, disembark, pilot replacement, downing, recovery, hostile capture and another load. A hostile operational Wartrooper can self-cast the same ability through its existing vanilla combat ThinkTree and then continue fighting.

The 300-tick effect, 900-tick cooldown and MoveSpeed modifier are deterministic development values rather than final balance. The next canonical milestone is pilot abilities and psycasts owned by the contained Pawn.

---

## 14.45. Proven Embarked Pilot Ability Bridge

An embarked pilot keeps every personal ability, psycast, cooldown and psychic resource on the original pilot Pawn. The operational Wartrooper supplies the spawned map position, target origin, warmup actor and job host required by RimWorld, Royalty, VEF and VPE pipelines. It never receives a copied pilot ability, ability tracker, VEF component, VPE state or psychic resource.

The selected Wartrooper forwards supported real vanilla, Royalty and VEF commands. Unsupported owner-dependent VPE warmups are blocked with a reason. Self abilities still affect the pilot, targeted and ground abilities originate from the current Wartrooper position, pilot swaps move no state, and disembark/ejection cancel transient targeting safely. Hostile Wartroopers can use AI-valid pilot abilities while the same ownership rules remain in force.

Compatibility is deliberately pipeline-based. Core has no VEF/VPE reference. The optional VEF assembly loads only with VEF and uses its public ability objects and job driver. The later compatibility-first core removed the experimental VPE warmup adaptation; owner-dependent VPE warmups are unsupported while embarked. Mods that bypass both supported ability pipelines or require a truly spawned owner may need their own later adapter. Ability loadouts remain outside this milestone.

## 14.5. Combined-Arms Principle

Mechs are intended to become common and dangerous military assets, but they must not be the only valid way to play.

The mod should support colonies that:

- invest heavily into their own mech forces
- field only a small number of elite Wartroopers
- recover and reuse enemy machines
- specialize in disabling and hacking hostile Wartroopers
- deliberately avoid using mechs and instead build dedicated anti-mecha infantry forces

Future anti-mecha options may include things such as:

- EMP / electronic disruption
- high-penetration weapons
- heavy anti-materiel weapons
- dedicated launchers
- sabotage
- hacking
- specialized close-range weapons
- targeting pilots or vulnerable systems where mechanically appropriate

These examples are future design space, not MVP requirements.

The important rule is:

```text
Mechs should reshape warfare.
They should not invalidate the rest of RimWorld warfare.

### Permanent humanoid Wartrooper damage foundation

The debug chassis now uses the original 25-part `WT_HumanoidWartrooperBody`. Real Pawn body parts and capacities degrade Manipulation, Moving, and Sight. Torso/Core loss destroys; Head/Cockpit loss or incapable Moving disables; accumulated peripheral injury, pain shock, Manipulation, and Sight do not define Wartrooper death.

Internal Cockpit injury can transfer definition-driven damage to the exact contained pilot through normal human damage and armor. Contained pilots receive normal ThingOwner/Pawn temporal simulation with independent JobTracker execution suppressed, and Downed or Kill transitions eject before ownership or corpse creation can become invalid. A healthy hostile or factionless Wartrooper abandoned by its pilot is inert and hackable.

The exact pilot may self-tend through a save-safe Wartrooper job using only their own inventory and Medicine skill. Development recovery no longer reconstructs missing parts. Construction work, material reconstruction, timed hacking redesign, Docking Bays, and service logistics remain assigned to the next Wartrooper Service & Docking milestone.
```

---

## 15. Explicit Non-Goals for Early Development

Do not implement these until the foundation is proven:

- public framework/API
- third-party mod support
- generic vehicle support
- large slot system
- giant mech customization UI
- passenger system unless needed by actual content
- complex heat simulation
- advanced power simulation
- custom pilot skill trees
- autonomous AI mechs
- automatic fire-control systems
- multiple chassis
- huge weapon catalog
- research balance
- faction balance
- Combat Extended compatibility
- multiplayer compatibility
- cross-mod compatibility matrix
- elaborate visual effects
- final art

Avoid speculative engineering.

If a system has no current gameplay requirement, leave it out.

---

## 16. UI Direction

The old custom UI may be studied to understand what information the author wanted visible.

Do not preserve its layout.

The old UI was considered too large and visually poor.

The new UI should prioritize clarity.

Likely useful information:

- chassis name
- pilot
- structural condition
- installed weapons
- utility equipment
- power source
- relevant mech stats
- embark/disembark controls
- later: recovery/hacking state

Avoid recreating Coventech's very large slot-heavy interface.

Do not spend custom UI space recreating normal Pawn controls. Drafting, movement and ordinary attack orders belong to normal Pawn interaction semantics.

The implemented Wartrooper inspect tab is compact and data-driven. It identifies and renames the chassis, shows real health-derived condition, reads the exact cockpit pilot and physical Weapon/Utility/Power objects, and exposes derived addon power without saving display copies. Pilot inspection reuses vanilla character and health drawers on the contained Pawn without temporary spawning. Hostile and factionless Wartroopers use the same panel read-only. Existing command bars remain authoritative for combat, Wartrooper abilities, pilot abilities and psycasts.

---

## 17. Source Control / Git Workflow

Use a dedicated feature branch.

Do not develop directly on `main`.

Before implementation:

- inspect repository state
- confirm RimWorld target version
- confirm required references
- establish a clean baseline
- create a dedicated feature branch

During implementation:

- create coherent commits at important milestones
- keep commits reviewable
- use descriptive commit messages
- avoid mixing unrelated refactors with feature work
- do not rewrite published history
- avoid giant one-shot implementation dumps

Suggested milestone commits might resemble:

```text
feat: add pilotable mech component and pilot container
feat: implement boarding and disembarking
feat: add manual mech weapon control
fix: preserve pilot state across save and load
feat: add emergency pilot ejection on mech disablement
```

The exact wording is not important.

The history should make major systems easy to inspect or revert.

---

## 18. Testing Philosophy

This project is being developed heavily through AI-assisted coding.

Therefore favor systems that can be tested with obvious outcomes.

Use RimWorld Dev Mode aggressively.

For every important feature, define a reproducible manual test.

Examples:

```text
TEST: Board mech
Expected:
- pilot leaves map
- pilot exists inside mech
- no duplicate pawn
- mech becomes controllable
```

```text
TEST: Save/load while boarded
Expected:
- pilot reference survives
- no duplicate pawn
- no world-pawn corruption
- mech remains controllable
```

```text
TEST: Kill mech
Expected:
- pilot is not destroyed with container
- pilot is spawned/ejected when possible
- save remains valid
```

Prefer one working vertical slice over large amounts of untested infrastructure.

---

## 19. Coding Philosophy

This project may be implemented primarily through vibecoding / AI-assisted development.

That is acceptable.

However, the codebase must be kept understandable enough that bugs can be isolated.

Priorities:

```text
explicit state
small components
minimal reflection
minimal global patches
clear ownership
clear lifecycle
few abstractions
reproducible tests
incremental commits
```

Avoid architecture created only because it "might be useful later."

Do not create generic factories, provider hierarchies, public APIs or extension systems unless a real mod feature needs them.

The framework is allowed to be opinionated because it belongs to one mod.

---

## 20. Long-Term Gameplay Vision

Once the foundation is mature, the mod should support a setting where humanoid mechs become central to faction warfare.

Possible future combat compositions:

```text
5 infantry
2 light humanoid mechs
1 command / specialist mech
```

or:

```text
several standardized general-purpose wartroopers
1 high-end ace unit
support infantry
```

Different factions can eventually develop identities through:

- preferred chassis families
- different levels of mech technology
- standardized vs improvised loadouts
- specialist wartroopers
- elite pilots
- recovered or stolen equipment
- autonomous systems where appropriate

A disabled enemy mech should create a tactical dilemma:

```text
destroy it now
or
risk recovering it later
```

The value of a battlefield mech wreck should be tangible.

This is one of the intended pillars of the mod.

---

## 21. Most Important Constraint

Do not attempt to build "the ultimate RimWorld mech framework."

Build the smallest stable system that supports **this specific humanoid-mech game**.

When choosing between:

```text
generic architecture that could support anything
```

and:

```text
simple architecture that cleanly supports the actual mod
```

prefer the second.

The intended end result is **WARTROOPERS: Manned Mecha Warfare**: a RimWorld mod where humanoid mechs become a major part of planetary warfare through specialized chassis, modular loadouts, enemy mech pilots, battlefield recovery and meaningful anti-mecha counterplay.

Everything else is subordinate to making that loop reliable and fun.

---

## 22. Wartrooper Service and Docking milestone

The garage loop was implemented and integrated into the baseline.

- Construction repairs real mechanical injuries and gains XP; Wartroopers do not heal structural damage naturally.
- Recoverable common-ancestor missing parts require chassis-defined work and physical Steel, then restore through the normal health API.
- Torso and Core remain fatal and cannot be reconstructed.
- hostile or factionless empty Wartroopers own persistent Intellectual-scaled hacking progress with Core-only feedback and no Odyssey dependency.
- boarding takes 300 ticks normally and 60 ticks on the derived 3x3 Docking Bay.
- Docked repair, reconstruction, and module service run at five times normal work speed.
- the visual Wartrooper tab queues exact stored Things in all six physical addon categories for Construction service, up to one ordered intent per category.
- active worker-specific service locks combat and every ability path while preserving the exact pilot, body, loadout, ability instances, and cooldowns.
- undocked removals drop exact modules nearby; docked removals and replacements queue same-worker hauling into valid nearby storage.

## 23. Modular Wartrooper Anatomy / Loadout 2.0

The permanent machine vocabulary is `Chassis`, `Head`, `Shoulder`, `Primary Weapon`, `Offhand`, `Utility`, and `Power`. Chassis is the actual `WartrooperPawn` definition and cannot be equipped or removed. The six configurable categories each have capacity one on the development chassis. Weapon stays in `Pawn_EquipmentTracker`; every other category has one dedicated physical `ThingOwner`. The old serialized enum values remain fixed and the three new categories are appended.

Module effects derive from the exact installed Thing. Passive projections require the configured body-part-group mount. Powered projections additionally require the generalized global static budget to cover the sum of every positive non-Power draw. A deficit disables every positive-draw powered effect together; it does not remove modules or passive effects. Reconciliation restores missing projections and removes stale ones after load, power changes, and body reconstruction.

The development Sensor Helmet changes real Wartrooper Sight and therefore normal ShootingAccuracy calculation. The Beam Sword retains its Manipulation penalty without power and gains a normal melee verb with power. The zero-draw Shield retains its passive cost and contributes armor only to configured body groups while vanilla `ArmorUtility` owns resolution. The Shoulder System's exact Thing deep-owns its normal Ability and cooldown, so storage, save/load, pilot replacement, and transfer to another Wartrooper preserve state.

Wartrooper weapons are ordinary haulable and storable Things, but central equipment eligibility rejects their use by ordinary Pawns and rejects unmarked human weapons on Wartroopers. Service, hacking, world ownership, mount destruction/reconstruction, downing, and salvage preserve exact physical identities. The Test Wartrooper composes Torso, intrinsic chassis Head, physical Helmet, and physical Shoulder through native render nodes. Primary/secondary masks and separate visor overlays support chassis-owned livery; see `WARTROOPER_RENDERING.md` and `WARTROOPER_ART_TEMPLATE.md`. Weapon sockets remain deferred.


## Compatibility-first core candidate

The current implementation contract is in ARCHITECTURE.md and COMPATIBILITY_CORE.md. Wartrooper-native execution and pilot-owned state replace the earlier scoped spatial projection. Contained pilots receive ordinary temporal ticking with independent jobs suppressed. The subclass remains for local lifecycle safety; exact thingClass injection remains a stated compatibility boundary. VEF is an explicitly packaged framework adapter. VPE owner-dependent warmup is unsupported while embarked and its generated-lambda transpiler is removed. No production chassis, research, faction content or new balance was part of that core milestone. Production design is now recorded separately; its implementation and playtesting remain next.
