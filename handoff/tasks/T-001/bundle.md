# Пакет задачи T-001

Репозиторий: https://github.com/vollod/Universal-3D-Hub

Коммит базы: e1db4e042da4980a80b083432725d7ef2481818d


## Состояние обмена

```json
{
  "schema": 1,
  "task": "T-001",
  "turn": "gemini",
  "base": "e1db4e042da4980a80b083432725d7ef2481818d",
  "round": 1,
  "bounces": 0,
  "updated": "2026-12-16T07:30:00+03:00",
  "comment": "turn=gemini: слово за Gemini. Меняет только Агент, вместе с коммитом."
}
```


## Задача

# T-001 — корневая кость: `hip` или `pelvis`

- **Статус:** ждёт ответа Gemini
- **База:** `e1db4e0`
- **Тип:** баг данных + расхождение теста и спецификации
- **Оценка:** 0.5 дня

## Симптом

`dotnet test` на чистом клоне:

```
BoneMappingServiceTests.ResolveEffectiveBoneMap_ToDaz_MapsCanonicalBackToGenesis [FAIL]
  Assert.Equal() Failure: Strings differ
  Expected: "hip"
  Actual:   "pelvis"
  at BoneMappingServiceTests.cs:123
```

Итого 17 из 19 тестов проходят. Второй падавший тест (`ContextLoader…`) уже исправлен — там был
`JsonSerializer` с экранированием кириллицы.

## Что говорит спецификация

`bone_mapping_spec.md:12`

> `hip` -> `pelvis` (для обоих полов; для анимации смещение root motion идёт от `hip` в `pelvis`).

`bone_mapping_spec.md:49`

> **DAZ:** корневой скелет орманата `Genesis8Female`, корневая кость `hip` (смещение по оси `y = 105.18`),
> по бокам сидят `pelvis` (в центре) и `abdomenLower` (в иерархии).

То есть на стороне DAZ кость называется **`hip`**, на стороне inZOI/UE — **`pelvis`**.

## Что лежит в данных

`bone_mapping.json` (schemaVersion 3.0.0, 9 профилей):

```
toModKit.directBoneMap.pelvis = "pelvis"        # DAZ -> inZOI, ключ назван pelvis
toDaz.directBoneMap.pelvis    = "pelvis"        # inZOI -> DAZ, значение тоже pelvis
profiles.Genesis9.toDaz.directBoneMap.pelvis = "pelvis"
primaryPairs[0] = { daz: "pelvis", inzoi: "pelvis" }
```

Проверка обратимости по всем 88 парам: **88 согласованы, 0 расхождений** — значит таблица
внутренне непротиворечива, но вся целиком использует `pelvis` как имя кости на стороне DAZ.
Строки `hip` в значениях `toDaz` нет вообще, при этом `toModKit.weightMergeRules["hip"]`
существует и указывает на `pelvis`.

## Почему это важно

`BoneMappingService.ResolveEffectiveBoneMap(..., ToDaz, ...)` отдаёт эту таблицу наружу — в адаптер DAZ.
Если DAZ получит `pelvis` вместо `hip`, корневая кость при переносе позы/анимации просто не найдётся:
поза применится ко всему, кроме таза, и это будет тихая ошибка без исключения.

## Ограничения

1. `Scripts/blender_worker.py:280` уже понимает оба имени (`("pelvis", "hip")`), но
   `Scripts/blender_worker.py:810` ищет **только** `pelvis` (`edit_bones.get("pelvis")`).
   После правки данных это место нужно проверить.
2. `bone_mapping.json` — 1 МБ, 9 профилей, 88 пар. Массовая замена «pelvis → hip» вслепую
   запрещена: сломается иерархия и root motion.
3. Тест `BoneMappingServiceTests.cs:123` был написан в том же коммите, что и данные (`e4e572c`),
   и никогда не проходил — CI в проекте не было.
4. `bone_mapping_spec.md:95` упоминает суффиксы `.001+` (`hip.001`) — при переименовании
   это надо учесть, чтобы не плодить неоднозначность.

## Критерии приёмки

1. `dotnet test Universal3DHub/Universal3DHub.sln -c Release` — **19/19** зелёные.
2. `ResolveEffectiveBoneMap(ToDaz, InzoiBase → Genesis9)["pelvis"] == "hip"`.
3. Обратимость сохранена: для каждой пары `toModKit[daz] = inzoi` существует `toDaz[inzoi] = daz`
   (кроме задокументированных исключений, если они появятся).
4. `blender_worker.py` не сломан: поиск корневой кости работает и для `hip`, и для `pelvis`.
5. `schemaVersion` не меняется; `sourceBoneCount` / `targetBoneCount` не меняются.
6. Новый тест на обратимость корневой пары, чтобы регрессия не вернулась.

## Что решить в первую очередь

Один вопрос, от которого зависит весь патч: **какое имя считается каноническим на стороне DAZ**
для этой таблицы — `hip` (как в спецификации и в реальном скелете DAZ) или `pelvis`
(как сейчас в данных)? Ответ обосновать ссылкой на `bone_mapping_spec.md` или на поведение
`blender_worker.py`.

Если решаем `hip` — патч затрагивает: `bone_mapping.json` (корень дерева + 9 профилей +
`primaryPairs[0]` + ключ `toModKit.directBoneMap`), `blender_worker.py:810`, тест.
Если решаем `pelvis` — меняется тест и добавляется комментарий в спецификацию, почему
расходимся с реальным скелетом DAZ; тогда нужен отдельный слой переименования при экспорте в DAZ.



## Исходники


### `bone_mapping_spec.md` (98 строк)

