using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

/// <summary>
/// The card that tells about the structure under the ray: Russian and Latin name, the part of the brain with its
/// atlas colour, where the structure lies and what it does, and whether the learner has studied it already.
/// It floats beside the model on the side of the structure (never over the model), turns to the learner and
/// is joined to the structure by a thin leader line. One card serves the training brain, another the showcase.
/// </summary>
public sealed class BrainLabInfoCard : MonoBehaviour
{
    public const float PixelSize = 0.001f;
    const float Width = 700f;
    const float Height = 400f;
    const float Gap = 0.4f;
    const float FadeSeconds = 0.14f;

    // Opaque, so nothing behind the card (a stand, a screen) shows through its text.
    static readonly Color Glass = new(0.055f, 0.09f, 0.125f, 1f);
    static readonly Color BodyText = new(0.82f, 0.87f, 0.90f);
    static readonly Color Muted = new(0.56f, 0.64f, 0.70f);

    CanvasGroup _group;
    Image _accent;
    Image _chip;
    Image _studiedDot;
    TextMeshProUGUI _region;
    TextMeshProUGUI _title;
    TextMeshProUGUI _latin;
    TextMeshProUGUI _summary;
    TextMeshProUGUI _studied;
    TextMeshProUGUI _progress;
    LineRenderer _leader;
    Transform _dot;

    Renderer _target;
    Bounds _model;
    bool _followTarget;
    bool _visible;
    bool _placed;
    float _alpha;

    public bool Visible => _visible;
    public string TechnicalName { get; private set; }
    public string Title => _title != null ? _title.text : string.Empty;
    public string Latin => _latin != null ? _latin.text : string.Empty;
    public string Summary => _summary != null ? _summary.text : string.Empty;
    public string Region => _region != null ? _region.text : string.Empty;

