using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Short "find the structure" sequence. Selection uses the existing grab interaction.
/// </summary>
public class BrainLabFindTask : MonoBehaviour
{
    [Serializable]
    public class Step
    {
        public string technicalBase;
        public string russianName;
        public string hint;
    }

    [SerializeField] BrainModelManager brainManager;
    [Tooltip("Three-part guided search.")]
    [SerializeField] Step[] steps;
    [Tooltip("Five-part timed search.")]
    [SerializeField] Step[] speedSteps;
    [SerializeField] Canvas taskCanvas;
    [SerializeField] TextMeshProUGUI titleText;
    [SerializeField] TextMeshProUGUI progressText;
    [SerializeField] TextMeshProUGUI promptText;
    [SerializeField] TextMeshProUGUI feedbackText;
    [SerializeField] Button restartButton;

    int _index;
    int _mistakes;
    bool _completed;
    bool _started;
    bool _isTimed;
    float _startedAt;
    float _finishedTime;
    Step[] _activeSteps;

    void Start()
    {
        if (brainManager != null)
            brainManager.PartChosen += OnPartChosen;

        if (restartButton != null)
            restartButton.onClick.AddListener(Restart);

        if (taskCanvas == null)
            taskCanvas = GetComponent<Canvas>();

        // The panel stands by the brain from the start and says what to do, instead of an empty stand.
        ShowIdle();
    }

    void ShowIdle()
    {
        if (titleText != null)
            titleText.text = "Задание";
        if (progressText != null)
            progressText.text = "Задание не выбрано";
        if (promptText != null)
            promptText.text = "Выберите режим на стойке у входа справа";
        SetFeedback("В режиме «Обучение» нужно найти 3 структуры, в режиме «На скорость» 5 структур на время.", new Color(0.36f, 0.42f, 0.48f));
        if (restartButton != null)
            restartButton.gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        if (brainManager != null)
            brainManager.PartChosen -= OnPartChosen;

        if (restartButton != null)
            restartButton.onClick.RemoveListener(Restart);
    }

    /// <summary>A challenge has been started from the menu.</summary>
    public bool Started => _started;

    public void Restart()
    {
        if (!_started)
            return;

        BeginChallenge(_isTimed ? speedSteps : steps, _isTimed);
    }

    public void StartStandardChallenge() => BeginChallenge(steps, timed: false);

    public void StartSpeedChallenge() => BeginChallenge(speedSteps, timed: true);

    void BeginChallenge(Step[] challengeSteps, bool timed)
    {
        _activeSteps = ShuffleSteps(challengeSteps);
        _isTimed = timed;
        _started = _activeSteps != null && _activeSteps.Length > 0;
        _index = 0;
        _mistakes = 0;
        _completed = false;
        _finishedTime = 0f;
        _startedAt = Time.realtimeSinceStartup;

        if (restartButton != null)
            restartButton.gameObject.SetActive(true);

        if (!_started)
        {
            SetFeedback("В модели нет структур для этого режима.", new Color(1f, 0.8f, 0.7f));
            return;
        }

        SetFeedback("Наведите луч контроллера на часть мозга и нажмите кнопку захвата.", new Color(0.22f, 0.28f, 0.36f));
        ShowCurrent();
    }

    static Step[] ShuffleSteps(Step[] steps)
    {
        if (steps == null)
            return Array.Empty<Step>();

        var shuffled = (Step[])steps.Clone();
        for (var i = shuffled.Length - 1; i > 0; i--)
        {
            var j = UnityEngine.Random.Range(0, i + 1);
            (shuffled[i], shuffled[j]) = (shuffled[j], shuffled[i]);
        }

        return shuffled;
    }

