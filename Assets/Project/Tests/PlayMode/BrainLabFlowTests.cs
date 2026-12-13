using System.Collections;
using System.Linq;
using NUnit.Framework;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// The learner's way through the app: moving between the rooms (where you appear and at what height), not falling
/// out or walking through walls and the closed door, the info card on both brains, the progress board and the new
/// achievements, and the solid look of the structures.
/// </summary>
public class BrainLabFlowTests
{
    const string HubScene = "BrainLab_Hub";
    const string LabScene = "BrainLab_Test";
    const string SchemeKey = "BrainAnatomy.ColorScheme";

    int _savedScheme = -1;

    [UnitySetUp]
    public IEnumerator ResetSavedData()
    {
        _savedScheme = PlayerPrefs.GetInt(SchemeKey, -1);
        PlayerPrefs.DeleteKey(SchemeKey);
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
        if (_savedScheme >= 0)
            PlayerPrefs.SetInt(SchemeKey, _savedScheme);
        else
            PlayerPrefs.DeleteKey(SchemeKey);
        yield return null;
    }

    // ---------- helpers ----------

    static IEnumerator Load(string scene)
    {
        SceneManager.LoadScene(scene);
        for (var i = 0; i < 10; i++)
            yield return null;
    }

    /// <summary>Waits for a faded scene switch to finish: the new scene, the start point, and the fade-in.</summary>
    static IEnumerator WaitForSwitch(string scene)
    {
        var deadline = Time.realtimeSinceStartup + 8f;
        while ((SceneManager.GetActiveScene().name != scene || BrainLabFade.IsSwitching) && Time.realtimeSinceStartup < deadline)
            yield return null;
        Assert.AreEqual(scene, SceneManager.GetActiveScene().name, "The scene did not switch");
        Assert.IsFalse(BrainLabFade.IsSwitching, "The switch did not finish");
        while (BrainLabFade.Alpha > 0.01f && Time.realtimeSinceStartup < deadline)
            yield return null;
        yield return null;
    }

    static XROrigin Rig => Object.FindAnyObjectByType<XROrigin>();

    static Vector3 Eye => Rig.Camera.transform.position;

    static float EyeHeight => Eye.y - Rig.transform.position.y;

    static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

    /// <summary>Moves the whole rig (body and head), as walking or a teleport does.</summary>
    static void PutEyeAt(Vector3 eye)
    {
        var rig = Rig.transform;
        var body = rig.GetComponent<CharacterController>();
        if (body != null) body.enabled = false;
        rig.position += new Vector3(eye.x - Eye.x, 0f, eye.z - Eye.z);
        if (body != null) body.enabled = true;
        Physics.SyncTransforms();
    }

    /// <summary>Moves only the head inside the rig, as leaning in a headset or W/A/S/D of the simulated headset does.</summary>
    static void LeanHead(Vector3 delta)
    {
        Rig.CameraFloorOffsetObject.transform.position += delta;
    }

    static XRDirectInteractor CreateBot(Vector3 position)
    {
        var go = new GameObject("TestBotHand");
        go.transform.position = position;
        var interactor = go.AddComponent<XRDirectInteractor>();
        interactor.interactionManager = Object.FindAnyObjectByType<XRInteractionManager>();
        return interactor;
    }

    static IEnumerator Grab(XRDirectInteractor bot, BrainStructurePart part)
    {
        var manager = bot.interactionManager;
        var grab = part.GetComponent<XRGrabInteractable>();
        manager.HoverEnterUnconditionally((IXRHoverInteractor)bot, (IXRHoverInteractable)grab);
        manager.SelectEnterUnconditionally((IXRSelectInteractor)bot, (IXRSelectInteractable)grab);
        yield return null;
        yield return null;
        manager.SelectExit((IXRSelectInteractor)bot, (IXRSelectInteractable)grab);
        yield return null;
    }

    // ---------- moving between the rooms ----------

