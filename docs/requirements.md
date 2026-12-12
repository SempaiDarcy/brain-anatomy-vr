# Требования и статус реализации

**Задание:** «Разработка комплексного VR-приложения с многоуровневой 3D-сценой и системой взаимодействий в среде Unity».
**Тема:** «Анатомические структуры головного мозга» (образовательный обзор, не медицинская диагностика).
**Версия Unity:** 6000.6.6f1 (требование «2022.3 LTS или новее» выполнено).
**Дата проверки:** 12.12.2026.

Статусы: **Выполнено** (есть в проекте и проверено автотестом или прогоном), **Проверить на шлеме** (работает в редакторе с XR Interaction Simulator и в автотестах, на физическом устройстве не проверялось), **Вне репозитория** (сдаётся отдельно).

Автотесты: 36 EditMode и 8 PlayMode (`Assets/Project/Tests`), все проходят. Как запустить: README, раздел «Автоматические тесты».

| № | Требование | Статус | Где в проекте | Чем проверено |
|---|---|---|---|---|
| 1 | Не менее двух связанных 3D-сцен, переходы, сохранение прогресса между сценами | **Выполнено** | `BrainLab_Hub` → `BrainLab_Test` (кнопка «НАЧАТЬ» и портал), возврат кнопкой на табло; `BrainLabSceneFlow`, `BrainLabProgress` (PlayerPrefs) | `Progress_IsVisibleInHubAfterLab`, `Hub_HasMenuBoardPortalAndMusic` |
| 2 | XR Origin, трекинг контроллеров, телепорт и непрерывное движение, виньетка от укачивания | **Выполнено**, проверить на шлеме | XR Origin (XR Rig) из XRI 3.6.1, Teleportation Area на полу, DynamicMoveProvider, Tunneling Vignette | симулятор, `Lab_HasRequiredStandardElements` |
| 3 | Не менее 8 стандартных элементов: Cube, Sphere, Plane, ≥2 типа Light, VR Camera, ≥2 Canvas, ≥2 Audio Source, Trigger Collider | **Выполнено** | Cube (стены, пьедестал), Sphere (кнопка двери, портал), Plane (пол); Directional и Point lights; камера XR Origin; Canvas: меню, табло, задания, подписи, уведомления, FPS; AudioSource: музыка, гул мозга, пул эффектов; триггеры: портал, вход в зал | `Lab_HasRequiredStandardElements`, `Hub_HasMenuBoardPortalAndMusic` |
| 4 | Не менее 5 различных механик взаимодействия | **Выполнено** | 1) наведение с подсветкой и подписью, 2) захват структуры, 3) автовозврат при отпускании и «Вернуть все», 4) кнопка-сфера открывает дверь, 5) телепорт и движение, 6) триггер-зоны (портал, свет в зале), 7) задания на поиск, 8) вращение мозга с кнопкой вкл/выкл (пауза при наведении) | `Bot_GrabsStructureAndItReturnsHome`, `Bot_OpensDoorWithButton`, `Turntable_SpinsWhenIdleAndPausesWhilePointedAt`, боты заданий |
| 5 | Инвентарь или сохранение прогресса между сценами | **Выполнено** | `BrainLabProgress`: изученные структуры, пройденные задания; `BrainLabBestTime`; `BrainLabAchievements` (7 достижений) | `Progress_SurvivesReload`, `Achievements_UnlockFromActivity` |
| 6 | Последовательный сценарий с условным переходом | **Выполнено** | `BrainLabFindTask`: шаги по порядку, переход к следующему только при верном выборе, ошибки считаются; дверь открывает зал; вход в зал включает свет | `Bot_CompletesGuidedSearchWithoutMistakes`, `Bot_SpeedSearchCountsMistakeAndSavesBestTime` |
| 7 | Rigidbody, Collider, физика, столкновения, обратная связь | **Выполнено** | Rigidbody и MeshCollider на каждой структуре (`BrainLabPartConfigurator`), триггеры с kinematic Rigidbody, звук и вибрация контроллера на захват, верный и неверный ответ | боты, симулятор |
| 8 | VR UI на World Space Canvas: меню, HUD, диалоги, индикатор прогресса | **Выполнено** | меню хаба, табло прогресса и достижений, панель заданий с таймером, подписи структур, всплывающие уведомления, табло FPS | `Lab_HasRequiredStandardElements` |
| 9 | Фоновая музыка, звуки взаимодействий, пространственный звук | **Выполнено** | `BrainLabAudio`: музыка (2D), гул у мозга (3D), 10 эффектов в 3D-пуле; звуки оригинальные, `tools/generate_audio.js` | `AudioClip_IsAvailable` ×12, `Hub_HasMenuBoardPortalAndMusic` |
| 10 | Базовая оптимизация с замером FPS до и после | **Выполнено** | `BrainLabOptimizer`, табло FPS; итоги в [performance.md](performance.md): после интерьера клиники 1 % low 93 → 147 FPS | `Lab_FpsBeforeAndAfterOptimization` |
| 11 | Тест с XR Device Simulator и на реальном устройстве | симулятор **Выполнено**, шлем **проверить** | XR Interaction Simulator в редакторе | автотесты через XRI, прогон в симуляторе |
| 12 | Не менее 4 собственных C# скриптов | **Выполнено** | более 25 скриптов в `Assets/Project/Scripts` (Core, Interactions, UI, Editor) | компиляция без ошибок |
| 13 | Структура каталогов: Scenes, Scripts, Prefabs, Materials, Models, Audio | **Выполнено** | `Assets/Project/*` | — |
| 14 | Нет критических ошибок в Console при запуске и смене сцен | **Выполнено** | — | PlayMode-тесты падают на любой ошибке в логе; все 9 проходят, включая смену сцен |
| 15 | README с установкой и запуском | **Выполнено** | `README.md` | — |
| 16 | Письменный отчёт | **Вне репозитория** (черновики в `docs/report`) | `docs/report/*.docx` | — |
| 17 | Демонстрационное видео 3–5 минут | **Вне репозитория** | — | — |
| 18 | Unity 2022.3 LTS+, XR Interaction Toolkit, OpenXR | **Выполнено** | Unity 6000.6.6f1, XRI 3.6.1, OpenXR 1.18.0 | `ProjectVersion_IsPinned` |

## Что остаётся сделать автору

- Пройти приложение на физическом шлеме (Quest через Link или SteamVR) и при желании записать FPS с табло в отчёт.
- Записать демонстрационное видео 3–5 минут (можно в редакторе с симулятором).
- Обновить отчёт: новые разделы про звук, достижения, триггеры, оптимизацию и автотесты.
