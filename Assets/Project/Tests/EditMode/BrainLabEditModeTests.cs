using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Fast checks that do not need Play Mode: name matching, saved progress, achievements,
/// required assets and build settings.
/// </summary>
public class BrainLabEditModeTests
{
    const string ModelPath = "Assets/Project/Models/blender-brain-opt.fbx";
    const string DatabasePath = "Assets/Project/Data/BrainStructureNameDatabase.asset";

    static readonly string[] PrefKeys =
    {
        "BrainAnatomy.Progress.v1",
        "BrainAnatomy.BestFivePartTimeSeconds"
    };

    readonly Dictionary<string, string> _savedStrings = new();
    readonly Dictionary<string, float> _savedFloats = new();
    readonly Dictionary<string, int> _savedAchievements = new();

    [SetUp]
    public void SavePlayerPrefs()
    {
        // The tests use the real PlayerPrefs; keep the learner's data and restore it afterwards.
        _savedStrings.Clear();
        _savedFloats.Clear();
        _savedAchievements.Clear();
        if (PlayerPrefs.HasKey(PrefKeys[0]))
            _savedStrings[PrefKeys[0]] = PlayerPrefs.GetString(PrefKeys[0]);
        if (PlayerPrefs.HasKey(PrefKeys[1]))
            _savedFloats[PrefKeys[1]] = PlayerPrefs.GetFloat(PrefKeys[1]);
        foreach (BrainLabAchievements.Id id in System.Enum.GetValues(typeof(BrainLabAchievements.Id)))
        {
            var key = "BrainAnatomy.Achievement." + id;
            if (PlayerPrefs.HasKey(key))
                _savedAchievements[key] = PlayerPrefs.GetInt(key);
        }

        BrainLabProgress.ResetAll();
        BrainLabAchievements.ResetAll();
        PlayerPrefs.DeleteKey(PrefKeys[1]);
    }

    [TearDown]
    public void RestorePlayerPrefs()
    {
        BrainLabProgress.ResetAll();
        BrainLabAchievements.ResetAll();
        PlayerPrefs.DeleteKey(PrefKeys[1]);
        foreach (var pair in _savedStrings)
            PlayerPrefs.SetString(pair.Key, pair.Value);
        foreach (var pair in _savedFloats)
            PlayerPrefs.SetFloat(pair.Key, pair.Value);
        foreach (var pair in _savedAchievements)
            PlayerPrefs.SetInt(pair.Key, pair.Value);
        PlayerPrefs.Save();
        BrainLabProgress.ResetCache();
    }

    // ---------- structure names ----------

    [TestCase("Frontal Lobe.L", "Frontal Lobe")]
    [TestCase("Frontal Lobe.CR", "Frontal Lobe")]
    [TestCase("Left Cerebellum.M", "Cerebellum")]
    [TestCase("Right Brain Stem.M", "Brain Stem")]
    [TestCase("Ventricle.M2", "Ventricle")]
    [TestCase("Thalamus", "Thalamus")]
    public void StructureKey_GroupsSidesAndHalves(string meshName, string expected)
    {
        Assert.AreEqual(expected, BrainLabProgress.StructureKey(meshName));
    }

    [TestCase("Cerebellum.CL", "Cerebellum", true)]
    [TestCase("Left Cerebellum.M", "Cerebellum", true)]
    [TestCase("Right Cerebellum.M", "Cerebellum", true)]
    [TestCase("Temporal Lobe.R", "Temporal Lobe", true)]
    [TestCase("Temporal Lobe.R", "Frontal Lobe", false)]
    [TestCase("Brain Stem.CL", "Cerebellum", false)]
    public void FindTask_MatchesWholeStructure(string meshName, string stepBase, bool expected)
    {
        Assert.AreEqual(expected, BrainLabFindTask.Matches(meshName, stepBase));
    }

    [Test]
    public void Model_ContainsEveryTaskStructure()
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        Assert.IsNotNull(model, "Brain model is missing");

        var meshNames = model.GetComponentsInChildren<MeshFilter>(true).Select(filter => filter.name).ToList();
        Assert.Greater(meshNames.Count, 50, "The brain model should be split into many structures");

