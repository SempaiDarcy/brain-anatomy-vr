# brain-anatomy-vr

Личный учебный VR-проект на Unity: интерактивное знакомство с **анатомическими структурами головного мозга** (без диагностики, хирургии и клинических сценариев). Формальное задание семестра отменено; мы **добровольно** ориентируемся на его техническую спецификацию — см. [docs/requirements.md](docs/requirements.md).

**Требуемая версия Unity:** `6000.6.0f1` (см. `ProjectSettings/ProjectVersion.txt`).

**Репозиторий:** https://github.com/SempaiDarcy/brain-anatomy-vr

**Рабочая сцена проекта:** `Assets/Project/Scenes/BrainLab_Test.unity`

---

## Для кого этот документ

Инструкция для **Danil** (Windows): клонирование, открытие проекта, базовая проверка сцены и правила совместной работы с **Akbar** (владелец ветки `main`).

---

## Что установить (Windows)

| Компонент | Зачем |
|-----------|--------|
| **Unity Hub** | Установка нужной версии редактора, добавление проекта из папки на диске |
| **Unity Editor 6000.6.0f1** | Сборка и запуск VR-сцены, импорт ассетов |
| **Git** | Клонирование репозитория, ветки, push/pull |
| **Cursor** (достаточно бесплатной версии) | Редактирование C#, Markdown, просмотр diff без обязательного Rider/VS |

Дополнительно для VR (по возможности): драйверы и OpenXR-совместимая гарнитура (Meta Quest через Link, SteamVR и т.д.). **Не проверено** на всех устройствах.

---

## Клонирование и открытие в Unity Hub

1. Установите Unity Hub и добавьте редактор **6000.6.0f1** (тот же patch, что в репозитории).
2. Откройте терминал (PowerShell или Git Bash):

```powershell
git clone https://github.com/SempaiDarcy/brain-anatomy-vr.git
cd brain-anatomy-vr
```

3. В Unity Hub: **Add** → **Add project from disk** → выберите папку `brain-anatomy-vr`.
4. Убедитесь, что Hub предлагает открыть проект редактором **6000.6.0f1**. Другая версия может сломать импорт пакетов (URP 17, XRI 3.6, OpenXR).
5. Первое открытие займёт время: Unity импортирует пакеты из `Packages/manifest.json` и сгенерирует папку `Library/` (она в `.gitignore` и в репозиторий не входит).

### Важно: состояние Git на момент аудита (октябрь 2026)

На `origin/main` зафиксирован в основном **шаблон VR-проекта** (коммит `chore: initialize Unity VR project`). Папка **`Assets/Project/`** (модель мозга, сцена `BrainLab_Test`, скрипты, материалы, данные) на удалённом репозитории **может отсутствовать**, если Akbar ещё не выполнил commit/push этих файлов.

**Перед работой Danil должен уточнить у Akbar**, что в `main` (или в общей точке синхронизации) уже есть полный `Assets/Project/`. Иначе после `git clone` вы получите только каркас без лаборатории.

---

## Роли инструментов

- **Unity Hub** — версии редактора, список проектов, модули (Windows Build Support, Android при необходимости).
- **Unity Editor** — сцены, Play Mode, Console, XR Plug-in Management, импорт FBX.
- **Cursor** — правка скриптов в `Assets/Project/Scripts/`, документации, просмотр истории Git.

---

## Открытие рабочей сцены и Play Mode

1. В Unity: **File → Open Scene** → `Assets/Project/Scenes/BrainLab_Test.unity`.
2. При первом открытии сцены в редакторе может сработать автоматическая логика из `BrainLabSceneSetup` (меню **Brain Anatomy → Setup Brain Lab Test Scene**): проверка модели, комнаты, UI и задания «найди структуру». Если появится диалог «Настройка Brain Lab» — можно согласиться на настройку.
3. Нажмите **Play**. Следите за окном **Console** (**Window → General → Console**): критические **errors** (красные) нужно устранять; **warnings** (жёлтые) часто связаны с импортом FBX, шейдерами или XR — см. раздел «Известные проблемы».
4. В **Editor Build Settings** (`File → Build Settings`) в репозитории указана сцена **`Assets/Scenes/SampleScene.unity`**, а не `BrainLab_Test`. Для разработки открывайте `BrainLab_Test` вручную; для сборки exe/apk список сцен нужно будет обновить (согласовать с Akbar).

### Без гарнитуры: XR Device Simulator

