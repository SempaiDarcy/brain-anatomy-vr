using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// "Bot" tests: they load the real scenes and play them through XR Interaction Toolkit,
/// hovering and grabbing brain structures with a scripted interactor the same way a controller does.
/// </summary>
public class BrainLabPlayModeTests
{
    const string HubScene = "BrainLab_Hub";
    const string LabScene = "BrainLab_Test";

    [UnitySetUp]
    public IEnumerator ResetSavedData()
    {
        BrainLabProgress.ResetAll();
        BrainLabAchievements.ResetAll();
        PlayerPrefs.DeleteKey("BrainAnatomy.BestFivePartTimeSeconds");
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator ClearSavedData()
    {
        BrainLabProgress.ResetAll();
        BrainLabAchievements.ResetAll();
        PlayerPrefs.DeleteKey("BrainAnatomy.BestFivePartTimeSeconds");
        yield return null;
    }

    static IEnumerator Load(string scene)
    {
        SceneManager.LoadScene(scene);
        // Scene flow and atmosphere finish their set-up a couple of frames after loading.
        for (var i = 0; i < 10; i++)
            yield return null;
    }

    // ---------- scene contents required by the assignment ----------

    [UnityTest]
    public IEnumerator Hub_HasMenuBoardPortalAndMusic()
    {
        yield return Load(HubScene);

        Assert.IsNotNull(Object.FindAnyObjectByType<BrainLabStartMenu>(), "Start menu");
        Assert.IsNotNull(GameObject.Find("BestTimeBoard"), "Best time and achievements board");
        Assert.IsNotNull(GameObject.Find("PortalTrigger"), "Portal doorway");
        Assert.IsTrue(GameObject.Find("PortalTrigger").GetComponent<Collider>().isTrigger, "Portal must be a trigger");
        Assert.IsNull(GameObject.Find("PortalSphere"), "No sphere in the hub any more");
        Assert.AreEqual(0, Object.FindObjectsByType<BrainStructurePart>().Length, "No brain in the hub");

        var music = Object.FindObjectsByType<AudioSource>().FirstOrDefault(source => source.loop && source.spatialBlend == 0f);
        Assert.IsNotNull(music, "Background music source");
        Assert.IsNotNull(music.clip, "Background music clip");
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator Lab_HasRequiredStandardElements()
    {
        yield return Load(LabScene);

        var meshes = Object.FindObjectsByType<MeshFilter>().Select(filter => filter.sharedMesh != null ? filter.sharedMesh.name : string.Empty).ToList();
        Assert.IsTrue(meshes.Any(name => name.StartsWith("Cube")), "Cube");
        Assert.IsTrue(meshes.Any(name => name.StartsWith("Sphere")), "Sphere (door handle knobs)");
        Assert.IsNotNull(GameObject.Find("Plane"), "Plane");

        var lights = Object.FindObjectsByType<Light>();
        Assert.IsTrue(lights.Any(light => light.type == LightType.Directional), "Directional light");
        Assert.IsTrue(lights.Any(light => light.type == LightType.Point), "Point light");

        Assert.GreaterOrEqual(Object.FindObjectsByType<Canvas>().Count(canvas => canvas.renderMode == RenderMode.WorldSpace), 2, "World space canvases");
        Assert.GreaterOrEqual(Object.FindObjectsByType<AudioSource>().Length, 2, "Audio sources");
        Assert.IsTrue(Object.FindObjectsByType<Collider>().Any(collider => collider.isTrigger && collider.GetComponent<BrainLabTriggerZone>() != null), "Trigger zone");
        Assert.IsNotNull(Camera.main, "VR camera");
        Assert.IsNotNull(Camera.main.GetComponentInChildren<BrainLabPlayerProbe>(), "Head probe for trigger zones");
        Assert.IsNotNull(GameObject.Find("PerformanceBoard"), "FPS board");

        var manager = Object.FindAnyObjectByType<BrainModelManager>();
        Assert.IsNotNull(manager, "Brain model manager");
        Assert.Greater(manager.Parts.Count, 50, "Brain structures registered");
        Assert.Greater(BrainLabProgress.TotalStructures, 10, "Distinct structures counted");
    }

    // ---------- bots ----------

    [UnityTest]
    public IEnumerator Bot_GrabsStructureAndItReturnsHome()
    {
        yield return Load(LabScene);
        var bot = CreateBot();
        var manager = Object.FindAnyObjectByType<BrainModelManager>();
        var part = manager.Parts.First(p => BrainLabFindTask.Matches(p.TechnicalName, "Frontal Lobe"));

        yield return Hover(bot, part);
        // Taken after hovering: the brain turntable is paused from here on.
        var home = part.transform.position;
        var label = Object.FindAnyObjectByType<BrainStructureLabelDisplay>(FindObjectsInactive.Include);
        Assert.IsNotNull(label);

        yield return Grab(bot, part);
        Assert.AreEqual(1, BrainLabProgress.StudiedCount, "Grabbed structure is studied");
        Assert.IsTrue(BrainLabAchievements.IsUnlocked(BrainLabAchievements.Id.FirstTouch), "First touch achievement");

        manager.PutBackAllParts();
        yield return new WaitForSeconds(1.3f);
        Assert.Less(Vector3.Distance(part.transform.position, home), 0.01f, "Return-all puts the part back");
    }

    [UnityTest]
    public IEnumerator Turntable_SpinsWhenIdleAndPausesWhilePointedAt()
    {
        BrainLabTurntable.Spinning = true;
        yield return Load(LabScene);
        var turntable = Object.FindAnyObjectByType<BrainLabTurntable>();
        Assert.IsNotNull(turntable, "Brain turntable");
        Assert.Greater(turntable.transform.lossyScale.x, 1.4f, "Brain shown larger");
        Assert.IsNotNull(GameObject.Find("TurntableButton"), "Turntable on/off button");

        yield return new WaitForSeconds(2f);
        var before = turntable.transform.rotation;
        yield return new WaitForSeconds(0.5f);
        Assert.Greater(Quaternion.Angle(before, turntable.transform.rotation), 2f, "Turns while nobody points at it");

        // Pointing a ray at a part highlights it (the bot hand has no ray, so highlight directly).
        var manager = Object.FindAnyObjectByType<BrainModelManager>();
        manager.SetHighlightedPart(manager.Parts.First(p => BrainLabFindTask.Matches(p.TechnicalName, "Frontal Lobe")));
        yield return null;
        before = turntable.transform.rotation;
        yield return new WaitForSeconds(0.5f);
        Assert.Less(Quaternion.Angle(before, turntable.transform.rotation), 0.01f, "Stops while a part is pointed at");

        turntable.Toggle();
        Assert.IsFalse(BrainLabTurntable.Spinning, "Button switches turning off");
        turntable.Toggle();
        Assert.IsTrue(BrainLabTurntable.Spinning);
    }

    [UnityTest]
    public IEnumerator Bot_CompletesGuidedSearchWithoutMistakes()
    {
        yield return Load(LabScene);
        var bot = CreateBot();
        var task = Object.FindAnyObjectByType<BrainLabFindTask>();
        var manager = Object.FindAnyObjectByType<BrainModelManager>();
        Assert.IsNotNull(task);

        task.StartStandardChallenge();
        yield return null;

        var steps = (System.Array)typeof(BrainLabFindTask).GetField("_activeSteps", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(task);
        Assert.AreEqual(3, steps.Length);

        foreach (var step in steps)
        {
            var technicalBase = (string)step.GetType().GetField("technicalBase").GetValue(step);
            var part = manager.Parts.First(p => BrainLabFindTask.Matches(p.TechnicalName, technicalBase));
            yield return Grab(bot, part);
        }

        Assert.IsTrue((bool)typeof(BrainLabFindTask).GetField("_completed", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(task), "Task completed");
        Assert.AreEqual(1, BrainLabProgress.GuidedCompleted);
        Assert.IsTrue(BrainLabAchievements.IsUnlocked(BrainLabAchievements.Id.Flawless));
    }

    [UnityTest]
    public IEnumerator Bot_SpeedSearchCountsMistakeAndSavesBestTime()
    {
        yield return Load(LabScene);
        var bot = CreateBot();
        var task = Object.FindAnyObjectByType<BrainLabFindTask>();
        var manager = Object.FindAnyObjectByType<BrainModelManager>();

        task.StartSpeedChallenge();
        yield return null;

        var steps = (System.Array)typeof(BrainLabFindTask).GetField("_activeSteps", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(task);
        Assert.AreEqual(5, steps.Length);

        // One deliberate mistake: a structure that is not part of any step.
        var wrong = manager.Parts.First(p => p.TechnicalName.StartsWith("Thalamus"));
        yield return Grab(bot, wrong);
        var feedback = (TextMeshProUGUI)typeof(BrainLabFindTask).GetField("feedbackText", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(task);
        StringAssert.Contains("Пока не то", feedback.text);

        foreach (var step in steps)
        {
            var technicalBase = (string)step.GetType().GetField("technicalBase").GetValue(step);
            // Medial halves of the cerebellum must count too.
            var part = manager.Parts.Last(p => BrainLabFindTask.Matches(p.TechnicalName, technicalBase));
            yield return Grab(bot, part);
        }

        Assert.IsTrue(BrainLabBestTime.HasResult, "Best time saved");
        Assert.AreEqual(1, BrainLabProgress.SpeedCompleted);
        Assert.IsFalse(BrainLabAchievements.IsUnlocked(BrainLabAchievements.Id.Flawless), "A mistake was made");
        StringAssert.Contains("Ошибки: 1", feedback.text);
    }

    [UnityTest]
    public IEnumerator Bot_OpensDoorWithButton()
    {
        yield return Load(LabScene);
        var bot = CreateBot();
        var door = Object.FindAnyObjectByType<BrainLabDoor>();
        var button = Object.FindAnyObjectByType<BrainLabDoorButton>();
        Assert.IsNotNull(door);
        Assert.IsNotNull(button);

        Assert.IsNotNull(button.GetComponent<BoxCollider>(), "Handle collider");
        Assert.IsNull(button.GetComponent<MeshRenderer>(), "The old sphere is gone");
        var interactable = button.GetComponent<XRSimpleInteractable>();
        bot.manager.SelectEnterUnconditionally((IXRSelectInteractor)bot.interactor, (IXRSelectInteractable)interactable);
        yield return null;
        bot.manager.SelectExit((IXRSelectInteractor)bot.interactor, (IXRSelectInteractable)interactable);
        yield return new WaitForSeconds(1.4f);
        Assert.IsTrue(door.IsOpen);
    }

    [UnityTest]
    public IEnumerator Progress_IsVisibleInHubAfterLab()
    {
        yield return Load(LabScene);
        var bot = CreateBot();
        var manager = Object.FindAnyObjectByType<BrainModelManager>();
        yield return Grab(bot, manager.Parts.First(p => p.TechnicalName.StartsWith("Amygdala")));

        yield return Load(HubScene);
        var board = GameObject.Find("BestTimeBoard");
        Assert.IsNotNull(board);
        var text = board.GetComponentInChildren<TextMeshProUGUI>().text;
        StringAssert.Contains("Изучено структур: 1", text);
        StringAssert.Contains("Первое касание", text);
    }

    // ---------- bot helpers ----------

    sealed class Bot
    {
        public XRInteractionManager manager;
        public XRDirectInteractor interactor;
    }

    static Bot CreateBot()
    {
        var manager = Object.FindAnyObjectByType<XRInteractionManager>();
        Assert.IsNotNull(manager, "XR Interaction Manager");

        // No collider: the bot hand never hovers anything by itself, only through the calls below.
        var go = new GameObject("TestBotHand");
        go.transform.position = new Vector3(0f, 1.2f, 7.2f);
        var interactor = go.AddComponent<XRDirectInteractor>();
        interactor.interactionManager = manager;
        return new Bot { manager = manager, interactor = interactor };
    }

    // The interaction manager ends hovers by itself on the next frame (the bot hand has no collider),
    // so the helpers never call HoverExit.
    static IEnumerator Hover(Bot bot, BrainStructurePart part)
    {
        var grab = part.GetComponent<XRGrabInteractable>();
        bot.manager.HoverEnterUnconditionally((IXRHoverInteractor)bot.interactor, (IXRHoverInteractable)grab);
        yield return null;
        yield return null;
    }

    static IEnumerator Grab(Bot bot, BrainStructurePart part)
    {
        var grab = part.GetComponent<XRGrabInteractable>();
        bot.manager.HoverEnterUnconditionally((IXRHoverInteractor)bot.interactor, (IXRHoverInteractable)grab);
        bot.manager.SelectEnterUnconditionally((IXRSelectInteractor)bot.interactor, (IXRSelectInteractable)grab);
        yield return null;
        yield return null;
        bot.manager.SelectExit((IXRSelectInteractor)bot.interactor, (IXRSelectInteractable)grab);
        yield return null;
    }
}