    public static BrainLabInfoCard Create(string name)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
        var card = go.AddComponent<BrainLabInfoCard>();
        card.Build();
        return card;
    }

    /// <summary>
    /// Shows the card for a structure. <paramref name="model"/> is the whole model the card stands beside;
    /// with <paramref name="followTarget"/> (a part held in the hand) it stands beside the part itself.
    /// </summary>
    public void Show(string technicalName, string displayName, Renderer target, Bounds model, bool followTarget)
    {
        if (target == null)
            return;

        var known = BrainStructureInfo.TryGet(technicalName, out var info);
        var region = BrainLabBrainColors.RegionOf(technicalName);
        var color = BrainLabBrainColors.AtlasColor(region);

        _title.text = known ? info.Russian : displayName;
        var piece = BrainStructureInfo.PieceOf(technicalName);
        var latin = known ? $"<i>{info.Latin}</i>" : string.Empty;
        if (!string.IsNullOrEmpty(piece))
            latin += (latin.Length > 0 ? "<color=#5C6B77>   ·   </color>" : string.Empty) + $"<color=#9AA8B3>{piece}</color>";
        _latin.text = latin;
        _region.text = (known ? info.Group : BrainLabBrainColors.RegionTitle(region)).ToUpperInvariant();
        _summary.text = known ? info.Summary : string.Empty;
        _chip.color = color;
        _accent.color = color;

        var studied = BrainLabProgress.IsStudied(technicalName);
        _studiedDot.color = studied ? BrainLabLook.TealLight : new Color(1f, 1f, 1f, 0.18f);
        _studied.text = studied ? "Изучено" : "Возьмите часть, чтобы отметить её изученной";
        _studied.color = studied ? BrainLabLook.TealLight : Muted;
        var total = BrainLabProgress.TotalStructures > 0 ? BrainLabProgress.TotalStructures : BrainStructureInfo.Count;
        _progress.text = total > 0 ? $"{BrainLabProgress.StudiedCount} из {total}" : string.Empty;

        var changedTarget = _target != target;
        TechnicalName = technicalName;
        _target = target;
        _model = model;
        _followTarget = followTarget;
        _visible = true;
        if (!_placed || changedTarget && _alpha < 0.05f)
            _placed = false;
        Place(snap: !_placed);
        _placed = true;
    }

    public void Hide() => _visible = false;

    void LateUpdate()
    {
        _alpha = Mathf.MoveTowards(_alpha, _visible ? 1f : 0f, Time.deltaTime / FadeSeconds);
        _group.alpha = _alpha;
        var shown = _alpha > 0.001f && _target != null;
        _leader.enabled = shown;
        _dot.gameObject.SetActive(shown);
        if (!shown)
        {
            if (!_visible)
                _placed = false;
            return;
        }

        Place(snap: false);
    }

    void Place(bool snap)
    {
        var camera = Camera.main;
        if (camera == null || _target == null)
            return;

        var viewer = camera.transform.position;
        var model = _followTarget ? _target.bounds : _model;
        var part = _target.bounds.center;

        var toModel = model.center - viewer;
        toModel.y = 0f;
        if (toModel.sqrMagnitude < 0.0001f)
            toModel = camera.transform.forward;
        toModel.y = 0f;
        toModel.Normalize();
        var right = Vector3.Cross(Vector3.up, toModel);

        // Further away the card grows, so the showcase card at the back wall reads as well as the one at the pedestal.
        var boost = Mathf.Clamp(Vector3.Distance(viewer, model.center) / 1.6f, 1f, 2.4f);
        var pixel = PixelSize * boost * Mathf.Lerp(0.94f, 1f, _alpha);
        transform.localScale = Vector3.one * pixel;
        var halfWidth = Width * pixel * 0.5f;

        // On the side of the structure, beside (not over) the model, a little towards the learner.
        var side = Vector3.Dot(part - model.center, right) >= 0f ? 1f : -1f;
        var radius = Mathf.Max(model.extents.x, model.extents.z);
        // Pulled towards the learner, in front of the stands that stand beside the brain.
        var pull = _followTarget ? 0.05f : Mathf.Min(0.45f, Vector3.Distance(viewer, model.center) * 0.3f);
        var desired = model.center + right * (side * (radius + Gap * boost * 0.5f + halfWidth)) - toModel * pull;
        desired.y = Mathf.Clamp(model.center.y + Mathf.Min(model.extents.y, 0.25f) + 0.1f, 1.2f, 1.9f);

        var position = snap ? desired : Vector3.Lerp(transform.position, desired, 1f - Mathf.Exp(-Time.deltaTime * 10f));
        var facing = Quaternion.LookRotation(position - viewer, Vector3.up);
        transform.SetPositionAndRotation(position, snap ? facing : Quaternion.Slerp(transform.rotation, facing, 1f - Mathf.Exp(-Time.deltaTime * 12f)));

        // Leader from the card's edge nearest the model to the surface of the structure.
        _leader.widthMultiplier = 0.0032f * boost;
        _dot.localScale = Vector3.one * (0.014f * boost);
        var edge = transform.position - transform.right * (side * halfWidth);
        var end = _target.bounds.ClosestPoint(edge);
        end = Vector3.Lerp(end, part, 0.35f);
        var elbow = new Vector3(Mathf.Lerp(edge.x, end.x, 0.35f), edge.y, Mathf.Lerp(edge.z, end.z, 0.35f));
        _leader.SetPosition(0, edge);
        _leader.SetPosition(1, elbow);
        _leader.SetPosition(2, end);
        _dot.position = end;
    }

    // ---------- building ----------

    void Build()
    {
        var canvas = GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 40;
        var rect = (RectTransform)transform;
        rect.sizeDelta = new Vector2(Width, Height);
        rect.localScale = Vector3.one * PixelSize;
        _group = GetComponent<CanvasGroup>();
        _group.alpha = 0f;
        _group.interactable = false;
        _group.blocksRaycasts = false;

        // A thin light frame shows around the dark glass.
        var frame = Rounded("Frame", transform, Vector2.zero, Vector2.one, new Color(0.45f, 0.75f, 0.80f, 0.35f));
        frame.offsetMin = new Vector2(-2.5f, -2.5f);
        frame.offsetMax = new Vector2(2.5f, 2.5f);
        var card = Rounded("Card", transform, Vector2.zero, Vector2.one, Glass);

        _accent = Rounded("Accent", card, new Vector2(0f, 1f), new Vector2(1f, 1f), Color.white).GetComponent<Image>();
        var accentRect = _accent.rectTransform;
        accentRect.offsetMin = new Vector2(26f, -10f);
        accentRect.offsetMax = new Vector2(-26f, -4f);
        _accent.pixelsPerUnitMultiplier = 6f;

        _chip = Rounded("RegionChip", card, new Vector2(0f, 1f), new Vector2(0f, 1f), Color.white).GetComponent<Image>();
        _chip.rectTransform.sizeDelta = new Vector2(22f, 22f);
        _chip.rectTransform.anchoredPosition = new Vector2(44f, -44f);

        _region = Text("Region", card, new Vector2(0f, 1f), new Vector2(1f, 1f), 19f, Muted);
        _region.rectTransform.offsetMin = new Vector2(66f, -60f);
        _region.rectTransform.offsetMax = new Vector2(-30f, -28f);
        _region.characterSpacing = 6f;
        _region.fontStyle = FontStyles.Bold;

        _title = Text("Title", card, new Vector2(0f, 1f), new Vector2(1f, 1f), 46f, Color.white);
        _title.rectTransform.offsetMin = new Vector2(32f, -128f);
        _title.rectTransform.offsetMax = new Vector2(-30f, -62f);
        _title.fontStyle = FontStyles.Bold;
        _title.enableAutoSizing = true;
        _title.fontSizeMin = 24f;
        _title.fontSizeMax = 46f;

        _latin = Text("Latin", card, new Vector2(0f, 1f), new Vector2(1f, 1f), 24f, BrainLabLook.TealLight);
        _latin.rectTransform.offsetMin = new Vector2(34f, -166f);
        _latin.rectTransform.offsetMax = new Vector2(-30f, -128f);

        var divider = Child("Divider", card, new Vector2(0f, 1f), new Vector2(1f, 1f)).gameObject.AddComponent<Image>();
        divider.rectTransform.offsetMin = new Vector2(32f, -182f);
        divider.rectTransform.offsetMax = new Vector2(-32f, -180f);
        divider.color = new Color(1f, 1f, 1f, 0.12f);
        divider.raycastTarget = false;

        _summary = Text("Summary", card, new Vector2(0f, 0f), new Vector2(1f, 1f), 24f, BodyText);
        _summary.rectTransform.offsetMin = new Vector2(32f, 70f);
        _summary.rectTransform.offsetMax = new Vector2(-32f, -194f);
        _summary.alignment = TextAlignmentOptions.TopLeft;
        _summary.lineSpacing = 6f;
        _summary.enableAutoSizing = true;
        _summary.fontSizeMin = 18f;
        _summary.fontSizeMax = 24f;

        _studiedDot = Rounded("StudiedDot", card, new Vector2(0f, 0f), new Vector2(0f, 0f), Color.white).GetComponent<Image>();
        _studiedDot.rectTransform.sizeDelta = new Vector2(16f, 16f);
        _studiedDot.rectTransform.anchoredPosition = new Vector2(42f, 38f);

        _studied = Text("Studied", card, new Vector2(0f, 0f), new Vector2(0.75f, 0f), 19f, Muted);
        _studied.rectTransform.offsetMin = new Vector2(60f, 22f);
        _studied.rectTransform.offsetMax = new Vector2(0f, 54f);

        _progress = Text("Progress", card, new Vector2(0.7f, 0f), new Vector2(1f, 0f), 19f, Muted);
        _progress.rectTransform.offsetMin = new Vector2(0f, 22f);
        _progress.rectTransform.offsetMax = new Vector2(-32f, 54f);
        _progress.alignment = TextAlignmentOptions.MidlineRight;

        var glow = BrainLabLook.Emissive(BrainLabLook.TealLight, BrainLabLook.TealLight * 1.4f);
        _leader = new GameObject("Leader").AddComponent<LineRenderer>();
        _leader.transform.SetParent(transform.parent, false);
        _leader.positionCount = 3;
        _leader.useWorldSpace = true;
        _leader.widthMultiplier = 0.0032f;
        _leader.numCapVertices = 2;
        _leader.numCornerVertices = 2;
        _leader.sharedMaterial = glow;
        _leader.shadowCastingMode = ShadowCastingMode.Off;
        _leader.receiveShadows = false;
        _leader.enabled = false;

        var dot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        dot.name = "LeaderDot";
        Destroy(dot.GetComponent<Collider>());
        dot.transform.localScale = Vector3.one * 0.014f;
        dot.GetComponent<MeshRenderer>().sharedMaterial = glow;
        dot.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        dot.SetActive(false);
        _dot = dot.transform;
    }

    void OnDestroy()
    {
        if (_leader != null)
            Destroy(_leader.gameObject);
        if (_dot != null)
            Destroy(_dot.gameObject);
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

    static RectTransform Rounded(string name, Transform parent, Vector2 min, Vector2 max, Color color)
    {
        var rect = Child(name, parent, min, max);
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = BrainLabUiStyle.Rounded;
        image.type = Image.Type.Sliced;
        image.color = color;
        image.raycastTarget = false;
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
        text.richText = true;
        return text;
    }
}
