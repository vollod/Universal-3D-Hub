# Скилл: Работа со светом, HDRI и атмосферой

## 1. Важное правило совместимости
* Источники света из DAZ и Blender **не переносятся автоматически** в игровые ассеты inZOI ModKit (ModKit импортирует только меши, скелеты, анимации и текстуры).
* Свет в DAZ и Blender настраивается для **рендера превью, VLM-проверки или постановки сцены**, а для **UE5** и **Unity** создается нативными командами самих движков.

## 2. DAZ Studio (Iray Свет `.dsa`)
* **Создание направленного источника света (Point / Spot / Distant):**
  ```javascript
  var oLight = new DzPointLight();
  oLight.setName("KeyLight_01");
  oLight.setLocalPos(new DzVec3(120, 180, 150)); // X, Y(высота), Z в см
  Scene.addNode(oLight);
  ```

## 3. Blender 4.2 – 5.x (Трехточечный свет и HDRI)
* **Создание студийного Area Light:**
  ```python
  import bpy, math
  light_data = bpy.data.lights.new(name="Key_Area", type='AREA')
  light_data.energy = 300.0
  light_data.size = 1.5
  light_data.color = (1.0, 0.95, 0.9)
  light_obj = bpy.data.objects.new(name="Key_Area", object_data=light_data)
  bpy.context.collection.objects.link(light_obj)
  light_obj.location = (2.0, -2.0, 2.5)
  light_obj.rotation_euler = (math.radians(55), 0, math.radians(45))
  ```
* **Подключение HDRI-карты окружения (World):**
  ```python
  world = bpy.context.scene.world
  world.use_nodes = True
  nodes = world.node_tree.nodes
  nodes.clear()
  out = nodes.new('ShaderNodeOutputWorld')
  bg = nodes.new('ShaderNodeBackground')
  env = nodes.new('ShaderNodeTexEnvironment')
  env.image = bpy.data.images.load("D:/HDRI/studio.exr")
  world.node_tree.links.new(env.outputs['Color'], bg.inputs['Color'])
  world.node_tree.links.new(bg.outputs['Background'], out.inputs['Surface'])
  ```

## 4. Unreal Engine 5 и Unity (Нативный свет)
* **UE5 (Python Editor Script):** `unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.PointLight, unreal.Vector(0, 0, 200))`
* **Unity (C# Editor):** `var go = new GameObject("PointLight"); var l = go.AddComponent<Light>(); l.type = LightType.Point; l.intensity = 2.0f;`
