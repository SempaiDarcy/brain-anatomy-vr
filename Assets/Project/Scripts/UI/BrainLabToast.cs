using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Short world-space notification that appears in front of the learner, stays still in the world
/// (no head-locked UI, which is uncomfortable in VR) and fades out.
/// </summary>
public sealed class BrainLabToast : MonoBehaviour
{
    const float Distance = 1.6f;
    const float VisibleSeconds = 3.2f;
    const float FadeSeconds = 0.6f;

    static BrainLabToast _current;

    CanvasGroup _group;

    public static void Show(string title, string body)
    {
        var camera = Camera.main;
        if (camera == null || !Application.isPlaying)
            return;

        if (_current != null)
            Destroy(_current.gameObject);

        var forward = camera.transform.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.001f)
            forward = Vector3.forward;
        forward.Normalize();

        var go = new GameObject("BrainLabToast", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup), typeof(Image));
        var rect = go.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(720f, 210f);
        rect.localScale = Vector3.one * 0.0014f;
        rect.position = camera.transform.position + forward * Distance + Vector3.down * 0.12f;
        rect.rotation = Quaternion.LookRotation(forward, Vector3.up);

        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = camera;
        canvas.sortingOrder = 50;
        go.GetComponent<Image>().color = new Color(0.97f, 0.98f, 0.98f, 0.97f);
        go.GetComponent<Image>().raycastTarget = false;

        var accent = new GameObject("Accent", typeof(RectTransform), typeof(Image));
        accent.transform.SetParent(go.transform, false);
        var accentRect = accent.GetComponent<RectTransform>();
        accentRect.anchorMin = new Vector2(0f, 0f);
        accentRect.anchorMax = new Vector2(0.012f, 1f);
        accentRect.offsetMin = accentRect.offsetMax = Vector2.zero;
        accent.GetComponent<Image>().color = BrainLabLook.Teal;
        accent.GetComponent<Image>().raycastTarget = false;

        var font = BrainLabUiStyle.Font != null ? BrainLabUiStyle.Font : FindAnyObjectByType<TextMeshProUGUI>()?.font;
        CreateText(go.transform, "Title", title, 44f, FontStyles.Bold, BrainLabLook.Teal, new Vector2(0.05f, 0.52f), new Vector2(0.97f, 0.94f), font);
        CreateText(go.transform, "Body", body, 30f, FontStyles.Normal, BrainLabLook.TextDark, new Vector2(0.05f, 0.08f), new Vector2(0.97f, 0.52f), font);

        _current = go.AddComponent<BrainLabToast>();
    }

    static void CreateText(Transform parent, string name, string value, float size, FontStyles style, Color color, Vector2 min, Vector2 max, TMP_FontAsset font)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var text = go.GetComponent<TextMeshProUGUI>();
        if (font != null)
            text.font = font;
        text.text = value;
        text.fontSize = size;
        text.fontStyle = style;
        text.color = color;
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.raycastTarget = false;
    }

    void Awake() => _group = GetComponent<CanvasGroup>();

    IEnumerator Start()
    {
        _group.alpha = 0f;
        for (var t = 0f; t < 1f; t += Time.deltaTime / 0.25f)
        {
            _group.alpha = t;
            yield return null;
        }

        _group.alpha = 1f;
        yield return new WaitForSeconds(VisibleSeconds);

        for (var t = 1f; t > 0f; t -= Time.deltaTime / FadeSeconds)
        {
            _group.alpha = t;
            yield return null;
        }

        Destroy(gameObject);
    }

    void OnDestroy()
    {
        if (_current == this)
            _current = null;
    }
}