    [UnityTest]
    public IEnumerator Start_HubPutsYouAtTheMenuAtStandingHeight()
    {
        yield return Load(HubScene);
        Assert.Less(Flat(Eye, BrainLabSceneFlow.HubStart), 0.3f, "Eyes over the hub start point");
        Assert.AreEqual(BrainLabHeadGuard.StandingEyeHeight, EyeHeight, 0.12f, "Standing eye height");
        Assert.AreEqual(0f, Rig.transform.position.y, 0.05f, "Feet on the floor");
        Assert.Greater(Rig.Camera.transform.forward.z, 0.5f, "Facing the menu and the doorway");
    }

    [UnityTest]
    public IEnumerator Transition_StartButtonTakesYouToTheCorridorAtStandingHeight()
    {
        yield return Load(HubScene);
        // The simulated head was lowered to the floor (Q in the editor's simulated headset).
        Rig.CameraFloorOffsetObject.transform.localPosition = new Vector3(0f, 0.1f, 0f);
        Object.FindAnyObjectByType<BrainLabStartMenu>().StartExperience();
        yield return WaitForSwitch(LabScene);

        Assert.Less(Flat(Eye, BrainLabSceneFlow.LabStart), 0.3f, "Eyes over the laboratory start point");
        Assert.AreEqual(BrainLabHeadGuard.StandingEyeHeight, EyeHeight, 0.12f, "Not at floor level after the switch");
        Assert.AreEqual(0f, Rig.transform.position.y, 0.05f);
        Assert.Greater(Rig.Camera.transform.forward.z, 0.5f, "Facing down the corridor");
        Assert.Less(BrainLabFade.Alpha, 0.05f, "The view is clear again");
    }

    [UnityTest]
    public IEnumerator Transition_BackToTheHubComesOutOfTheDoorway()
    {
        yield return Load(LabScene);
        BrainLabSceneFlow.GoToHub();
        Assert.IsTrue(BrainLabFade.IsSwitching, "The switch fades");
        yield return WaitForSwitch(HubScene);

        Assert.Less(Flat(Eye, BrainLabSceneFlow.HubReturn), 0.3f, "Out of the hub doorway, not back at the menu");
        Assert.AreEqual(BrainLabHeadGuard.StandingEyeHeight, EyeHeight, 0.12f);
        Assert.IsFalse(BrainLabSceneFlow.ArrivedFromLab, "Used once");

        // And again into the laboratory: the round trip always ends at the start of the corridor.
        BrainLabSceneFlow.GoToLab();
        yield return WaitForSwitch(LabScene);
        Assert.Less(Flat(Eye, BrainLabSceneFlow.LabStart), 0.3f);
    }

    [UnityTest]
    public IEnumerator Doorways_LinkTheRoomsAndDoNotFireOnArrival()
    {
        yield return Load(LabScene);
        var exit = GameObject.Find("HubPortal");
        Assert.IsNotNull(exit, "Doorway back to the hub at the start of the corridor");
        var exitZone = exit.GetComponentInChildren<BrainLabTriggerZone>();
        Assert.IsNotNull(exitZone);
        Assert.GreaterOrEqual(exitZone.ArmAfterSeconds, 1f, "Arriving next to the doorway does not send you back");
        Assert.IsFalse(exitZone.GetComponent<Collider>().bounds.Contains(Eye), "The start point is outside the doorway");
        Assert.Less(Flat(exit.transform.position, BrainLabSceneFlow.LabStart), 1.6f, "The doorway is right behind the start point");

        yield return Load(HubScene);
        var portal = GameObject.Find("LabPortal");
        Assert.IsNotNull(portal, "Doorway to the laboratory");
        var portalZone = portal.GetComponentInChildren<BrainLabTriggerZone>();
        Assert.GreaterOrEqual(portalZone.ArmAfterSeconds, 1f);
        var bounds = portalZone.GetComponent<Collider>().bounds;
        Assert.IsFalse(bounds.Contains(new Vector3(BrainLabSceneFlow.HubReturn.x, 1.6f, BrainLabSceneFlow.HubReturn.z)), "Coming back from the laboratory does not walk you into the portal again");
        Assert.Less(Flat(portal.transform.position, BrainLabSceneFlow.HubReturn), 2f, "You come back next to the doorway you went through");
    }

