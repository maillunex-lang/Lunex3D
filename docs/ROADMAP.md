# Пепел корон · дорожная карта

Утверждена 27 ноября 2026. Состояние выполнения ведётся в `tasks.json` и отражается здесь. Цикл 4 завершён по отчётам. AL-01/05 приняты; AL-02/03/04 в работе; AL-06/08 подготовлены.

Релиз AL-11 — единый офлайн-APK с Солёной гаванью, всей вводной главой и четырьмя полными классами. P0 блокирует релиз, P1 — значимые работы этапа, P2 — дальнейшее развитие.

| ID | Цель | Зависимости | Готовность | Тесты | Приоритет · статус |
|---|---|---|---|---|---|
| M00 | Аудит оригинала | — | Источники, измерения камеры и Play Mode задокументированы | Сверить оставшиеся проверки с пакетами импорта и Android | P0 · done |
| GDD-01 | Утвердить дизайн и сюжет | M00 | Утверждены четыре полных класса, Вардена и Солёная гавань | Сверить GDD с решениями владельца | P0 · done |
| PLAN-01 | Утвердить дорожную карту | GDD-01 | Порядок работ и единая офлайн-поставка утверждены | Сверить зависимости и итоговый критерий | P0 · done |
| AL-01 | Unity, URP и Android | PLAN-01 | Собрать внутренний APK с ARM64/IL2CPP, применить мобильный URP и альбомную ориентацию | Batchmode, чистая установка, холодный запуск, лог Android. Unity 6000.3.27f1; фактический URP 17.3.0, manifest 17.0.1 до фиксации | P0 · done |
| AL-02 | Документация, Git и воспроизводимость | AL-01 | Документировать зависимости, ввести Git и тестовую сборку; отдельный GitHub после выбора имени и видимости | Чистый checkout, сборка, проверка восстановления ресурсов по SHA-256 | P0 · in_progress |
| AL-03 | Полный каталог классов и побережья | PLAN-01 | Связать активные и пассивные навыки, уровни, клипы, VFX и зависимости сцены со стабильными ID; зафиксировать пропуски | Сверка t_playerinfo, t_skill, t_skill_action, SkillprofConfig и PassiveskillConfig. 32 стартовых ID найдены. Проверить всю совокупность, не считать все 1108 строк классовыми | P0 · in_progress |
| AL-04 | Импорт героев и визуальных профилей | AL-01, AL-03 | Привязать модели, оружие, клипы, материалы и VFX всех классов к заменяемым профилям; закрыть недостающие ссылки | Humanoid/Generic, Animator, оба клинка Ассасина, масштаб эффектов, URP на Android | P0 · in_progress |
| AL-05 | Камера, ввод и HUD | AL-01 | Реализовать профиль побережья, джойстик, тап, свайп и щипок, полноэкранный HUD 2750 × 1260 | Ракурс M00, safe area в обеих ориентациях, 16:9 / 19,5:9 / 20:9, одновременные касания | P0 · done |
| AL-06 | Ручной бой и полные наборы | AL-03, AL-04, AL-05 | Все классовые умения и анимации доступны; симуляция управляет уроном, а представление воспроизводит события | Матрица по каждому ID: цель, дальность, попадание, VFX, кулдаун, пассивки, смерть и возрождение | P0 · in_progress |
| AL-07 | Автобой | AL-06 | Выбор цели, сближение, применение навыков, граница преследования и ручная остановка | Группа монстров, отсутствие цели, прерывание, выход из зоны | P0 · pending |
| AL-08 | Солёная гавань и первая глава | AL-03, AL-04, AL-05, AL-06 | Создать сцену со стартом, NPC, безопасной зоной, пауками, погасшим маяком и приказом в башне | Пройти главу всеми классами, проверить навигацию, Terrain, коллизии и звук | P0 · pending |
| AL-09 | Инструменты моделей | AL-04, AL-06 | Asset Library, Meshy Import Wizard, Character, Animation и Weapon Editor дают предпросмотр и замену профиля | Подменить модель без изменения навыка; проверить несовместимый риг и оружейный сокет | P1 · pending |
| AL-10 | Инструменты мира и боя | AL-07, AL-08 | Skill, Monster, Spawn, World и NPC Editor редактируют данные главы в Unity | Изменить умение, спавн и диалог через редактор; проверить отсутствующие ссылки | P1 · pending |
| AL-11 | Единая офлайн-альфа | AL-02, AL-06, AL-07, AL-08, AL-09, AL-10 | Один APK, офлайн-прохождение главы всеми четырьмя героями с полными наборами | Чистая установка, матрица навыков, FPS, память и загрузка на iQOO 15R | P0 · pending |
| ON-01 | Серверный прототип | AL-11 | .NET LTS, PostgreSQL, миграции, Docker Compose и WebSocket разворачиваются на Ubuntu | Две сессии, reconnect, нагрузка и восстановление БД | P0 · pending |
| ON-02 | Сетевая альфа и регионы | ON-01 | Вход, серверный бой и движение, общий PvE, переходы в город и инстанс | Задержка, повтор команд, reconnect и камеры регионов | P0 · pending |
| ON-03 | Прогрессия, инвентарь и квесты | ON-02 | Персонаж, награды и экипировка сохраняются; Quest/Item/Loot Editor редактируют контент | Уровни, атомарные награды, загрузка сохранения | P1 · pending |
| ON-04 | Экономика и социальные системы | ON-03 | Реализованы согласованные валюты, торговля, группы, чат и гильдии | Баланс источников и стоков, права и нагрузка | P1 · pending |
| ON-05 | PvP, рейды, регионы | ON-02, ON-03 | Режимы, награды, инстансы и новые главы согласованы и работают | Подбор, выход и повторный вход, выдача наград | P2 · pending |
| REL-01 | Закрытая бета | ON-03, ON-04, ON-05 | Подтверждены бюджеты производительности, обновление и откат | Длительная сессия, обновление APK и контента, восстановление | P0 · pending |
| REL-02 | Релиз | REL-01 | Подписанная сборка, воспроизводимое развёртывание, мониторинг | Smoke-тест VPS и Android, восстановление, проверка магазина | P0 · pending |