        foreach (var structure in new[] { "Frontal Lobe", "Parietal Lobe", "Temporal Lobe", "Occipital Lobe", "Cerebellum" })
            Assert.IsTrue(meshNames.Any(name => BrainLabFindTask.Matches(name, structure)), structure + " is not in the model");
    }

    [Test]
    public void NameDatabase_HasRussianNameForEveryMesh()
    {
        var database = AssetDatabase.LoadAssetAtPath<BrainStructureNameDatabase>(DatabasePath);
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        Assert.IsNotNull(database);
        Assert.IsNotNull(model);

        foreach (var filter in model.GetComponentsInChildren<MeshFilter>(true))
        {
            var name = database.GetDisplayName(filter.name);
            Assert.IsFalse(string.IsNullOrWhiteSpace(name), filter.name + " has no display name");
            StringAssert.DoesNotContain("[проверить]", name, filter.name + " is still marked for review");
        }
    }

    // ---------- progress, best time, achievements ----------

    [Test]
    public void Progress_CountsEachStructureOnce()
    {
        BrainLabProgress.SetTotalStructures(3);
        Assert.IsTrue(BrainLabProgress.MarkStudied("Frontal Lobe.L"));
        Assert.IsFalse(BrainLabProgress.MarkStudied("Frontal Lobe.R"), "The other half is the same structure");
        Assert.IsTrue(BrainLabProgress.MarkStudied("Left Cerebellum.M"));
        Assert.AreEqual(2, BrainLabProgress.StudiedCount);
        StringAssert.Contains("2 из 3", BrainLabProgress.SummaryText());
    }

    [Test]
    public void Progress_SurvivesReload()
    {
        BrainLabProgress.MarkStudied("Thalamus.L");
        BrainLabProgress.RecordCompletion(timed: false, mistakes: 1);
        BrainLabProgress.ResetCache();
        Assert.AreEqual(1, BrainLabProgress.StudiedCount);
        Assert.AreEqual(1, BrainLabProgress.GuidedCompleted);
    }

    [Test]
    public void BestTime_KeepsOnlyFasterResults()
    {
        BrainLabBestTime.Record(42f);
        BrainLabBestTime.Record(50f);
        Assert.AreEqual(42f, BrainLabBestTime.Seconds, 0.001f);
        BrainLabBestTime.Record(30.5f);
        Assert.AreEqual(30.5f, BrainLabBestTime.Seconds, 0.001f);
        BrainLabBestTime.Record(float.NaN);
        Assert.AreEqual(30.5f, BrainLabBestTime.Seconds, 0.001f);
        StringAssert.Contains("00:30.5", BrainLabBestTime.DisplayText());
    }

    [Test]
    public void Achievements_UnlockFromActivity()
    {
        Assert.AreEqual(0, BrainLabAchievements.UnlockedCount);
        BrainLabProgress.SetTotalStructures(40);
        BrainLabProgress.MarkStudied("Amygdala.L");
        Assert.IsTrue(BrainLabAchievements.IsUnlocked(BrainLabAchievements.Id.FirstTouch));

        BrainLabAchievements.OnChallengeCompleted(timed: true, mistakes: 0, seconds: 45f, guidedTotal: 1, speedTotal: 1);
        Assert.IsTrue(BrainLabAchievements.IsUnlocked(BrainLabAchievements.Id.Flawless));
        Assert.IsTrue(BrainLabAchievements.IsUnlocked(BrainLabAchievements.Id.Sprinter));
        Assert.IsTrue(BrainLabAchievements.IsUnlocked(BrainLabAchievements.Id.Expert));
        Assert.IsFalse(BrainLabAchievements.IsUnlocked(BrainLabAchievements.Id.Anatomist));
        StringAssert.Contains("4/7", BrainLabAchievements.ListText());
    }

    // ---------- assets and project settings ----------

    [TestCase("music_ambient_loop")]
    [TestCase("hum_brain_loop")]
    [TestCase("sfx_hover")]
    [TestCase("sfx_grab")]
    [TestCase("sfx_release")]
    [TestCase("sfx_click")]
    [TestCase("sfx_correct")]
    [TestCase("sfx_wrong")]
    [TestCase("sfx_complete")]
    [TestCase("sfx_door")]
    [TestCase("sfx_portal")]
    [TestCase("sfx_zone")]
    public void AudioClip_IsAvailable(string clip)
    {
        Assert.IsNotNull(Resources.Load<AudioClip>("BrainLabAudio/" + clip));
    }

    [TestCase("GlowCyan")]
    [TestCase("GlowViolet")]
    [TestCase("GlowAmber")]
    [TestCase("GlowSoft")]
    public void GlowMaterial_IsAvailable(string material)
    {
        var loaded = Resources.Load<Material>("BrainLabMaterials/" + material);
        Assert.IsNotNull(loaded);
        Assert.IsTrue(loaded.IsKeywordEnabled("_EMISSION"), material + " should glow");
    }

    [Test]
    public void BuildSettings_StartWithHubThenLab()
    {
        var scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
        Assert.GreaterOrEqual(scenes.Length, 2);
        Assert.AreEqual("Assets/Project/Scenes/BrainLab_Hub.unity", scenes[0]);
        Assert.AreEqual("Assets/Project/Scenes/BrainLab_Test.unity", scenes[1]);
    }

    [Test]
    public void ProjectVersion_IsPinned()
    {
        Assert.AreEqual("6000.6.6f1", Application.unityVersion, "Open the project with Unity 6000.6.6f1");
    }
}