    // ---------- falling, walls, the closed door ----------

    [UnityTest]
    public IEnumerator Fall_BodyUnderTheFloorComesBackToTheStart()
    {
        yield return Load(LabScene);
        Assert.IsNotNull(GameObject.Find("SafetyGround"), "A safety floor under the whole building");
        Assert.IsFalse(GameObject.Find("SafetyGround").GetComponent<Collider>().isTrigger);

        var rig = Rig.transform;
        var body = rig.GetComponent<CharacterController>();
        body.enabled = false;
        rig.position = new Vector3(0f, -6f, 9f);
        body.enabled = true;
        for (var i = 0; i < 6; i++)
            yield return null;

        Assert.AreEqual(0f, rig.position.y, 0.05f, "Back on the floor");
        Assert.Less(Flat(Eye, BrainLabSceneFlow.LabStart), 0.3f, "Back at the start point");

        // Sinking a little under the floor only lifts the body back up, where it stands.
        PutEyeAt(new Vector3(0f, 0f, 2f));
        body.enabled = false;
        rig.position = new Vector3(rig.position.x, -0.6f, rig.position.z);
        body.enabled = true;
        yield return null;
        yield return null;
        Assert.AreEqual(0f, rig.position.y, 0.05f);
        Assert.AreEqual(2f, Eye.z, 0.3f, "Stays where it was");
    }

    [UnityTest]
    public IEnumerator Fall_BodyStandsOnTheFloorWithGravity()
    {
        yield return Load(LabScene);
        var rig = Rig.transform;
        for (var i = 0; i < 90; i++)
            yield return null;
        Assert.AreEqual(0f, rig.position.y, 0.08f, "Standing on the floor after 1.5 seconds");
        Assert.Greater(EyeHeight, BrainLabHeadGuard.MinEyeHeight - 0.01f);
    }

    [UnityTest]
    public IEnumerator HeadGuard_LowSimulatedHeadIsLiftedToStandingRange()
    {
        yield return Load(LabScene);
        if (!BrainLabHeadGuard.SimulatedHead)
            Assert.Ignore("A real headset reports the real height");
        Rig.CameraFloorOffsetObject.transform.localPosition = new Vector3(0f, -1.2f, 0f);
        yield return null;
        Assert.GreaterOrEqual(EyeHeight, BrainLabHeadGuard.MinEyeHeight - 0.01f, "Eyes are not at floor level");
        Rig.CameraFloorOffsetObject.transform.localPosition = new Vector3(0f, 3f, 0f);
        yield return null;
        Assert.LessOrEqual(EyeHeight, BrainLabHeadGuard.MaxEyeHeight + 0.01f, "Eyes are not in the ceiling");
    }

    [UnityTest]
    public IEnumerator HeadGuard_HeadCannotGoThroughTheClosedDoor()
    {
        yield return Load(LabScene);
        var door = Object.FindAnyObjectByType<BrainLabDoor>();
        Assert.IsFalse(door.IsOpen);
        var leaf = door.GetComponentsInChildren<Collider>()
            .Where(c => !c.isTrigger && c.GetComponentInParent<XRBaseInteractable>() == null)
            .OrderByDescending(c => c.bounds.size.x * c.bounds.size.y)
            .First();
        var face = leaf.bounds.min.z;

        PutEyeAt(new Vector3(leaf.bounds.center.x, 0f, face - 0.7f));
        yield return null;
        yield return null;
        var deepest = float.MinValue;
        for (var i = 0; i < 24; i++)
        {
            LeanHead(new Vector3(0f, 0f, 0.08f));
            yield return null;
            deepest = Mathf.Max(deepest, Eye.z);
        }

        Assert.Less(deepest, face - BrainLabHeadGuard.Radius + 0.03f, "The head stopped at the door");
    }