```markdown
# Спецификация двустороннего маппинга скелетов: Genesis8Female <-> InzoiBase

Данный документ описывает математику пересчета осей, согласование исходной A-позы и правила переноса весов (Vertex Weights) на основе эталонов `daz_g8_spec.json` (170 костей) и `inzoi_skeleton_spec.json` (363 кости).

---

## 1. Сводка покрытия (`bone_mapping.json`)
* **Прямые пары 1:1 (`primaryPairs`):** `88` пар (туловище, шея, голова, основные сегменты конечностей, 4 пястные кости и все 15 фаланг кисти, стопа и все 10 фаланг пальцев ног, а также twist-кости плеча, предплечья и бедра — 1:1 по умолчанию с опцией принудительного слияния в родителя в WPF).
* **Направление `ToModKit` (DAZ -> inZOI, все 170 костей DAZ):**
  * `88` костей переносятся 1:1 через `toModKit.directBoneMap`.
  * `82` лишних кости DAZ переносятся через `toModKit.weightMergeRules`:
    * `hip` -> `pelvis` (для весов меша; для анимации глобальный root motion идет с `hip` на `pelvis`).
    * `lPectoral` / `rPectoral` -> `spine_05` по умолчанию (для исключения артефактов деформации одежды в игре; в настройках WPF доступна опция 1:1 -> `clavicle_pec_l/r`).
    * `lMetatarsals` / `rMetatarsals` -> `foot_l` / `foot_r`.
    * `77` костей области головы (включая **все** 63 мимические кости `facial_rig`, 10 костей челюстей/зубов/языка `jaw_mouth`, 2 глаза `lEye`/`rEye` и 2 уха `lEar`/`rEar`; суммарно `63 + 10 + 2 + 2 = 77`) -> `head` (у базового скелета `InzoiBase` нет дочерних лицевых костей под `head`). Итого баланс `weightMergeRules`: `1 + 2 + 2 + 77 = 82`.
* **Направление `ToDaz` (inZOI -> DAZ, все 363 кости inZOI):**
  * `88` костей переносятся 1:1 через `toDaz.directBoneMap` (инверсия `primaryPairs`).
  * `258` корректирующих, грудных (`clavicle_pec_*`), объемных (`*_bulge_*`, `*_half_*`, `*_mcp_*`, `*_pip_*`, `*_dip_*`, `*_correctiveRoot_*`, `stomach_*`, `spine_04_latissimus_*`, `calf_twist_*`, `ankle_*`, `wrist_*`, `clavicle_out/scap_*`) и дополнительных сегментов позвоночника (`spine_02` -> `abdomenLower`) сливаются в ближайшего анатомического предка через `toDaz.weightMergeRules`.
  * `17` нескининговых IK/Interaction-костей (`ik_foot_*`, `ik_hand_*`, `interaction_*`) помечены в `toDaz.nonDeformingUtilityBones` и удаляются (при наличии случайных весов используется `utilityBoneFallback`).

---

## 2. Пересчет осей и масштаба (`Y-Up <-> Z-Up`)

Из анализа координат обоих эталонов (`1 unit = 1 cm` в обоих форматах):

| Параметр | DAZ Genesis 8 Female | inZOI Base (`InzoiBase`) |
| :--- | :--- | :--- |
| Вверх (Up) | **`+Y`** (`head.y = 162.55 cm`) | **`+Z`** (`head.z = 153.45 cm`) |
| Вперед (Forward) | **`+Z`** (`Nose.z = +10.35`, `lToe.z = +7.04`) | **`-Y`** (`ball_l.y = -12.41`, `clavicle_pec_l.y = -10.62`) |
| Влево (Left) | **`+X`** (`lShldrBend.x = +15.41`) | **`+X`** (`upperarm_l.x = +13.99`) |
| Рост до головы / таз | `162.55 cm` / `105.18 cm` | `153.45 cm` / `93.98 cm` |

### Точные формулы преобразования (правая тройка, чистый поворот вокруг оси X)
* **DAZ -> inZOI (`ToModKit`):** поворот **`+90°` вокруг `+X`** ($R_x(+90^\circ)$):
  $$X_{\text{inz}} = +X_{\text{daz}}, \quad Y_{\text{inz}} = -Z_{\text{daz}}, \quad Z_{\text{inz}} = +Y_{\text{daz}}$$
* **inZOI -> DAZ (`ToDaz`):** поворот **`-90°` вокруг `+X`** ($R_x(-90^\circ)$):
  $$X_{\text{daz}} = +X_{\text{inz}}, \quad Y_{\text{daz}} = +Z_{\text{inz}}, \quad Z_{\text{daz}} = -Y_{\text{inz}}$$
* **Экспорт в Blender FBX для UE5/ModKit:**
  * При импорте DAZ FBX с `use_prepost_rot=True` Blender уже переводит сцену в `Z-Up`, `-Y Forward`, что **совпадает** с системой координат `inzoi_skeleton_spec.json`.
  * При экспорте под ModKit (`axis_forward='-Z'`, `axis_up='Y'` в экспортере Blender FBX или `UpAxis='Z'` в 3ds Max) локальные трансформации объекта должны быть применены (`Location=0, Rotation=0, Scale=1`).
* **Коррекция роста и уровня таза (критично для `Character` и `Animation`):** коэффициент `0.944` (`153.45 / 162.55`) выведен по высоте головы и **не является** равномерным масштабом всей анатомии. При умножении высоты таза DAZ на `0.944` получается `105.18 × 0.944 = 99.29 cm`, тогда как у эталона `InzoiBase` таз стоит на `93.98 cm` (реальный тазовый коэффициент `93.98 / 105.18 ≈ 0.8935`, расхождение **`~5.31 cm`** из-за более коротких ног и иной пропорции тела inZOI). Поэтому:
  * Для **`Clothing` / `Hair` (`ToModKit`)** коэффициент `0.944` применяется только к мешу как первичное масштабирование, а финальная посадка по туловищу/ногам всегда выполняется подгонкой по референсному телу `Zoi_Female_Body.fbx` / `Zoi_Male_Body.fbx` (и при необходимости `Shrinkwrap / Surface Deform` + `Transfer Weights`).
  * Для **`Character` и `Animation` (root motion)** нельзя применять `0.944` напрямую к перемещению таза `pelvis`/`hip` — вертикальный root motion пересчитывается через тазовый коэффициент (`~0.8935` в ModKit / `~1.1192` в DAZ) либо через пропорциональный IK/FK-ретаргет по длинам костей эталона `Zoi_Base_Skeleton.fbx`.

---

## 3. Корневая иерархия скелета (Root Bone)
* **DAZ:** корневой объект арматуры `Genesis8Female`, корневая кость `hip` (находится на высоте таза `y = 105.18`), от которой отходят `pelvis` (к ногам) и `abdomenLower` (к позвоночнику).
* **inZOI ModKit (UE5):** корневая кость **`root`** обязана находиться в `(0, 0, 0)`, а первой дочерней деформационной костью является `pelvis` (`z = 93.98`), от которой отходят `thigh_l/r` и `spine_01`.
* **Правило сборки в Blender:** объект арматуры именуется **`root`**, а при экспорте выставляется `armature_nodetype='NULL'` и `add_leaf_bones=False` — тогда UE5/ModKit воспринимает корень корректно без лишней прослойки `Armature`.

---

## 4. Согласование исходной позы (A-Pose / Reference Pose)

Оба скелета находятся в **A-позе**, но с заметными угловыми различиями в локтях и разведении ног (рассчитано по векторам `head -> child.head` из JSON-эталонов):

| Сустав | DAZ G8F | InzoiBase | Дельта (`ToModKit`) | Комментарий для пайплайна |
| :--- | :--- | :--- | :--- | :--- |
| **Плечо** (опускание от горизонтали `+X`) | `-48.07°` | `-49.97°` | **`-1.90°`** | Плечи почти совпадают; минимальная коррекция при ретаргете |
| **Локоть** (сгиб вперед по оси Forward) | `16.14°` | `35.92°` | **`+19.78°`** | **Критично:** у inZOI локоть согнут вперед почти на `20°` сильнее! |
| **Бедро** (отведение ноги в сторону от вертикали) | `7.94°` | `2.50°` | **`-5.45°`** | У DAZ ноги расставлены шире A-стойкой, у inZOI стоят почти вертикально |

### Порядок согласования позы при конвертации:
1. **Для одежды и аксессуаров (`Clothing / Hair`):**
   * Нельзя просто переименовать кости без коррекции позы: из-за разницы в `19.78°` на локте и `5.45°` на бедре рукава и штанины привяжутся со смещением.
   * **Алгоритм `ToModKit`:**
     1. Привязать/позировать DAZ-скелет в позу `InzoiBase` (довернуть `l/rForearmBend` вперед на `+19.78°`, свести `l/rThighBend` внутрь на `5.45°` и поправить стопы).
     2. Применить модификатор `Armature` на меше одежды (`Apply as Rest Pose` / `Bake Mesh`), обнулив смещение вершин.
     3. Перенести веса по `bone_mapping.json` (объединив веса 82 лишних костей), перепривязать меш к чистому эталонному скелету `InzoiBase` и зажать лимит до **4 весов на вершину** (`Limit Total = 4` + `Normalize All`).
   * **Алгоритм `ToDaz`:** обратная процедура (привести арматуру inZOI к углам A-позы G8F -> запечь геометрию -> объединить веса `258` корректирующих костей по `toDaz.weightMergeRules` -> привязать к `Genesis8Female`).
2. **Для анимаций (`Animation FBX`):**
   * Вычитается/добавляется постоянная угловая дельта между Rest-позами (через IK/FK Retargeting или Additive Pose Offset на `upperarm`, `lowerarm`, `thigh`, `foot`) на каждом кадре при `30 fps`.

---

## 5. Поддержка поколений DAZ: Genesis 1, 2, 3, 8 и 9 (`bone_mapping.json v2.0.0`)

Начиная с `v2.0.0`, контракт `bone_mapping.json` содержит секцию `profiles` со 100%-ным покрытием костей для всех поколений фигур DAZ (как мужских, так и женских):

| Профиль (`SkeletonType`) | Кости DAZ | Прямых пар 1:1 | Исх. поза | Опускание плеча -> `-49.97°` | Сгиб локтя -> `35.92°` | Отведение бедра -> `2.50°` | Масштаб (голова / таз) |
| :--- | :---: | :---: | :--- | :---: | :---: | :---: | :---: |
| **`Genesis1Female` / `Male`** | `72` | `58` | **T-Pose** | `-1.97°` (`-47.99°`) | `21.44°` (`+14.48°`) | `2.89°` (`-0.39°`) | `0.9481` / `0.9047` |
| **`Genesis2Female` / `Male`** | `80` | `66` | **T-Pose** | `-2.21° / -2.55°` (`~-47.6°`) | `21.68° / 19.29°` (`+14.2°..+16.6°`) | `1.86° / 2.66°` (`+0.64° / -0.16°`) | `0.9460` / `0.8877..0.9064` |
| **`Genesis3Female` / `Male`** | `172` | `88` | **T-Pose** | `-3.28° / -3.53°` (`~-46.5°`) | `16.29° / 13.05°` (`+19.6°..+22.9°`) | `1.96° / 2.79°` (`+0.54° / -0.29°`) | `0.9440 / 0.9404` |
| **`Genesis8Female` / `Male`** | `170` | `88` | **A-Pose** | `-48.07° / -48.48°` (`~-1.7°`) | `16.14° / 12.93°` (`+19.8°..+23.0°`) | `7.94° / 8.77°` (`-5.45° / -6.27°`) | `0.9440 / 0.9404` |
| **`Genesis9` (Unisex)** | `143` (+5 конт.) | `94` | **A-Pose** | `-47.23°` (`-2.73°`) | `13.64°` (`+22.28°`) | `2.40°` (`+0.09°`) | **`1.0009`** / `0.9675` |

### Важные анатомические и технические различия между поколениями
1. **Genesis 1 & 2 (`T-Pose`, единый `lShldr`/`lForeArm`/`lThigh`):** нет отдельных `twist`-костей, одна кость `neck` -> `neck_01`, 3 сегмента спины (`abdomen`, `abdomen2`, `chest`), только 2 пястные кости (`lCarpal1/2`). У Genesis 1 отсутствует разделение мизинцев/средних пальцев ног (только `lBigToe`/`rBigToe`), у Genesis 2 есть `lSmallToe1..4`.
2. **Genesis 3 (`T-Pose`, 172 кости):** иерархия почти идентична Genesis 8, но руки горизонтальны в **T-позе** (`blender_worker.py` автоматически опускает их на `-46.7°`), добавлены пяточные кости `lHeel`/`rHeel` (сливаются в `foot_l/r`), а пальцы ног растут из `lMetatarsals`.
3. **Genesis 9 (`Unisex`, snake_case-скелет):** рост до головы (`153.31 см`) почти `1:1` с `InzoiBase` (`153.45 см`, коэффициент `1.0009`), **4** кости позвоночника (`spine1..4`), **2** сегмента twist на плече, предплечье и бедре (`94` прямые пары!), а также `l_hand_anchor` -> `hand_l`.
   * **Критично по twist предплечья G9:** по координатам `l_forearmtwist1` находится **проксимально у локтя** -> `lowerarm_twist_02_l`, а `l_forearmtwist2` **дистально у кисти** -> `lowerarm_twist_01_l`.
   * **Дочерние фигуры и дубликаты `.001+`:** в FBX из G8/G9 прикрепленные ассеты (`Eyelashes`, `Tear`, `Eyes`, `Mouth`, `G9EyebrowCards`) импортируются в Blender с суффиксами `.001`..`.005` (`hip.001`, `lowerteeth.001`, `l_eye.003`). Воркер `blender_worker.py` автоматически снимает суффикс и сливает веса/кости в целевой анатомический узел (`pelvis` / `head`), гарантируя `unmappedBones = 0`.
4. **Авто-определение в `blender_worker.py`:** если пользователь загрузил FBX в Blender и забыл переключить выпадающий список `CurrentSkeleton`, воркер определяет поколение (`G1`/`G2`/`G3`/`G8`/`G9`) автоматически по сигнатурным костям (`l_thigh`/`spine1`, `lHeel`, `lShldrBend`, `abdomen2` + `lSmallToe1`).
5. **Эталоны `inzoi_Female_spec` / `inzoi_Male_spec` (`BaseBody_for_Skin`):** статичные меши тела (0 костей, 5 слотов `MI_*_Head_002`, `MI_*_Body_001`, `mi_inzoi_eyeball`, `MI_EyeTear` / `mi_eye_ao`, `M_EyeTear`), используемые при авто-посадке, а общий скелет ModKit остается единым 363-костным `InzoiBase`.

```

