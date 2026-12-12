using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// Renders both scenes from fixed viewpoints into Logs/screens/*.png, for reviewing the look without a headset.
/// Explicit: runs only when asked for (tools\unity-batch.ps1 -Mode screens).
/// </summary>
[Explicit, Category("Screenshots")]
public class BrainLabScreenshotTests
{
    const int Width = 1600;
    const int Height = 900;
    const string SchemeKey = "BrainAnatomy.ColorScheme";
    int _savedScheme;

    // Shots start from a fresh learner and leave no progress behind for the next run or for the editor.
    [UnitySetUp]
    public IEnumerator SetUp()
    {
        _savedScheme = PlayerPrefs.GetInt(SchemeKey, -1);
        PlayerPrefs.DeleteKey(SchemeKey);
        BrainLabProgress.ResetAll();
        BrainLabAchievements.ResetAll();
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        BrainLabProgress.ResetAll();
        BrainLabAchievements.ResetAll();
        if (_savedScheme >= 0)
            PlayerPrefs.SetInt(SchemeKey, _savedScheme);
        else
            PlayerPrefs.DeleteKey(SchemeKey);
        yield return null;
    }

    [UnityTest]
    public IEnumerator Capture_Hub()
    {
        SceneManager.LoadScene("BrainLab_Hub");
        yield return Settle(20);
        yield return Shot("hub_start", new Vector3(0f, 1.6f, -6.3f), new Vector3(0f, 1.4f, -2f));
        yield return Shot("hub_portal", new Vector3(-1.0f, 1.6f, -4.9f), new Vector3(-1.65f, 1.3f, -2.13f));
        yield return Shot("hub_left_wall", new Vector3(0.8f, 1.6f, -4.4f), new Vector3(-2.5f, 1.5f, -5.2f));
        yield return Shot("hub_back", new Vector3(0f, 1.6f, -3.2f), new Vector3(0f, 1.2f, -7f));
        yield return Shot("hub_menu_from_behind", new Vector3(0.3f, 1.6f, -2.6f), new Vector3(0f, 1.5f, -4.15f));
        yield return Shot("hub_board", new Vector3(0.2f, 1.6f, -5.2f), new Vector3(1.8f, 1.5f, -3.8f), 2.5f);
    }

    [UnityTest]
    public IEnumerator Capture_Lab()
    {
        SceneManager.LoadScene("BrainLab_Test");
        yield return Settle(20);
        yield return Shot("lab_corridor", new Vector3(0f, 1.6f, -1.6f), new Vector3(0f, 1.5f, 5.4f));
        yield return Shot("lab_exit_doorway", new Vector3(0.2f, 1.6f, 0.6f), new Vector3(0f, 1.3f, -1.9f));

        yield return Shot("lab_door_handle", new Vector3(0.35f, 1.35f, 4.55f), new Vector3(0.67f, 1.02f, 5.33f));

        var door = Object.FindAnyObjectByType<BrainLabDoor>();
        if (door != null)
            door.SetOpen(true);
        yield return new WaitForSeconds(7.5f);

        yield return Shot("lab_door_open", new Vector3(0.4f, 1.6f, 3.4f), new Vector3(-0.3f, 1.3f, 6.6f));
        yield return Shot("lab_hall_entrance", new Vector3(0f, 1.6f, 5.0f), new Vector3(0f, 1.3f, 12f), 2.5f);
        yield return Shot("lab_brain", new Vector3(0.35f, 1.55f, 7.35f), new Vector3(0f, 1.15f, 8.4f), 2.5f);
        yield return Shot("lab_showcase", new Vector3(0.9f, 1.6f, 9.2f), new Vector3(0f, 1.4f, 11.75f), 1f);
        var manager = Object.FindAnyObjectByType<BrainModelManager>();

        // The info card beside the training brain, as when the ray points at the temporal lobe.
        var temporal = manager.Parts.First(p => p.TechnicalName == "Temporal Lobe.L");
        manager.SetHighlightedPart(temporal);
        manager.ShowLabelFor(temporal);
        yield return Shot("lab_card", new Vector3(0.45f, 1.6f, 7.0f), new Vector3(-0.1f, 1.25f, 8.4f), 1f);
        manager.ClearHighlight();
        manager.HideLabel();

        // The same on the showcase: it stops turning and shows its own card.
        var hover = BrainLabShowcaseHover.Current;
        if (hover != null)
        {
            hover.Pin(hover.GetComponentsInChildren<MeshRenderer>().First(r => r.name == "Temporal Lobe.R"));
            yield return Shot("lab_showcase_card", new Vector3(0.5f, 1.6f, 8.6f), new Vector3(-0.5f, 1.6f, 11.6f), 1f);
            hover.Pin(null);
        }

        // A lobe taken out and turned round: its inner side is solid tissue, not a hollow shell.
        var frontal = manager.Parts.First(p => p.TechnicalName == "Frontal Lobe.L");
        var held = frontal.transform;
        var home = (held.parent, held.localPosition, held.localRotation);
        var eye = new Vector3(0.9f, 1.55f, 7.6f);
        held.SetParent(null, true);
        var spot = eye + new Vector3(-0.3f, -0.12f, 0.42f);
        for (var turn = 0; turn < 4; turn++)
        {
            held.Rotate(Vector3.up, 90f, Space.World);
            held.position += spot - frontal.GetComponent<Renderer>().bounds.center;
            yield return Shot("lab_part_inside_" + turn * 90, eye, spot);
        }
        // The same view without the inner side, for comparison.
        foreach (var inside in frontal.GetComponentsInChildren<MeshRenderer>().Where(r => r.name == BrainLabSolidParts.InsideName))
            inside.enabled = false;
        yield return Shot("lab_part_inside_off", eye, spot);
        foreach (var inside in frontal.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name == BrainLabSolidParts.InsideName))
            inside.enabled = true;
        held.SetParent(home.parent, false);
        held.localPosition = home.localPosition;
        held.localRotation = home.localRotation;