    [UnityTest]
    public IEnumerator HeadGuard_HeadSlidesAlongTheCorridorWall()
    {
        yield return Load(LabScene);
        var wall = GameObject.Find("CorridorLeftWall").GetComponent<Collider>();
        var inner = wall.bounds.max.x;
        PutEyeAt(new Vector3(inner + 0.5f, 0f, 1.5f));
        yield return null;
        yield return null;

        for (var i = 0; i < 20; i++)
        {
            // Diagonally into the wall: the sideways part is stopped, the forward part remains.
            LeanHead(new Vector3(-0.06f, 0f, 0.04f));
            yield return null;
            Assert.Greater(Eye.x, inner + BrainLabHeadGuard.Radius - 0.03f, "The head stays out of the wall");
        }
        Assert.Greater(Eye.z, 1.5f + 0.4f, "It slides along the wall");
    }

    [UnityTest]
    public IEnumerator HeadGuard_PushesTheHeadOutOfAWallAfterATeleport()
    {
        yield return Load(LabScene);
        var wall = GameObject.Find("CorridorRightWall").GetComponent<Collider>();
        var inner = wall.bounds.min.x;
        PutEyeAt(new Vector3(inner - 0.05f, 0f, 2.5f));
        yield return null;
        yield return null;
        Assert.Less(Eye.x, inner - BrainLabHeadGuard.Radius + 0.03f, "Pushed back into the corridor");
    }

    // ---------- the info card ----------

    [UnityTest]
    public IEnumerator Card_HoverShowsTheStructureBesideTheBrain()
    {
        yield return Load(LabScene);
        PutEyeAt(new Vector3(0.2f, 0f, 7.2f));
        yield return null;
        var manager = Object.FindAnyObjectByType<BrainModelManager>();
        var part = manager.Parts.First(p => p.TechnicalName == "Temporal Lobe.L");
        var bot = CreateBot(part.transform.position);
        var grab = part.GetComponent<XRGrabInteractable>();
        bot.interactionManager.HoverEnterUnconditionally((IXRHoverInteractor)bot, (IXRHoverInteractable)grab);

        var card = manager.LabelDisplay.Card;
        Assert.IsTrue(card.Visible, "The card shows while the structure is pointed at");
        Assert.AreEqual("Височная доля", card.Title);
        StringAssert.Contains("Lobus temporalis", card.Latin);
        StringAssert.Contains("левое полушарие", card.Latin);
        StringAssert.Contains("КОРА", card.Region);
        Assert.Greater(card.Summary.Length, 60, "It says what the structure does");

        // Beside the model, not over it, and turned to the learner.
        var model = manager.ModelBounds();
        Assert.Greater(Flat(card.transform.position, model.center), Mathf.Max(model.extents.x, model.extents.z) + 0.2f, "The card does not cover the brain");
        var toCard = (card.transform.position - Eye).normalized;
        Assert.Greater(Vector3.Dot(card.transform.forward, toCard), 0.9f, "Readable from the learner's side");
        Assert.Less(Vector3.Distance(card.transform.position, Eye), 2.2f, "Near enough to read");
        var hidden = Object.FindAnyObjectByType<BrainStructureLabelDisplay>().GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
        Assert.IsTrue(hidden == null || !hidden.gameObject.activeInHierarchy, "The old caption over the brain is gone");

        // Glows in its own colour instead of a flat colour.
        var glow = part.GetComponent<MeshRenderer>().sharedMaterial;
        Assert.IsTrue(glow.IsKeywordEnabled("_EMISSION"));
        Assert.AreSame(BrainLabBrainColors.HighlightOf(BrainLabBrainColors.MaterialFor(BrainLabBrainColors.RegionOf(part.TechnicalName))), glow);

        yield return new WaitForSeconds(0.5f);
        Assert.IsFalse(card.Visible, "Gone when the ray leaves");
        Object.Destroy(bot.gameObject);
    }