### `Universal3DHub/Universal3DHub/Services/BoneMappingService.cs` (136 строк)

```csharp
using System.IO;
using System.Text.Json;
using Universal3DHub.Models;

namespace Universal3DHub.Services;

public sealed class BoneMappingService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public BoneMappingDocument LoadMapping(string mappingFilePath)
    {
        if (string.IsNullOrWhiteSpace(mappingFilePath) || !File.Exists(mappingFilePath))
        {
            throw new FileNotFoundException($"Файл соответствия костей не найден: {mappingFilePath}", mappingFilePath);
        }

        var json = File.ReadAllText(mappingFilePath);
        return JsonSerializer.Deserialize<BoneMappingDocument>(json, JsonOptions)
            ?? throw new InvalidDataException($"Некорректный формат bone_mapping.json: {mappingFilePath}");
    }

    public static (ToModKitMappingSection ToModKit, ToDazMappingSection ToDaz, string ProfileName) ResolveMappingSections(
        BoneMappingDocument doc,
        TransferDirection direction,
        SkeletonType currentSkeleton,
        SkeletonType targetSkeleton)
    {
        var dazSkeleton = direction == TransferDirection.ToDaz ? targetSkeleton : currentSkeleton;
        var key = dazSkeleton.ToString();
        if (dazSkeleton != SkeletonType.None
            && dazSkeleton != SkeletonType.InzoiBase
            && doc.Profiles.TryGetValue(key, out var profile))
        {
            return (profile.ToModKit, profile.ToDaz, key);
        }

        return (doc.ToModKit, doc.ToDaz, string.IsNullOrWhiteSpace(doc.SourceSkeleton) ? "Genesis8Female" : doc.SourceSkeleton);
    }

    public static TargetSkeletonProfile? ResolveTargetProfile(BoneMappingDocument doc, SkeletonType targetSkeleton)
    {
        var key = targetSkeleton.ToString();
        if (doc.TargetProfiles.TryGetValue(key, out var tp))
        {
            return tp;
        }
        return doc.TargetProfiles.TryGetValue("InzoiBase", out var fallback) ? fallback : null;
    }

    /// <summary>
    /// Возвращает эффективную таблицу соответствия (sourceBone -> targetBone) с учетом направления,
    /// поколения скелета DAZ (G1/G2/G3/G8/G9), целевого профиля движка (InzoiBase / Ue5Mannequin / UnityHumanoid)
    /// и пользовательских опций (Twist 1:1, Pectoral -> spine_05 / 1:1).
    /// </summary>
    public Dictionary<string, string> ResolveEffectiveBoneMap(
        BoneMappingDocument doc,
        TransferDirection direction,
        AppSettings settings,
        SkeletonType currentSkeleton = SkeletonType.Genesis8Female,
        SkeletonType targetSkeleton = SkeletonType.InzoiBase)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        var (toModKit, toDaz, _) = ResolveMappingSections(doc, direction, currentSkeleton, targetSkeleton);

        if (direction == TransferDirection.ToDaz)
        {
            foreach (var (inzoiBone, dazBone) in toDaz.DirectBoneMap)
            {
                result[inzoiBone] = dazBone;
            }

            foreach (var (inzoiExtra, rule) in toDaz.WeightMergeRules)
            {
                result[inzoiExtra] = rule.TargetBone;
            }

            foreach (var (utilityBone, fallbackDaz) in toDaz.UtilityBoneFallback)
            {
                result.TryAdd(utilityBone, fallbackDaz);
            }

            return result;
        }

        // Базовое преобразование DAZ -> канонический InzoiBase
        foreach (var (dazBone, inzoiBone) in toModKit.DirectBoneMap)
        {
            result[dazBone] = inzoiBone;
        }

        foreach (var (dazExtra, rule) in toModKit.WeightMergeRules)
        {
            result[dazExtra] = rule.TargetBone;
        }

        // Опция 1: Принудительно сливать Twist-кости (upperarm_twist, lowerarm_twist, thigh_twist) в родителя
        if (settings.ForceMergeTwistToParent)
        {
            foreach (var (dazTwistBone, parentInzoiBone) in toModKit.OptionalStripTwistToParent)
            {
                result[dazTwistBone] = parentInzoiBone;
            }
        }

        // Опция 2: По умолчанию lPectoral/rPectoral сливаются в spine_05; если включена опция — 1:1 в clavicle_pec_l/r
        if (settings.PreservePectoralBones)
        {
            foreach (var (dazPecBone, inzoiPecBone) in toModKit.OptionalPreservePectoralMap)
            {
                result[dazPecBone] = inzoiPecBone;
            }
        }

        // Цепочка InzoiBase -> целевой профиль движка (Ue5Mannequin / UnityHumanoid) при необходимости
        var targetProfile = ResolveTargetProfile(doc, targetSkeleton);
        if (targetProfile is not null && targetProfile.CanonicalToTargetMap.Count > 0)
        {
            var keys = result.Keys.ToList();
            foreach (var srcKey in keys)
            {
                var canonical = result[srcKey];
                if (targetProfile.CanonicalToTargetMap.TryGetValue(canonical, out var mappedEngineBone)
                    && !string.IsNullOrWhiteSpace(mappedEngineBone))
                {
                    result[srcKey] = mappedEngineBone;
                }
            }
        }

        return result;
    }
}
```