        yield return Shot("lab_board", new Vector3(1.9f, 1.65f, 7.3f), new Vector3(3.5f, 1.68f, 7.3f), 1f);

        // The stand with the ten tests, and a deep question: what covers the hippocampus is hidden in both hemispheres.
        var menuStand = GameObject.Find("ChallengeMenuAnchor");
        var task = Object.FindAnyObjectByType<BrainLabFindTask>();
        if (menuStand != null)
            yield return Shot("lab_tests_menu", new Vector3(0.6f, 1.6f, 6.2f), menuStand.transform.position, 2.5f);
        if (task != null)
        {
            task.StartQuiz(8);
            var guard = 0;
            while (task.CurrentTarget != "Hippocampal Formation" && guard++ < 200)
                task.StartQuiz(1);
            BrainLabReveal.Reveal(manager, "Hippocampal Formation");
            yield return Shot("lab_reveal_hippocampus", new Vector3(0.55f, 1.6f, 7.2f), new Vector3(0f, 1.15f, 8.4f), 1f);
            yield return Shot("lab_reveal_panel", new Vector3(-0.2f, 1.6f, 6.9f), GameObject.Find("TaskPanelAnchor").transform.position, 1f);
            BrainLabReveal.ShowAll();
        }

        BrainLabBrainColors.Set(BrainLabBrainColors.Scheme.Atlas, manager);
        yield return Shot("lab_brain_atlas", new Vector3(0.35f, 1.55f, 7.35f), new Vector3(0f, 1.15f, 8.4f), 2.5f);
        yield return Shot("lab_showcase_atlas", new Vector3(0.9f, 1.6f, 9.2f), new Vector3(0f, 1.4f, 11.75f), 1f);
        BrainLabBrainColors.Set(BrainLabBrainColors.Scheme.Hologram, manager);
        yield return Shot("lab_showcase_hologram", new Vector3(0.9f, 1.6f, 9.2f), new Vector3(0f, 1.4f, 11.75f), 1f);
        BrainLabBrainColors.Set(BrainLabBrainColors.Scheme.Natural, manager);
        yield return Shot("lab_left_side", new Vector3(1.4f, 1.6f, 7.0f), new Vector3(-3.5f, 1.3f, 10.2f), 2.5f);
        yield return Shot("lab_right_side", new Vector3(-1.4f, 1.6f, 7.0f), new Vector3(3.5f, 1.3f, 9.4f), 2.5f);
        yield return Shot("lab_stand_from_behind", new Vector3(-2.3f, 1.6f, 9.8f), new Vector3(-1.3f, 1.3f, 8.4f), 3f);
        yield return Shot("lab_back_to_door", new Vector3(0f, 1.6f, 11f), new Vector3(0f, 1.5f, 5.4f), 2.5f);
    }

    static IEnumerator Settle(int frames)
    {
        for (var i = 0; i < frames; i++)
            yield return null;
    }

    static IEnumerator Shot(string name, Vector3 eye, Vector3 target, float wait = 0f)
    {
        var camera = Camera.main;
        Assert.IsNotNull(camera);
        // Without a headset the tracked pose drivers (or the editor XR simulator) would move the camera back.
        foreach (var behaviour in camera.GetComponents<Behaviour>())
            if (behaviour.GetType().Name.Contains("TrackedPoseDriver"))
                behaviour.enabled = false;
        camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye, Vector3.up));
        camera.fieldOfView = 70f;
        // Time for stands to turn to the new viewpoint and the guide card to catch up.
        if (wait > 0f)
            yield return new WaitForSeconds(wait);

        var rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
        camera.targetTexture = rt;
        // Let animated items update, then render by hand: WaitForEndOfFrame never comes in batch mode
        // when the computer screen is locked or asleep.
        yield return null;
        yield return null;
        camera.Render();

        var previous = RenderTexture.active;
        RenderTexture.active = rt;
        var texture = new Texture2D(Width, Height, TextureFormat.RGB24, false);
        texture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
        texture.Apply();
        RenderTexture.active = previous;
        camera.targetTexture = null;

        var folder = Path.Combine("Logs", "screens");
        Directory.CreateDirectory(folder);
        File.WriteAllBytes(Path.Combine(folder, name + ".png"), texture.EncodeToPNG());
        Object.Destroy(texture);
        rt.Release();
    }
}
