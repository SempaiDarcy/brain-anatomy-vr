using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Step-by-step hints from the moment a scene opens. A small card floats low in front of the learner and
/// catches up with the view when they turn away (lazy follow, comfortable in a headset). Each step is
/// ticked off on its own when the learner does it, then the next one appears.
/// </summary>
public sealed class BrainLabGuide : MonoBehaviour
{
    const float Distance = 1.2f;
    const float Drop = 0.45f;
    const float FollowAngle = 28f;

    struct Step
    {
        public string Title;
        public string Detail;
        public Func<bool> Done;
    }

    Step[] _steps;
    int _index;
    float _doneAt = -1f;
    float _finishedAt = -1f;
    TextMeshProUGUI _counter;
    TextMeshProUGUI _title;
    TextMeshProUGUI _detail;
    Image _check;
    CanvasGroup _group;
    Transform _camera;
    bool _following;
    float _turned;
    Vector3 _lastForward;

    Action<BrainLabBrainColors.Scheme> _onColor;

    public static BrainLabGuide Instance { get; private set; }

    void OnDestroy()
    {
        if (_onColor != null)
            BrainLabBrainColors.Changed -= _onColor;
        if (Instance == this)
            Instance = null;
    }
    public int StepIndex => _index;
    public int StepCount => _steps?.Length ?? 0;
    public string CurrentTitle => _steps != null && _index < _steps.Length ? _steps[_index].Title : "";

#if UNITY_EDITOR
    const string Walk = "Идти: Shift + I J K L. Осмотреться: зажмите правую кнопку мыши и двигайте мышь";
    const string Grab = "G";
    const string Trigger = "T";
    const string Look = "Зажмите правую кнопку мыши и подвигайте мышью";
#else
    const string Walk = "Левый стик, чтобы идти, правый стик, чтобы повернуться";
    const string Grab = "кнопку захвата";
    const string Trigger = "курок";
    const string Look = "Поверните голову";
#endif

    public static BrainLabGuide Create(bool hub)
    {
        if (Instance != null)
            Destroy(Instance.gameObject);
        var guide = new GameObject("BrainLabGuide").AddComponent<BrainLabGuide>();
        guide._steps = hub ? HubSteps(guide) : LabSteps(guide);
        guide.Build();
        Instance = guide;
        return guide;
    }

    static Step[] HubSteps(BrainLabGuide guide) => new[]
    {
        new Step { Title = "Осмотритесь", Detail = Look, Done = () => guide._turned > 60f },
        new Step
        {
            Title = "Войдите в лабораторию",
            Detail = $"Пройдите в светящийся проём слева или наведите луч на «НАЧАТЬ» и нажмите {Trigger}. {Walk}",
            Done = () => false
        }
    };

    static Step[] LabSteps(BrainLabGuide guide)
    {
        var door = FindAnyObjectByType<BrainLabDoor>();
        var manager = FindAnyObjectByType<BrainModelManager>();
        var task = FindAnyObjectByType<BrainLabFindTask>();
        var colorChanged = false;
        var returned = false;
        guide._onColor = _ => colorChanged = true;
        BrainLabBrainColors.Changed += guide._onColor;
        if (manager != null)
            manager.PartsReturned += () => returned = true;

        bool AnyAway()
        {
            if (manager == null) return true;
            foreach (var part in manager.Parts)
                if (part != null && part.IsAway)
                    return true;
            return false;
        }

        var tookPart = false;
        return new[]
        {
            new Step { Title = "Пройдите по коридору к двери", Detail = Walk, Done = () => Camera.main != null && Camera.main.transform.position.z > 3.3f },
            new Step { Title = "Откройте дверь", Detail = $"Наведите луч на ручку двери и нажмите {Grab}", Done = () => door == null || door.IsOpen },
            new Step { Title = "Наведите луч на мозг", Detail = "Сбоку появится карточка с описанием структуры", Done = () => manager == null || manager.HighlightedPart != null },
            new Step
            {
                Title = "Возьмите часть мозга",
                Detail = $"Наведите луч и нажмите {Grab}. Когда отпустите, часть вернётся на место",
                Done = () => tookPart |= AnyAway()
            },
            new Step { Title = "Соберите модель", Detail = $"Нажмите «Вернуть все части» на стойке справа ({Trigger})", Done = () => returned || !AnyAway() && tookPart },
            new Step { Title = "Смените цвет модели", Detail = $"Нажмите «Цвет» на той же стойке: натуральный, отделы, голограмма", Done = () => colorChanged },
            new Step { Title = "Пройдите задание", Detail = "Выберите «Обучение» или «На скорость» на стойке у входа справа", Done = () => task == null || task.Started },
        };
    }

    void Build()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 50;
        _group = gameObject.AddComponent<CanvasGroup>();
        _group.interactable = false;
        _group.blocksRaycasts = false;
        var rect = (RectTransform)transform;
        rect.sizeDelta = new Vector2(620f, 150f);
        rect.localScale = Vector3.one * 0.001f;

        var card = Child("Card", transform, Vector2.zero, Vector2.one);
        var cardImage = card.gameObject.AddComponent<Image>();
        cardImage.sprite = BrainLabUiStyle.Rounded;
        cardImage.type = Image.Type.Sliced;
        cardImage.color = new Color(0.10f, 0.15f, 0.20f, 0.92f);

