# AL-03 · Каталог героев и побережья (статический цикл)

Дата: 2026-11-27. Режим: **только статика** (без запуска Unity и без импорта).

Источники:
- Исходник: `C:\Source\Darklord-Final\Client\Assets`
- Библиотека: `C:\Source\Resources`
- Сцена: `C:\Source\Darklord-Final\Client\Assets\Scene\allMap\cs_yw_haitan01\cs_yw_haitan01.unity`
- Табличный вывод: `C:\LunexMMORPG\docs\handoff\AL-03-ASSETS.csv` (632 строки)
- Опорные каталоги библиотеки: `14_Catalog\01-player-classes.json`, `14_Catalog\03-class-skills-vfx.csv`, `14_Catalog\weapon-socket-probe.json`, `14_Catalog\MISSING_GUIDS.md`

Маппинг классов (GDD / `t_playerinfo`):

| classId | Герой | Папка исходника | Стартовый профиль |
|---:|---|---|---|
| 1 | Маг | `AssetsRaw/Animation/player/fashi` | `FS_W_01` |
| 2 | Лучник | `AssetsRaw/Animation/player/GJS` | `GJS_M_01` |
| 3 | Воин | `AssetsRaw/Animation/player/zhanshi` | `ZS_M_01` |
| 4 | Ассасин | `AssetsRaw/Animation/player/cike` | `CK_W_01` |

Статусы в CSV: `in_source_and_library`, `in_source_not_library`, `missing`, `unity_builtin`, `socket_verified_in_probe`, `needs_urp_*`.

Полные деревья классов в исходнике гораздо шире пилота (`fashi` 373 файла, `GJS` 367, `zhanshi` 449, `cike` 379 под `AssetsRaw/Animation/player`). Ниже зафиксированы **стартовые профили `*_01`**, оружие `*_wuqi_01*`, сокеты, материалы и VFX Darklord; пилот `01-player-classes` уже скопировал боевой минимум.

---

## 1. Маг (classId=1, `fashi` / `FS_W_01`)

### Модель / риг
| Роль | GUID | Исходник | Библиотека |
|---|---|---|---|
| model+rig | `657b2315e69437d449da39ce0a316163` | `...\AssetsRaw\Animation\player\fashi\FS_W_01\FS_W_01.FBX` | есть → `01_Characters\Heroes\...` |

### Оружие / сокет
| Роль | GUID | Исходник | Библиотека |
|---|---|---|---|
| weapon | `ba074840f6fe0fb409673bf5527699ae` | `...\fashi\FS_W_wuqi\FS_W_wuqi_01\FS_W_wuqi_01.FBX` | есть → `03_Weapons\...` |
| socket `DM_R_Hand` | тот же GUID оружия | probe: `14_Catalog\weapon-socket-probe.json` | оружие в библиотеке |

### Клипы
В библиотеке (пилот): `attack001–003`, `attack_run`, `attack_stand`, `run`, `stand`, `skill001–004`, `skill002_path` (+ `.anim`).

В исходнике, **ещё не в библиотеке** (примеры GUID):
- `FS_W_01@die001.FBX` — `f74b065f178937f469bf6a...` (полный в CSV)
- `FS_W_01@hit001.FBX`, `@hit014`, `@idle`, `@enter001*`, `@fly_*`, `@mount_*`, `@open`, `@show`

Итого по стартеру: 13 клипов в библиотеке, 12 клипов только в исходнике.

### Материалы
| GUID | Путь | Статус | URP |
|---|---|---|---|
| `0be31e82490d9fa42987723ce4c3a030` | `FS_W_01/Materials/FS_W_01.mat` | в библиотеке | **needs_urp_or_shader_check** |
| `6bb89b1c6d7d5c94699b113988341b8c` | `FS_W_01/Materials/FS_W_01_pvp.mat` | в библиотеке | — |
| `edeab79b3850f3549a7b03542b040ecf` | `FS_W_wuqi_01.mat` | в библиотеке | **needs_urp_or_shader_check** + **missing GUID** `544943c602e5a9b4086feb806aab2a56` |
| `687167f4827872c4f98cb149eec304bc` | `FS_W_wuqi_01_pvp.mat` | в библиотеке | тот же missing GUID текстуры |

