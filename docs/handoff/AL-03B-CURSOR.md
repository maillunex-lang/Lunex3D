# AL-03B · Полный каталог моделей, анимаций, VFX и окружения

Исполнитель: Cursor. Цикл №2. ID: AL-03. Дата: 2026-11-27.

Режим: **статический анализ только**. Unity / импорт / Git / VPS не запускались. AL-04 не начинался.

## Изменённые файлы (только разрешённые)

| Файл | Назначение |
|---|---|
| `C:\LunexMMORPG\docs\handoff\AL-03-ASSETS-FINAL.csv` | 339 строк: стартовые модели/префабы/сокеты/клипы/оружие/материалы |
| `C:\LunexMMORPG\docs\handoff\AL-03-SKILL-ASSET-MAP.csv` | 245 строк: 64 skill_id × клипы/VFX/hurt |
| `C:\LunexMMORPG\docs\handoff\AL-03-COAST-MANIFEST.csv` | 225 строк: замыкание GUID сцены + рекурсия depth≤2 |
| `C:\LunexMMORPG\docs\handoff\AL-04-IMPORT-PLAN.json` | План импорта для следующего исполнителя |
| `C:\LunexMMORPG\docs\handoff\AL-03B-CURSOR.md` | Этот отчёт |

Предыдущие каталоги (`AL-03-ASSETS.csv`, `AL-03-SKILLS.csv`, `AL-03-CURSOR.md` и др.) **не изменялись**.

---

## 1. Результат по классам

Маппинг: 1=Маг/`fashi`/`FS_W_01`, 2=Лучник/`GJS`/`GJS_M_01`, 3=Воин/`zhanshi`/`ZS_M_01`, 4=Ассасин/`cike`/`CK_W_01`.

### Общие выводы по ригу и оружию

- Стартовые префабы используют **Legacy Animation** (список clip GUID), не Mecanim AnimatorController.
- Сокеты `DM_R_Hand` (все) и `DM_L_Hand` (ассасин) подтверждены в `*_pre.prefab` с локальными transform.
- Родитель оружия в рантайме: `Scripts/Core/Actor/CActorObject.cs` → `ChangeWeapon`: `SetParent(hand)`, **`localPosition = 0`**, **`localRotation = identity`**, scale = morphScale/1.
- Ассасин: из префаба оружия берутся узлы `DM_R_wuqi01` / `DM_L_wuqi01` и вешаются на обе руки; корень префаба уничтожается.
- Корни weapon-prefab имеют identity transform (pos0/rot identity/scale1) — смещение меша внутри иерархии prefab, не в hand-offset.

### Маг (1)

| Метрика | Значение |
|---|---:|
| Строк в FINAL | 70 |
| model_rig | 1 (`FS_W_01.FBX`, GUID `657b2315e69437d449da39ce0a316163`) |
| character_prefab | 5 (`FS_W_01_pre*` ) |
| clip_fbx + clip_anim | 24 + 25 |
| weapon model/prefab | 1 + 2 |
| sockets | `DM_R_Hand`, `Bip001 Prop1`, `DM_mount` |

`DM_R_Hand` (из `FS_W_01_pre.prefab`): pos ≈ `{0,0,0}`, rot ≈ z −90° quat `{z:-0.70710623,w:0.70710737}`, scale ≈ 1. Под `Bip001 Prop1`.

Оружие: `FS_W_wuqi_01` / prefab root identity → attach `DM_R_Hand`.

Клипы: idle/run/stand/attack*/skill*/die/hit/enter/fly/mount/open/show — **найдены** (Resources `.anim` + AssetsRaw `@FBX`). Mount/fly есть как оригинальные ресурсы; механика вне офлайн-альфы, но ассеты каталогизированы.

### Лучник (2)

| Метрика | Значение |
|---|---:|
| Строк | 86 |
| model GUID | `e403b07e9ef258c4fb0fd675c18c9ecc` |
| clips fbx/anim | 33 / 32 |
| weapon | `GJS_M_01_wuqi` → `DM_R_Hand` |

`DM_R_Hand`: pos `{0,0,0}`, rot `{z:0.7071068,w:0.7071068}`. Есть `chongfeng`, fly/mount, rebirth.

### Воин (3)

| Метрика | Значение |
|---|---:|
| Строк | 75 |
| model GUID | `d560e0af3e5061b458741e898aab1782` |
| clips fbx/anim | 27 / 28 |
| weapon | `ZS_M_wuqi_01` → `DM_R_Hand` |

