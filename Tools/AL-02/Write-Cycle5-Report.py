from pathlib import Path
from collections import Counter
import csv,hashlib,re
d=Path('docs/handoff')
def rows(n):
 with (d/n).open(encoding='utf-8-sig',newline='') as f:return list(csv.DictReader(f))
a=rows('AL-02-CYCLE5-AUDIT.csv'); m=rows('AL-02-CYCLE5-MANIFEST-PREVIEW.csv'); g=rows('AL-02-CYCLE5-GUID-RESOLUTION.csv')
s={}
import json
for x in a:
 if x['check']=='summary':
  k,v=x['detail'].split('=',1);s[k]=json.loads(v)
c4=[x for x in m if 'C4_import' in x['state']]
assert len({x['project_path'] for x in m})==len(m)
assert len(c4)==34
prev=[x for x in g if int(x['previous_reference_count'])]
assert len(prev)==38
legacy=[x for x in m if 'prior_origin_candidate' in x['state']]
assert len(legacy)==33
issues=s['issues']
def mib(n):return f'{n/2**20:.1f}'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
asset=next(x for x in m if x['project_path']=='Assets/Settings/Mobile_RPAsset.asset')
profiles=[x for x in m if 'visual_profile_C4' in x['state']]
res=Counter(x['status'] for x in g)
res_old=Counter(x['status'] for x in prev)
old_origins=Counter(x['provenance'] for x in legacy)
text=f"""# AL-02 · Цикл №5 · Отчёт директору

27.11.2026, Windows LUNEX, C:/LunexMMORPG. Предварительное наблюдение после AL-04-C4. Codex параллельно формирует AL-06. Снимок, даже без изменений в пределах двух наблюдений, не является финальной ревизией.

| Проверка | Результат |
|---|---|
| Кандидаты Git во время обхода | {s['candidate_files']} файлов, {mib(s['bytes'])} МиБ, отдельно сжатые файлы ≈ {mib(s['estimated_compressed_bytes'])} МиБ. Это оценка, без pack/delta. |
| Параллельные изменения | {s['changed_paths']} изменений пути, размера или отметки времени от начала до конца обхода. |
| .meta | Файловых пропусков {issues.get('missing_file_meta',0)}, папочных {issues.get('missing_folder_meta',0)}, невалидных GUID {issues.get('missing_or_invalid_guid',0)}, строк дублирования {issues.get('duplicate_guid',0)}, сиротских .meta {issues.get('orphan_meta',0)}. |
| Секреты | Срабатываний по содержимому {issues.get('potential_secret',0)}, по имени {issues.get('sensitive_filename',0)}. Проверка эвристическая. В аудит пишутся имена и номера строк без секретных значений. |
| Старые 38 кандидатов GUID | {dict(res_old)}. |
| Текущий срез GUID | {s['current_guid_count']} кандидатов, включая ссылки в Settings и архивных копиях. Пакетных совпадений по lock — {s['unique_refs_resolved_in_cache']}. |
| Индекс исходников | Проверено {s['source_meta_examined']} .meta в Darklord Assets и Resources. Без валидного GUID либо недоступны {s['source_meta_without_valid_guid']}. |
| Прежние 33 неопознанных происхождения | {dict(old_origins)}. |
| C4 | Сверены {s['c4_verified']} из {len(c4)} записей импорта (33 аудиофайла и один 3DS). |
| Манифест | {len(m)} строк. Ранее утверждённые SHA-256 и текущие наблюдения хранятся отдельно. |
| Git | При проверке main без HEAD, индекс пуст, remote отсутствует. |

Сопоставление идентичности ресурса с GUID и реестром C4 не доказывает правильность маршрута звука. Замечание AL-04-AUDIO-001 по Лучнику остаётся у владельца визуальной интеграции. Все четыре Visual Profiles присутствуют в манифесте. Для сохранённых профилей зафиксированы наблюдаемые хеши и отличия от C4-preview. Материалы, для которых найдены только одноимённые копии, остаются без доказанного происхождения. У FX_EnvGrayStreak_001_TEX_HKB 1.tga найден совпадающий SHA-256 полезной нагрузки по пути Darklord. Хеш .meta отличается, поэтому совпадение пакета с исходным импортёром требует отдельного решения.

## Mobile_RPAsset

| Наблюдение | Значение |
|---|---|
| Утверждённый SHA-256 | {asset['recorded_project_sha256']} |
| Текущий SHA-256 | {asset['sha256']} |
| Текущий .meta SHA-256 | {asset['meta_sha256']} |
| Render Scale и MSAA | 0.8 и 1 (без мультисэмплинга) |
| Тени | Основной свет 1024, 50 единиц, 1 каскад. Дополнительные и мягкие тени выключены. |
| Свет | Main/Additional rendering mode 1, до 4 дополнительных источников на объект. Mixed lighting, cookies, layers и HDR включены. |
| Постобработка | Volume Profile GUID 10fc4df2da32a41aaa32d77bc913491c, LUT 32, grading mode 0, alpha output выключен. У Mobile_Renderer нет renderer features, режим 0. Применение эффектов зависит от камеры и Volume сцены. |
| Мобильные ограничения | Depth/Opaque Texture выключены, SRP Batcher включён, Dynamic Batching и GPU Resident Drawer выключены, Adaptive Performance flag включён. Реальная работа адаптивного провайдера требует проверки на устройстве. |

Хеш текущего файла совпадает со снимками C3/C4. В проверенных папках проекта, Builds и доступном исходном дереве одноимённые прежние байты не найдены. Из исторического хеша нельзя построить diff. Android использует уровень качества 0 с Mobile RPAsset, глобальный fallback ссылается на другой профиль. Настройки не менялись.

Проверка на iQOO 15R после сборки Codex. Сравнить одинаковые сценарии на той же версии APK и настройках телефона. Холодная загрузка, проход по побережью, бой с одновременным VFX, затем повтор после 10–15 минут прогрева. Измерить median/p95/p99 frame time, CPU/GPU, PSS, температуру и пропуски кадров. Записать API, частоту дисплея, режим питания и Render Scale. Предложить целевой бюджет после замеров. Любой эксперимент с другим профилем требует согласования.

## Входы и следующие ворота

Unity 6000.3.27f1, manifest URP 17.0.1 и resolution 17.3.0. Lock и метаданные кэша согласованы на core/shadergraph 17.3.0 и universal-config 17.0.3. План фиксации в AL-02-CYCLE5-FREEZE-PLAN.md. Четыре APK AL-01/04/04-C4/05 сверены по SHA-256. Правила Git проверены через check-ignore/check-attr. Для текущего локального объёма LFS не требуется. Пересчитать после завершения AL-06 и последующего импорта побережья.

В C5 появился статический метод Lunex.AL06.Editor.Cycle5.Build и отдельный PrepareAndBuild. Фактический лог Codex подтвердил запуск PrepareAndBuild, который сохранил сцену и каталог и вызвал Build. Финальный результат этого запуска проверяется отдельно. Сценарий Plan-AL06C5.ps1 по умолчанию только перечисляет хеши APK и состояние контракта. Точный метод, входы и свежий выход должен подтвердить Codex.

Закрыто на этой стадии: обновлены наблюдения по прежним кандидатам, сверен импорт C4, подготовлены повторяемый аудит, манифест и dry-run плана коммита. Остановка всех исполнителей нужна для окончательной инвентаризации, утверждения отклонений и проверки достижимых GUID. Отдельное разрешение требуется на pin Packages, git add, первый commit, изолированный checkout и чистую сборку. Unity, Packages, ProjectSettings, Assets, Git-индекс и общие статусы в этом цикле AL-02 не менялись.
"""
f=d/'AL-02-CYCLE5-WORK.md'
f.write_text(text,'utf-8')
assert f.read_text('utf-8')==text
print('verified',len(a),len(m),len(g),dict(res_old),dict(old_origins),len(profiles),s['c4_verified'],s['current_guid_count'])