### `Universal3DHub/Universal3DHub/Models/BoneMappingModels.cs` (171 строк)

```csharp
using System.Text.Json.Serialization;

namespace Universal3DHub.Models;

public sealed class BoneMappingDocument
{
    [JsonPropertyName("schemaVersion")]
    public string SchemaVersion { get; set; } = string.Empty;

    [JsonPropertyName("sourceSkeleton")]
    public string SourceSkeleton { get; set; } = string.Empty;

    [JsonPropertyName("targetSkeleton")]
    public string TargetSkeleton { get; set; } = string.Empty;

    [JsonPropertyName("sourceBoneCount")]
    public int SourceBoneCount { get; set; }

    [JsonPropertyName("targetBoneCount")]
    public int TargetBoneCount { get; set; }

    [JsonPropertyName("primaryPairs")]
    public List<PrimaryBonePair> PrimaryPairs { get; set; } = [];

    [JsonPropertyName("toModKit")]
    public ToModKitMappingSection ToModKit { get; set; } = new();

    [JsonPropertyName("toDaz")]
    public ToDazMappingSection ToDaz { get; set; } = new();

    [JsonPropertyName("profiles")]
    public Dictionary<string, BoneMappingProfile> Profiles { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    [JsonPropertyName("targetProfiles")]
    public Dictionary<string, TargetSkeletonProfile> TargetProfiles { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public sealed class TargetSkeletonProfile
{
    [JsonPropertyName("targetKey")]
    public string TargetKey { get; set; } = string.Empty;

    [JsonPropertyName("displayName")]
    public string DisplayName { get; set; } = string.Empty;

    [JsonPropertyName("engine")]
    public string Engine { get; set; } = string.Empty;

    [JsonPropertyName("upAxis")]
    public string UpAxis { get; set; } = "Z";

    [JsonPropertyName("forwardAxis")]
    public string ForwardAxis { get; set; } = "-Y";

    [JsonPropertyName("unitScaleMeters")]
    public double UnitScaleMeters { get; set; } = 0.01;

    [JsonPropertyName("fbxGlobalScaleFromCm")]
    public double FbxGlobalScaleFromCm { get; set; } = 1.0;

    [JsonPropertyName("poseStandard")]
    public string PoseStandard { get; set; } = "A-Pose";

    [JsonPropertyName("rootBone")]
    public string RootBone { get; set; } = "root";

    [JsonPropertyName("maxBoneInfluencesPerVertex")]
    public int MaxBoneInfluencesPerVertex { get; set; } = 4;

    [JsonPropertyName("textureStandard")]
    public string TextureStandard { get; set; } = "UE5_ORM_DirectX";

    [JsonPropertyName("ikHelperBones")]
    public List<string> IkHelperBones { get; set; } = [];

    [JsonPropertyName("canonicalToTargetMap")]
    public Dictionary<string, string> CanonicalToTargetMap { get; set; } = new(StringComparer.Ordinal);
}

public sealed class BoneMappingProfile
{
    [JsonPropertyName("skeletonKey")]
    public string SkeletonKey { get; set; } = string.Empty;

    [JsonPropertyName("displayName")]
    public string DisplayName { get; set; } = string.Empty;

    [JsonPropertyName("sourceSkeleton")]
    public string SourceSkeleton { get; set; } = string.Empty;

    [JsonPropertyName("targetSkeleton")]
    public string TargetSkeleton { get; set; } = string.Empty;

    [JsonPropertyName("sourceBoneCount")]
    public int SourceBoneCount { get; set; }

    [JsonPropertyName("targetBoneCount")]
    public int TargetBoneCount { get; set; }

    [JsonPropertyName("primaryPairs")]
    public List<PrimaryBonePair> PrimaryPairs { get; set; } = [];

    [JsonPropertyName("toModKit")]
    public ToModKitMappingSection ToModKit { get; set; } = new();

    [JsonPropertyName("toDaz")]
    public ToDazMappingSection ToDaz { get; set; } = new();
}

public sealed class PrimaryBonePair
{
    [JsonPropertyName("daz")]
    public string Daz { get; set; } = string.Empty;

    [JsonPropertyName("inzoi")]
    public string Inzoi { get; set; } = string.Empty;

    [JsonPropertyName("category")]
    public string Category { get; set; } = string.Empty;

    [JsonPropertyName("notes")]
    public string Notes { get; set; } = string.Empty;
}

public sealed class BoneWeightMergeRule
{
    [JsonPropertyName("targetBone")]
    public string TargetBone { get; set; } = string.Empty;

    [JsonPropertyName("category")]
    public string Category { get; set; } = string.Empty;

    [JsonPropertyName("reason")]
    public string Reason { get; set; } = string.Empty;
}

public sealed class ToModKitMappingSection
{
    [JsonPropertyName("directBoneMap")]
    public Dictionary<string, string> DirectBoneMap { get; set; } = new();

    [JsonPropertyName("weightMergeRules")]
    public Dictionary<string, BoneWeightMergeRule> WeightMergeRules { get; set; } = new();

    [JsonPropertyName("optionalStripTwistToParent")]
    public Dictionary<string, string> OptionalStripTwistToParent { get; set; } = new();

    [JsonPropertyName("optionalPreservePectoralMap")]
    public Dictionary<string, string> OptionalPreservePectoralMap { get; set; } = new();

    [JsonPropertyName("preserveZeroWeightBonesInHierarchy")]
    public List<string> PreserveZeroWeightBonesInHierarchy { get; set; } = [];

    [JsonPropertyName("maxBoneInfluencesPerVertex")]
    public int MaxBoneInfluencesPerVertex { get; set; } = 4;
}

public sealed class ToDazMappingSection
{
    [JsonPropertyName("directBoneMap")]
    public Dictionary<string, string> DirectBoneMap { get; set; } = new();

    [JsonPropertyName("weightMergeRules")]
    public Dictionary<string, BoneWeightMergeRule> WeightMergeRules { get; set; } = new();

    [JsonPropertyName("nonDeformingUtilityBones")]
    public List<string> NonDeformingUtilityBones { get; set; } = [];

    [JsonPropertyName("utilityBoneFallback")]
    public Dictionary<string, string> UtilityBoneFallback { get; set; } = new();
}
```

