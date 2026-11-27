# AL-08 · Цикл №5 · Отчёт директору

Unity не запускался. Assets/Git/статусы не изменялись. Физическое копирование в `Assets` не выполнялось.

## Итог

| | |
|---|---|
| Coast ready к импорту | **203** файла / **52.92 MB** · objects **467** |
| Entity asset manifest | **199** строк / **61.7 MB** · GUID у всех · path missing **0** |
| Chapter-1 | monsters **2** id (14 точек) · NPC **6** · spiders **10** точек |
| Birth | (10,56) · dir **4.32 rad ≈ 247.518°** |
| Dry-run | ready=203 · sha_mismatch=0 · dry_run=true |
| Static validation | errors **0** |

Пакет готов для владельца Unity: не нужно заново исследовать тысячи исходников.

## 1. Импортный пакет побережья

- Манифест: `AL-03-COAST-IMPORT-MANIFEST.csv` (из цикла 4)
- Пакет: `AL-08-IMPORT-PACKAGE.json` — целевые папки `Assets/AL08/{Original,Generated,Scenes,Editor}`, шаги, meta policy
- Исключено: legacy Darklord gameplay scripts (`do_not_import`)
- GUID/.meta: preserve при `copy_source_meta_preserve_guid` и отсутствии конфликта; missing originals не фабрикуются

## 2. Автоматизация (вне Assets)

`Tools/AL-08-Prep/Editor/`:

- `CoastImportRunner.cs` — SHA-256, dry-run default, GUID conflicts, no foreign overwrite, idempotent same-SHA skip
- `CoastSceneBuilder.cs` — editable scene, render settings, hierarchy/nav stubs, TRS helpers
- `CoastImportWindow.cs` — menu `Lunex/AL08/...`
- `CoastImportModels.cs` — DTO

Копирование в `Assets/AL08/Editor` — только владельцем Unity в следующем цикле.

## 3. Графика

- `Tools/AL-08-Prep/Shaders/LunexCoastWaterURP.shader` — MainAlpha 0.528, ReflectionAlpha 0.676, DirectionUv/tiling/fog colors из `cs_haitan_water.mat`
- `LunexCoastTerrainBlendURP.shader` — splat stand-in вместо T4M scripts
- Небо/отражения: URP reconstruction; GUID `da976b1a…` / `0fcdbb9f…` absent
- Отсутствующие water textures — adaptation only, не original
- **Не компилировались** в этом цикле

## 4. NPC / монстры

`AL-08-ENTITY-RUNTIME.json` + `AL-08-ENTITY-ASSET-MANIFEST.csv`

Паук **100101005** (оригинал MonsterConfig):

- hp **638**, att **2**, def **217**, level **13**
- warning **5**, chase_dis **6**, patrol_speed **2**, chase_speed **0**, back_speed **5**
- rebirth_pram `100,100`, refresh_pram `3,2#5,3#7,3.5#10,7`
- base_exp **39**, default_skill **6000001**, prefab `monster_037_pre`

Предложенные настройки новой игры — отдельно в `proposed_gameplay_overrides` (не смешаны с оригиналом).

NPC префабы: NPC_034/027/028/015/024/029 — подтверждены на диске.

## 5. Глава 1

`AL-08-CHAPTER1-DATA.json` — сюжет GDD **не изменён**.

- Safe zone у birth
- 6 dialogue points
- 6 quest triggers (arrival → beacon → keeper → spiders → tower → seal order)
- Координаты с MapPoint / NPC selection цикла 4

## 6. Мини-карта / навигация

`AL-08-MINIMAP-CALIBRATION.md`

- 013.png **504×504**
- UV: `u=(x+24)/210`, `v=y/230` (+ optional flip)
- Control points: birth, Тиас, spider pack, tower NPC, corners
- block.bin 48320 bytes (header `mesh`)

## Требует Unity (следующий цикл)

1. Copy Editor → `Assets/AL08/Editor`, compile
2. Dry-run menu, затем execute copy
3. Copy/compile proposed shaders (label non-original)
4. Restore hierarchy TRS / materials / water
5. URP sky + reflection probes
6. NavMesh bake + chapter1 spawns
7. Minimap calibration QA
8. Visual compare water/fog/horizon

Чеклист: `AL-08-IMPORT-ACCEPTANCE.md`

## Выходы

- `docs/handoff/AL-08-CYCLE5-CURSOR.md`
- `docs/handoff/AL-08-IMPORT-PACKAGE.json`
- `docs/handoff/AL-08-ENTITY-RUNTIME.json`
- `docs/handoff/AL-08-CHAPTER1-DATA.json`
- `docs/handoff/AL-08-ENTITY-ASSET-MANIFEST.csv`
- `docs/handoff/AL-08-MINIMAP-CALIBRATION.md`
- `docs/handoff/AL-08-IMPORT-ACCEPTANCE.md`
- `Tools/AL-08-Prep/Editor/*`
- `Tools/AL-08-Prep/Shaders/*`
