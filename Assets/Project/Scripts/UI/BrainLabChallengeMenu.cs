using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// The stand with the ten tests (BrainLabQuizzes). It stays open: another test can be chosen at any time, and the
/// one running is marked.
/// </summary>
public sealed class BrainLabChallengeMenu : MonoBehaviour
{
    const float Width = 780f;
    const float Height = 640f;

    [SerializeField] BrainLabFindTask task;
    [SerializeField] Button guidedButton;
    [SerializeField] Button speedButton;

    readonly List<Button> _buttons = new();
    readonly List<Image> _faces = new();

    /// <summary>One button per test, in the order of BrainLabQuizzes.All.</summary>
    public IReadOnlyList<Button> Buttons => _buttons;

    void Awake()
    {
        // The two old mode buttons give way to the ten tests.
        if (guidedButton != null)
            Destroy(guidedButton.gameObject);
        if (speedButton != null)
            Destroy(speedButton.gameObject);

        var rect = (RectTransform)transform;
        rect.sizeDelta = new Vector2(Width, Height);
        var background = GetComponent<Image>();
        if (background != null)
        {
            background.sprite = BrainLabUiStyle.Rounded;
            background.type = Image.Type.Sliced;
            background.color = BrainLabLook.Panel;
        }

        var title = transform.Find("Title")?.GetComponent<TextMeshProUGUI>();
        if (title != null)
        {
            Place(title.rectTransform, 30f, 70f, 40f, Width - 40f);
            title.text = "ВЫБЕРИТЕ ТЕСТ";
            title.fontSize = 34f;
            title.fontStyle = FontStyles.Bold;
            title.characterSpacing = 2f;
            title.color = new Color(0.03f, 0.33f, 0.37f);
            title.alignment = TextAlignmentOptions.Center;
        }

        var hint = transform.Find("Description")?.GetComponent<TextMeshProUGUI>();
        if (hint != null)
        {
            Place(hint.rectTransform, 96f, 52f, 40f, Width - 40f);
            hint.fontSize = 20f;
            hint.color = BrainLabLook.TextMuted;
            hint.alignment = TextAlignmentOptions.Center;
#if UNITY_EDITOR
            hint.text = "В каждом тесте 5 случайных вопросов. Ответ: наведите луч на часть мозга и нажмите G.";
#else
            hint.text = "В каждом тесте 5 случайных вопросов. Ответ: наведите луч на часть мозга и нажмите кнопку захвата.";
#endif
        }

        const float top = 160f;
        const float gap = 12f;
        const float columnGap = 16f;
        var columnWidth = (Width - 2f * 36f - columnGap) * 0.5f;
        var rowHeight = (Height - top - 30f - gap * 4f) / 5f;
        for (var i = 0; i < BrainLabQuizzes.All.Count; i++)
        {
            var column = i / 5;
            var row = i % 5;
            var x = 36f + column * (columnWidth + columnGap);
            var y = top + row * (rowHeight + gap);
            CreateButton(i, x, y, columnWidth, rowHeight);
        }

        BrainLabUiStyle.AddDeviceBackPlate(rect);
        if (task != null)
            task.QuizStarted += MarkRunning;
        MarkRunning();
    }

    void OnDestroy()
    {
        if (task != null)
            task.QuizStarted -= MarkRunning;
    }

    void CreateButton(int index, float x, float y, float width, float height)
    {
        var quiz = BrainLabQuizzes.All[index];
        var go = new GameObject($"Quiz {index + 1}", typeof(RectTransform));
        go.transform.SetParent(transform, false);
        var rect = (RectTransform)go.transform;
        Place(rect, y, height, x, x + width);

        var face = go.AddComponent<Image>();
        face.sprite = BrainLabUiStyle.Rounded;
        face.type = Image.Type.Sliced;
        face.pixelsPerUnitMultiplier = 1.6f;
        var button = go.AddComponent<Button>();
        button.targetGraphic = face;
        var colors = button.colors;
        colors.highlightedColor = new Color(0.85f, 0.97f, 0.97f);
        colors.pressedColor = new Color(0.75f, 0.9f, 0.9f);
        button.colors = colors;
        button.onClick.AddListener(() => Choose(index));

        var label = new GameObject("Label", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        label.transform.SetParent(go.transform, false);
        var labelRect = label.rectTransform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(16f, 4f);
        labelRect.offsetMax = new Vector2(-12f, -4f);
        if (BrainLabUiStyle.Font != null)
            label.font = BrainLabUiStyle.Font;
        label.enableAutoSizing = true;
        label.fontSizeMin = 14f;
        label.fontSizeMax = 23f;
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.color = Color.white;
        label.raycastTarget = false;
        label.text = $"<b>{index + 1}. {quiz.Title}</b>\n<size=75%><color=#CFE7EA>{quiz.Subtitle}</color></size>";

        _buttons.Add(button);
        _faces.Add(face);
    }

    void Choose(int index)
    {
        task?.StartQuiz(index);
        MarkRunning();
    }

    // The running test in teal, the others in navy.
    void MarkRunning()
    {
        var running = task != null ? task.QuizIndex : -1;
        for (var i = 0; i < _faces.Count; i++)
            _faces[i].color = i == running ? BrainLabLook.Teal : BrainLabLook.Navy;
    }

    // Top-anchored placement in canvas units, measured from the top-left corner.
    static void Place(RectTransform rect, float top, float height, float left, float right)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(left, -top);
        rect.sizeDelta = new Vector2(right - left, height);
    }
}