`DM_R_Hand`: pos ≈ `{0,0,-0.04483917}`, rot ≈ z −90°.

### Ассасин (4)

| Метрика | Значение |
|---|---:|
| Строк | 108 |
| model GUID | `4f6ae8f1a127a2c4fa275bebc196ab59` |
| clips fbx/anim | 32 / 38 |
| weapons | `CK_W_wuqi_01_a`→`DM_R_Hand`, `CK_W_wuqi_01_b`→`DM_L_Hand` |

Оба сокета подтверждены. Dual-wield правило — из кода, не «на глаз».

---

## 2. Матрица полноты визуальных ресурсов (стартовые профили)

| Класс | Модель | Prefab | Сокеты | Оружие+TRS | Idle/Run | Attack | Skills | Hit/Die | Enter | Mount | Fly | VFX skills | URP |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Маг | OK | OK | OK | OK* | OK | OK | OK | OK | OK | OK | OK | OK пути | risk |
| Лучник | OK | OK | OK | OK | OK | OK | OK | OK | OK | OK | OK | OK | risk |
| Воин | OK | OK | OK | OK | OK | OK | OK | OK | OK | OK | OK | OK | risk |
| Ассасин | OK | OK | OK R+L | OK dual | OK | OK | OK | OK | OK | OK | OK | OK | risk |

\*Маг: MainTex оружия OK (`4550d8f36f157924f9af882f256cd331` → `FS_W_wuqi_01.png`); `_SpecTex` orphan GUID — см. §4.

Легенда: OK = путь+GUID подтверждены статически. URP risk = материал/шейдер найден, совместимость **не** подтверждена.

Полные деревья скинов `L_*` / `XN_*` / `*_02+` **намеренно не развёрнуты** в FINAL (фокус AL-04 стартеров). Их наличие в исходнике отмечено ранее (сотни файлов на класс под `AssetsRaw/Animation/player`).

---

## 3. Связь умений ↔ клипы / эффекты

Источник строк: `AL-03-SKILLS.csv` (16 ID на класс) + `t_skill_action.lua.txt` (duration/hit_time/vfx path).

| class_id | skill_id | Связанные строки карты | Клипы с GUID | VFX prefab с GUID |
|---:|---:|---:|---:|---:|
| 1 | 16 | ~55 | да (attack/skill/chongfeng) | частично (см. map) |
| 2 | 16 | ~61 | да | да |
| 3 | 16 | ~64 | да | да |
| 4 | 16 | ~65 | да | да |

Поля карты: `class_id, skill_id, family_id, original_skill_id, action_id, animation_key, vfx_key, projectile_key, audio_key, asset_path, guid, sub_asset, attachment, confidence` (+ duration/hit_time).

`audio_key` в таблицах действий для стартеров часто пуст — звуки не выдуманы; нужны отдельные Sound-таблицы в AL-04/AL-06.

**Важно:** наличие VFX-prefab ≠ URP-совместимость. В map стоит `needs_urp_visual_qa` / `prefab_found_not_proof_of_urp_compat`.

---

## 4. Текстура Мага `544943c602e5a9b4086feb806aab2a56`

| Вопрос | Результат |
|---|---|
| Где ссылки | Только `FS_W_wuqi_01.mat` и `FS_W_wuqi_01_pvp.mat`, слот **`_SpecTex`** |
| Есть ли `.meta` с этим GUID | **Нет** во всём `Client\Assets` (rg по `*.meta`) и в library lookup |
| MainTex | GUID `4550d8f36f157924f9af882f256cd331` = `FS_W_wuqi_01.png` — **существует** |
| Причина | Orphan reference: specular map удалена/не попала в снимок; GUID «висит» в YAML |
| Подмена | **Запрещена произвольная.** У соседних mage-weapon mats `_SpecTex` часто `{fileID:0}` |
| Рекомендация AL-04 | Очистить `_SpecTex` → fileID 0 после визуального сравнения; либо восстановить **только** если найден архив с тем же GUID |

---

## 5. Пять неразрешённых GUID побережья

Сцена: `...\cs_yw_haitan01\cs_yw_haitan01.unity`.

Перепроверка (rg по Assets + Resources): **активов с этими GUID нет**.