Шейдер персонажа: `Resources/Shaders/Custom-Character.shader` — GUID `fc39ed277a42ab04b9921720cd614363` (исходник и `12_Shaders` библиотеки).

### Эффекты
Darklord VFX в каталоге `03-class-skills-vfx`: **56** ассетов, все скопированы в `09_VFX\03_ClassSkills\Darklord\...`. Prefab навыков игрока: 5. Материалы/шейдеры VFX: **23** помечены URP-проверкой; 3 prefab — `scripts_stripped_needed`.

---

## 2. Лучник (classId=2, `GJS` / `GJS_M_01`)

### Модель / риг
| GUID | Исходник | Библиотека |
|---|---|---|
| `e403b07e9ef258c4fb0fd675c18c9ecc` | `...\GJS\GJS_M_01\GJS_M_01.FBX` | есть |

### Оружие / сокет
| GUID | Исходник | Сокет |
|---|---|---|
| `9ed59930a0b6dc94bbcafee2be714658` | `...\GJS_M_wuqi\GJS_M_01_wuqi\GJS_M_01_wuqi.FBX` | `DM_R_Hand` (probe OK) |

### Клипы
В библиотеке: `attack001–004`, `attack_run/stand`, `run`, `stand`, `skill001–004`, `skill002_path`.

Не в библиотеке (исходник есть): `@chongfeng*`, `@die001`, `@enter001*`, `@fit`, `@fly_*`, `@hit*`, `@idle`, `@mount_*`, `@open`, `@rebirth`, `@show`, `ClipCurve/chongfeng_path.anim`.

Итого: 14 в библиотеке, 19 только в исходнике.

### Материалы
| GUID | Путь | URP |
|---|---|---|
| `ab4530702e4f88b40a94e40f5227b3ca` | `GJS_M_01.mat` | **needs_urp_or_shader_check** |
| `df6f2b3aaedc507419cb1867fecd3e96` | `GJS_M_01_wuqi.mat` | **needs_urp_or_shader_check** |

### Эффекты
VFX Darklord: **88** / 88 в библиотеке; URP-флаг на 38; `scripts_stripped_needed` на 5.

---

## 3. Воин (classId=3, `zhanshi` / `ZS_M_01`)

### Модель / риг
| GUID | Исходник | Библиотека |
|---|---|---|
| `d560e0af3e5061b458741e898aab1782` | `...\zhanshi\ZS_M_01\ZS_M_01.FBX` | есть |

### Оружие / сокет
| GUID | Исходник | Сокет |
|---|---|---|
| `336ba6f0111e69a4e8eba0796ddec05a` | `...\ZS_M_wuqi\ZS_M_wuqi_01\ZS_M_wuqi_01.FBX` | `DM_R_Hand` (probe OK) |

### Клипы
В библиотеке: `attack001–003`, `attack_run/stand`, `run`, `stand`, `skill001–004`, `attack004_path`, `skill002_path`.

Не в библиотеке: `@chongfeng`, `@die001`, `@enter001*`, `@fly_*`, `@hit*`, `@idle`, `@mount_*`, `@open`, `@show`, `chongfeng_path`.

Итого: 15 в библиотеке, 15 только в исходнике.

### Материалы
| GUID | Путь | URP |
|---|---|---|
| `8f0860d243f098b46b17f6d2ec731cdc` | `ZS_M_01.mat` | **needs_urp_or_shader_check** |
| `e7605809d03b354468f7b56464e77b68` | `ZS_M_01_pvp.mat` | — |
| `410badb3afcbc034fb310091fc7ade27` | `ZS_M_wuqi_01.mat` | **needs_urp_or_shader_check** |
| `3c51abc25a2cbbe478a95f4e54bea250` | `ZS_M_wuqi_01_pvp.mat` | — |

### Эффекты
VFX Darklord: **107** / 107 в библиотеке; URP 43; scripts_stripped 4. Корневые prefab: например `Resources\Effect\skill\player\ZS_M\ZS_M_attack001.prefab` — GUID `949acd6abda419e489e7689bec2c9a4b`.

---

## 4. Ассасин (classId=4, `cike` / `CK_W_01`)

### Модель / риг
| GUID | Исходник | Библиотека |
|---|---|---|
| `4f6ae8f1a127a2c4fa275bebc196ab59` | `...\cike\CK_W_01\CK_W_01.FBX` | есть |

