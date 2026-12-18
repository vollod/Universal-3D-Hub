# Скилл: Морфинг, мимика и Shape Keys (DAZ / Blender 5.x / Движки)

## 1. Критические ограничения и защита Shape Keys
* **Запрет на разрушение топологии:** если у меша есть морфы / Shape Keys, **ЗАПРЕЩЕНО** применять модификаторы `Decimate`, `Remesh` (в `add_or_apply_modifier` заблокировано автоматически) или объединять вершины (`Merge by Distance`), иначе все морфы будут уничтожены.
* **Клэмпинг пределов:** держи `clampToLimits: true`, чтобы не выводить морфы/Shape Keys за безопасные пределы (`min..max` / `slider_min..slider_max`).
* **Экспорт из DAZ:** для сохранения морфов в FBX включай `doMorphs = true` (в настройках Hub: `ExportMorphs = true`).

## 2. Поиск, аудит и условный морфинг (`morph_by_condition`)
* **Сначала проверь активные и доступные морфы по категориям:**
  * DAZ: `{"tool":"search_morphs","query":"ear","category":"Shapes"}` и `{"tool":"get_active_morphs"}`
  * Blender: `{"tool":"blender_action","action":"search_shape_keys","query":"smile","category":"expressions"}` и `{"tool":"get_active_morphs"}` (вызовет `get_active_shape_keys`)
* **Применение через детерминированный рецепт `run_recipe` (`morph_by_condition`):**
  ```agent_tool
  {"tool":"run_recipe","recipe":"morph_by_condition","target":"Genesis8Female","clampToLimits":true,"clampMin":0.0,"clampMax":1.0,"resetOthers":false,"frame":15,"morphs":{"Athletic":0.6,"Elf_Ears":0.85}}
  ```
* В Blender `set_shape_keys` поддерживает поиск по подстрокам/синонимам (`matchBySubstring: true`), `clampToLimits`, `resetOthers` и ключевание по кадру `frame`.
* В DAZ `set_morphs` поддерживает `clampToLimits: true`, `resetOthers` и ключевание морфов на кадр `frame`.

## 3. DAZ Studio (Управление морфами `.dsa`)
* **Поиск и изменение морфа фигуры или головы:**
  ```javascript
  var oNode = Scene.getPrimarySelection();
  var oObj = oNode ? oNode.getObject() : null;
  if (oObj) {
      for (var i = 0; i < oObj.getNumModifiers(); i++) {
          var oMod = oObj.getModifier(i);
          if (oMod.inherits("DzMorph") && oMod.getName().indexOf("Smile") !== -1) {
              oMod.getValueChannel().setValue(Scene.getTime(), 0.85); // 85%
          }
      }
  }
  ```

## 4. Blender 4.2 – 5.x (Shape Keys в `bpy`)
* **Изменение и анимация существующего Shape Key:**
  ```python
  obj = bpy.context.active_object
  if obj and obj.data.shape_keys:
      kb = obj.data.shape_keys.key_blocks.get("Smile_Open")
      if kb:
          kb.value = 1.0
          kb.keyframe_insert(data_path="value", frame=20)
  ```
* **Создание нового корректирующего Shape Key:**
  ```python
  if not obj.data.shape_keys:
      obj.shape_key_add(name="Basis", from_mix=False)
  sk = obj.shape_key_add(name="Custom_Fix", from_mix=False)
  ```
* **Перенос морфа с тела на одежду:** используй модификатор `Surface Deform` (привязать к телу -> изменить морф тела -> `Apply as Shape Key`).

## 5. UE5 / inZOI ModKit / Unity
* **UE5 / inZOI:** при экспорте из Blender обязательно включай `use_mesh_modifiers=False` (или применяй все модификаторы *кроме* Armature вручную), иначе Blender не выгрузит Shape Keys в FBX как `Morph Targets`.
* **Unity:** Shape Keys автоматически импортируются как `BlendShapes` на компоненте `SkinnedMeshRenderer`.
