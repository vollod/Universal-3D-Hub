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