### `Universal3DHub/Universal3DHub.Tests/BoneMappingServiceTests.cs` (126 строк)

```csharp
using System.IO;
using Universal3DHub.Models;
using Universal3DHub.Services;
using Xunit;

namespace Universal3DHub.Tests;

public sealed class BoneMappingServiceTests
{
    private static string ResolveBoneMappingPath()
    {
        var bundled = Path.Combine(AppContext.BaseDirectory, "bone_mapping.json");
        if (File.Exists(bundled)) return bundled;

        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "bone_mapping.json");
            if (File.Exists(candidate)) return candidate;
            dir = dir.Parent;
        }

        throw new FileNotFoundException("bone_mapping.json не найден для тестов.");
    }

    [Theory]
    [InlineData(SkeletonType.Genesis1Female)]
    [InlineData(SkeletonType.Genesis1Male)]
    [InlineData(SkeletonType.Genesis2Female)]
    [InlineData(SkeletonType.Genesis2Male)]
    [InlineData(SkeletonType.Genesis3Female)]
    [InlineData(SkeletonType.Genesis3Male)]
    [InlineData(SkeletonType.Genesis8Female)]
    [InlineData(SkeletonType.Genesis8Male)]
    [InlineData(SkeletonType.Genesis9)]
    public void ResolveEffectiveBoneMap_ToModKit_CoversAllGenesisGenerations(SkeletonType sourceSkeleton)
    {
        var service = new BoneMappingService();
        var doc = service.LoadMapping(ResolveBoneMappingPath());
        var settings = new AppSettings();

        var map = service.ResolveEffectiveBoneMap(
            doc,
            TransferDirection.ToModKit,
            settings,
            sourceSkeleton,
            SkeletonType.InzoiBase);

        Assert.NotEmpty(map);
        Assert.Equal("pelvis", map["hip"]);
        Assert.Equal("head", map["head"]);
    }

    [Fact]
    public void ResolveEffectiveBoneMap_Ue5MannequinAndUnityHumanoid_RemapsCanonicalBones()
    {
        var service = new BoneMappingService();
        var doc = service.LoadMapping(ResolveBoneMappingPath());
        var settings = new AppSettings();

        var ue5Map = service.ResolveEffectiveBoneMap(
            doc,
            TransferDirection.ToModKit,
            settings,
            SkeletonType.Genesis8Female,
            SkeletonType.Ue5Mannequin);

        var unityMap = service.ResolveEffectiveBoneMap(
            doc,
            TransferDirection.ToModKit,
            settings,
            SkeletonType.Genesis8Female,
            SkeletonType.UnityHumanoid);

        Assert.Equal("pelvis", ue5Map["hip"]);
        Assert.Equal("upperarm_l", ue5Map["lShldrBend"]);
        Assert.Equal("Hips", unityMap["hip"]);
        Assert.Equal("LeftUpperArm", unityMap["lShldrBend"]);
        Assert.Equal("Head", unityMap["head"]);
    }

    [Fact]
    public void ResolveEffectiveBoneMap_RespectsTwistAndPectoralOptions()
    {
        var service = new BoneMappingService();
        var doc = service.LoadMapping(ResolveBoneMappingPath());

        var defaultSettings = new AppSettings
        {
            ForceMergeTwistToParent = false,
            PreservePectoralBones = false
        };
        var strictSettings = new AppSettings
        {
            ForceMergeTwistToParent = true,
            PreservePectoralBones = true
        };

        var defaultMap = service.ResolveEffectiveBoneMap(doc, TransferDirection.ToModKit, defaultSettings, SkeletonType.Genesis8Female, SkeletonType.InzoiBase);
        var strictMap = service.ResolveEffectiveBoneMap(doc, TransferDirection.ToModKit, strictSettings, SkeletonType.Genesis8Female, SkeletonType.InzoiBase);

        Assert.Equal("upperarm_twist_02_l", defaultMap["lShldrTwist"]);
        Assert.Equal("upperarm_l", strictMap["lShldrTwist"]);
        Assert.Equal("spine_05", defaultMap["lPectoral"]);
        Assert.Equal("clavicle_pec_l", strictMap["lPectoral"]);
    }

    [Fact]
    public void ResolveEffectiveBoneMap_ToDaz_MapsCanonicalBackToGenesis()
    {
        var service = new BoneMappingService();
        var doc = service.LoadMapping(ResolveBoneMappingPath());
        var settings = new AppSettings();

        var map = service.ResolveEffectiveBoneMap(
            doc,
            TransferDirection.ToDaz,
            settings,
            SkeletonType.InzoiBase,
            SkeletonType.Genesis9);

        Assert.NotEmpty(map);
        Assert.Equal("hip", map["pelvis"]);
        Assert.Equal("head", map["head"]);
    }
}
```

