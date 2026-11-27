# AL-03B · Цикл №4 / подготовка AL-08 · Отчёт директору

Unity не запускался. Assets/Git/статусы не изменялись. Тяжёлые ассеты не копировались.

## Итог

- 12 GUID побережья: оригинал в индексе **0 / 12**; все `original_absent` с вариантами adaptation/new_resource (не выданы за оригинал).
- AL-04 absent GUIDs: **9** unique; meta found **0** (Assets+Resources index).
- Dry-run ready: **203** файлов, **52.92 MB**; skip=22; missing=0; sha_mismatch=0.
- Манифест строк: **225**; объектов сцены: **467**.
- Каталог карты 110200011: monsters **103**, NPC **17** (не 338 — прежний разбор захватывал соседние карты).
- Chapter-1: monster points **14**, spider named **10**, NPC unique ids **6** / points **6**.
- Terrain/water/lighting: параметры извлечены; URP шейдеры в `Tools/AL-08-Prep/Shaders/` (нужна компиляция).
- Навигация: `AL-08-NAVIGATION-SPEC.md` — dir **radians**; minimap `Atlas/Map/013.png`; block.bin.

## 1. Двенадцать GUID

- `0fcdbb9fc363c444691c5a8e4c9b05bf` · cubemap · RenderSettings.m_CustomReflection · original_absent · default=new_resource
- `408d849c8667f82488b6dbd570cff3ed` · material · scene/prefab material slot · original_absent · default=adaptation
- `76aed485a033cf74eb4e7354e9ad71d2` · material · scene/prefab material slot · original_absent · default=adaptation
- `c8ec32a81b1c30145acc9c42b292b2bb` · script · MonoBehaviour.m_Script · original_absent · default=new_resource
- `da976b1a4f7ebb949b0f71341e4f1821` · material · RenderSettings.m_SkyboxMaterial · original_absent · default=adaptation
- `06499db5a8fde4a48b7d6fbc1567faab` · plugin_dep · HT1RsPlugin.prefab dependency · original_absent · default=new_resource
- `33247af21940b2f41be4998e1e6be7ca` · sky_prefab_dep · cs_zhucheng_sky.prefab dependency · original_absent · default=new_resource
- `55dd192813d15404ea07a9449a0530b2` · sky_prefab_dep · cs_zhucheng_sky.prefab dependency · original_absent · default=new_resource
- `926ed8c81b10b4945a191c3408ee9f1a` · sky_prefab_dep · cs_zhucheng_sky.prefab dependency · original_absent · default=new_resource
- `edc90ff4acbbedf4387a7943e75d3bc7` · camera_dep · FBCamera.prefab dependency · original_absent · default=new_resource
- `185c19517ce8ae14ea467be74a887439` · texture · cs_haitan_water.mat _Normal · original_absent · default=adaptation
- `92a6d0b4d3d251e4baa800ff336dfa22` · texture · cs_haitan_water.mat _MainTex · original_absent · default=adaptation

Индекс: Assets (31715) + Resources (1451). Scoped ref-scan Scene/AssetsRaw/Shaders/Atlas — без полного rg.
Вода: shader `LD_water` GUID `dcedba1e…` **найден**; отсутствуют `_MainTex`/`_Normal` — adaptation `water_N.tga` / `cs_senlin_water*`.

## 2. Импортный комплект

- `AL-03-COAST-IMPORT-MANIFEST.csv` — source/dest/GUID/SHA/size/type/deps/order/adaptation/meta_policy
- `AL-03-COAST-RECOVERY.json` — objects TRS + unresolved recovery
- `Tools/AL-08-Prep/Import-CoastDryRun.ps1` — **dry-run по умолчанию**
- last-dry-run.json: ready=203 MB=52.92 dry_run=True

## 3. Render

- `AL-03-COAST-RENDER-SPEC.md` — fog linear 15→141.7, ambient, sun intensity 1.8, water alphas
- Proposed (non-original): `LunexCoastWaterURP.shader`, `LunexCoastTerrainBlendURP.shader`

## 4. NPC / пауки

- Полный каталог: `AL-08-NPC-MONSTER-ASSETS.csv`
- Subset: `AL-08-SPAWN-PLAN.json` (сюжет GDD не переписан)

## 5. Навигация

- mapW/H 210×230, tileSize 8, birth (10,56), dir 4.32 rad ≈ 247.5°
- Minimap texture Map:013 / `Atlas/Map/013.png`, originOffset {-24,0}, mapScale 4475

## 6. AL-04 evidence

- `AL-04-MISSING-GUID-EVIDENCE.csv`
  - `544943c602e5a9b4086feb806aab2a56` · FS_W_wuqi_01.mat _SpecTex · meta_found=False
  - `6ea3a8b3f28efde4d929f605c38a2334` · shared mesh/sub-asset referenced by weapon prefabs and particle FX · meta_found=False
  - `ea5540d460241b14c8caa3a0b2e3ae3f` · long_smoke.mat texture/shader slot · meta_found=False
  - `51f36e58b4794b64f8a06ca6ec5b8c74` · long_smoke.mat texture/shader slot · meta_found=False
  - `aa0f97fd9f618ef4c8bbf0adb6a74e0b` · long_smoke.mat texture/shader slot · meta_found=False
  - `0372f992ca129834cadb1b83f89d590b` · long_smoke.mat texture/shader slot · meta_found=False
  - `46faf807aa4b9bd4c8807d03b2638999` · bingfenghuang.mat dependency · meta_found=False
  - `ce47f77d4c07edb4884aed22d1665409` · fx_g_plane002*_lv.mat dependency · meta_found=False
  - `7092f57430e19f74b839df9ec67df041` · ef_gnvjain-1.FBX dependency (likely material/texture) · meta_found=False
- Codex files not modified.

## Риски

1. Skybox/reflection/water textures originals absent.
2. T4M → URP terrain blend needs visual QA.
3. Shared missing mesh `6ea3a8b3…` across weapons/FX.
4. Legacy HT1RsPlugin / FBCamera / Missing Script — do not port.
5. Minimap scale needs Play Mode calibration.
6. Actual copy only next cycle (`-ExecuteCopy`) when Unity free.

## Выходы
- `C:\LunexMMORPG\docs\handoff\AL-03B-CYCLE4-CURSOR.md` exists=True bytes=5127
- `C:\LunexMMORPG\docs\handoff\AL-03-COAST-IMPORT-MANIFEST.csv` exists=True bytes=101804
- `C:\LunexMMORPG\docs\handoff\AL-03-COAST-RECOVERY.json` exists=True bytes=354547
- `C:\LunexMMORPG\docs\handoff\AL-03-COAST-RENDER-SPEC.md` exists=True bytes=3570
- `C:\LunexMMORPG\docs\handoff\AL-08-NPC-MONSTER-ASSETS.csv` exists=True bytes=25860
- `C:\LunexMMORPG\docs\handoff\AL-08-SPAWN-PLAN.json` exists=True bytes=16586
- `C:\LunexMMORPG\docs\handoff\AL-08-NAVIGATION-SPEC.md` exists=True bytes=2426
- `C:\LunexMMORPG\docs\handoff\AL-04-MISSING-GUID-EVIDENCE.csv` exists=True bytes=10692
- Tools: `C:\LunexMMORPG\Tools\AL-08-Prep`
