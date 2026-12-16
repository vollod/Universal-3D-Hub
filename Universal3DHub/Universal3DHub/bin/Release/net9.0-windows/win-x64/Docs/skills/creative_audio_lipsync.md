# Скилл: Работа со звуком, синхронизацией и липсинком

## 1. Стандарты аудио для 3D-пайплайна
* **Формат файлов:** используй несжатый **WAV (PCM, 16-bit, 44100 Hz или 48000 Hz, Mono/Stereo)**. MP3 часто вызывает рассинхрон кадров при запекании анимации.

## 2. DAZ Studio (Звук на таймлайне `.dsa`)
* **Загрузка звуковой дорожки в сцену для синхронизации анимации:**
  ```javascript
  var oAudio = Scene.getAudio();
  if (oAudio) {
      oAudio.openFile("D:/Audio/voice_line.wav");
  }
  ```
* **Синхронизация:** после загрузки звука проверь длительность дорожки и подстрой `Scene.setAnimRange(...)` под количество кадров речи.

## 3. Blender 4.2 – 5.x (Звук в VSE и анимация по звуку / Sound to Samples)
* **Добавление звука в Video Sequence Editor (VSE) для озвучки таймлайна:**
  ```python
  import bpy
  scene = bpy.context.scene
  if not scene.sequence_editor:
      scene.sequence_editor_create()
  scene.sequence_editor.sequences.new_sound(
      name="VoiceTrack",
      filepath="D:/Audio/voice_line.wav",
      channel=1,
      frame_start=1
  )
  ```
* **Автоматическая анимация челюсти / эквалайзера по громкости звука (Bake Sound to F-Curves):**
  ```python
  # Выделить объект или кость с ключом на frame 1, открыть Graph Editor и запечь частоты речи (100-3000 Гц):
  bpy.ops.graph.sound_to_samples(filepath="D:/Audio/voice_line.wav", low=100.0, high=3000.0)
  ```
* **Важно для экспорта в игры:** сам WAV-файл из FBX не передается в ModKit/UE5/Unity — экспортируются только запеченные по звуку ключи костей или Shape Keys, а WAV-файл импортируется в движок отдельно.

## 4. Unreal Engine 5 и Unity (Привязка звука к анимации)
* **UE5 / inZOI:** импортируй `.wav` как `SoundWave`, затем в редакторе анимации (`AnimSequence`) добавь трек **Notifies -> Play Sound** на нужном кадре (например, шаг или взмах).
* **Unity:** добавь компонент `AudioSource` на объект персонажа и вызывай воспроизведение через `AnimationEvent` на нужном кадре клипа.