### `Universal3DHub/Universal3DHub/Services/Nodes/DazAdapter.cs` (91 строк)

```csharp
using System.IO;
using Universal3DHub.Models;

namespace Universal3DHub.Services.Nodes;

public sealed class DazAdapter(IProcessRunner processRunner) : IBidirectionalNode
{
    public NodeType NodeType => NodeType.DAZ;

    public Task<NodeExecutionResult> ExportToWorkspaceAsync(
        JobContext context,
        StepExecutionMode mode,
        CancellationToken ct)
    {
        return RunDazWorkerAsync(context, mode, operation: "export", ct);
    }

    public Task<NodeExecutionResult> ImportFromWorkspaceAsync(
        JobContext context,
        StepExecutionMode mode,
        CancellationToken ct)
    {
        return RunDazWorkerAsync(context, mode, operation: "import", ct);
    }

    private async Task<NodeExecutionResult> RunDazWorkerAsync(
        JobContext context,
        StepExecutionMode mode,
        string operation,
        CancellationToken ct)
    {
        var dazExe = context.Settings.DazExePath;
        var bridgeScript = Path.Combine(context.Settings.ScriptsDirectory, "daz_bridge.dsa");
        var legacyScript = Path.Combine(context.Settings.ScriptsDirectory, "daz_worker.dsa");
        var scriptPath = File.Exists(bridgeScript) || !File.Exists(legacyScript) ? bridgeScript : legacyScript;

        var env = new Dictionary<string, string>
        {
            ["HUB_MANIFEST_PATH"] = context.ManifestPath,
            ["HUB_OPERATION"] = operation,
            ["HUB_MODE"] = mode.ToString(),
            ["HUB_DIRECTION"] = context.Manifest.Direction.ToString(),
            ["HUB_ASSET_TYPE"] = context.Manifest.AssetType.ToString()
        };

        if (mode == StepExecutionMode.Manual)
        {
            if (File.Exists(scriptPath))
            {
                processRunner.LaunchGuiProcess(dazExe, [scriptPath], context.JobDirectory, env, out var cmd);
                context.Log($"[DAZ/Manual] Запущен GUI со скриптом daz_bridge.dsa: {cmd}");
            }
            else
            {
                processRunner.LaunchGuiProcess(dazExe, [], context.JobDirectory, env, out var cmd);
                context.Log($"[DAZ/Manual] Открыт DAZ Studio ({cmd}). Сохраните FBX в {context.Manifest.FbxFilePath} и нажмите «Продолжить».");
            }

            return new NodeExecutionResult(
                Success: true,
                RequiresManualPause: true,
                Message: $"Ожидание ручной работы в DAZ Studio ({operation}).");
        }

        if (!File.Exists(scriptPath))
        {
            var err = $"Скрипт-бридж DAZ не найден: {scriptPath}. Проверьте наличие daz_bridge.dsa в {context.Settings.ScriptsDirectory} или переключите шаг в Manual.";
            context.ReportCliError(err);
            return new NodeExecutionResult(false, false, err, err);
        }

        context.Log($"[DAZ/Auto] Запуск экспорта/импорта ({operation}) через {Path.GetFileName(scriptPath)}...");
        var result = await processRunner.RunAsync(
            dazExe,
            [scriptPath, context.ManifestPath],
            context.JobDirectory,
            env,
            line => context.Log($"[DAZ] {line}"),
            line => context.Log($"[DAZ ERR] {line}"),
            ct).ConfigureAwait(false);

        if (!result.IsSuccess)
        {
            var fullErr = $"Команда: {result.CommandLine}\nExitCode: {result.ExitCode}\n{result.StandardError}";
            context.ReportCliError(fullErr);
            return new NodeExecutionResult(false, false, "Ошибка выполнения DAZ Studio CLI.", fullErr);
        }

        return new NodeExecutionResult(true, false, $"DAZ ({operation}) завершен успешно.");
    }
}
```