В проекте есть настройки XRI (`Assets/XRI/Settings/Resources/XRDeviceSimulatorSettings.asset`), но **автоподключение симулятора выключено** (`m_AutomaticallyInstantiateSimulatorPrefab: 0`, prefab не назначен). Пакет **XR Interaction Toolkit** установлен; prefab симулятора лежит в Samples XRI.

**Не проверено** end-to-end: включение симулятора через **Project Settings → XR Plug-in Management → XR Device Simulator** (или ручное добавление prefab из Samples) и полный цикл grab/teleport в `BrainLab_Test`. Если симulator не настроен, Play Mode может не дать полноценного VR-ввода без гарнитуры.

---

## Структура каталогов (актуальная для разработки)

```
brain-anatomy-vr/
├── Assets/
│   ├── Project/                    # Основной контент (см. статус Git выше)
│   │   ├── Scenes/
│   │   │   └── BrainLab_Test.unity # Рабочая VR-лаборатория
│   │   ├── Scripts/
│   │   │   ├── Core/               # База имён, ScriptableObject, менеджеры
│   │   │   ├── Interactions/       # BrainStructurePart (grab, hover, return)
│   │   │   ├── UI/                 # Подписи, задание, кнопки
│   │   │   └── Editor/             # BrainLabSceneSetup (только Editor)
│   │   ├── Models/
│   │   │   └── blender-brain-opt.fbx
│   │   ├── Materials/              # Lab, Source, BrainHighlighted…
│   │   ├── Data/
│   │   │   └── BrainStructureNameDatabase.asset
│   │   ├── Audio/                  # Папка зарезервирована (.meta), клипов нет
│   │   └── Prefabs/                # Пусто (заглушка .meta)
│   ├── Samples/                    # XRI / XR Hands — примеры (не наш код)
│   ├── Scenes/                     # SampleScene, BasicScene (шаблон)
│   ├── VRTemplateAssets/           # Ассеты шаблона Unity VR
│   └── XR/, XRI/                   # OpenXR, настройки XR
├── Packages/manifest.json          # URP, OpenXR, XRI 3.6.0, Input System…
├── ProjectSettings/
├── docs/requirements.md            # Чеклист по учебной спецификации
└── tools/extract_fbx_names.py      # Вспомогательный скрипт имён из FBX (не в Git на момент аудита)
```

### Ключевые пользовательские скрипты (runtime)

| Скрипт | Назначение |
|--------|------------|
| `BrainLabSceneBootstrap` | При старте регистрирует части мозга в менеджере |
| `BrainModelManager` | Список частей, подсветка, подписи, «вернуть все» |
| `BrainLabPartConfigurator` | Добавляет MeshCollider, Rigidbody, XRGrabInteractable |
| `BrainStructurePart` | Hover/select, материал, анимация возврата на место |
| `BrainStructureLabelDisplay` | World Space подпись у структуры |
| `BrainLabFindTask` | Последовательное задание «найди 3 структуры» (в рамках одной сцены) |
| `BrainLabReturnAllButton` | UI-кнопка сброса всех частей |
| `BrainStructureNameDatabase` + `BrainStructureRussianNameMap` | RU-названия структур |

Редакторский **`BrainLabSceneSetup`** собирает комнату, свет, UI, экземпляр FBX и сохраняет сцену.

---

## Текущая реализация и ограничения

### Реализовано (по коду и YAML сцены; поведение в Play Mode — **частично не проверено** агентом)

- Одна основная сцена **`BrainLab_Test`**: комната (Plane + кубы), пьедестал, модель мозга, освещение (directional + point).
- Prefab **XR Origin (XR Rig)** из XRI Starter Assets: непрерывное движение (`DynamicMoveProvider`), телепорт (компоненты в prefab; на полу — **Teleportation Area** на объекте `Plane`).
- **XR Interaction Manager** в сцене.
- Интерактивные части мозга: **XR Grab**, подсветка при наведении, подпись, возврат части и кнопка «Вернуть все части».
- **World Space Canvas**: панель задания (`TaskPanel`), кнопка возврата, плавающая подпись.
- **ScriptableObject** `BrainStructureNameDatabase` с русскими названиями (часть записей помечена `needsReview`).
- Последовательный сценарий **внутри одной сцены** (`BrainLabFindTask`, 3 шага).

### Не реализовано или только запланировано