## Подзадачи ближайшей поставки

### AL-01

1. Проверить фактические версии Unity, URP и Android toolchain.
2. Создать диагностическую сцену и воспроизводимый метод сборки.
3. Проверить ARM64/IL2CPP, установку и холодный старт.

### AL-03

1. Извлечь принадлежность навыков по серверным и клиентским таблицам, включая пассивные и улучшенные.
2. Связать действия, анимационные клипы, материалы, эффекты, сокеты и звуки.
3. Собрать замыкание зависимостей побережья и пометить несовпадения с прежним отчётом Darklord-Working.

### AL-06

1. Определить игровой контур команд и независимые правила попадания.
2. Заполнить данные всех классов с проверкой происхождения каждого ID.
3. Проверить навыки на боевых сценариях и сопоставить эффекты с событиями.

### AL-08

1. Подготовить сцену и навигацию.
2. Разместить NPC, безопасную зону и группы противников.
3. Собрать и проверить авторскую главу о маяке.

### AL-11

1. Прогнать полную матрицу четырёх классов.
2. Проверить устройство, форматы экрана и производительность.
3. Сохранить APK, SHA-256, журнал сборки и известные ограничения.

## Ведение статуса

Правила работы описаны в AGENTS.md. Записывайте как обновления статусов, так и доказательства, блокеры и следующий доступный шаг. Публикация в новый GitHub зависит от согласования имени и видимости. Локальная работа продолжается независимо.

## Приёмка первого цикла

- AL-01 принят владельцем. Сверена SHA-256 диагностического APK. Холодный запуск после принудительной остановки, две альбомные ориентации и logcat остаются проверками AL-11.
- AL-03 открыт. Сопоставить пассивы с классами, свести каталоги умений и ресурсов по клипам и VFX, разобрать пять неразрешённых GUID побережья. AL-04 следует после AL-03.
- AL-05 разблокирован. Спецификация docs/handoff/AL-05-WORK.md готова к реализации. Диапазон зума 5–12,5 предложен для новой игры.
- AL-02 разблокирован. Локальная документация и воспроизводимость Windows. Имя и видимость нового GitHub согласуются отдельно.

## AL-02 - cycle 2 interim acceptance

- Cycle 2: docs/handoff/AL-02-WORK.md; AL-02-REPRODUCIBILITY.md; Tools/AL-02 (4 scripts and Asset-Manifest.csv). Director verified local main, no HEAD/remotes, scripts present, URP manifest 17.0.1 vs lock 17.3.0. Executor reports syntax/dry-run and 10 asset checks passed. Pending: metadata, final manifest, first commit after write freeze, clean checkout and Android build.

## AL-03A - cycle 2 interim acceptance