        var accent = Child("Accent", card, new Vector2(0f, 0f), new Vector2(0f, 1f));
        accent.offsetMin = new Vector2(14f, 22f);
        accent.offsetMax = new Vector2(20f, -22f);
        accent.gameObject.AddComponent<Image>().color = BrainLabLook.TealLight;

        _check = Child("Check", card, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f)).gameObject.AddComponent<Image>();
        _check.rectTransform.sizeDelta = new Vector2(46f, 46f);
        _check.rectTransform.anchoredPosition = new Vector2(-46f, 0f);
        _check.sprite = BrainLabUiStyle.Rounded;
        _check.type = Image.Type.Sliced;
        _check.pixelsPerUnitMultiplier = 0.9f;
        _check.color = new Color(1f, 1f, 1f, 0.15f);

        _counter = Text("Counter", card, new Vector2(0.06f, 0.66f), new Vector2(0.85f, 0.92f), 19f, BrainLabLook.TealLight);
        _counter.characterSpacing = 4f;
        _title = Text("Title", card, new Vector2(0.06f, 0.36f), new Vector2(0.85f, 0.70f), 32f, Color.white);
        _title.fontStyle = FontStyles.Bold;
        _detail = Text("Detail", card, new Vector2(0.06f, 0.06f), new Vector2(0.85f, 0.38f), 19f, new Color(0.78f, 0.85f, 0.88f));
        ShowStep();
    }

    static RectTransform Child(string name, Transform parent, Vector2 min, Vector2 max)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    static TextMeshProUGUI Text(string name, Transform parent, Vector2 min, Vector2 max, float size, Color color)
    {
        var text = Child(name, parent, min, max).gameObject.AddComponent<TextMeshProUGUI>();
        if (BrainLabUiStyle.Font != null)
            text.font = BrainLabUiStyle.Font;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.overflowMode = TextOverflowModes.Truncate;
        text.raycastTarget = false;
        return text;
    }

    void ShowStep()
    {
        if (_index >= _steps.Length)
        {
            _counter.text = "ГОТОВО";
            _title.text = "Вы освоили управление";
            _detail.text = "Изучайте мозг дальше. Прогресс и достижения видны на табло";
            _check.color = BrainLabLook.TealLight;
            return;
        }

        _counter.text = $"ШАГ {_index + 1} ИЗ {_steps.Length}";
        _title.text = _steps[_index].Title;
        _detail.text = _steps[_index].Detail;
        _check.color = new Color(1f, 1f, 1f, 0.15f);
    }

    void Update()
    {
        if (_steps == null)
            return;

        var cameraComponent = Camera.main;
        if (cameraComponent != null)
            _camera = cameraComponent.transform;
        TrackTurning();

        if (_index < _steps.Length)
        {
            if (_doneAt < 0f && _steps[_index].Done())
            {
                // Tick, hold a moment, then the next step.
                _doneAt = Time.time;
                _check.color = BrainLabLook.TealLight;
                BrainLabAudio.PlayUi(BrainLabSound.Click);
            }
            else if (_doneAt >= 0f && Time.time - _doneAt > 0.9f)
            {
                _doneAt = -1f;
                _index++;
                ShowStep();
                if (_index >= _steps.Length)
                    _finishedAt = Time.time;
            }
        }
        else if (_finishedAt >= 0f && Time.time - _finishedAt > 6f)
        {
            _group.alpha = Mathf.MoveTowards(_group.alpha, 0f, Time.deltaTime);
            if (_group.alpha <= 0f)
                gameObject.SetActive(false);
        }
    }

    void TrackTurning()
    {
        if (_camera == null)
            return;
        var forward = Vector3.ProjectOnPlane(_camera.forward, Vector3.up);
        if (forward.sqrMagnitude < 0.0001f)
            return;
        forward.Normalize();
        if (_lastForward != Vector3.zero)
            _turned += Vector3.Angle(_lastForward, forward);
        _lastForward = forward;
    }

    void LateUpdate()
    {
        if (_camera == null)
            return;

        var forward = Vector3.ProjectOnPlane(_camera.forward, Vector3.up);
        if (forward.sqrMagnitude < 0.0001f)
            forward = Vector3.forward;
        forward.Normalize();
        var target = _camera.position + forward * Distance + Vector3.down * Drop;

        // Lazy follow: stay put while the card is in view; glide back once the learner looks away or walks off.
        var toCard = transform.position - _camera.position;
        var angle = Vector3.Angle(forward, Vector3.ProjectOnPlane(toCard, Vector3.up));
        if (_index == 0 && _doneAt < 0f && Time.timeSinceLevelLoad < 0.5f || transform.position == Vector3.zero)
            transform.position = target;
        if (angle > FollowAngle || (transform.position - target).magnitude > 0.6f)
            _following = true;
        if (_following)
        {
            transform.position = Vector3.Lerp(transform.position, target, 1f - Mathf.Exp(-4f * Time.deltaTime));
            if ((transform.position - target).magnitude < 0.03f)
                _following = false;
        }

        var look = transform.position - _camera.position;
        look.y = 0f;
        if (look.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(look.normalized, Vector3.up);
    }
}
