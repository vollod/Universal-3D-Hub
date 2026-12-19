# Техническое задание и контракт архитектуры: Universal 3D Hub (DAZ <-> Blender <-> 3ds Max <-> inZOI ModKit + Local AI)

## 1. Окружение и пути (Заполняется пользователем)
* **ОС и Стек:** Windows 10 (64-bit), C# .NET 9.0 (WPF, MVVM).
* **Рабочая директория (Workspace):** `D:\Ai_Box\3D_Hub_Workspace` (папки `Inbox`, `Staging`, `Outbox`, `Backups`).
* **Путь к Blender:** `C:\Program Files\Blender Foundation\Blender 4.2\blender.exe`
* **Путь к 3ds Max:** `C:\Program Files\Autodesk\3ds Max 2024\3dsmax.exe` (и `3dsmaxbatch.exe`)
* **Путь к DAZ Studio:** `C:\Program Files\DAZ 3D\DAZStudio4\DAZStudio.exe`
* **Путь к проектам inZOI ModKit:** `D:\inZOI_ModKit\Projects`
* **Локальный ИИ (OpenAI-compatible API):** `http://localhost:1234/v1` (LM Studio / Ollama; модели: текстовая для кода `bpy`/`pymxs` и VLM для анализа рендеров).

---

## 2. Архитектура системы (Двусторонняя шина / Hub-and-Spoke)
Программа является **универсальным маршрутизатором (Router)** между 4 равноправными двусторонними 3D-узлами и 1 ИИ-узлом. Маршрут не зашит жестко: пользователь собирает цепочку шагов в любом направлении (например, `DAZ -> Blender -> 3ds Max -> ModKit` или обратный перенос `ModKit -> Blender -> DAZ`).

### Ключевые правила архитектуры:
1. **Единый интерфейс адаптера (`IBidirectionalNode`):**
   Каждый узел (`DazAdapter`, `BlenderAdapter`, `MaxAdapter`, `ModKitAdapter`) реализует два направления:
   * `ExportToWorkspace(JobContext)` — выгрузка ассета в промежуточный FBX + обновление `manifest.json`.
   * `ImportFromWorkspace(JobContext)` — загрузка ассета из буфера с адаптацией под целевой софт.
2. **Два режима выполнения каждого шага (`StepExecutionMode`):**
   * `Auto` — фоновый запуск через CLI (`blender --background`, `3dsmaxbatch.exe`) без участия человека.
   * `Manual` — открытие файла в графическом окне программы (GUI), постановка очереди C# на паузу (`WaitingForUser`) и ожидание сохранения файла или нажатия кнопки «Продолжить» в WPF.
3. **Песочница и бэкапы:** Перед запуском любого шага (особенно `AiAssistantNode` или `Manual`) C# создает копию текущего FBX в `Workspace\Backups\`.

---

## 3. Единый контракт данных (`manifest.json`)
Все узлы обмениваются данными исключительно через папку `Workspace\Job_{Id}\` с помощью файла `manifest.json`:

```json
{
  "jobId": "guid-or-timestamp",
  "assetName": "SciFi_Jacket_01",
  "assetType": "Clothing", // StaticProp | Clothing | Hair | Character | Animation
  "direction": "ToModKit", // ToModKit | ToDaz | Custom
  "currentSkeleton": "Genesis8Female", // None | Genesis8Female | Genesis8Male | Genesis9 | InzoiBase
  "targetSkeleton": "InzoiBase",
  "fbxFilePath": "D:/Ai_Box/3D_Hub_Workspace/Job_01/current.fbx",
  "texturesDir": "D:/Ai_Box/3D_Hub_Workspace/Job_01/Textures",
  "previewRenders": [],
  "pipelineSteps": [
    { "stepIndex": 0, "node": "DAZ", "mode": "Auto", "status": "Completed" },
    { "stepIndex": 1, "node": "Blender", "mode": "Auto", "status": "Pending" },
    { "stepIndex": 2, "node": "LocalAI", "mode": "Auto", "status": "Pending" },
    { "stepIndex": 3, "node": "3dsMax", "mode": "Manual", "status": "Pending" },
    { "stepIndex": 4, "node": "ModKit", "mode": "Auto", "status": "Pending" }
  ],
  "aiDirectives": {
    "userPrompt": "Уменьши полигонаж на 30% и проверь пересечения в районе плеч",
    "lastAiAction": "",
    "lastAiComment": ""
  },
  "materialSlots": ["Jacket_Main", "Zipper_Metal"],
  "unmappedBones": []
}
```

---

## 4. Интеграция локального ИИ-агента (`LocalAiService`)
Локальный ИИ подключается как полноправный узел маршрута (`LocalAI`) и умеет работать в обе стороны (и при переносе в ModKit, и при обратной адаптации под DAZ):
* **Входные данные для ИИ:** `manifest.json`, список костей/материалов, текстовый запрос пользователя и (опционально) 2–3 скриншота из Blender в Base64 (для VLM-проверки дефектов сетки).
* **Обязательный формат ответа ИИ (JSON Schema):**
  ```json
  {
    "action": "approve | run_blender_script | run_max_script | pause_for_manual_edit",
    "targetTool": "Blender | 3dsMax",
    "scriptCode": "чистый код на bpy или pymxs без markdown-оберток",
    "boneMappingSuggestions": { "sourceBone": "targetBone" },
    "comment": "краткое пояснение для лога WPF"
  }
  ```
* **Управление памятью (VRAM):** Перед запуском тяжелых 3D-процессов (симуляция ткани в Max, рендер) C# отправляет запрос на выгрузку модели из VRAM, если включена опция экономии видеопамяти.

---

## 5. Требования к коду (Для Google AI Studio)
1. Писать только полный, компилируемый код без заглушек и сокращений (`// TODO` запрещены).
2. Двусторонний маппинг костей читать из внешнего файла `bone_mapping.json` (при движении `ToModKit` использовать пары `daz -> inzoi`, при движении `ToDaz` — автоматически инвертировать `inzoi -> daz`).
3. Все пути передавать с экранированием кавычек; ошибки CLI (`StandardError`) выводить в UI с кнопкой «Скопировать лог ошибки».