- Cycle 2 AL-03A interim acceptance: docs/handoff/AL-03A-CHATGPT.md, AL-03-SKILLS-FINAL.csv, AL-03-CLASS-CATALOG.json, AL-03-SKILL-VISUAL-KEYS.csv. Director verified 3997 skill records, 4056 visual links, zero duplicate skill IDs and zero orphan visual links; 16 active skills, 16 basic attack phases, 5 profession passives, 25 common passives, 3614 unresolved records. Client archer transfer grants and profession-indexed server grant code inspected; server empty field reported by executor. Pending classification, archer discrepancy, report table clarification and Cursor cross-check. AL-04 remains dependent.

## AL-03B - cycle 2 interim acceptance

- Cycle 2 AL-03B interim acceptance: AL-03B-CURSOR.md, ASSETS-FINAL (339), SKILL-ASSET-MAP (245 rows/64 original IDs), COAST-MANIFEST (225), AL-04-IMPORT-PLAN.json parsed. Starter visual handoff accepted provisionally. Stable skill_id mismatch across A/B (all 245 rows use numeric IDs instead of namespaced IDs); reconcile by original ID/action before integration. Coast recursion limited to depth 2, 16 unresolved GUIDs; mage SpecTex orphan, URP and animation runtime QA pending. AL-03 remains in_progress; AL-04 not started.

## AL-05 - cycle 2 interim acceptance

- Cycle 2 AL-05 interim acceptance: AL-05-CODEX.md, AL-05-TESTS.csv; director verified APK size 41124491 and SHA256 B21ACD62E502F95ACB94C31454C431F8A98A9644697540549483172EFF2C3BA6, successful build log, four PNG files and test matrix (24 PASS including build and AL-01 preservation, 3 NOT_RUN device, 1 PENDING data). Diagnostic geometry, not final coast or heroes; 64 records include ranks/phases. Physical iQOO 15R QA and final catalog pending.

## AL-05 - owner acceptance

- Owner acceptance 2026-11-27: AL-05 APK installed on iQOO 15R, owner reports all ideal and checked all nine device checklist items. Device acceptance by owner, not independently observed by director. Logcat and final catalog integration deferred to AL-11 and AL-03/AL-06 respectively. AL-05 done.

## AL-02 - cycle 3 interim acceptance

- Cycle 3 AL-02 preparation accepted; remains in_progress. Director verified report/audit/commit plan, empty Git index on main, both accepted APK hashes and four scripts syntax. Executor audit is non-stable during AL-04: 172 unread objects, 45 candidate unresolved GUIDs, pending CoastHud and Mobile_RPAsset hashes. URP 17.3.0 observed; pin proposed after Unity owner stops. No staging or build until stable snapshot and director approval.

## AL-03A - cycle 3 interim acceptance

- Cycle 3 AL-03A interim acceptance: verified 3997 unique skills, 3153 unresolved, 382 new system passives and 79 system context records, 1964 grant rows, 4056 visual rows with zero orphan IDs, all 245 Cursor rows match original ID/action, JSON parses. AL-06 may use 32 confirmed starter IDs. Unresolved player grant scope and original dangling links remain; AL-03 in_progress pending B and scope review. Director design decision: symmetric five Archer promotion passives following client stages, explicit deviation from original server; owner may override.

## AL-04 - cycle 3 interim acceptance

- Cycle 3 AL-04 interim acceptance: director verified APK SHA256 E0C979879F91AAB4035E0FAD5846D1CA2C3B10C07E9144BC94902DAACC500EDE, AL01/05 hashes unchanged, 747 imported manifest rows, test matrix 263 PASS/41 FAIL/1 NOT_RUN/2 PENDING. Executor reports 4 Generic heroes, 239 clips (204 fully bound), 39 unique VFX, dual weapon checks. Open: 35 clip bindings, 3 mage action mappings, 3 VFX dependency failures, 9 missing GUIDs, attachment/visual QA and owner Android test. AL04 in_progress.

## AL-04 - owner device acceptance

- 2026-11-27 owner Android acceptance: AL-04 APK installed on iQOO 15R, owner reports all good and marks all ten device checklist items passed. Owner evidence, not independently observed. AL-04 remains in_progress for 35 clip binding issues, 3 mage action mappings, 3 VFX dependency failures and remaining visual parity checks. Logcat not supplied.

## AL-03B - cycle 3 acceptance

