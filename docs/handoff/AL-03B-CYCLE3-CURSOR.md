# AL-03B · Цикл №3 · Отчёт директору

**Режим:** Windows, только статический анализ. Unity не запускался. Тяжёлые ресурсы не копировались. Предыдущие каталоги / Git / статусы не изменялись.

## Итог для директора

| Метрика | Значение |
|---|---|
| Полный граф зависимостей побережья | **225** узлов (root GUIDs сцены = 98, max_depth = **2**, edges_seen = 440) |
| Resolved / builtin / unresolved | **210** / **3** / **12** |
| Объектов сцены (GameObject+Transform) | **467** |
| Аудиосвязей (строк / файлов на диске) | **242** / **172** |
| Нормализованная карта скиллов | **245** строк (1:1 с Codex map) |
| Спауны 110200011 | monsters **103**, npcs **338**, named spiders **10** |
| Birth | map **110200011**, point **{10,56}**, dir **4.32** |
| Готовность к импорту | **План machine-readable готов**; физический импорт запрещён (Unity у Codex) |

Unlimited BFS с защитой от циклов (`visited_expand`, depth назначается один раз) дал тот же потолок глубины, что и прежний depth≤2: цепочка YAML для этой сцены естественно заканчивается на `texture` / отсутствующем `shader`. Meta-файлы тоже разворачивались (edges 440 vs 230 ранее).

## 1. Полное замыкание зависимостей побережья

**Источник:** `C:\Source\Darklord-Final\Client\Assets\Scene\allMap\cs_yw_haitan01\cs_yw_haitan01.unity`  
**Индекс:** 31715 GUID из Assets `*.meta`.

**Артефакты:**
- `docs/handoff/AL-03-COAST-CLOSURE.csv` — полный граф
- `docs/handoff/AL-03-COAST-OBJECTS.csv` — 467 объектов с local position/rotation/scale и иерархией

### Категории графа (counts)

| category | n |
|---|---|
| geometry | 55 |
| texture | 32 |
| material_or_shader | 27 |
| decoration | 21 |
| building_or_ruin | 15 |
| water | 12 |
| vegetation | 11 |
| prefab | 8 |
| terrain | 7 |
| navigation | 7 |
| legacy_script | 7 |
| unresolved_scene_ref | 5 |
| audio | 4 |
| unity_builtin | 3 |
| particles | 2 |
| lighting | 1 |
| shadow_decal | 1 |
| unresolved (child) | 7 |

### Разделение required

| required | n | смысл |
|---|---|---|
| required_visual | 200 | обязательные визуальные ресурсы |
| broken_reference | 12 | отсутствующие GUID |
| service_do_not_port | 7 | старый код / legacy scripts — **не переносить** |
| system | 3 | Unity builtin |
| optional_visual | 3 | тени/опциональное |

Трансформации и структура сцены сохранены в OBJECTS CSV как авторский эталон TRS (не модифицировались).

## 2. Отсутствующие GUID

Расследовано **17** записей (5 корневых сцены + prior child + SpecTex + unresolved из графа).  
Поиск `.meta` в Assets (31715), `C:\Source\Resources` (1451), Client/Library (0).  
**Meta оригинал найден: 0 для целевых missing GUID** (кроме ссылок-файлов, которые *указывают* на GUID).  
`is_original_substitute = false` везде — замена за оригинал не выдаётся.

### Пять корневых сцены