### Оружие / сокеты (парные клинки)
| Роль | GUID | Исходник | Сокет |
|---|---|---|---|
| клинок A | `56c6b44b3b0106742bb2ff5c672de2d0` | `CK_W_wuqi_01_a.FBX` | `DM_R_Hand` |
| клинок B | `5415d9cb4ef2f694b96aa09622ad7a17` | `CK_W_wuqi_01_b.FBX` | `DM_L_Hand` |

Оба в `03_Weapons`; probe подтверждает parent/finite.

### Клипы
В библиотеке: `attack001–004`, `attack_run/stand` (+ `.anim`), `run`, `stand`, `skill001–004`, path-клипы `attack004/skill003/skill004`, `skill004.anim`.

Не в библиотеке: `@chongfeng`, `@die001`, `@enter001*`, `@fit`, `@fly_*`, `@hit014`, `@hunli_idle`, `@idle`, `@mount_*`, `@open`, `@rebirth`, `@show`, `hunli_idle.anim`, `stand.anim` (отдельный), `chongfeng_path`.

Итого: 21 в библиотеке, 20 только в исходнике.

### Материалы
| GUID | Путь | URP |
|---|---|---|
| `5cb3014ef0899ff4a9eb3c9282ad1ef3` | `CK_W_01.mat` | **needs_urp_or_shader_check** |
| `da0515f44d25453409e3b398f3aa287e` | `CK_W_01_a.mat` | **needs_urp_or_shader_check** |
| `10a842734363a4040ac7e41d72104ed7` | `CK_W_01_pvp.mat` | — |
| `9168e4cffcf97b24d8620b296e5dd62d` | `CK_W_01_a_pvp.mat` | — |
| `743311646ac9cfe438b7b2e6da362123` | `CK_W_wuqi_01_a.mat` | **needs_urp_or_shader_check** |
| `66276de8d99ed6048ad4bc4e8f0b9fb1` | `CK_W_wuqi_01_b.mat` | **needs_urp_or_shader_check** |

### Эффекты
VFX Darklord: **103** / 103 в библиотеке; URP 48; scripts_stripped 3.

---

## 5. Сцена `cs_yw_haitan01` — замыкание по GUID

Файл: `C:\Source\Darklord-Final\Client\Assets\Scene\allMap\cs_yw_haitan01\cs_yw_haitan01.unity`

| Метрика | Значение |
|---|---:|
| Уникальных GUID в сцене | 97 |
| Найдены в исходнике Assets | 90 |
| Unity built-in (`0000000000000000e/f...`) | 2 |
| Отсутствуют в Assets и в библиотеке | 5 |
| Уже подготовлены в `C:\Source\Resources` | **0** |

Разбивка найденных 90 по корню относительного пути:
- `AssetsRaw/...` — 69 (префабы/FBX/материалы сцены haitan)
- `Resources/...` — 9 (звуки и др.)
- `T4MOBJ/...` — 5 (terrain mesh/mat)
- `Scripts/...` — 4
- `Scene/...` — 2 (`LightingData.asset` и др.)
- `T4M/...` — 1

Ключевые найденные зависимости (GUID → путь от `Client\Assets`):
- Terrain mesh `198c20107a66fe7458f043394ce4f1af` → `T4MOBJ/Terrains/Meshes/cs_yw_haitan_dixing_g.FBX`
- Terrain mat `a8328787d4decc34f810d0d3aa3d71cd` → `T4MOBJ/Terrains/Material/cs_yw_haitan_dixing_g_a.mat`
- Ground mat `5ffefaa50f2fd7a439d6126dfeb21643` → `T4MOBJ/Terrains/Material/cs_haitan_dm03.mat`
- Walksurface `307cb1f3a38cd6c44ae3ce6841a756dc` → `AssetsRaw/Scene/prefab/walksurface/cs_yw_haitan_dixing_walksurface.prefab`
- Water `aa1086cafcdf5d949962ca23dfdb85ec` → `AssetsRaw/Scene/prefab/water/cs_yw_haitan_water01.prefab`
- Sound `36469eb5bfbeaff4ba4eb5def50e32b1` → `Resources/Sound/scene/cs_haitan.mp3`
- Lighting `df98b60a6c4deb748a31c3f021954959` → `Scene/allMap/cs_yw_haitan01/cs_yw_haitan01/LightingData.asset`

