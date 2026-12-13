using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Free-standing panels as kiosks: a floor base and a steel post under the panel, and the panel slowly
/// turns to face the learner, so its front is always readable and nobody walks into its blank back.
/// Also adds the "Цвет модели" button to the model-controls stand.
/// </summary>
public sealed class BrainLabStand : MonoBehaviour
{
    const float TurnSpeed = 3.5f;
    const float MaxDistance = 9f;

    /// <summary>Puts a post under the panel and makes the turning part (the panel or its anchor) follow the learner.</summary>
    public static void Make(Transform turning, Transform panel, bool follow = true)
    {
        if (turning == null || panel == null || panel.Find("StandPost") != null)
            return;

        var bottom = LowestPoint(panel);
        var foot = new Vector3(turning.position.x, 0f, turning.position.z);
        var steel = BrainLabLook.Lit(BrainLabLook.Steel, 0.6f, 0.7f);
        var graphite = BrainLabLook.Lit(BrainLabLook.Graphite, 0.55f, 0.2f);

        var postHeight = Mathf.Max(0.05f, bottom - 0.02f);
        // Stand pieces belong to the panel, so they hide with it (the challenge menu hides during a task).
        Piece(panel, "StandPost", foot + Vector3.up * postHeight * 0.5f, new Vector3(0.05f, postHeight * 0.5f, 0.05f), steel);
        Piece(panel, "StandBase", foot + Vector3.up * 0.012f, new Vector3(0.42f, 0.012f, 0.42f), graphite);
        Piece(panel, "StandBaseRing", foot + Vector3.up * 0.026f, new Vector3(0.3f, 0.004f, 0.3f),
            BrainLabLook.Emissive(BrainLabLook.TealLight, BrainLabLook.TealLight * 0.7f));

        if (follow && turning.GetComponent<BrainLabStand>() == null)
            turning.gameObject.AddComponent<BrainLabStand>();
    }

    static void Piece(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
    {
        var piece = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        piece.name = name;
        Destroy(piece.GetComponent<Collider>());
        piece.transform.position = position;
        piece.transform.localScale = scale;
        piece.transform.SetParent(parent, true);
        piece.GetComponent<MeshRenderer>().sharedMaterial = material;
    }

    static float LowestPoint(Transform panel)
    {
        var lowest = float.MaxValue;
        var corners = new Vector3[4];
        foreach (var rect in panel.GetComponentsInChildren<RectTransform>(true))
        {
            if (rect.GetComponent<Canvas>() == null)
                continue;
            rect.GetWorldCorners(corners);
            foreach (var c in corners)
                lowest = Mathf.Min(lowest, c.y);
        }
        return lowest == float.MaxValue ? panel.position.y : lowest;
    }

    void LateUpdate()
    {
        var camera = Camera.main;
        if (camera == null)
            return;
        var toEye = camera.transform.position - transform.position;
        toEye.y = 0f;
        var distance = toEye.magnitude;
        if (distance < 0.25f || distance > MaxDistance)
            return;
        var target = Quaternion.LookRotation(-toEye / distance, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, target, 1f - Mathf.Exp(-TurnSpeed * Time.deltaTime));
    }

    /// <summary>Copies the "Вернуть все части" button into a colour scheme button just below it.</summary>
    public static GameObject AddColorButton(BrainModelManager manager)
    {
        var source = FindAnyObjectByType<BrainLabReturnAllButton>(FindObjectsInactive.Include);
        if (source == null || GameObject.Find("ColorSchemeButton") != null)
            return null;

        // Copy while the source is inactive, so its own script never wires the copy.
        var wasActive = source.gameObject.activeSelf;
        source.gameObject.SetActive(false);
        var copy = Instantiate(source.gameObject, source.transform.parent);
        source.gameObject.SetActive(wasActive);
        copy.name = "ColorSchemeButton";
        DestroyImmediate(copy.GetComponent<BrainLabReturnAllButton>());

        var rect = (RectTransform)source.transform;
        var height = rect.rect.height * rect.lossyScale.y;
        copy.transform.SetPositionAndRotation(source.transform.position - source.transform.up * height * 1.35f, source.transform.rotation);

        var label = copy.GetComponentInChildren<TextMeshProUGUI>(true);
        void Refresh(BrainLabBrainColors.Scheme scheme)
        {
            if (label != null)
                label.text = "Цвет: " + BrainLabBrainColors.Title(scheme);
        }
        Refresh(BrainLabBrainColors.Current);
        BrainLabBrainColors.Changed += Refresh;
        copy.AddComponent<Unsubscribe>().Action = () => BrainLabBrainColors.Changed -= Refresh;

        var button = copy.GetComponent<Button>();
        if (button != null)
            button.onClick.AddListener(() => BrainLabBrainColors.Next(manager));
        copy.SetActive(true);
        return copy;
    }

    sealed class Unsubscribe : MonoBehaviour
    {
        public System.Action Action;
        void OnDestroy() => Action?.Invoke();
    }
}
