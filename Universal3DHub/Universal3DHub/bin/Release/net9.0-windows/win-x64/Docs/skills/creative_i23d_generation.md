# Скилл: Двухфазная реконструкция объектов по фото/скриншоту (Image-to-3D)

## 1. Главное правило: две фазы и запрет сырых вершин
* **Никогда не генерируй сырые списки координат вершин.**
  * Параметрические формы (мебель, посуда, техника) — процедурный `bpy` или `blender_ops_*`.
  * Форма по фото / скриншоту (F9) — локальный воркер `Scripts/i23d_worker.py` (ComfyUI `:8188` / GradioPinokio `:7861`; облачный `cloud_api` **выключен по умолчанию** и включается только пользователем).
* **Обязательная двухфазная схема (`i23d_spec.json`):**
  1. **Фаза 1 (`awaiting_confirmation`)** — собери `i23d_spec.json`, покажи пользователю понятный план (что генерируется, режим, качество, количество `seed`, честный источник рига, целевая станция) и **останови цикл до явного подтверждения**.
  2. **Фаза 2 (`approved` -> `running` -> `completed`)** — запускается только после подтверждения пользователя (кнопка «Подтвердить и запустить» в панели Image→3D Копилота либо `confirm: true` с существующим `specPath`).

```agent_tool
{"tool":"generate_object_from_image","imagePath":"D:/Refs/chair.png","assetName":"VintageChair","mode":"FullMeshAndPbr","assetKind":"StaticProp","quality":"draft","seedCount":3,"exportTarget":"Blender"}
```

## 2. Режимы, качество и VRAM-дисциплина
* **Режимы (`mode`):** `FullMeshAndPbr` (меш + UV + PBR), `MeshWithVertexColor` (цвет в вершинах, `Vertex_Color(channel=0)`), `MeshOnlyGray` (нейтральный серый меш для доработки), `TextureOnlyFromImage` (только текстуры на выбранный меш).
* **Качество (`quality`):** `draft` (быстрый отбор), `final`, `best`.
* **Пакетный прогон `seeds`:** генерируй все `3–4` seed за один запуск воркера **после однократной выгрузки LLM из VRAM** — без пинг-понга «seed → LLM → seed».
* **Provenance обязателен:** фиксируй `model`, `seed`, `referenceImagePath`, `quality`, `license`, `isStaticPropOutput = true` в `i23d_report.json` и манифесте задачи.

## 3. Честный источник рига и маршрут между станциями
* Результат воркера — **статический пропс** (`.glb`/`.obj`/`.fbx`): без рига, морфов и весов Genesis.
* Не обещай кости от `i23d_worker`: источник рига указывается честно (`not_required`, `fit_clothing_layers` или отдельные скиллы риггинга).
* **Blender** (`reconstruct_and_clean_mesh`) — импорт кандидатов, выравнивание pivot `(0,0,0)`, Remesh/Decimate, UV0/UV1 >= 95%, запекание цвета / Vertex Color, опц. одежда/риг, сравнение 4 QA-ракурсов (до 3 итераций).
* **Autodesk 3ds Max** (`import_reconstructed_asset`) — внутри `pymxs.undo`, тихий импорт `.fbx`/`.obj` (`.glb`/`.gltf` сначала через Blender), `ResetXForm` без коллапса `Skin`, pivot `(0,0,floorZ)`, `ProOptimizer` (`KeepTextures = true`), `PhysicalMaterial`, `Skin_Wrap` / `Cloth`, `Skin.bone_Limit = 4`.
* **DAZ Studio** (`import_static_prop`, строго ES5) — импорт как **статический пропс** (не фигура!), `+Y up`, cm, pivot `(0,0,0)`, Iray `Base Color` внутри `beginUndo()`/`acceptUndo()`.
* **UE5 / Unity / inZOI ModKit** — только конечные точки: правки делаются в Blender/3ds Max, затем реэкспорт FBX.

## 4. Лицензии и ответственность
* Проверяй лицензию выбранного бэкенда; образовательные лицензии (например, 3ds Max Education) не подходят для коммерции; брендированные объекты по чужим фото не предназначены для распространения; пользователь сам отвечает за соблюдение EULA стороннего ПО.
