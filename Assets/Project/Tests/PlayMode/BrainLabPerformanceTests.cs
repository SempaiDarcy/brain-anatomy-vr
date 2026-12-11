using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// Measures the lab scene with the optimizations switched off and on (same camera view, vsync off)
/// and writes the comparison to Logs/fps-benchmark.md. It fails only if the scene becomes unplayable.
/// </summary>
public class BrainLabPerformanceTests
{
    const string OptimizationKey = "BrainAnatomy.OptimizationsEnabled";
    const int WarmupFrames = 60;
    const int MeasuredFrames = 400;

    struct Sample
    {
        public float averageFps;
        public float lowFps;
        public float averageMs;
        public int batches;
        public int setPassCalls;
        public int shadowCasters;
    }

    [UnityTest, Category("Performance")]
    public IEnumerator Lab_FpsBeforeAndAfterOptimization()
    {
        var hadKey = PlayerPrefs.HasKey(OptimizationKey);
        var savedValue = PlayerPrefs.GetInt(OptimizationKey, 1);
        var savedVSync = QualitySettings.vSyncCount;
        var savedTarget = Application.targetFrameRate;
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = -1;

        var results = new Dictionary<bool, Sample>();
        try
        {
            foreach (var optimized in new[] { false, true })
            {
                PlayerPrefs.SetInt(OptimizationKey, optimized ? 1 : 0);
                var sample = new Sample();
                yield return Measure(value => sample = value);
                results[optimized] = sample;
            }
        }
        finally
        {
            if (hadKey) PlayerPrefs.SetInt(OptimizationKey, savedValue);
            else PlayerPrefs.DeleteKey(OptimizationKey);
            QualitySettings.vSyncCount = savedVSync;
            Application.targetFrameRate = savedTarget;
        }

        var before = results[false];
        var after = results[true];
        var report = new StringBuilder()
            .AppendLine("# FPS benchmark: lab scene")
            .AppendLine()
            .AppendLine($"Machine: {SystemInfo.processorType}, {SystemInfo.graphicsDeviceName}, {SystemInfo.graphicsDeviceType}")
            .AppendLine($"Unity {Application.unityVersion}, vsync off, {MeasuredFrames} frames per mode after {WarmupFrames} warm-up frames, same camera view of the brain and the hall.")
            .AppendLine()
            .AppendLine("| | Without optimizations | With optimizations |")
            .AppendLine("|---|---|---|")
            .AppendLine($"| Average FPS | {before.averageFps:0.0} | {after.averageFps:0.0} |")
            .AppendLine($"| 1% low FPS | {before.lowFps:0.0} | {after.lowFps:0.0} |")
            .AppendLine($"| Frame time, ms | {before.averageMs:0.00} | {after.averageMs:0.00} |")
            .ToString();
        // Render counters are only recorded when the editor renders with a profiler-enabled device.
        if (before.batches >= 0 && after.batches >= 0)
            report += $"| Batches | {before.batches} | {after.batches} |\n" +
                      $"| SetPass calls | {Fmt(before.setPassCalls)} | {Fmt(after.setPassCalls)} |\n" +
                      $"| Shadow casters | {Fmt(before.shadowCasters)} | {Fmt(after.shadowCasters)} |\n";

        Directory.CreateDirectory("Logs");
        File.WriteAllText(Path.Combine("Logs", "fps-benchmark.md"), report);
        Debug.Log(report);

        Assert.Greater(before.averageFps, 20f, "Scene is unplayable without optimizations");
        Assert.Greater(after.averageFps, 20f, "Scene is unplayable with optimizations");
    }

    static string Fmt(int value) => value < 0 ? "n/a" : value.ToString();

    static IEnumerator Measure(System.Action<Sample> done)
    {
        SceneManager.LoadScene("BrainLab_Test");
        for (var i = 0; i < 10; i++)
            yield return null;

        // Open the door and look from the corridor at the brain, so both rooms are rendered.
        var door = Object.FindAnyObjectByType<BrainLabDoor>();
        if (door != null && !door.IsOpen)
            door.SetOpen(true);

        var camera = Camera.main;
        var rig = camera.transform.root;
        rig.position = new Vector3(0f, 0f, 3.6f);
        camera.transform.position = new Vector3(0f, 1.6f, 3.6f);
        camera.transform.LookAt(new Vector3(0f, 1.12f, 7.55f));

        for (var i = 0; i < WarmupFrames; i++)
            yield return null;

        var times = new List<float>(MeasuredFrames);
        var batchesSum = 0L;
        var setPassSum = 0L;
        var shadowsSum = 0L;
        using (var batchesRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count"))
        using (var setPassRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count"))
        using (var shadowsRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Shadow Casters Count"))
        {
            for (var i = 0; i < MeasuredFrames; i++)
            {
                yield return null;
                times.Add(Time.unscaledDeltaTime);
                batchesSum += batchesRecorder.LastValue;
                setPassSum += setPassRecorder.LastValue;
                shadowsSum += shadowsRecorder.LastValue;
            }
        }

        var batches = batchesSum > 0 ? (int)(batchesSum / MeasuredFrames) : -1;
        var setPass = setPassSum > 0 ? (int)(setPassSum / MeasuredFrames) : -1;
        var shadows = shadowsSum > 0 ? (int)(shadowsSum / MeasuredFrames) : -1;

        var average = times.Average();
        var slowest = times.OrderByDescending(t => t).Take(Mathf.Max(1, times.Count / 100)).Average();
        done(new Sample
        {
            averageFps = 1f / average,
            lowFps = 1f / slowest,
            averageMs = average * 1000f,
            batches = batches,
            setPassCalls = setPass,
            shadowCasters = shadows
        });
    }
}
