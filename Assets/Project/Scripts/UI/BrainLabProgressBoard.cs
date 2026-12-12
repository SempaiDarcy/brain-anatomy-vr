using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

/// <summary>
/// The learner's progress, in both rooms: a bar "изучено N из 38", completed tasks, best time and every achievement
/// with its condition, the unlocked ones lit. It updates the moment a structure is studied or an achievement unlocked.
/// In the laboratory it hangs on the right wall of the hall and has the "back to the hub" button.
/// </summary>
public sealed class BrainLabProgressBoard : MonoBehaviour
{
    public const string ObjectName = "BestTimeBoard";
    const float Width = 760f;
    const float HubHeight = 900f;
    const float LabHeight = 980f;
    const float PixelSize = 0.00135f;

    static readonly Color Glass = new(0.07f, 0.11f, 0.15f, 0.97f);
    static readonly Color Tile = new(1f, 1f, 1f, 0.06f);
    static readonly Color Muted = new(0.60f, 0.67f, 0.73f);
    static readonly Color Locked = new(1f, 1f, 1f, 0.16f);

    TextMeshProUGUI _headline;
    TextMeshProUGUI _percent;
    RectTransform _fill;
    TextMeshProUGUI _tasks;
    TextMeshProUGUI _best;
    TextMeshProUGUI _achievementCount;
    readonly List<(BrainLabAchievements.Id id, Image mark, TextMeshProUGUI title, TextMeshProUGUI hint)> _rows = new();

    public Button ReturnButton { get; private set; }

    /// <summary>All the board's text, for tests and the hub test.</summary>
    public string AllText
    {
        get
        {
            var builder = new StringBuilder();
            foreach (var text in GetComponentsInChildren<TMP_Text>(true))
                builder.Append(text.text).Append('\n');
            return builder.ToString();
        }
    }

    public float FillAmount => _fill != null && _fill.gameObject.activeSelf ? _fill.anchorMax.x : 0f;

    /// <summary>The board shows this achievement as unlocked (its mark is lit).</summary>
    public bool ShowsUnlocked(BrainLabAchievements.Id id)
    {
        foreach (var row in _rows)
            if (row.id == id)
                return row.mark.color == BrainLabLook.TealLight;
        return false;
    }

