using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Darkens the learner's view and brings it back: every move between the hub and the laboratory goes through
/// a short fade instead of a jump cut, and the view also darkens while the head is inside a wall.
/// The overlay is a hemisphere in front of the eyes drawn over everything with the stereo-safe
/// tunnelling vignette shader of XR Interaction Toolkit, so it works the same in a headset and on a monitor.
/// </summary>
public sealed class BrainLabFade : MonoBehaviour
{
    public const float OutSeconds = 0.3f;
    public const float InSeconds = 0.45f;

    static readonly int ApertureId = Shader.PropertyToID("_ApertureSize");
    static readonly int FeatherId = Shader.PropertyToID("_FeatheringEffect");
    static readonly int ColorId = Shader.PropertyToID("_VignetteColor");
    static readonly int BlendId = Shader.PropertyToID("_VignetteColorBlend");
    static readonly Color Dark = new(0.02f, 0.03f, 0.04f, 1f);

    static BrainLabFade _instance;

    MeshRenderer _overlay;
    Camera _overlayCamera;
    MaterialPropertyBlock _block;
    float _sceneAlpha;
    float _wallAlpha;

    /// <summary>A scene switch has started and the new scene is not shown yet.</summary>
    public static bool IsSwitching { get; private set; }

    /// <summary>How dark the view is now (0 = clear, 1 = black).</summary>
    public static float Alpha => _instance != null ? Mathf.Max(_instance._sceneAlpha, _instance._wallAlpha) : 0f;

    static BrainLabFade Instance
    {
        get
        {
            if (_instance == null)
            {
                var go = new GameObject("BrainLabFade");
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<BrainLabFade>();
            }
            return _instance;
        }
    }

    /// <summary>Fades out, loads the scene and fades in once the learner stands at the new start point.</summary>
    public static void LoadScene(string scene)
    {
        if (!Application.isPlaying)
        {
            SceneManager.LoadScene(scene);
            return;
        }
        if (IsSwitching)
            return;
        Instance.StartCoroutine(Instance.Switch(scene));
    }

    /// <summary>Darkness while the head is inside a wall (0 = none).</summary>
    public static void SetWallDarkness(float alpha)
    {
        if (alpha <= 0f && _instance == null)
            return;
        Instance._wallAlpha = Mathf.Clamp01(alpha);
    }

    IEnumerator Switch(string scene)
    {
        IsSwitching = true;
        for (var t = _sceneAlpha; t < 1f; t += Time.unscaledDeltaTime / OutSeconds)
        {
            _sceneAlpha = t;
            yield return null;
        }
        _sceneAlpha = 1f;
        yield return null;

        var loading = SceneManager.LoadSceneAsync(scene);
        while (loading != null && !loading.isDone)
            yield return null;

        // The scene flow puts the learner at the start point during the first frames after loading.
        for (var i = 0; i < 4; i++)
            yield return null;
        IsSwitching = false;

        for (var t = 1f; t > 0f; t -= Time.unscaledDeltaTime / InSeconds)
        {
            _sceneAlpha = t;
            yield return null;
        }
        _sceneAlpha = 0f;
    }

    void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;

    void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

    // The new camera gets the overlay in the frame it appears, so the new scene never flashes before the fade-in.
    void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Refresh();

    void LateUpdate() => Refresh();

    void Refresh()
    {
        var alpha = Mathf.Max(_sceneAlpha, _wallAlpha);
        if (alpha <= 0.001f)
        {
            if (_overlay != null)
                _overlay.enabled = false;
            return;
        }

        if (!EnsureOverlay())
            return;

        _overlay.enabled = true;
        var color = new Color(Dark.r, Dark.g, Dark.b, alpha);
        _block.SetFloat(ApertureId, 0f);
        _block.SetFloat(FeatherId, 0f);
        _block.SetColor(ColorId, color);
        _block.SetColor(BlendId, color);
        _overlay.SetPropertyBlock(_block);
    }

    bool EnsureOverlay()
    {
        var camera = Camera.main;
        if (camera == null)
            return false;
        if (_overlay != null && _overlayCamera == camera)
            return true;

        var source = Resources.Load<GameObject>("BrainLabMovementVignette");
        var mesh = source != null ? source.GetComponentInChildren<MeshFilter>(true)?.sharedMesh : null;
        var material = source != null ? source.GetComponentInChildren<MeshRenderer>(true)?.sharedMaterial : null;
        if (mesh == null || material == null)
            return false;

        var go = new GameObject("BrainLabFadeOverlay", typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(camera.transform, false);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        _overlay = go.GetComponent<MeshRenderer>();
        _overlay.sharedMaterial = material;
        _overlay.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        _overlay.receiveShadows = false;
        // Drawn after the movement vignette and every world-space panel.
        _overlay.sortingOrder = 1000;
        _block ??= new MaterialPropertyBlock();
        _overlayCamera = camera;
        return true;
    }
}
