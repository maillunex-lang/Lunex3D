
# Тестирование — 27.11.2026
- AL-01/05 приняты владельцем. C4: 279 PASS, 39 FAIL, 1 NOT_RUN, 2 PENDING; VFX 42/42 по отчёту. Владелец: всё хорошо кроме звука Лучника. Директор сверил APK и матрицу, Unity не повторял; logcat отсутствует.
- AL-06: 55 векторов, C# не запускался. AL-08: dry-run 203 ready по отчёту, импорт и компиляция шейдеров не выполнены. AL-02: аудит нестабилен до заморозки.
- AL-11: полная матрица классов, холодный запуск, обе ориентации, logcat, FPS, память, прохождение главы.

## AL-06 - cycle 5 review

- Cycle 5 Codex interim acceptance: director verified C5 APK SHA E1DB9F18260D4256F4480FCDE2B28B9EC00238910F80313D7CA9E1D6DAE1234B, 60810979 bytes, build/play exit 0, implementation JSON and 67 test rows (57 PASS, 8 PARTIAL, 1 FAIL, 1 NOT_RUN). Executor reports 55 original vectors 46 PASS/8 PARTIAL/1 FAIL and 4 Play Mode checks. Source TitanStatisComponent.cpp:564-568 independently confirms integer truncation of HP percent. Preserve source behavior; revise shield fixture with evidence, not historical results. Archer exact routing PASS per executor, C4 fallback not found, common voice retained; device retest pending. 69 runtime records, full class scope, motion 32999, timing and visual gaps remain. Cycle 5 reports 4/4.

## Cycle 5 - owner device acceptance

- Cycle 5 owner acceptance: AL-06-C5 APK tested on iQOO 15R, all 12 checklist items passed including offline launch, all four classes, Archer audio, damage timing, HP, cooldowns, joystick plus skill, death/revive and subjective performance. AL-04-AUDIO-001 closed by owner device acceptance. No independent device observation or logcat; remaining AL04/AL06 technical blockers retained. All four cycle 5 reports and owner QA received.

## C6 stabilization review

- C6 Codex stabilization READY interim: director verified 42 resolution rows, 388 regression rows, 119 changed-file rows, build JSON, APK SHA B3716F959CB77231D00B24D0F06535223AB5710D4967ED1782B4B5B99096CF5F and 61560984 bytes, URP manifest 17.3.0, unchanged Mobile_RPAsset and empty Git index. Executor reports 20 GUID cleared, 47/55 PASS 8 PARTIAL, 5 shield boundaries and 4 Play Mode PASS. 17 archive GUID retained. Assassin highlight changed, device C6 QA pending. Final Work audit required before staging.

## C6 owner acceptance

- C6-STABLE owner reports APK downloaded and everything is good. General device acceptance recorded; individual six checklist results and logcat not independently confirmed.