    void OnPartChosen(BrainStructurePart part)
    {
        if (!_started || _completed || part == null || _activeSteps == null || _index >= _activeSteps.Length)
            return;

        var step = _activeSteps[_index];
        if (Matches(part.TechnicalName, step.technicalBase))
        {
            _index++;
            if (_index >= _activeSteps.Length)
            {
                _completed = true;
                _finishedTime = Time.realtimeSinceStartup - _startedAt;
                BrainLabProgress.RecordCompletion(_isTimed, _mistakes);
                BrainLabAchievements.OnChallengeCompleted(_isTimed && _activeSteps.Length == 5, _mistakes, _finishedTime, BrainLabProgress.GuidedCompleted, BrainLabProgress.SpeedCompleted);
                BrainLabAudio.PlayAt(BrainLabSound.Complete, part.transform.position);
                BrainLabHaptics.Success();
                if (_isTimed && _activeSteps.Length == 5)
                {
                    BrainLabBestTime.Record(_finishedTime);
                }
                BrainLabSceneFlow.RefreshBoards();
                SetFeedback($"Ошибки: {_mistakes}", new Color(0.22f, 0.28f, 0.36f));
            }
            else
            {
                SetFeedback("Верно. Найдите следующую структуру.", new Color(0.13f, 0.40f, 0.28f));
                BrainLabAudio.PlayAt(BrainLabSound.Correct, part.transform.position);
                BrainLabHaptics.Success();
            }

            ShowCurrent();
            return;
        }

        _mistakes++;
        BrainLabAudio.PlayAt(BrainLabSound.Wrong, part.transform.position);
        BrainLabHaptics.Error();
        var selected = brainManager != null
            ? brainManager.GetDisplayName(part.TechnicalName)
            : part.TechnicalName;
        var hint = string.IsNullOrWhiteSpace(step.hint) ? string.Empty : " " + step.hint;
        SetFeedback($"Пока не то. Выбрано: {selected}.{hint}", new Color(0.58f, 0.24f, 0.14f));
    }

    void ShowCurrent()
    {
        if (titleText != null)
            titleText.text = _completed ? "Результат поиска" : _isTimed ? "Поиск на скорость" : "Анатомическая лаборатория";

        if (_activeSteps == null || _activeSteps.Length == 0)
        {
            if (progressText != null)
                progressText.text = "Задание недоступно";
            if (promptText != null)
                promptText.text = "В модели нет структур для этого сценария.";
            return;
        }

        if (_completed)
        {
            if (progressText != null)
                progressText.text = $"Готово: {_activeSteps.Length} из {_activeSteps.Length}";
            if (promptText != null)
                promptText.text = $"Время: {FormatDuration(_finishedTime)}";
            return;
        }

        var step = _activeSteps[Mathf.Clamp(_index, 0, _activeSteps.Length - 1)];
        if (progressText != null)
            progressText.text = $"Задание {_index + 1} из {_activeSteps.Length}";
        if (promptText != null)
            promptText.text = $"Найдите: {step.russianName}";

    }

    void SetFeedback(string message, Color color)
    {
        if (feedbackText == null)
            return;

        feedbackText.text = message;
        feedbackText.color = color;
    }

    static string FormatDuration(float seconds)
    {
        var duration = TimeSpan.FromSeconds(Mathf.Max(0f, seconds));
        return $"{(int)duration.TotalMinutes:00}:{duration.Seconds:00}.{duration.Milliseconds / 100:0}";
    }

    public static bool Matches(string technicalName, string technicalBase)
    {
        if (string.IsNullOrEmpty(technicalName) || string.IsNullOrEmpty(technicalBase))
            return false;

        if (string.Equals(technicalName, technicalBase, StringComparison.Ordinal))
            return true;

        // Medial halves are named "Left Cerebellum.M" / "Right Brain Stem.M": they belong to the same structure.
        if (string.Equals(BrainLabProgress.StructureKey(technicalName), technicalBase, StringComparison.Ordinal))
            return true;

        return technicalName.StartsWith(technicalBase + ".", StringComparison.Ordinal);
    }
}