| GUID | Место ссылки | Назначение | Визуальный эффект | Восстановление |
|---|---|---|---|---|
| `0fcdbb9fc363c444691c5a8e4c9b05bf` | `RenderSettings.m_CustomReflection` | custom reflection cubemap | нет кастомных отражений | bake URP reflection probes / null |
| `da976b1a4f7ebb949b0f71341e4f1821` | `RenderSettings.m_SkyboxMaterial` | skybox material | пустое/дефолтное небо | новый URP/HDRI skybox (**не** Darklord GUID) |
| `76aed485a033cf74eb4e7354e9ad71d2` | `MeshRenderer.m_Materials[0]` | материал меша сцены | pink/missing material | URP-аналог после визуальной ID |
| `408d849c8667f82488b6dbd570cff3ed` | PrefabInstance material override | override материала | pink на instance | то же |
| `c8ec32a81b1c30145acc9c42b292b2bb` | `MonoBehaviour.m_Script` | legacy script | Missing Script | **не переносить**; strip/replace Lunex |

### Orphan `_SpecTex` мага

- GUID: `544943c602e5a9b4086feb806aab2a56`
- Ссылки: `FS_W_wuqi_01.mat`, `FS_W_wuqi_01_pvp.mat` (`_SpecTex`)
- Meta: **не найдена** в Assets / Resources / Library
- Impact: нет specular map на стартовом оружии мага; MainTex на месте
- Recovery: после визуального сравнения очистить `_SpecTex` → `{fileID:0}`; восстанавливать **только** при нахождении архива с тем же GUID

Полные `reference_hits` / `scene_context` / `recovery` — в `AL-03-COAST-IMPORT-PLAN.json` → `unresolved_investigations`.

## 3. Звуки и эффекты

**Артефакт:** `docs/handoff/AL-03-AUDIO-MAP.csv` (242 строки).

**Цепочка доказательств:**  
`t_skill.sound_id` / `talk_sound_id` / `behit_sound` / `pfx_hurt` → `t_AudioDesc` → `Client/Assets/Resources/Sound/...`  
(+ код PlaySound / PlaySound2 / BehitState — статически зафиксировано в `evidence`).

| audio_role | count | смысл |
|---|---|---|
| cast_or_weapon_swing | 64 | `sound_id` (каст / взмах оружия) |
| hit_impact_sound | 64 | `behit_sound` |
| hit_vfx_not_projectile | 64 | `pfx_hurt` — **не projectile** |
| hero_voice | 48 | `talk_sound_id` |
| environment | 2 | `Sound/scene/cs_haitan`, `cs_haitan_hailang` |

- Файлов существует на диске: **172**
- Death / отдельный projectile audio: отдельных подтверждённых привязок через `t_skill` **не найдено** (path-pattern die по префиксам FS/GJS/ZS/CK в этом прогоне не дал hits в AudioDesc с файлами)
- **Правило соблюдено:** `pfx_hurt` классифицирован как `hit_vfx_not_projectile`, не как projectile

## 4. Унификация идентификаторов

**Исходная** `AL-03-SKILL-ASSET-MAP.csv` (**245** строк) — **не изменялась** (Codex).  
**Новая:** `AL-03-SKILL-ASSET-MAP-NORMALIZED.csv` — канонические `skill_id` из `AL-03-SKILLS-FINAL.csv`.

Join-ключ: `original_skill_id` + `action_id` (подтверждает вывод директора о совпадении с каталогом ChatGPT).

| Результат | n | Причина |
|---|---|---|
| `reconciled_numeric_to_namespaced` | **245** | Cursor `skill_id` = numeric original; FINAL = `darklord:a:<id>` |
| `hurt_effect_in_projectile_field` | **245** | в Cursor `projectile_key` лежит hurt VFX path (`Effect/skill/hurt/...`) — **не доказанный projectile** |
| `family_mismatch` | **65** | формат имени семьи: Cursor `1:1001` vs FINAL `1:active:1001001` (семантика та же семья, разный naming scheme) |

Проверены class / family / action / clip / effect / sound относительно FINAL и VISUAL-KEYS. Иных `skill_id_mismatch` / `no_FINAL_row` / animation|vfx|audio key mismatch по точным (original+action) — **0**.

## 5. Подготовка переноса Солёной гавани

**Артефакт:** `docs/handoff/AL-03-COAST-IMPORT-PLAN.json`