    [UnityTest]
    public IEnumerator Card_ShowsWhetherTheStructureIsStudied()
    {
        yield return Load(LabScene);
        var manager = Object.FindAnyObjectByType<BrainModelManager>();
        var part = manager.Parts.First(p => p.TechnicalName.StartsWith("Amygdala"));
        manager.ShowLabelFor(part);
        var card = manager.LabelDisplay.Card;
        Assert.IsFalse(card.GetComponentsInChildren<TMPro.TMP_Text>().Any(t => t.text == "Изучено"));
        yield return Grab(CreateBot(part.transform.position), part);
        manager.ShowLabelFor(part);
        Assert.IsTrue(card.GetComponentsInChildren<TMPro.TMP_Text>().Any(t => t.text == "Изучено"), "Marked studied after it was held");
        Assert.IsTrue(card.GetComponentsInChildren<TMPro.TMP_Text>().Any(t => t.text.StartsWith("1 из ")));
    }

    // ---------- the showcase brain ----------

    [UnityTest]
    public IEnumerator Showcase_AnswersTheRayWithItsOwnCard()
    {
        yield return Load(LabScene);
        var hover = BrainLabShowcaseHover.Current;
        Assert.IsNotNull(hover, "The showcase reacts to the ray");
        Assert.IsNotNull(hover.Interactable);
        Assert.AreEqual(0, BrainLabExhibit.Showcase.GetComponentsInChildren<XRGrabInteractable>().Length, "It cannot be grabbed");
        Assert.Greater(hover.Interactable.colliders.Count, 50, "Every structure answers the ray");

        // A hand near a structure of the showcase points at the nearest one.
        var target = hover.GetComponentsInChildren<MeshCollider>().First(c => c.name.StartsWith("Cerebellum") || c.name.Contains("Cerebellum"));
        var bot = CreateBot(target.bounds.center);
        bot.interactionManager.HoverEnterUnconditionally((IXRHoverInteractor)bot, (IXRHoverInteractable)hover.Interactable);
        Assert.IsTrue(hover.IsPointed);
        StringAssert.Contains("Cerebellum", hover.PointedName);
        Assert.IsTrue(hover.Card.Visible);
        StringAssert.Contains("Мозжечок", hover.Card.Title);
        Assert.IsTrue(target.GetComponent<MeshRenderer>().sharedMaterial.IsKeywordEnabled("_EMISSION"), "The pointed structure glows");

        // The showcase holds still while you read.
        var spinner = BrainLabExhibit.Showcase.Find("ShowcaseSpinner");
        var before = spinner.rotation;
        yield return null;
        yield return null;
        Assert.Less(Quaternion.Angle(before, spinner.rotation), 0.5f, "Stops turning while pointed at");

        yield return new WaitForSeconds(0.6f);
        Assert.IsFalse(hover.IsPointed, "Released when the ray leaves");
        Assert.AreSame(BrainLabBrainColors.MaterialFor(BrainLabBrainColors.RegionOf(target.name)), target.GetComponent<MeshRenderer>().sharedMaterial);
        before = spinner.rotation;
        yield return new WaitForSeconds(0.3f);
        Assert.Greater(Quaternion.Angle(before, spinner.rotation), 1f, "Turns again");
        Object.Destroy(bot.gameObject);
    }

    [UnityTest]
    public IEnumerator Showcase_FiveStructuresGiveTheCuratorAchievement()
    {
        yield return Load(LabScene);
        var hover = BrainLabShowcaseHover.Current;
        var seen = 0;
        foreach (var renderer in hover.GetComponentsInChildren<MeshCollider>().Select(c => c.GetComponent<MeshRenderer>()).GroupBy(r => BrainLabProgress.StructureKey(r.name)).Select(g => g.First()).Take(5))
        {
            hover.Point(renderer);
            seen++;
        }
        hover.Point(null);
        Assert.AreEqual(5, seen);
        Assert.IsTrue(BrainLabAchievements.IsUnlocked(BrainLabAchievements.Id.Curator));
    }