### `Scripts/blender_worker.py` (строки 270-300 из 1351)

```python
    Определяет по координатам костей головы/таза (или габаритам меша),
    ориентирован ли импортированный скелет в Y-Up вместо Z-Up.
    """
    if armature_obj is not None:
        head_bone = None
        pelvis_bone = None
        for b in armature_obj.data.bones:
            lname = b.name.lower()
            if lname == "head":
                head_bone = b
            elif lname in ("pelvis", "hip"):
                pelvis_bone = b
        if head_bone is not None:
            head_world = armature_obj.matrix_world @ head_bone.head_local
            pelvis_world = (
                armature_obj.matrix_world @ pelvis_bone.head_local
                if pelvis_bone is not None
                else Vector((0.0, 0.0, 0.0))
            )
            delta = head_world - pelvis_world
            return abs(delta.y) > abs(delta.z)

    if meshes:
        mesh = meshes[0]
        bbox = [mesh.matrix_world @ Vector(c) for c in mesh.bound_box]
        y_span = max(v.y for v in bbox) - min(v.y for v in bbox)
        z_span = max(v.z for v in bbox) - min(v.z for v in bbox)
        return y_span > z_span * 1.15

    return False

```

### `Scripts/blender_worker.py` (строки 455-500 из 1351)

```python


def append_anatomical_bone_fallbacks(
    effective_map: dict[str, str],
    armature_obj: bpy.types.Object | None,
    meshes: list[bpy.types.Object],
    direction: str,
) -> int:
    """
    При экспорте анатомических дополнений из DAZ (exportAnatomicalMeshes=True)
    дополнительные кости без маппинга (genitalia/shaft/labia/pelvic_att и т.д.)
    сливаются в pelvis для совместимости с ToModKit.
    """
    if direction == "ToDaz":
        return 0

    anatomical_keywords = (
        "genital", "penis", "shaft", "scrot", "testic", "glans",
        "vagina", "labia", "clit", "anus", "rectum", "pelvic_att", "phallus"
    )
    candidate_names: set[str] = set()
    if armature_obj is not None:
        candidate_names.update(b.name for b in armature_obj.data.bones)
    for m in meshes:
        candidate_names.update(vg.name for vg in m.vertex_groups)

    added = 0
    for name in candidate_names:
        if resolve_mapped_target(name, effective_map) is not None or name == "root":
            continue
        lname = name.lower()
        if any(kw in lname for kw in anatomical_keywords):
            effective_map[name] = "pelvis"
            added += 1

    if added > 0:
        log(f"Анатомический режим: {added} доп. костей сопоставлены -> pelvis для совместимости с ModKit.")
    return added


def _rotate_pose_bone_world_axis(
    armature_obj: bpy.types.Object,
    pose_bone: bpy.types.PoseBone,
    world_axis: Vector,
    angle_deg: float,
) -> None:
```

