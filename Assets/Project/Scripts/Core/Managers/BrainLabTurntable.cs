using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Shows the brain larger and turns it slowly, like a 3D exhibit.
/// The turn pauses while a part is pointed at, held or flying back, so labels stay readable
/// and parts return to the right place. A button above "Вернуть все части" switches it on and off.
/// </summary>
public class BrainLabTurntable : MonoBehaviour
{
    public const float BrainScale = 1.5f;
    const float DegreesPerSecond = 14f;
    const float ResumeDelay = 1.5f;
    const string Key = "BrainAnatomy.TurntableOn";

    BrainModelManager _manager;
    TextMeshProUGUI _buttonLabel;
    Transform _returnButton;
    Transform _toggleButton;
    float _idle;

    public static bool Spinning
    {
        get => PlayerPrefs.GetInt(Key, 1) == 1;
        set
        {
            PlayerPrefs.SetInt(Key, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    public static BrainLabTurntable Create(Transform brainRoot, BrainModelManager manager)
    {
        if (brainRoot == null || brainRoot.GetComponentInParent<BrainLabTurntable>() != null)
            return null;

        var renderers = brainRoot.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
            return null;
        var bounds = renderers[0].bounds;
        foreach (var r in renderers)
            bounds.Encapsulate(r.bounds);

        // Pivot at the bottom centre, so the bigger brain still stands on the pedestal and turns about its middle.
        var pivot = new GameObject("BrainTurntable");
        pivot.transform.position = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        pivot.transform.SetParent(brainRoot.parent, true);
        brainRoot.SetParent(pivot.transform, true);
        pivot.transform.localScale *= BrainScale;

        // Interpolation would keep each part at its own physics pose and tear the brain apart while it turns.
        foreach (var body in brainRoot.GetComponentsInChildren<Rigidbody>())
            body.interpolation = RigidbodyInterpolation.None;

        var turntable = pivot.AddComponent<BrainLabTurntable>();
        turntable._manager = manager;
        turntable.AddToggleButton();
        return turntable;
    }

    void Update()
    {
        if (_manager != null && _manager.IsBusy)
        {
            _idle = 0f;
            return;
        }

        _idle += Time.deltaTime;
        if (Spinning && _idle > ResumeDelay)
            transform.Rotate(Vector3.up, DegreesPerSecond * Time.deltaTime, Space.World);
    }

    void AddToggleButton()
    {
        var source = FindAnyObjectByType<BrainLabReturnAllButton>();
        if (source == null)
            return;

        // Copy the "return all" button while it is inactive, so its own script never wires the copy.
        var wasActive = source.gameObject.activeSelf;
        source.gameObject.SetActive(false);
        var copy = Instantiate(source.gameObject, source.transform.parent);
        source.gameObject.SetActive(wasActive);

        copy.name = "TurntableButton";
        DestroyImmediate(copy.GetComponent<BrainLabReturnAllButton>());
        _returnButton = source.transform;
        _toggleButton = copy.transform;
        FollowReturnButton();

        _buttonLabel = copy.GetComponentInChildren<TextMeshProUGUI>(true);
        var button = copy.GetComponent<Button>();
        if (button != null)
            button.onClick.AddListener(Toggle);
        copy.SetActive(true);
        RefreshLabel();
    }

    // The scene set-up may still move the "return all" button; keep ours right above it (below it would sink into the pedestal).
    void LateUpdate() => FollowReturnButton();

    void FollowReturnButton()
    {
        if (_returnButton == null || _toggleButton == null)
            return;
        var rect = ((RectTransform)_returnButton).rect;
        var scale = _returnButton.lossyScale.y;
        // Up and a little to the side, away from the (bigger) brain.
        var offset = _returnButton.up * rect.height * scale * 1.4f + _returnButton.right * rect.width * scale * 0.25f;
        _toggleButton.SetPositionAndRotation(_returnButton.position + offset, _returnButton.rotation);
    }

    public void Toggle()
    {
        Spinning = !Spinning;
        _idle = ResumeDelay;
        BrainLabAudio.PlayAt(BrainLabSound.Hover, transform.position, 0.6f);
        RefreshLabel();
    }

    void RefreshLabel()
    {
        if (_buttonLabel != null)
            _buttonLabel.text = Spinning ? "Остановить вращение" : "Вращать мозг";
    }
}