- **Вторая связанная сцена** (хаб + переход в лабораторию) и **сохранение прогресса между сценами** (PlayerPrefs/JSON) — **не найдено** в коде `Assets/Project`.
- Папки **Audio** и **Prefabs** проекта пустые; **AudioSource** в `BrainLab_Test` **не найдены** в YAML.
- **Tunneling / anti-motion-sickness vignette** в prefab XR Origin **не найдена**; отдельный prefab vignette есть только в Samples XRI.
- **Trigger Collider** (`isTrigger = true`) в сцене лаборатории **не найден**.
- Примитив **Sphere** в сцене **не найден** (есть Plane, кубы комнаты/пьедестала).
- Оптимизация (Occlusion bake, LOD, замеры FPS) — **не выполнена** в репозитории.
- Итоговый **отчёт** и **демо-видео** — вне репозитория.

Подробная матрица требований: [docs/requirements.md](docs/requirements.md).

---

## Известные проблемы

| Тип | Описание |
|-----|----------|
| **Блокер Git** | Основной контент `Assets/Project/` может отсутствовать на GitHub до push от Akbar |
| **Editor** | При открытии `BrainLab_Test` Editor-скрипт может **пересохранить сцену** — не редактировать сцену одновременно двум людям |
| **Editor** | Несохранённые локально изменения в Sample-материалах XRI / TMP Fallback (видны в `git status` у Akbar) |
| **Runtime** | **Не проверено** автоматически: ошибки Console при Play, grab всех мешей, работа UI лучом контроллера |
| **Контент** | Крупные файлы: `blender-brain-opt.fbx` (~20 MB), `boiler_room_4k.exr` (~23 MB) — ниже лимита GitHub 100 MB, но клонирование дольше |
| **XR** | Симулятор устройств **не настроен** по умолчанию |
| **Переводы** | В базе имён есть метки `[проверить]` для отдельных структур |

Различайте **warnings** при импорте FBX/шейдеров (часто терпимы на этапе прототипа) и **errors** при Play (ломают задание/граб).

---

## Git: совместная работа

### Владение ветками

- **Akbar** — владелец **`main`**. Только Akbar решает, что попадает в `main`, и пушит туда с рабочей станции Akbar.
- **Danil** работает **только** в постоянной ветке **`danil-dev`**: коммиты и `git push` **напрямую** в `origin/danil-dev`.
- **Pull Request не используются** по договорённости команды.
- **Danil не пушит и не мержит в `main`** со своего ПК.

### Первый запуск ветки Danil

```powershell
git clone https://github.com/SempaiDarcy/brain-anatomy-vr.git
cd brain-anatomy-vr
git fetch origin
git checkout -b danil-dev origin/danil-dev
```

Если ветки `danil-dev` на remote ещё нет, **Akbar создаёт её** (например от актуального `main`) и пушит: `git push -u origin danil-dev`. Danil затем выполняет `git fetch` и `checkout` как выше.

### Ежедневная работа Danil

```powershell
git checkout danil-dev
# ... правки ...
git add .
git commit -m "краткое описание"
git push origin danil-dev
```

### Обновление `danil-dev` из `main` (только когда Akbar явно попросит)

Чтобы подтянуть изменения Akbar **без перезаписи** своих коммитов:

```powershell
git checkout danil-dev
git fetch origin
git merge origin/main
# при конфликтах — разрешить вручную, затем:
git commit
git push origin danil-dev
```

Альтернатива (если Akbar предпочитает линейную историю): `git rebase origin/main` на `danil-dev` — **только по явной инструкции**, rebase переписывает историю локальных коммитов.

**Не выполнять** `git push --force` на общие ветки без согласования.

### Unity: `.meta` и сцены

- Каждый файл в `Assets/` должен иметь парный **`.meta`**. Не удаляйте `.meta` и не коммитьте ассеты без них — иначе у напарника «поплывут» GUID и ссылки в сценах.
- **Не редактируйте одну и ту же `.unity` сцену одновременно** (особенно `BrainLab_Test.unity`): последний push перетрёт изменения. Договоритесь, кто правит сцену, или делите работу (код vs. level design) по времени.
- После pull всегда открывайте Unity и дождитесь окончания импорта перед правкой сцен.

---

## Дальнейшие шаги

1. Убедиться, что **`Assets/Project/`** есть на remote (блокер для Danil).
2. Прочитать [docs/requirements.md](docs/requirements.md) — статус по учебной спецификации и приоритетный backlog.
3. Локально прогнать Play Mode в `BrainLab_Test` и зафиксировать фактические ошибки Console.

---

## Связанные документы

- [docs/requirements.md](docs/requirements.md) — требования учебной спецификации, статус, доказательства из репозитория, оставшаяся работа.
