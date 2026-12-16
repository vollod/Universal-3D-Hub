# Скилл: Нестандартные пропорции (Карлик/Гигант) и Фэнтези-черты (Уши, Глаза, Клыки)

## 1. Главная ловушка пайплайна (Как не сломать рост и суставы)
* **Запрет на жесткую нормализацию роста:** если из DAZ идет персонаж с измененными пропорциями (карлик, ребенок, гигант), **НЕ применяй** стандартный коэффициент выравнивания роста `0.944` по высоте головы — переводи только базовые единицы (1:1 в см для UE5/inZOI, `0.01` для Unity), чтобы сохранить задуманный рост.
* **Скелет должен совпадать с мешем:** если пропорции меняются в Blender через масштабирование костей в `Pose Mode` (например, укорочение ног `thigh` и `calf` для карлика), обязательно выполни **Apply Pose as Rest Pose** (`bpy.ops.pose.armature_apply()`) и примени модификатор `Armature` на меше с повторной привязкой, иначе в игре персонаж вернется к обычному росту.

## 2. DAZ Studio (Сборка образа через морфы и материалы `.dsa`)
* **Пропорции тела (Карлик / Низкий рост):**
  * Ищи в библиотеке морфы из наборов *Body Morphs / Creature Creator* (`Height`, `Dwarf`, `Short`, `Stocky`, `Torso Length`, `Leg Length`) через `search_library` и применяй через `set_morphs`.
* **Эльфийские уши и клыки:**
  * Морфы головы: `Ear Elf`, `Ear Pointed`, `Ears Elf Long`, `Fangs`, `Vampire` (включаются через `DzMorph` на узле головы/фигуры).
* **Глаза вампира (Смена текстуры / эмиссии радужки):**
  * Глаза в DAZ — отдельные поверхности (`Irises`, `Pupils`, `Sclera`, `Cornea`). Агент может подгрузить готовый пресет материалов глаз (`.duf`) через `App.getContentMgr().openFile(...)` или изменить цвет/свечение (`Emission Color`) поверхности `Irises` на красный/желтый через `DzMaterial`.

## 3. Blender 4.2 – 5.x (Если нужных морфов нет в библиотеке DAZ)
* **Создание карлика из обычной фигуры через пропорции костей (`bpy`):**
  ```python
  import bpy
  arm = bpy.context.active_object
  bpy.ops.object.mode_set(mode='POSE')
  # Укорачиваем ноги и чуть расширяем торс для пропорций фэнтези-карлика:
  for b_name in ["thigh_l", "thigh_r", "calf_l", "calf_r"]:
      if b_name in arm.pose.bones:
          arm.pose.bones[b_name].scale = (1.15, 0.65, 1.15)
  if "pelvis" in arm.pose.bones:
      arm.pose.bones["pelvis"].location.z -= 0.35 # Опускаем таз к полу (в метрах Blender)
  ```
  *Важно:* перед экспортом в игровой движок обязательно запеки новую позу в `Rest Pose` (сначала дублируй модификатор `Armature` на меше и примени его, затем сделай `bpy.ops.pose.armature_apply()`).
* **Вытягивание эльфийских ушей (Proportional Editing / Shape Key):**
  * Создай новый Shape Key `Elf_Ears`, перейди в `Edit Mode` и вытяни верхние вершины ушных раковин (`ear` zone) назад и вверх с плавным спадом (`Proportional Editing: SMOOTH`).
* **Глаза вампира (Светящаяся радужка в Shader Nodes):**
  * В материале радужки (`MI_Eye` / `Irises`) подключи `Principled BSDF` -> `Emission Color = (0.9, 0.05, 0.02, 1.0)` и `Emission Strength = 2.5`.

## 4. Особенности переноса в игры (inZOI / UE5 / Unity)
* **Одежда для карлика:** стандартная одежда Zoi не сядет на карлика автоматически. Одежду нужно подгонять **поверх уже измененного тела карлика** в Blender (модификатором `Surface Deform` или `Shrinkwrap` с отступом `0.003 м`), а затем заново перенести веса (`Data Transfer`) от тела карлика на одежду.
* **Ретрагетинг анимаций в UE5 / Unity:** в движке для скелета карлика обязательно включи режим **`Skeleton` / `Animation Scaled`** на костях ног и позвоночника (в UE5 Retargeting Options), иначе стандартные анимации ходьбы растянут ноги карлика до роста обычного человека.

## 5. Сборка гибридных существ (`HybridCreatureSpec` / `transform_species_hybrid`, `Docs/hybrid_creature_profiles.json`)
* Для преобразования модели в гибридное существо в Blender используй рецепт `run_recipe` **`transform_species_hybrid`** (или профиль из `Docs/hybrid_creature_profiles.json`):
  * **`centaur`** (кентавр): верх человека от талии `spine_01`/`abdomenLower` + корпус лошади без шеи/головы (`horse_pelvis`..`horse_chest`), сшивка по поясному кольцу (`bridge_edge_loops`), `pelvis` связан с конским туловищем.
  * **`fairy_winged`** (фея): полный человек + левое/правое крыло на `spine_03` (`chestUpper`) с костями `wing_l_1..wing_l_4`, `wing_r_1..wing_r_4`.
  * **`harpy`** (гарпия): верх/лицо женщины + птичьи крылья (`wing_l_1..4`, `wing_r_1..4`) на `spine_03` и птичьи ноги/когти от бедра/колена с авто-коррекцией длины до `Z=0`.
  * **`naga_lamia`** (нага/ламия): верх женщины до талии/бёдер + змеиный хвост с цепочкой `tail_01..tail_12`, начинающейся от `pelvis`.
* Пример вызова рецепта (`preserveFaceVertices: true`, `preserveShapeKeys: true` — **лицо и Shape Keys не искажаются!**):
```agent_tool
{"tool":"run_recipe","recipe":"transform_species_hybrid","archetype":"centaur","upperObject":"Human_Body","lowerObject":"Horse_Body","floorZ":0.0}
```

