using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// "Find the structure" tests (BrainLabQuizzes): ten topics, a few random questions each. Selection uses the grab
/// interaction. When the structure asked for lies inside the brain, what covers it is hidden in both hemispheres
/// (BrainLabReveal) and comes back with the next question.
/// </summary>
public class BrainLabFindTask : MonoBehaviour
{
    [Serializable]
    public class Step
    {
        public string technicalBase;
        public string russianName;
        public string hint;
        [NonSerialized] public string prompt;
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
    int _quiz = -1;
    static readonly System.Random Random = new();

    /// <summary>The test running now (index in BrainLabQuizzes.All), or -1.</summary>
    public int QuizIndex => _quiz;

    /// <summary>Raised when a test starts, so the menu can mark it.</summary>
    public event Action QuizStarted;

    void Start()
    {
        if (brainManager != null)
            brainManager.PartChosen += OnPartChosen;

        if (restartButton != null)
            restartButton.onClick.AddListener(Restart);

        if (taskCanvas == null)
            taskCanvas = GetComponent<Canvas>();

        // Questions about functions and the list of hidden structures are longer than a name: they shrink to fit.
        foreach (var text in new[] { promptText, feedbackText })
            if (text != null)
            {
                text.fontSizeMax = text.fontSize;
                text.fontSizeMin = 16f;
                text.enableAutoSizing = true;
                text.textWrappingMode = TextWrappingModes.Normal;
            }

        // The panel stands by the brain from the start and says what to do, instead of an empty stand.
        ShowIdle();
    }

    void Update()
    {
        if (BrainLabReveal.HiddenKeys.Count > 0)
            BrainLabReveal.HideReturned(brainManager);
    }

    void ShowIdle()
    {
        if (titleText != null)
            titleText.text = "Задание";
        if (progressText != null)
            progressText.text = "Задание не выбрано";
        if (promptText != null)
            promptText.text = "Выберите тест на стойке у входа справа";
        SetFeedback("Тестов 10: доли, лимбическая система, ядра, функции, латынь, на скорость и другие.", new Color(0.36f, 0.42f, 0.48f));
        if (restartButton != null)
            restartButton.gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        if (brainManager != null)
            brainManager.PartChosen -= OnPartChosen;

        if (restartButton != null)
            restartButton.onClick.RemoveListener(Restart);
        BrainLabReveal.ShowAll();
    }

    /// <summary>A challenge has been started from the menu.</summary>
    public bool Started => _started;

    public void Restart()
    {
        if (!_started)
            return;

        if (_quiz >= 0)
            StartQuiz(_quiz);
        else
            BeginChallenge(_isTimed ? speedSteps : steps, _isTimed);
    }

    public void StartStandardChallenge() => StartQuiz(0);

    public void StartSpeedChallenge() => StartQuiz(BrainLabQuizzes.SpeedIndex);

    /// <summary>Starts one of the ten tests with a fresh random set of questions.</summary>
    public void StartQuiz(int index)
    {
        if (index < 0 || index >= BrainLabQuizzes.All.Count)
            return;
        var quiz = BrainLabQuizzes.All[index];
        var present = new HashSet<string>(StringComparer.Ordinal);
        if (brainManager != null)
            foreach (var part in brainManager.Parts)
                if (part != null)
                    present.Add(BrainLabProgress.StructureKey(part.TechnicalName));

        var quizSteps = BrainLabQuizzes.Pick(quiz, present, Random).Select(key =>
        {
            BrainStructureInfo.TryGet(key, out var entry);
            return new Step
            {
                technicalBase = key,
                russianName = entry?.Russian ?? key,
                hint = entry != null ? $"Подсказка: ищите в разделе «{entry.Group}»." : string.Empty,
                prompt = BrainLabQuizzes.Question(quiz, key)
            };
        }).ToArray();

        _quiz = index;
        BeginChallenge(quizSteps, quiz.Timed);
        QuizStarted?.Invoke();
    }

    /// <summary>The structure asked for now, or null.</summary>
    public string CurrentTarget => _started && !_completed && _activeSteps != null && _index < _activeSteps.Length
        ? _activeSteps[_index].technicalBase
        : null;

    /// <summary>The question shown now.</summary>
    public string CurrentPrompt => promptText != null ? promptText.text : string.Empty;

    void BeginChallenge(Step[] challengeSteps, bool timed)
    {
        _activeSteps = ShuffleSteps(challengeSteps);
        BrainLabReveal.ShowAll();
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
        RevealCurrent(string.Empty);
    }

    // Hides what covers the structure asked for and says so on the panel.
    void RevealCurrent(string lead)
    {
        var target = CurrentTarget;
        if (target == null)
        {
            BrainLabReveal.ShowAll();
            return;
        }

        var hidden = BrainLabReveal.Reveal(brainManager, target);
        if (hidden.Count == 0)
            return;

        var names = hidden.Select(key => BrainStructureInfo.TryGet(key, out var entry) ? entry.Russian.ToLowerInvariant() : key);
        SetFeedback($"{lead}Чтобы её было видно, убрано в обоих полушариях: {string.Join(", ", names)}.", new Color(0.22f, 0.28f, 0.36f));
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
                BrainLabReveal.ShowAll();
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
            if (!_completed)
                RevealCurrent("Верно. ");
            else
                SetFeedback($"Ошибки: {_mistakes}. Мозг снова целый, можно выбрать другой тест.", new Color(0.22f, 0.28f, 0.36f));
            return;
        }

        _mistakes++;
        BrainLabAudio.PlayAt(BrainLabSound.Wrong, part.transform.position);
        BrainLabHaptics.Error();
        var selected = brainManager != null
            ? brainManager.GetDisplayName(part.TechnicalName)
            : part.TechnicalName;
        var hint = string.IsNullOrWhiteSpace(step.hint) ? string.Empty : " " + step.hint;
        SetFeedback($"Неверно, это {selected}.{hint}", new Color(0.58f, 0.24f, 0.14f));
    }

    void ShowCurrent()
    {
        if (titleText != null)
            titleText.text = _completed ? "Результат теста"
                : _quiz >= 0 ? BrainLabQuizzes.All[_quiz].Title
                : _isTimed ? "Поиск на скорость" : "Анатомическая лаборатория";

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
            progressText.text = $"Вопрос {_index + 1} из {_activeSteps.Length}";
        if (promptText != null)
            promptText.text = string.IsNullOrEmpty(step.prompt) ? $"Найдите: {step.russianName}" : step.prompt;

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