- Cycle 3 AL-03B accepted as static handoff: verified 225 closure rows (210 resolved, 3 builtin, 12 unresolved), 467 scene objects, 245 normalized rows with zero unknown canonical IDs, 242 audio rows and valid import plan JSON. Executor reports unlimited BFS depth 2, 172 audio files, hurt not projectile. AL-03 remains in_progress: unresolved player grant scope and missing resource decisions require review. Coast import may be prepared from confirmed subset, no claim of visual parity. Cycle 3 reports 4/4 received.

## AL-03B - cycle 4 acceptance

- Cycle 4 AL-03B static preparation accepted: director verified 225 manifest rows, 120 entity rows, 9 AL04 missing GUID evidence rows, recovery/spawn JSON parse and prep tools. Executor reports 203 ready files 52.92 MB, 12 coast and 9 AL04 GUIDs absent in searched indexes; corrected map count 103 monster points and 17 NPC points. Proposed replacement assets are not originals. AL03 remains in_progress pending A scope review; AL08 prep only, no Unity import authorized.

## AL-03A - cycle 4 acceptance

- Cycle 4 AL-03A interim acceptance: verified 3997 unique IDs, 2546 unresolved, 989 system passives (+607), 4056 visual rows zero orphan IDs, 3153 closure review rows, valid runtime/catalog/test JSON and 55 vectors. Base manual combat specification accepted for implementation planning; 243 class scope records and other acquisition gaps remain. AL03 in_progress, AL06 not yet started; open combat decisions and executable tests required. Cycle 4 reports 2/4.

## AL-02 - cycle 4 acceptance

- Cycle 4 AL-02 interim acceptance: director verified audit 531 rows, preview manifest 1226 rows, Git main empty index/no remotes, DECISIONS exists, all three accepted APK hashes unchanged and four PowerShell scripts parse without errors. Executor snapshot reports 2526 Git candidates, 369.2 MiB, 38 unresolved GUID candidates, 33 unlisted origins, concurrent writes. AL02 remains in_progress; freeze, final audit, manifest approval, URP pin, first commit and clean build remain. Cycle 4 reports 3/4.

## AL-04 - cycle 4 acceptance

- Cycle 4 AL04 report accepted provisionally: 321 test rows, 90 clip-resolution rows, 34 new import rows; executor reports 42/42 VFX tests, 33 original audio files, 35 clips and 3 mage chongfeng unresolved, 9 missing GUIDs remain. C4 APK and previous APK hash checked by director; physical C4 test pending. AL04 in_progress. Cycle 4 reports 4/4.

## AL-04-C4 - owner device feedback

- 2026-11-27 owner device feedback AL-04-C4: owner reports all good except Archer skill audio sounds identical to basic attack. Device acceptance with exception AL-04-AUDIO-001; investigate original per-skill cast/swing/impact mappings and runtime fallback before closure. Owner report, not independently observed; logcat not supplied. AL04 remains in_progress.

## Актуальный срез после цикла 4 (27.11.2026)

AL-01/05 done; AL-02/03/04 in_progress; AL-06/08 pending, подготовка принята. Все 4 отчёта получены. C4 принят владельцем с замечанием AL-04-AUDIO-001: звук умений Лучника совпадает с обычной атакой.

- AL-02: 38 спорных GUID, 33 происхождения ресурсов; заморозка записи, финальный аудит, URP 17.3.0, манифест, локальный коммит, чистая сборка.
- AL-03: 3997 ID, 1451 классифицировано, 2546 unresolved (2291 подсистемы, 243 классовая принадлежность, 12 RideWar); 4056 визуальных связей без orphan.
- AL-04: 204/239 клипов, 35 открыты, 3 chongfeng, 9 GUID, звук Лучника, визуальный паритет. VFX 42/42, 33 аудио.
- AL-06: 69 runtime записей, 55 тестовых векторов; разрешена подготовка реализации подтверждённого ядра до полного закрытия AL-03/04, без сокращения итоговых критериев.
- AL-08: 225 узлов, 203 ready по отчёту, 52.92 MB, 467 объектов, 12 отсутствующих GUID; 103 точки монстров, 17 NPC; глава 14 точек монстров и 6 NPC. Импорт ещё не выполнен.

План цикла 5: отдельное окно стабилизации Git; ручной бой; исправление аудио и анимаций; исследование 243 спорных классовых записей; импорт побережья только назначенным владельцем Unity. Задания ещё не выданы. Полные зависимости приёмки сохраняются. GitHub/VPS не подключать.

## AL-08 - cycle 5 review