    // ---------- solid structures ----------

    [UnityTest]
    public IEnumerator Structures_HaveAnInnerSideInEveryScheme()
    {
        yield return Load(LabScene);
        var manager = Object.FindAnyObjectByType<BrainModelManager>();
        foreach (var part in manager.Parts)
        {
            var inside = part.transform.Find(BrainLabSolidParts.InsideName);
            Assert.IsNotNull(inside, part.TechnicalName + " looks hollow from inside");
            var renderer = inside.GetComponent<MeshRenderer>();
            Assert.AreSame(BrainLabBrainColors.InsideFor(BrainLabBrainColors.Current, BrainLabBrainColors.RegionOf(part.TechnicalName)), renderer.sharedMaterial);
            Assert.IsNull(inside.GetComponent<Collider>());
        }
        Assert.Greater(BrainLabExhibit.ShowcaseModel.GetComponentsInChildren<Transform>().Count(t => t.name == BrainLabSolidParts.InsideName), 50, "The showcase too");

        BrainLabBrainColors.Set(BrainLabBrainColors.Scheme.Hologram, manager);
        var first = manager.Parts[0];
        Assert.AreSame(BrainLabBrainColors.InsideFor(BrainLabBrainColors.Scheme.Hologram, BrainLabBrainColors.RegionOf(first.TechnicalName)),
            first.transform.Find(BrainLabSolidParts.InsideName).GetComponent<MeshRenderer>().sharedMaterial, "Follows the colour scheme");
    }

    [UnityTest]
    public IEnumerator Structures_HeldPartKeepsItsInnerSide()
    {
        yield return Load(LabScene);
        var manager = Object.FindAnyObjectByType<BrainModelManager>();
        var part = manager.Parts.First(p => p.TechnicalName.StartsWith("Frontal Lobe"));
        var bot = CreateBot(part.transform.position + Vector3.back * 0.5f);
        var grab = part.GetComponent<XRGrabInteractable>();
        bot.interactionManager.SelectEnterUnconditionally((IXRSelectInteractor)bot, (IXRSelectInteractable)grab);
        yield return null;
        yield return null;
        var inside = part.transform.Find(BrainLabSolidParts.InsideName);
        Assert.IsTrue(inside.gameObject.activeInHierarchy);
        Assert.Less(Vector3.Distance(inside.position, part.transform.position), 0.0001f, "Moves with the part");
        bot.interactionManager.SelectExit((IXRSelectInteractor)bot, (IXRSelectInteractable)grab);
        Object.Destroy(bot.gameObject);
    }

    // ---------- progress board and achievements ----------

    [UnityTest]
    public IEnumerator Board_ShowsProgressAsItHappens()
    {
        yield return Load(LabScene);
        var board = Object.FindAnyObjectByType<BrainLabProgressBoard>();
        Assert.IsNotNull(board, "Progress board in the laboratory");
        Assert.IsNotNull(board.ReturnButton, "With the way back to the hub");
        Assert.AreEqual(0f, board.FillAmount);
        StringAssert.Contains("Изучено структур: 0 из " + BrainLabProgress.TotalStructures, board.AllText);
        Assert.IsFalse(board.ShowsUnlocked(BrainLabAchievements.Id.FirstTouch));

        var manager = Object.FindAnyObjectByType<BrainModelManager>();
        var part = manager.Parts.First(p => p.TechnicalName.StartsWith("Thalamus"));
        yield return Grab(CreateBot(part.transform.position), part);

        StringAssert.Contains("Изучено структур: 1 из " + BrainLabProgress.TotalStructures, board.AllText);
        Assert.Greater(board.FillAmount, 0f, "The bar moved");
        Assert.IsTrue(board.ShowsUnlocked(BrainLabAchievements.Id.FirstTouch), "The achievement lights up at once");
        StringAssert.Contains($"1/{BrainLabAchievements.Total}", board.AllText);
        Assert.IsNotNull(GameObject.Find("BrainLabToast"), "And a toast says so");
        foreach (var id in BrainLabAchievements.All)
            StringAssert.Contains(BrainLabAchievements.Describe(id).description, board.AllText, "Every condition is on the board");
    }

