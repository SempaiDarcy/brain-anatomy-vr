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
        Assert.IsNotNull(GameObject.Find("BestTimeBoard").GetComponent<BrainLabProgressBoard>(), "It is the progress board");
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
    public IEnumerator Exhibit_TrainingBrainStillShowcaseTurnsColoursSwitch()
    {
        PlayerPrefs.DeleteKey("BrainAnatomy.ColorScheme");
        yield return Load(LabScene);
        var manager = Object.FindAnyObjectByType<BrainModelManager>();
        var part = manager.Parts.First(p => BrainLabFindTask.Matches(p.TechnicalName, "Frontal Lobe"));
        Assert.IsNotNull(GameObject.Find("TrainingBrainScale"), "Training brain shown larger");

        // The training brain does not move by itself any more.
        var pose = part.transform.position;
        yield return new WaitForSeconds(1f);
        Assert.Less(Vector3.Distance(pose, part.transform.position), 0.0001f, "Training brain stays still");

        // The showcase brain turns on its own, far from the pedestal; it answers the ray but cannot be grabbed.
        var showcase = BrainLabExhibit.Showcase;
        Assert.IsNotNull(showcase, "Showcase brain");
        Assert.Greater(showcase.position.z - part.transform.position.z, 2.5f, "Showcase stands at the back of the hall");
        Assert.AreEqual(0, showcase.GetComponentsInChildren<XRGrabInteractable>().Length, "Showcase cannot be grabbed");
        Assert.IsNotNull(showcase.GetComponentInChildren<XRSimpleInteractable>(), "Showcase answers the ray");
        Assert.IsTrue(BrainLabExhibit.ShowcaseModel.GetComponentsInChildren<Collider>().All(c => c is MeshCollider { convex: false }), "Exact shapes for the ray");
        Assert.IsTrue(showcase.GetComponentsInChildren<Collider>().Any(c => c is BoxCollider && !c.isTrigger), "Solid plinth");
        var spinner = showcase.Find("ShowcaseSpinner");
        var before = spinner.rotation;
        yield return new WaitForSeconds(0.5f);
        Assert.Greater(Quaternion.Angle(before, spinner.rotation), 3f, "Showcase turns");
        Assert.Greater(showcase.GetComponentsInChildren<MeshRenderer>().Length, 50, "Showcase copies the structures");

        // Colour scheme button cycles the schemes on both brains.
        Assert.IsNotNull(GameObject.Find("ColorSchemeButton"), "Colour button");
        Assert.AreEqual(BrainLabBrainColors.Scheme.Natural, BrainLabBrainColors.Current);
        var naturalMaterial = part.GetComponent<MeshRenderer>().sharedMaterial;
        BrainLabBrainColors.Next(manager);
        Assert.AreEqual(BrainLabBrainColors.Scheme.Atlas, BrainLabBrainColors.Current);
        Assert.AreNotSame(naturalMaterial, part.GetComponent<MeshRenderer>().sharedMaterial, "Training brain recoloured");
        var showcaseFrontal = showcase.GetComponentsInChildren<MeshRenderer>().First(r => r.name == part.name);
        Assert.AreSame(part.GetComponent<MeshRenderer>().sharedMaterial, showcaseFrontal.sharedMaterial, "Showcase recoloured the same way");

        // Highlight (the scheme's own colour, glowing) wins over the scheme, and the scheme comes back after it.
        manager.SetHighlightedPart(part);
        var glow = part.GetComponent<MeshRenderer>().sharedMaterial;
        Assert.AreSame(BrainLabBrainColors.HighlightOf(BrainLabBrainColors.MaterialFor(BrainLabBrainColors.RegionOf(part.TechnicalName))), glow);
        Assert.IsTrue(glow.IsKeywordEnabled("_EMISSION"));
        BrainLabBrainColors.Next(manager);
        Assert.AreSame(BrainLabBrainColors.HighlightOf(BrainLabBrainColors.MaterialFor(BrainLabBrainColors.RegionOf(part.TechnicalName))),
            part.GetComponent<MeshRenderer>().sharedMaterial, "Switching the scheme keeps the glow in the new colours");
        BrainLabBrainColors.Next(manager);
        BrainLabBrainColors.Next(manager);
        manager.ClearHighlight();
        Assert.AreSame(BrainLabBrainColors.MaterialFor(BrainLabBrainColors.RegionOf(part.TechnicalName)), part.GetComponent<MeshRenderer>().sharedMaterial);
        BrainLabBrainColors.Next(manager);
        BrainLabBrainColors.Next(manager);
        Assert.AreEqual(BrainLabBrainColors.Scheme.Natural, BrainLabBrainColors.Current, "Three schemes, then back");
    }

    [UnityTest]
    public IEnumerator Lab_StandsFaceTheLearnerAndGuideLeads()
    {
        yield return Load(LabScene);
        yield return new WaitForSeconds(0.3f);
        var guide = BrainLabGuide.Instance;
        Assert.IsNotNull(guide, "Step-by-step guide");
        Assert.AreEqual(0, guide.StepIndex, "Guide starts at the first step");
        StringAssert.Contains("коридору", guide.CurrentTitle);

        var stand = GameObject.Find("TaskPanelAnchor").GetComponent<BrainLabStand>();
        Assert.IsNotNull(stand, "Task panel is on a turning stand");
        Assert.IsNotNull(GameObject.Find("ChallengeMenuAnchor").GetComponent<BrainLabStand>(), "Challenge menu on a stand");

        // Walk behind the task stand: it turns round to show its front.
        // Move the rig (the tracked camera inside it follows), as walking would.
        var camera = Camera.main.transform;
        var rig = GameObject.Find("XR Origin (XR Rig)").transform;
        void PutEyeAt(Vector3 eye) => rig.position += new Vector3(eye.x - camera.position.x, 0f, eye.z - camera.position.z);
        PutEyeAt(stand.transform.position + new Vector3(-1.2f, 0f, 1.2f));
        yield return new WaitForSeconds(2.5f);
        var toCamera = Vector3.ProjectOnPlane(camera.position - stand.transform.position, Vector3.up).normalized;
        Assert.Greater(Vector3.Dot(-stand.transform.forward, toCamera), 0.9f, "Stand front faces the learner");

        // The door swing never touches a stand: the challenge stand is outside the swing radius.
        var hinge = Object.FindAnyObjectByType<BrainLabDoor>().transform.position;
        var challenge = GameObject.Find("ChallengeMenuAnchor").transform.position;
        Assert.Greater(Vector3.Distance(new Vector3(hinge.x, 0f, hinge.z), new Vector3(challenge.x, 0f, challenge.z)), 2.2f);

        PutEyeAt(new Vector3(0f, 0f, 4f));
        yield return new WaitForSeconds(1.2f);
        Assert.AreEqual(1, guide.StepIndex, "Walking down the corridor ticks the first step");
        Object.FindAnyObjectByType<BrainLabDoor>().SetOpen(true);
        yield return new WaitForSeconds(1.2f);
        Assert.AreEqual(2, guide.StepIndex, "Opening the door ticks the second step");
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
        Assert.AreEqual(BrainLabQuizzes.All[0].Questions, steps.Length);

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

        // One deliberate mistake: a structure that is not part of any step and is not hidden.
        var asked = new System.Collections.Generic.List<string>();
        foreach (var step in steps)
            asked.Add((string)step.GetType().GetField("technicalBase").GetValue(step));
        var wrong = manager.Parts.First(p => !asked.Any(key => BrainLabFindTask.Matches(p.TechnicalName, key)) && !BrainLabReveal.IsHidden(p));
        yield return Grab(bot, wrong);
        var feedback = (TextMeshProUGUI)typeof(BrainLabFindTask).GetField("feedbackText", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(task);
        StringAssert.Contains("Неверно", feedback.text);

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
        var board = GameObject.Find("BestTimeBoard")?.GetComponent<BrainLabProgressBoard>();
        Assert.IsNotNull(board);
        StringAssert.Contains("Изучено структур: 1", board.AllText);
        StringAssert.Contains("Первое касание", board.AllText);
        Assert.IsTrue(board.ShowsUnlocked(BrainLabAchievements.Id.FirstTouch), "Unlocked achievement is lit");
        Assert.IsFalse(board.ShowsUnlocked(BrainLabAchievements.Id.Anatomist));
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
        go.transform.position = new Vector3(0f, 1.2f, 8.0f);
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