Полный список 97 GUID — в CSV (`scope=scene`).

### Отсутствующие ссылки сцены (GUID без `.meta` в Darklord и Resources)

| GUID | Контекст в `.unity` | Тип |
|---|---|---|
| `0fcdbb9fc363c444691c5a8e4c9b05bf` | `m_CustomReflection` | Cubemap/Reflection (type 3) |
| `da976b1a4f7ebb949b0f71341e4f1821` | `m_SkyboxMaterial` | Material (type 2) |
| `76aed485a033cf74eb4e7354e9ad71d2` | `m_Materials[0]` | Material (type 2) |
| `408d849c8667f82488b6dbd570cff3ed` | Prefab override `m_Materials` у родителя `e2a0b551dfd7c424d9ae54f45ccd27a4` | Material (type 2) |
| `c8ec32a81b1c30145acc9c42b292b2bb` | `m_Script` | Script/DLL (type 3) |

Два built-in GUID `0000000000000000e000000000000000` / `...f000...` — штатные ссылки Unity, не дефект контента.

---

## 6. Отсутствующие / проблемные ссылки вне сцены

| GUID | Где | Суть |
|---|---|---|
| `544943c602e5a9b4086feb806aab2a56` | `FS_W_wuqi_01.mat` и `_pvp.mat` (`m_Texture`) | Текстура не найдена ни в Darklord Assets, ни в lookup (`missing-guid-local-lookup.json` → `[]`). Зафиксировано в `14_Catalog\MISSING_GUIDS.md`. |

Остальные missing GUID из `MISSING_GUIDS.md` относятся к UI-пакету (AL/combat-ui), не к героям/haitan.

---

## 7. Где нужна проверка URP

Проект LunexMMORPG целится в **URP**; библиотека пилота валидировалась на Built-in (`14_Catalog\UNITY6_NOTES.md`). Статически помечено:

1. **Материалы героев** со статусом `needs_shader` / `needs_urp_or_shader_check` (см. таблицы выше) + шейдер `Custom-Character.shader` (`fc39ed277a42ab04b9921720cd614363`).
2. **Все `.mat` классовых VFX** в `09_VFX\03_ClassSkills\Darklord` (152+ строк с URP-флагом в CSV) и legacy particle/custom шейдеры эффектов.
3. **Сцена haitan**: материалы `cs_haitan_dm03`, `cs_yw_haitan_dixing_g_a`, `cs_senlin_zhibei*`, `cs_caijiwu_zawu01`; T4M-террейн (`T4MObjSC.cs` / T4MOBJ meshes) — отдельная миграция под URP Terrain/Lit.
4. Prefab VFX с `scripts_stripped_needed=True` — после URP нужна замена legacy MonoBehaviour и визуальная QA масштаба.

Импорт/Play Mode в этом цикле **не выполнялись**.

---

## 8. Сводка готовности

| Область | В исходнике | В библиотеке | Пробелы |
|---|---|---|---|
| Стартовые модели 4 героев | да | да (пилот 01) | — |
| Стартовое оружие (+2 клинка ассасина) | да | да | — |
| Сокеты `DM_R_Hand` / `DM_L_Hand` | да (probe) | оружие да | runtime Animator bind — AL-04 |
| Боевые/skill/idle/run клипы | да | да (пилот) | — |
| Die/hit/idle/mount/fly/enter/show и др. | да | **нет** | добрать в следующий batch анимаций |
| Материалы героев | да | да | URP + missing tex мага `5449…` |
| VFX навыков (Darklord) | да | да (354 строк CSV / 4 класса) | URP + scripts strip |
| Сцена haitan01 | 90/97 GUID | **0** | batch окружения не начат; 5 битых ссылок |

CSV: `C:\LunexMMORPG\docs\handoff\AL-03-ASSETS.csv`  
Колонки: `scope,class_id,family,hero_name,category,asset_role,source_path,source_rel,guid,bytes,library_path,library_status,catalog_status,urp_flag,notes,scene_ref`.

Следующий рабочий шаг по зависимостям: закрыть missing tex мага, добрать недостающие starter-клипы в библиотеку, затем пакет окружения haitan (priority 05) с пометкой 5 absent GUID.
