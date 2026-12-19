# Известные проблемы

Список того, что **сейчас не проходит проверку** или требует внимания перед стартом шага.

CI (`verify.ps1` / `.github/workflows/ci.yml`) гоняет полный набор тестов; открытых сбоев нет.

| ID | Что | Статус | Задача |
|---|---|---|---|
| — | Открытых сбоев нет. **`T-101`–`T-131`** (включая всю Фазу 3 `T-124`–`T-131`) закрыты (`288/288` тестов, 0 предупреждений, 0 ошибок). | Закрыто | — |

## Исправлено по аудиту 19.12.2026 (подробности — в `error.txt` в корне репозитория)

- `Scripts/blender_live_addon.py`: добавлен импорт `Quaternion` — `apply_baked_animation` больше не падает с `NameError`.
- Веб-инспектор возвращён в корень репозитория (`src/`, `public/`, `index.html`, `package.json`, `package-lock.json`, `vite.config.ts`, `tsconfig.json`): `npm ci && npm run lint && npm run build` проходят, панель «Файлы проекта» снова видит файлы репозитория и `.github`/`.gitignore`.
- `.github/workflows/ci.yml`: `python -m compileall -q Scripts` + `pyflakes`, Node 22, `npm ci` из корня; добавлен `package-lock.json`, устранён конфликт `esbuild`/`vite`.
- C#: `AsyncRelayCommand` перехватывает исключения; запуск DAZ без `cmd.exe` (ShellExecute, minimized); `ProcessRunnerService.QuoteArgument` по правилам Windows + ожидание завершения stdout/stderr; `Dispose` у `MainViewModel`/`SettingsViewModel`/`LiveBridgeService`; `InvariantCulture` в разборе/форматировании чисел и дат; снимок `BatchQueueItems`; кэш `JsonSerializerOptions`; без `.Result`.
- `Universal3DHub.csproj`: `__pycache__`/`*.pyc` не копируются в выход.
- `Scripts/ue5_live_bridge.py`: `_apply_baked_animation` возвращает ошибки/предупреждения (`ok:false` при сбое записи AnimSequence), `AnimationKeyFormat` вместо «магического» 4 (с fallback), почищены pyflakes-замечания.
- Документация: README актуализирован (v3.1.0, 13 скриптов, дерево репозитория), `Docs/bone_mapping_spec.md` синхронизирован с корнем, устаревший `logs/build.txt` удалён.

Проверено локально: `dotnet build/test -c Release` — 0 ошибок / 0 предупреждений, 288/288 тестов; `python -m compileall` + `pyflakes Scripts` — чисто; `npm ci`, `npm run lint`, `npm run build` — успешно.