### Порядок импорта (URP)

1. terrain_and_ground  
2. water (URP shader recreate)  
3. buildings_ruins_props (TRS из OBJECTS; strip legacy scripts)  
4. vegetation  
5. navigation_collision (bake NavMesh; walksurface = authoring ref)  
6. lighting_sky_audio (новые sky/reflection; ambient haitan)  
7. chapter_entities (birth + spiders по GDD)

### Точки появления (сюжет главы 1 не менялся)

| Тип | Данные | Источник |
|---|---|---|
| Игрок | map 110200011, **(10, 56)**, dir 4.32 | `Server-Windows/data/config/PlayerinfoConfig.lua` |
| Монстры | 103 точки | `MapPoint.lua#[110200011].monster` |
| NPC | 338 точек | `MapPoint.lua#[110200011].npc` |
| Пауки (named) | **10** × `遺跡蜘蛛` id **100101005** | `t_doc_monster` + MapPoint |

**Выравнивание с главой 1:** GDD требует группу пауков у пирса. Named spider packs есть на карте; координаты MapPoint — **справочные** для постановки у пирса/маяка. Сюжетные биты не переписывались.

### Критерии приёмки (из плана)

- URP сцена грузит ground/water/buildings у birth без критичных missing mesh  
- Spawn ≈ (10,56), facing ~4.32  
- Spider pack на пути пирс → маяк  
- Без Darklord gameplay scripts  
- Sky/reflection — новые URP активы, помечены как non-original  
- Ambient coast audio  
- TRS из OBJECTS сохранены

## Блокеры и риски URP

1. **5 корневых missing GUID** (skybox, reflection, 2 materials, 1 script) — визуальные дыры до замены.  
2. **~7 child unresolved** (в т.ч. шейдеры вроде `69751f9c...`) — pink materials.  
3. **T4M / water / terrain** шейдеры — обязательный URP migration.  
4. **Haitan env отсутствует** в `C:\Source\Resources` library — импорт только из Darklord Assets.  
5. **Legacy scripts** (`service_do_not_port`) — Missing Script, не портить.  
6. **Unity занят Codex** — физический импорт отложен; этот цикл только планы/карты.  
7. Cursor `projectile_key` = hurt VFX на всех 245 — риск неверной классификации снарядов в AL-04, если не читать NORMALIZED notes.

## Доказательные пути

- Сцена: `C:\Source\Darklord-Final\Client\Assets\Scene\allMap\cs_yw_haitan01\cs_yw_haitan01.unity`
- Spawn: `C:\Source\Darklord-Final\Server-Windows\data\config\MapPoint.lua`, `PlayerinfoConfig.lua`
- Audio: `Client\Assets\Resources\Lua\Data\t_skill.lua.txt`, `t_AudioDesc.lua.txt`, `Resources\Sound\`
- Skills: `C:\LunexMMORPG\docs\handoff\AL-03-SKILLS-FINAL.csv`, `AL-03-SKILL-ASSET-MAP.csv`, `AL-03-SKILL-VISUAL-KEYS.csv`
- SpecTex mats: `AssetsRaw\Animation\player\fashi\FS_W_wuqi\FS_W_wuqi_01\Materials\`

## Выходные файлы (только разрешённая область)

| Файл | Назначение |
|---|---|
| `AL-03-COAST-CLOSURE.csv` | полный GUID-граф |
| `AL-03-COAST-OBJECTS.csv` | 467 объектов + TRS |
| `AL-03-COAST-IMPORT-PLAN.json` | план URP + spawn + GUID investigations |
| `AL-03-SKILL-ASSET-MAP-NORMALIZED.csv` | 245 строк, канонические ID |
| `AL-03-AUDIO-MAP.csv` | аудио/VFX роли классов + ambient |
| `AL-03B-CYCLE3-CURSOR.md` | этот отчёт |