| GUID | Контекст | Вердикт |
|---|---|---|
| `0fcdbb9fc363c444691c5a8e4c9b05bf` | `m_CustomReflection` | Cubemap отсутствует |
| `da976b1a4f7ebb949b0f71341e4f1821` | `m_SkyboxMaterial` | Материал skybox отсутствует |
| `76aed485a033cf74eb4e7354e9ad71d2` | `m_Materials[0]` | Материал объекта отсутствует |
| `408d849c8667f82488b6dbd570cff3ed` | PrefabOverride materials; parent `e2a0b551dfd7c424d9ae54f45ccd27a4` | Override-материал отсутствует |
| `c8ec32a81b1c30145acc9c42b292b2bb` | `m_Script` | Legacy script/DLL отсутствует |

Дополнительно при рекурсии depth≤2 выявлено **ещё 11 unresolved GUID** у зависимостей (не в корне сцены) — перечислены в `AL-03-COAST-MANIFEST.csv` (`status=unresolved`). Их нужно закрывать при разборе конкретных prefab/mat.

Built-in: `0000000000000000e...` / `f...` (+1 вариант) — системные.

---

## 6. Манифест Солёной гавани

`AL-03-COAST-MANIFEST.csv`: **225** строк после корневых 97 + рекурсии.

| status | count |
|---|---:|
| resolved | 206 |
| unresolved | 16 (5 корневых + 11 дочерних) |
| unity_builtin | 3 |

Категории (фрагмент): geometry 55, texture 32, material/shader 25, decoration 21, building/ruin 15, vegetation 11, water 11, terrain 7, navigation 7, audio 4, legacy_script 6.

Поля: guid, depth, category, required (`required` / `optional` / `service_do_not_port` / `broken_reference`), source_path, bytes, sha256 (для файлов &lt;50MB), urp_flag, notes.

**План переноса визуала без старой архитектуры:** импортировать только `required` визуал/terrain/water/nav/audio; `legacy_script` не портировать; битые GUID заменить URP skybox/reflection/материалами в новой сцене Lunex; NPC/пауки — отдельные Visual Profiles по данным главы (в корневом GUID-графе сцены явных spider-prefab мало; спавны/таблицы монстров — следующий слой AL-08).

В библиотеке `C:\Source\Resources` пакет haitan **по-прежнему не подготовлен** (0 совпадений в прошлом цикле; этот цикл копий не создавал).

---

## 7. Риски URP

1. `Custom-Character.shader` (`fc39ed277a42ab04b9921720cd614363`) + все hero/weapon materials.
2. Классовые VFX (Built-in particles / custom mats) — обязателен визуальный прогон; prefab ≠ совместимость.
3. T4M / IceFire / scene materials / water haitan.
4. LightingData + missing skybox/reflection — пересборка освещения под URP.
5. Legacy Animation → при желании Mecanim в AL-04; это отдельное решение, не блокер каталога.

---

## 8. Неразрешённые зависимости

- Mage `_SpecTex` GUID `5449…`.
- 5 корневых + 11 дочерних GUID побережья.
- `audio_key` для многих skill rows пуст (нет доказательной привязки в t_skill_action).
- Полные деревья fashion/альтернативных скинов не включены в FINAL (вне стартового импорта AL-04).
- Animation events внутри бинарных FBX/части `.anim` — **требуют импорта Unity** (помечено confidence: static vs needs_import).

---

## 9. Выполненные проверки

- Чтение GDD/AUDIT/ROADMAP/handoff/class-skill-seeds/SKILLS.csv.
- Парсинг transform сокетов из YAML prefab.
- Сверка attach с `CActorObject.ChangeWeapon`.
- Инвентаризация starter AssetsRaw + Resources Animation.
- Связка 64 skill_id через action → clip/VFX GUID.
- rg-поиск GUID `5449…` и пяти scene GUID.
- Рекурсивный индекс ~10k meta для scene-графа.
- Проверка существования путей в FINAL (0 broken_listed_paths при сборке; random spot-check OK).
- CSV/JSON записаны и перечитаны; skill_id после фикса BOM = 16 на класс.

---

## 10. Рекомендация директору по приёмке

**Принять AL-03B как достаточный handoff для старта AL-04** при условиях:

1. Импорт идёт строго по `AL-04-IMPORT-PLAN.json` (B1 герои → B2 VFX → B3 берег).
2. Mage SpecTex не подменяется случайной текстурой.
3. Пять битых GUID сцены закрываются в новой сцене, а не «лечатся» копированием мёртвых ссылок.
4. URP QA обязателен до done по AL-04.
5. Исполнитель AL-04 читает FINAL + SKILL-ASSET-MAP + COAST-MANIFEST; повторный поиск исходников не требуется для стартеров.

Блокеров, останавливающих остальной каталог, нет. Unity в этом цикле не занимался (занят Codex) — это соответствует заданию.