    [UnityTest]
    public IEnumerator Board_ReturnButtonGoesBackToTheHubBoard()
    {
        yield return Load(LabScene);
        var manager = Object.FindAnyObjectByType<BrainModelManager>();
        var part = manager.Parts.First(p => p.TechnicalName.StartsWith("Insula"));
        yield return Grab(CreateBot(part.transform.position), part);

        Object.FindAnyObjectByType<BrainLabProgressBoard>().ReturnButton.onClick.Invoke();
        yield return WaitForSwitch(HubScene);
        Assert.Less(Flat(Eye, BrainLabSceneFlow.HubReturn), 0.3f);
        var hubBoard = Object.FindAnyObjectByType<BrainLabProgressBoard>();
        Assert.IsNotNull(hubBoard);
        Assert.IsNull(hubBoard.ReturnButton, "No way back from the hub board");
        StringAssert.Contains("Изучено структур: 1", hubBoard.AllText);
        Assert.IsTrue(hubBoard.ShowsUnlocked(BrainLabAchievements.Id.FirstTouch));
    }

    [UnityTest]
    public IEnumerator Achievements_TidyAndPaletteComeFromTheStand()
    {
        yield return Load(LabScene);
        var manager = Object.FindAnyObjectByType<BrainModelManager>();
        var part = manager.Parts.First(p => p.TechnicalName.StartsWith("Putamen"));
        var bot = CreateBot(part.transform.position);
        var grab = part.GetComponent<XRGrabInteractable>();
        bot.interactionManager.SelectEnterUnconditionally((IXRSelectInteractor)bot, (IXRSelectInteractable)grab);
        yield return null;
        // Carried away from the brain and put down on the side, so it does not fly home by itself.
        bot.transform.position += Vector3.back * 0.6f;
        for (var i = 0; i < 10; i++)
            yield return null;
        if (Vector3.Distance(part.transform.position, bot.transform.position) > 0.3f)
            part.transform.position = bot.transform.position;
        bot.interactionManager.SelectExit((IXRSelectInteractor)bot, (IXRSelectInteractable)grab);
        yield return null;
        Assert.IsTrue(part.IsAway, "The part is out of the model");

        var returnAll = Object.FindAnyObjectByType<BrainLabReturnAllButton>();
        Assert.IsNotNull(returnAll);
        returnAll.GetComponentInChildren<UnityEngine.UI.Button>(true).onClick.Invoke();
        Assert.IsTrue(BrainLabAchievements.IsUnlocked(BrainLabAchievements.Id.Tidy), "Gathering the model unlocks Порядок в зале");

        Assert.IsFalse(BrainLabAchievements.IsUnlocked(BrainLabAchievements.Id.Palette));
        BrainLabBrainColors.Next(manager);
        BrainLabBrainColors.Next(manager);
        Assert.IsTrue(BrainLabAchievements.IsUnlocked(BrainLabAchievements.Id.Palette), "Three colour schemes seen");
        BrainLabBrainColors.Next(manager);
        Object.Destroy(bot.gameObject);
    }

    [UnityTest]
    public IEnumerator Scene_NoErrorsInTheLog()
    {
        yield return Load(HubScene);
        yield return new WaitForSeconds(0.5f);
        yield return Load(LabScene);
        yield return new WaitForSeconds(0.5f);
        LogAssert.NoUnexpectedReceived();
    }
}
