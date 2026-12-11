using System;
using System.Globalization;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

/// <summary>
/// World-space FPS board for the optimisation task: shows the current and average FPS,
/// keeps the best measured average for each optimisation mode and writes every
/// 10-second sample to fps_log.csv in Application.persistentDataPath.
/// The button switches the optimisations on/off and restarts the scene.
/// </summary>
public sealed class BrainLabPerformanceBoard : MonoBehaviour
{
    const float SampleSeconds = 10f;
    const string AverageKeyPrefix = "BrainAnatomy.FpsAverage.";

    TextMeshProUGUI _text;
    float _windowTime;
    int _windowFrames;
    float _worstFrame;
    float _sessionTime;
    int _sessionFrames;
    float _displayTimer;
    float _currentFps;

    public static string LogPath => Path.Combine(Application.persistentDataPath, "fps_log.csv");

    public static void Create(Vector3 position, Vector3 viewer)
    {
        var board = new GameObject("PerformanceBoard", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster), typeof(TrackedDeviceGraphicRaycaster), typeof(Image));
        var rect = board.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(560f, 330f);
        rect.localScale = Vector3.one * 0.0014f;
        rect.position = position;
        var toEye = viewer - position;
        toEye.y = 0f;
        if (toEye.sqrMagnitude > 0.001f)
            rect.rotation = Quaternion.LookRotation(-toEye.normalized, Vector3.up);

        var canvas = board.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = Camera.main;
        board.GetComponent<Image>().color = new Color(0.05f, 0.09f, 0.16f, 0.94f);

        var font = FindFirstObjectByType<TextMeshProUGUI>()?.font;

        var label = new GameObject("FpsText", typeof(RectTransform), typeof(TextMeshProUGUI));
        label.transform.SetParent(board.transform, false);
        var labelRect = label.GetComponent<RectTransform>();
        labelRect.anchorMin = new Vector2(0.06f, 0.33f);
        labelRect.anchorMax = new Vector2(0.94f, 0.95f);
        labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
        var text = label.GetComponent<TextMeshProUGUI>();
        if (font != null)
            text.font = font;
        text.fontSize = 27f;
        text.color = new Color(0.88f, 0.94f, 1f);
        text.alignment = TextAlignmentOptions.TopLeft;
        text.raycastTarget = false;

        var buttonObject = new GameObject("ToggleOptimizations", typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(board.transform, false);
        var buttonRect = buttonObject.GetComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(0.08f, 0.06f);
        buttonRect.anchorMax = new Vector2(0.92f, 0.27f);
        buttonRect.offsetMin = buttonRect.offsetMax = Vector2.zero;
        buttonObject.GetComponent<Image>().color = BrainLabOptimizer.Enabled ? new Color(0.13f, 0.45f, 0.4f) : new Color(0.55f, 0.3f, 0.16f);
        buttonObject.GetComponent<Button>().onClick.AddListener(BrainLabOptimizer.ToggleAndReload);

        var caption = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        caption.transform.SetParent(buttonObject.transform, false);
        var captionRect = caption.GetComponent<RectTransform>();
        captionRect.anchorMin = Vector2.zero;
        captionRect.anchorMax = Vector2.one;
        captionRect.offsetMin = captionRect.offsetMax = Vector2.zero;
        var captionText = caption.GetComponent<TextMeshProUGUI>();
        if (font != null)
            captionText.font = font;
        captionText.text = BrainLabOptimizer.Enabled ? "ВЫКЛЮЧИТЬ ОПТИМИЗАЦИЮ" : "ВКЛЮЧИТЬ ОПТИМИЗАЦИЮ";
        captionText.fontSize = 24f;
        captionText.alignment = TextAlignmentOptions.Center;
        captionText.color = Color.white;

        var component = board.AddComponent<BrainLabPerformanceBoard>();
        component._text = text;
    }

    void Update()
    {
        var dt = Time.unscaledDeltaTime;
        if (dt <= 0f)
            return;

        _windowTime += dt;
        _windowFrames++;
        _worstFrame = Mathf.Max(_worstFrame, dt);
        _sessionTime += dt;
        _sessionFrames++;
        _currentFps = Mathf.Lerp(_currentFps <= 0f ? 1f / dt : _currentFps, 1f / dt, 0.1f);

        if (_windowTime >= SampleSeconds)
            FlushSample();

        _displayTimer -= dt;
        if (_displayTimer <= 0f)
        {
            _displayTimer = 0.5f;
            Refresh();
        }
    }

    void FlushSample()
    {
        var average = _windowFrames / _windowTime;
        var minimum = 1f / Mathf.Max(_worstFrame, 0.0001f);
        var mode = BrainLabOptimizer.Enabled ? "on" : "off";

        // Skip the first sample after loading: it contains scene start-up hitches.
        if (_sessionTime > SampleSeconds * 1.5f)
        {
            PlayerPrefs.SetFloat(AverageKeyPrefix + mode, average);
            PlayerPrefs.Save();
            try
            {
                var newFile = !File.Exists(LogPath);
                using var writer = new StreamWriter(LogPath, append: true);
                if (newFile)
                    writer.WriteLine("time,scene,optimizations,avg_fps,min_fps,platform");
                writer.WriteLine(string.Join(",",
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
                    SceneManager.GetActiveScene().name,
                    mode,
                    average.ToString("F1", CultureInfo.InvariantCulture),
                    minimum.ToString("F1", CultureInfo.InvariantCulture),
                    Application.platform));
            }
            catch (IOException exception)
            {
                Debug.LogWarning("FPS log could not be written: " + exception.Message);
            }
        }

        _windowTime = 0f;
        _windowFrames = 0;
        _worstFrame = 0f;
    }

    void Refresh()
    {
        if (_text == null)
            return;

        var session = _sessionTime > 0f ? _sessionFrames / _sessionTime : 0f;
        _text.text =
            "<b>ПРОИЗВОДИТЕЛЬНОСТЬ</b>\n" +
            $"Оптимизация: <b>{BrainLabOptimizer.ModeName}</b>\n" +
            $"FPS сейчас: {_currentFps:F0}   среднее: {session:F1}\n" +
            $"Замер с оптимизацией: {Stored("on")}\n" +
            $"Замер без оптимизации: {Stored("off")}";
    }

    static string Stored(string mode) =>
        PlayerPrefs.HasKey(AverageKeyPrefix + mode) ? PlayerPrefs.GetFloat(AverageKeyPrefix + mode).ToString("F1") + " FPS" : "нет данных";
}
