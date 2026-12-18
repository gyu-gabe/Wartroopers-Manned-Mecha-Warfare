# Validation

## Active workflow

Use builds, static/XML/package validation and pure policy checks during implementation.
They do not start RimWorld. At the completed candidate run ONE disposable quicktest
process. A second process is allowed only after a concrete failure and a fix.
Do not run historical Full/Smoke/phase/DLC/ability matrices.

```powershell
./scripts/Build.ps1 -RimWorldDir 'G:/SteamLibrary/steamapps/common/RimWorld' -PackageMode CoreOnly -Clean
./scripts/Test-Static.ps1 -RimWorldDir 'G:/SteamLibrary/steamapps/common/RimWorld'
dotnet run --project Tests/Policy -c Release
# Optional framework release is an explicit package choice
./scripts/Build.ps1 -RimWorldDir 'G:/SteamLibrary/steamapps/common/RimWorld' -PackageMode WithVEF -Clean
# Execute once at the completed milestone, with an authorized visible window
# for native Unity GUI events; Hidden cannot finish the current GUI stages.
./scripts/Run-LiveTests.ps1 -RimWorldDir 'G:/SteamLibrary/steamapps/common/RimWorld' -WithVEF -WithInstalledTrackers -Visible -RunName 'architecture-unique-name'
```

The current acceptance uses one controlled arena on a generated disposable map.
It covers truthful unspawned pilot state, health/needs/ordinary comps/inventory
and installed gene/psychic trackers, actual pilot and module second casts,
vanilla targeted/ground execution, one real Royalty psycast when installed,
one generic VEF framework cast/tick when requested, service lock families,
physical transactions with an injected despawn exception, blocked queue
selection, reconstruction target/cost invalidation, pilot swap/cancellation,
Wartrooper-vs-Wartrooper and infantry acquisition, ordinary combat jobs and four popup
bounds/screenshots. Optional CanaryDir loads an available mod as an unmodified
external canary in that SAME process; it never changes Wartrooper packaging.

Acceptance logs and screenshots are evidence, not a claim of complete visual
quality or universal compatibility. Every launched process must be reported,
including failures. Human QA owns broad save/load, long-duration gameplay,
down/death ejection regression, world/transport flows and the user's actual
mod-list UI. The old ability runner is retired; the historical suites linked below
are records for their original commits, not current executable instructions.

Before the identity change, the 2026-10-13 compatibility-core milestone required twelve focused launches
after explicit additional user allowances. Every attempt and its concrete
failure/correction is retained in the historical record linked below. The final a35a1bd
process passed the full flow, native Error count zero and the runner log gate.
The preceding process had passed mechanical assertions but was rejected after
image/log review found no-Lord duty errors which the old text filter missed.
Acceptance now checks the native error queue before declaring success.

## Evidence boundary

The rebrand changes package/Harmony IDs, XML DefNames, localization keys,
assembly/type names and serialized field keys. It does not migrate old prototype
saves. Start a fresh test colony; remove the previous prototype from the active
mod list before loading Wartroopers.

Historical lifecycle, compatibility and manual QA evidence belongs to the
pre-rebrand implementation. Raw reports in `test-results/` remain unchanged.
Read the exact baseline [validation record](https://github.com/gyu-gabe/Wartroopers-Manned-Mecha-Warfare/blob/2b21e0a96d2d5ccb695ef4e6caaba9c914335992/docs/VALIDATION.md)
and [compatibility acceptance](https://github.com/gyu-gabe/Wartroopers-Manned-Mecha-Warfare/blob/2b21e0a96d2d5ccb695ef4e6caaba9c914335992/docs/COMPATIBILITY_CORE.md).
No previous test result is asserted as a new Wartroopers runtime result.

For the renamed build, run the active build, policy, static/package and focused
acceptance workflow above against installed 1.6 references, then verify from a
fresh save: boarding, normal pawn controls, saving/reloading, down/death
ejection, enemies and hacking, service, render layers, paint, UI and abilities.
The rebrand itself adds no new gameplay, balance, content or compatibility.
