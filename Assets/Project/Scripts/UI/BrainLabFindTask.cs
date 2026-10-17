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
    [SerializeField] Step[] steps;
    [SerializeField] TextMeshProUGUI titleText;
    [SerializeField] TextMeshProUGUI progressText;
    [SerializeField] TextMeshProUGUI promptText;
    [SerializeField] TextMeshProUGUI feedbackText;
    [SerializeField] Button restartButton;

    int _index;
    bool _completed;

    void Start()
    {
        if (brainManager != null)
            brainManager.PartChosen += OnPartChosen;

        if (restartButton != null)
            restartButton.onClick.AddListener(Restart);

        ShowCurrent();
    }

    void OnDestroy()
    {
        if (brainManager != null)
            brainManager.PartChosen -= OnPartChosen;

        if (restartButton != null)
            restartButton.onClick.RemoveListener(Restart);
    }

    public void Restart()
    {
        _index = 0;
        _completed = false;
        SetFeedback("Выберите структуру на модели.", new Color(0.9f, 0.94f, 1f));
        ShowCurrent();
    }

    void OnPartChosen(BrainStructurePart part)
    {
        if (_completed || part == null || steps == null || _index >= steps.Length)
            return;

        var step = steps[_index];
        if (Matches(part.TechnicalName, step.technicalBase))
        {
            _index++;
            if (_index >= steps.Length)
            {
                _completed = true;
                SetFeedback("Верно. Задание выполнено: вы нашли все три структуры.", new Color(0.75f, 0.95f, 0.8f));
            }
            else
            {
                SetFeedback("Верно. Переходим к следующей структуре.", new Color(0.75f, 0.95f, 0.8f));
            }

            ShowCurrent();
            return;
        }

        var selected = brainManager != null
            ? brainManager.GetDisplayName(part.TechnicalName)
            : part.TechnicalName;
        var hint = string.IsNullOrWhiteSpace(step.hint) ? string.Empty : " " + step.hint;
        SetFeedback($"Пока не то. Выбрано: {selected}.{hint}", new Color(1f, 0.9f, 0.72f));
    }

    void ShowCurrent()
    {
        if (titleText != null)
            titleText.text = "Анатомическая лаборатория";

        if (steps == null || steps.Length == 0)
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
                progressText.text = $"Готово: {steps.Length} из {steps.Length}";
            if (promptText != null)
                promptText.text = "Все структуры найдены. Можно начать задание заново.";
            return;
        }

        var step = steps[Mathf.Clamp(_index, 0, steps.Length - 1)];
        if (progressText != null)
            progressText.text = $"Задание {_index + 1} из {steps.Length}";
        if (promptText != null)
            promptText.text = $"Найдите: {step.russianName}";

        if (_index == 0 && feedbackText != null && string.IsNullOrEmpty(feedbackText.text))
            SetFeedback("Выберите структуру на модели.", new Color(0.9f, 0.94f, 1f));
    }

    void SetFeedback(string message, Color color)
    {
        if (feedbackText == null)
            return;

        feedbackText.text = message;
        feedbackText.color = color;
    }

    public static bool Matches(string technicalName, string technicalBase)
    {
        if (string.IsNullOrEmpty(technicalName) || string.IsNullOrEmpty(technicalBase))
            return false;

        if (string.Equals(technicalName, technicalBase, StringComparison.Ordinal))
            return true;

        return technicalName.StartsWith(technicalBase + ".", StringComparison.Ordinal);
    }
}