- Cycle 5 Cursor static handoff provisionally accepted: director verified 199 entity manifest rows, 3 JSON files parse, 4 Editor sources and 2 shader sources. Executor reports 203 coast files 52.92 MB, 467 objects, 199 entity rows 61.7 MB, zero dry-run SHA mismatch. Director source review found hierarchy and navigation methods are stubs; actual object/component restoration, NavMesh, entity import and fail-closed GUID preflight still required. Runner counts GUID conflicts but does not globally abort before copy; dry-run scene helper creates folders. Do not execute unchanged. AL08 pending full implementation; cycle 5 reports 1/4.

## AL-03A - cycle 5 review

- Cycle 5 AL03A interim review: director verified 3997 unique IDs, 243 scope rows, 2546 unresolved rows, 64 Archer audio evidence rows and 3 JSON parses. Original t_AudioDesc lines 41-44 independently confirm empty 601001-601003 and SS_Skill_04 for 601004. No newly closed class scope; BingHun dynamic grant and AutoFightAI traced by executor. AL03 remains in_progress. AL07 static specification ready, implementation pending. Cycle 5 reports 2/4.

## AL-02 - cycle 5 review

- Cycle 5 AL02 interim acceptance: director verified audit 456 rows, manifest 1305 rows, GUID resolution 38 rows, freeze/clean-build plans present, Git main empty index/no remote. Executor reports 57 concurrent changes, 377 MiB candidates, 1 GUID resolved, 17 source owners not imported, 20 no scoped owner, 30/33 origins confirmed. Current Mobile_RPAsset historical diff unavailable. Final stable audit, reachable GUID closure, provenance/meta approval, URP pin, first commit and clean build remain. Cycle 5 reports 3/4.

## AL-06 - cycle 5 review

- Cycle 5 Codex interim acceptance: director verified C5 APK SHA E1DB9F18260D4256F4480FCDE2B28B9EC00238910F80313D7CA9E1D6DAE1234B, 60810979 bytes, build/play exit 0, implementation JSON and 67 test rows (57 PASS, 8 PARTIAL, 1 FAIL, 1 NOT_RUN). Executor reports 55 original vectors 46 PASS/8 PARTIAL/1 FAIL and 4 Play Mode checks. Source TitanStatisComponent.cpp:564-568 independently confirms integer truncation of HP percent. Preserve source behavior; revise shield fixture with evidence, not historical results. Archer exact routing PASS per executor, C4 fallback not found, common voice retained; device retest pending. 69 runtime records, full class scope, motion 32999, timing and visual gaps remain. Cycle 5 reports 4/4.

## Cycle 5 - owner device acceptance

- Cycle 5 owner acceptance: AL-06-C5 APK tested on iQOO 15R, all 12 checklist items passed including offline launch, all four classes, Archer audio, damage timing, HP, cooldowns, joystick plus skill, death/revive and subjective performance. AL-04-AUDIO-001 closed by owner device acceptance. No independent device observation or logcat; remaining AL04/AL06 technical blockers retained. All four cycle 5 reports and owner QA received.

## C6 technical window decision

- C6 Work audit accepted BLOCKED: director verified 6 reports, 1350 manifest rows, 2649 proposed files, 37 GUID rows, empty index and C5 APK hash. Executor reports stable 31s samples. Director accepts 17 archive legacy references, 3 unverified archive material origins explicitly labeled, original texture payload with project meta, current Mobile_RPAsset baseline SHA 3e1ad0b0d6f5b7f8d4a8897148d9d3005a907ff75903edba98e5e12dd1513b11. Codex sole Unity owner for 9 reachable and 11 renderer references and authorized URP manifest pin 17.3.0. No commit or second checkout yet.

## C6 stabilization review

- C6 Codex stabilization READY interim: director verified 42 resolution rows, 388 regression rows, 119 changed-file rows, build JSON, APK SHA B3716F959CB77231D00B24D0F06535223AB5710D4967ED1782B4B5B99096CF5F and 61560984 bytes, URP manifest 17.3.0, unchanged Mobile_RPAsset and empty Git index. Executor reports 20 GUID cleared, 47/55 PASS 8 PARTIAL, 5 shield boundaries and 4 Play Mode PASS. 17 archive GUID retained. Assassin highlight changed, device C6 QA pending. Final Work audit required before staging.

## C6 owner acceptance

- C6-STABLE owner reports APK downloaded and everything is good. General device acceptance recorded; individual six checklist results and logcat not independently confirmed.