    public static BrainLabProgressBoard Create(bool hub, Vector3 position, Quaternion rotation)
    {
        var go = new GameObject(ObjectName, typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster), typeof(TrackedDeviceGraphicRaycaster));
        var board = go.AddComponent<BrainLabProgressBoard>();
        var rect = (RectTransform)go.transform;
        rect.SetPositionAndRotation(position, rotation);
        board.Build(hub);
        board.Refresh();
        return board;
    }

    void OnEnable()
    {
        BrainLabProgress.Changed += Refresh;
        BrainLabAchievements.Unlocked += OnUnlocked;
    }

    void OnDisable()
    {
        BrainLabProgress.Changed -= Refresh;
        BrainLabAchievements.Unlocked -= OnUnlocked;
    }

    void OnUnlocked(BrainLabAchievements.Id id) => Refresh();

    public void Refresh()
    {
        if (_headline == null)
            return;

        var studied = BrainLabProgress.StudiedCount;
        // Before the first visit to the laboratory the model has not been counted yet: it has 38 structures.
        var total = BrainLabProgress.TotalStructures > 0 ? BrainLabProgress.TotalStructures : BrainStructureInfo.Count;
        _headline.text = $"Изучено структур: {studied} из {total}";
        var fraction = total > 0 ? Mathf.Clamp01((float)studied / total) : 0f;
        _percent.text = $"{Mathf.RoundToInt(fraction * 100f)}%";
        _fill.anchorMax = new Vector2(Mathf.Max(fraction, 0.0001f), 1f);
        _fill.gameObject.SetActive(fraction > 0f);

        _tasks.text = $"<size=150%><b>{BrainLabProgress.CompletedChallenges}</b></size>\nзаданий пройдено";
        var best = BrainLabBestTime.DisplayText().Replace("ЛУЧШЕЕ ВРЕМЯ\n", string.Empty);
        _best.text = BrainLabBestTime.HasResult ? $"<size=150%><b>{best}</b></size>\nлучшее время" : "<size=120%><b>нет данных</b></size>\nлучшее время";
        _achievementCount.text = $"<size=150%><b>{BrainLabAchievements.UnlockedCount}/{BrainLabAchievements.Total}</b></size>\nдостижений";

        foreach (var (id, mark, title, hint) in _rows)
        {
            var done = BrainLabAchievements.IsUnlocked(id);
            mark.color = done ? BrainLabLook.TealLight : Locked;
            title.color = done ? Color.white : Muted;
            hint.color = done ? new Color(0.70f, 0.86f, 0.87f) : new Color(0.45f, 0.52f, 0.58f);
        }
    }

    // ---------- building ----------

    void Build(bool hub)
    {
        var canvas = GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = Camera.main;
        var rect = (RectTransform)transform;
        rect.sizeDelta = new Vector2(Width, hub ? HubHeight : LabHeight);
        rect.localScale = Vector3.one * PixelSize;

        var card = Panel("Card", transform, Vector2.zero, Vector2.one, Glass);
        var accent = Panel("Accent", card, new Vector2(0f, 1f), new Vector2(1f, 1f), BrainLabLook.TealLight);
        accent.offsetMin = new Vector2(36f, -12f);
        accent.offsetMax = new Vector2(-36f, -6f);
        accent.GetComponent<Image>().pixelsPerUnitMultiplier = 6f;

        var top = -40f;
        var caption = Text("Title", card, 22f, BrainLabLook.TealLight, top, 34f);
        caption.text = hub ? "ВАШ ПРОГРЕСС" : "ПРОГРЕСС В ЛАБОРАТОРИИ";
        caption.characterSpacing = 8f;
        caption.fontStyle = FontStyles.Bold;

        _headline = Text("Headline", card, 38f, Color.white, top - 46f, 52f);
        _headline.fontStyle = FontStyles.Bold;

        _percent = Text("Percent", card, 30f, BrainLabLook.TealLight, top - 46f, 52f);
        _percent.alignment = TextAlignmentOptions.MidlineRight;

        var track = Panel("ProgressTrack", card, new Vector2(0f, 1f), new Vector2(1f, 1f), new Color(1f, 1f, 1f, 0.1f));
        track.offsetMin = new Vector2(40f, top - 138f);
        track.offsetMax = new Vector2(-40f, top - 112f);
        track.GetComponent<Image>().pixelsPerUnitMultiplier = 1.7f;
        _fill = Panel("ProgressFill", track, Vector2.zero, new Vector2(0.3f, 1f), BrainLabLook.TealLight);
        _fill.GetComponent<Image>().pixelsPerUnitMultiplier = 1.7f;

        // Three figures in tiles.
        var tilesTop = top - 166f;
        var tileWidth = (Width - 80f - 2f * 18f) / 3f;
        _tasks = TileText(card, 0, tileWidth, tilesTop);
        _best = TileText(card, 1, tileWidth, tilesTop);
        _achievementCount = TileText(card, 2, tileWidth, tilesTop);

        var listTop = tilesTop - 140f;
        var listCaption = Text("AchievementsCaption", card, 20f, Muted, listTop, 30f);
        listCaption.text = "ДОСТИЖЕНИЯ";
        listCaption.characterSpacing = 8f;
        listCaption.fontStyle = FontStyles.Bold;

        // Achievements in two columns, a lit mark for unlocked ones and the condition below every title.
        var rowsTop = listTop - 40f;
        var index = 0;
        var columnWidth = (Width - 80f - 24f) * 0.5f;
        const float rowHeight = 74f;
        foreach (var id in BrainLabAchievements.All)
        {
            var column = index % 2;
            var row = index / 2;
            var x = 40f + column * (columnWidth + 24f);
            var y = rowsTop - row * rowHeight;
            var (title, description) = BrainLabAchievements.Describe(id);

            var mark = Panel("Mark " + id, card, new Vector2(0f, 1f), new Vector2(0f, 1f), Locked).GetComponent<Image>();
            mark.rectTransform.sizeDelta = new Vector2(22f, 22f);
            mark.rectTransform.anchoredPosition = new Vector2(x + 11f, y - 16f);

            var titleText = Text("Achievement " + id, card, 22f, Color.white, y, 32f, x + 34f, x + columnWidth);
            titleText.text = title;
            titleText.fontStyle = FontStyles.Bold;
            var hintText = Text("Hint " + id, card, 17f, Muted, y - 30f, 42f, x + 34f, x + columnWidth);
            hintText.text = description;
            hintText.textWrappingMode = TextWrappingModes.Normal;
            hintText.alignment = TextAlignmentOptions.TopLeft;
            _rows.Add((id, mark, titleText, hintText));
            index++;
        }

        if (!hub)
        {
            var button = Panel("ReturnToHub", card, new Vector2(0f, 0f), new Vector2(1f, 0f), BrainLabLook.Teal);
            button.offsetMin = new Vector2(40f, 30f);
            button.offsetMax = new Vector2(-40f, 96f);
            button.GetComponent<Image>().raycastTarget = true;
            button.GetComponent<Image>().pixelsPerUnitMultiplier = 1.6f;
            ReturnButton = button.gameObject.AddComponent<Button>();
            ReturnButton.targetGraphic = button.GetComponent<Image>();
            var colors = ReturnButton.colors;
            colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f);
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f);
            ReturnButton.colors = colors;
            ReturnButton.onClick.AddListener(BrainLabSceneFlow.GoToHub);
            var label = Text("Text", button, 26f, Color.white, 0f, 0f);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
            label.alignment = TextAlignmentOptions.Center;
            label.fontStyle = FontStyles.Bold;
            label.text = "ВЕРНУТЬСЯ В ХАБ";
        }

        BrainLabUiStyle.AddDeviceBackPlate(rect);
    }

    TextMeshProUGUI TileText(Transform card, int index, float width, float top)
    {
        var x = 40f + index * (width + 18f);
        var tile = Panel("Tile" + index, card, new Vector2(0f, 1f), new Vector2(0f, 1f), Tile);
        tile.pivot = new Vector2(0f, 1f);
        tile.sizeDelta = new Vector2(width, 112f);
        tile.anchoredPosition = new Vector2(x, top);
        tile.GetComponent<Image>().pixelsPerUnitMultiplier = 1.4f;
        var text = Text("Value", tile, 20f, Muted, 0f, 0f);
        text.rectTransform.anchorMin = Vector2.zero;
        text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.offsetMin = new Vector2(10f, 6f);
        text.rectTransform.offsetMax = new Vector2(-10f, -6f);
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        return text;
    }

    static RectTransform Panel(string name, Transform parent, Vector2 min, Vector2 max, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var image = go.GetComponent<Image>();
        image.sprite = BrainLabUiStyle.Rounded;
        image.type = Image.Type.Sliced;
        image.color = color;
        image.raycastTarget = false;
        return rect;
    }

    /// <summary>A line of text across the card (or between <paramref name="left"/> and <paramref name="right"/>).</summary>
    static TextMeshProUGUI Text(string name, Transform parent, float size, Color color, float top, float height, float left = 40f, float right = -1f)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        if (right < 0f)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.offsetMin = new Vector2(left, top - height);
            rect.offsetMax = new Vector2(-40f, top);
        }
        else
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(left, top);
            rect.sizeDelta = new Vector2(right - left, height);
        }
        var text = go.GetComponent<TextMeshProUGUI>();
        if (BrainLabUiStyle.Font != null)
            text.font = BrainLabUiStyle.Font;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Truncate;
        text.raycastTarget = false;
        return text;
    }
}
