# Скилл: Морфинг, мимика и Shape Keys (DAZ / Blender 5.x / Движки)

## 1. Критические ограничения
* **Запрет на изменение топологии:** если у меша есть морфы / Shape Keys, **ЗАПРЕЩЕНО** применять модификаторы `Decimate`, `Remesh` или объединять вершины (`Merge by Distance`) — это уничтожит все морфы.
* **Экспорт из DAZ:** для сохранения морфов в FBX включай `doMorphs = true` (в настройках Hub: `ExportMorphs = true`).

## 2. DAZ Studio (Управление морфами `.dsa`)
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

## 3. Blender 4.2 – 5.x (Shape Keys в `bpy`)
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

## 4. UE5 / inZOI ModKit / Unity
* **UE5 / inZOI:** при экспорте из Blender обязательно включай `use_mesh_modifiers=False` (или применяй все модификаторы *кроме* Armature вручную), иначе Blender не выгрузит Shape Keys в FBX как `Morph Targets`.
* **Unity:** Shape Keys автоматически импортируются как `BlendShapes` на компоненте `SkinnedMeshRenderer`.
