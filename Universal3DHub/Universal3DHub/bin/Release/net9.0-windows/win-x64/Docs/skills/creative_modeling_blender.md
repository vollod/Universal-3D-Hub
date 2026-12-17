# Скилл: Параметрическое моделирование ИИ-моделью в Blender 4.2–5.2

## 1. Цикл моделирования (Черновик → Модификаторы → VLM-QA → Правка)
Не генерируй сырые вершины/OBJ текстом в ответе. Собирай детали по шагам через структурированные JSON-инструменты `blender_action` (с автоматическим `Undo`):

1. **Инспекция сцены (`inspect_scene`):** проверь единицы (`unitScale`), масштаб персонажа, имена мешей, костей и наличие `Shape Keys`.
2. **Базовый черновик (`create_primitive_part`):**
   * Формы: `cube`, `cylinder`, `sphere`, `icosphere`, `cone`, `torus`, `plane`, `grid`, а для ремней/рогов/хвостов/рёбер крыльев — 3D-кривая `bezier_curve` с `bevelDepth` и массивом `points`.
   * Аксессуары и украшения сразу привязывай к кости (`parent: "root"`, `bone: "head"` / `"spine_01"` / `"hand_l"`), не искажая их `Shrinkwrap`-ом.
3. **Неразрушающий стек модификаторов (`add_or_apply_modifier`, `mode="add"`):**
   * Симметрия: `MIRROR` (`useAxis: ["X"]`, `useClip: true`); сглаживание: `SUBSURF` (`levels: 2`); толщина ткани/брони: `SOLIDIFY`; фаски: `BEVEL`; подгонка: `SHRINKWRAP`; вырезы: `BOOLEAN`; гибкая форма: `LATTICE` / `DISPLACE`.
4. **Точечная правка силуэта (`edit_mesh_bmesh`):**
   * Выделение зоны: `all`, `bbox` (`bboxMin`/`bboxMax`), `vertex_group` или `side` (`left`/`right`/`top`/`bottom`).
   * Операции: `translate` (с `proportionalRadius` для плавного спада), `scale`, `rotate`, `smooth`, `inflate`, `extrude`, `inset`, `bevel`, `bisect`, `recalc_normals`.
5. **Обязательный цикл QA и доводки:**
   * Вызови `render_qa_check` (рендер 4 ракурсов `render_qa_views` для визуальной оценки VLM: пропорции, симметрия, посадка) и `validate_scene_qa` (`BVHTree` клиппинг, нормали, материалы, полы).
   * По замечаниям VLM/QA поправь форму через `edit_mesh_bmesh` или параметры модификатора и повтори проверку.

## 2. Защита Shape Keys и совместимость с Blender 4.2–5.2
* **Строгий запрет разрушения Shape Keys:** если на меше есть морфы (`Shape Keys`), операции смены топологии (`extrude`, `inset`, `bevel`, `bisect`) и `mode="apply"` для `SUBSURF`/`SOLIDIFY`/`MIRROR`/`BEVEL`/`BOOLEAN`/`DECIMATE` заблокированы. Держи их в стеке (`mode="add"`), а для деформаций (`SHRINKWRAP`, `DISPLACE`, `LATTICE`, `SMOOTH`, `CORRECTIVE_SMOOTH`) используй безопасное запекание в `Basis`.
* **Без устаревшего API:** сглаживание задаётся через `smoothShading: true` на полигонах; в материалах `assign_pbr_material` используются сокеты `Principled BSDF` (`Specular IOR Level`, `Emission Strength`).

## 3. Короткие шаблоны шагов
* Создать деталь на кости: `{"tool":"blender_action","action":"create_primitive_part","primitive":"torus","name":"Belt_Base","location":[0,0,0.95],"dimensions":[0.34,0.24,0.06],"parent":"root","bone":"spine_01"}`
* Вытянуть зону по `bbox`: `{"tool":"blender_action","action":"edit_mesh_bmesh","target":"Belt_Base","operation":"translate","region":"bbox","bboxMin":[-0.2,-0.2,0.9],"bboxMax":[0.2,0.2,1.05],"offset":[0,0,0.03],"proportionalRadius":0.12}`
* Добавить толщину неразрушающе: `{"tool":"blender_action","action":"add_or_apply_modifier","target":"Belt_Base","type":"SOLIDIFY","mode":"add","thickness":0.008}`
