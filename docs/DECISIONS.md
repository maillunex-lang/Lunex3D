
## AL-03A - cycle 3 interim acceptance

- Cycle 3 AL-03A interim acceptance: verified 3997 unique skills, 3153 unresolved, 382 new system passives and 79 system context records, 1964 grant rows, 4056 visual rows with zero orphan IDs, all 245 Cursor rows match original ID/action, JSON parses. AL-06 may use 32 confirmed starter IDs. Unresolved player grant scope and original dangling links remain; AL-03 in_progress pending B and scope review. Director design decision: symmetric five Archer promotion passives following client stages, explicit deviation from original server; owner may override.

## 27.11.2026 — цикл 4
- Unity 6000.3.27f1, URP 17.3.0 (pin ещё не выполнен). Локальный Git, сохранение оригиналов и .meta, сборка без обязательного пути Darklord.
- Симуляция независима от Animator и FPS. Подтверждённое ядро AL-06 допускается до полного закрытия AL-03/04; критерии не сокращаются.
- Небо/отражения реконструировать в URP, воду и terrain адаптировать по оригиналам; маркировать реконструкции.
- Сброс серии, шаг канала, Мощный удар, ореол из сейва и возрождение требуют уточнения/утверждения.

- Cycle 5 director audio decision: no basic attack fallback for empty Archer cast paths 601001-601003; preserve verified voice/impact and original 601004 SS_Skill_04. Device retest required. Auto combat proposed policies not yet approved.

- C5 shield: preserve original integer HP percent truncation (TitanStatisComponent.cpp:564-568); 301/1000 becomes 30. Correct fixture separately. Timing 10 ms and combo reset 3500 ms are provisional offline settings, not verified original.

## C6 technical window decision

- C6 Work audit accepted BLOCKED: director verified 6 reports, 1350 manifest rows, 2649 proposed files, 37 GUID rows, empty index and C5 APK hash. Executor reports stable 31s samples. Director accepts 17 archive legacy references, 3 unverified archive material origins explicitly labeled, original texture payload with project meta, current Mobile_RPAsset baseline SHA 3e1ad0b0d6f5b7f8d4a8897148d9d3005a907ff75903edba98e5e12dd1513b11. Codex sole Unity owner for 9 reachable and 11 renderer references and authorized URP manifest pin 17.3.0. No commit or second checkout yet.

## C6 stabilization review

- C6 Codex stabilization READY interim: director verified 42 resolution rows, 388 regression rows, 119 changed-file rows, build JSON, APK SHA B3716F959CB77231D00B24D0F06535223AB5710D4967ED1782B4B5B99096CF5F and 61560984 bytes, URP manifest 17.3.0, unchanged Mobile_RPAsset and empty Git index. Executor reports 20 GUID cleared, 47/55 PASS 8 PARTIAL, 5 shield boundaries and 4 Play Mode PASS. 17 archive GUID retained. Assassin highlight changed, device C6 QA pending. Final Work audit required before staging.
