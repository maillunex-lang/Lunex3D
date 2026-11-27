# AL-08 · Import Acceptance Checklist

For Unity owner after physical import (Cycle 5 package).

## Package gates (pre-Unity)
- [x] Manifest ready rows: 203
- [x] Dry-run bytes MB: 52.92
- [x] Entity asset rows: 199 (~61.7 MB)
- [x] Editor importer sources present under Tools/AL-08-Prep/Editor/
- [x] Proposed shaders present (uncompiled)

## Requires Unity compile / Play Mode
- [ ] Copy Editor scripts Tools/AL-08-Prep/Editor → Assets/AL08/Editor
- [ ] Copy proposed shaders into Assets/AL08/Generated/Shaders (label non-original)
- [ ] Menu Lunex/AL08/Coast Import Dry-Run
- [ ] Execute import when dry-run clean
- [ ] Open Assets/AL08/Scenes/SaltyHarbor_Chapter1.unity
- [ ] Hierarchy TRS vs AL-03-COAST-RECOVERY objects sample (≥20 props)
- [ ] Water material uses proposed shader + adaptation textures (not fake original GUIDs)
- [ ] Fog/ambient/sun match RENDER-SPEC within ~10%
- [ ] URP sky + reflection probes assigned (documented non-original)
- [ ] NavMesh bake on walksurface; player walks birth→spider path
- [ ] Chapter1 spawns: 6 NPC + spider packs visible
- [ ] Minimap control points UV match MINIMAP-CALIBRATION (±2px after flip check)
- [ ] No Darklord gameplay scripts on imported objects
- [ ] Missing dependency report reviewed (12 coast + AL-04 absents)

## Visual compare (sky/water)
- Capture Darklord reference frame if available; compare Lunex pier/water/horizon.
- Water MainAlpha≈0.528, ReflectionAlpha≈0.676, fog linear 15→141.7
- Mark any reconstruction in scene notes / Prefab labels: `AL08_RECONSTRUCTED`