### `Scripts/blender_worker.py` (строки 795-830 из 1351)

```python
        if target_name and target_name != b_name:
            target_eb = edit_bones.get(target_name)
            if target_eb is None:
                eb.name = target_name
            else:
                for child in list(eb.children):
                    if child != target_eb:
                        child.parent = target_eb
                edit_bones.remove(eb)
        else:
            unmapped_bones.append(b_name)

    # Привязываем верхние корневые кости к 'root' (для ToModKit)
    if direction != "ToDaz":
        root_eb = edit_bones.get("root")
        pelvis_eb = edit_bones.get("pelvis")
        if root_eb is not None:
            for eb in list(edit_bones):
                if eb.name != "root" and eb.parent is None:
                    eb.parent = root_eb
            if pelvis_eb is not None and pelvis_eb.parent != root_eb:
                pelvis_eb.parent = root_eb
    else:
        root_eb = edit_bones.get("root")
        if root_eb is not None:
            for child in list(root_eb.children):
                child.parent = None
            edit_bones.remove(root_eb)

    bpy.ops.object.mode_set(mode="OBJECT")
    return sorted(set(unmapped_bones))


# ---------------------------------------------------------------------------
# Авто-посадка одежды и перенос весов с референсного меша Zoi (ZoiFemale / ZoiMale)
# ---------------------------------------------------------------------------
```



## Контракт ответа (обязателен)

## 5. Формат ответа Gemini

Ровно четыре блока, в таком порядке. Без преамбул и извинений.

````markdown
## ПЛАН
1–5 пунктов: что и зачем.

## ПАТЧ
```diff
--- a/путь/файл.cs
+++ b/путь/файл.cs
@@ ...
```
Новый файл целиком — блоком ```file path=путь/файл.cs

## ПРОВЕРКА
Команды и критерии, по которым видно, что готово.

## РИСКИ
Что может сломаться и куда смотреть глазами.
````

Правила:
- **Один патч — одна задача.** Не «заодно поправил ещё пять файлов».
- **Не выдумывать API.** Ссылаться только на то, что есть в `context.md`.
- **Unified diff обязателен**; при сомнении — полный файл в блоке `file`.
- Если данных не хватает — блок `## ПЛАН` с одним пунктом «нужен файл X» и пустой `## ПАТЧ`.