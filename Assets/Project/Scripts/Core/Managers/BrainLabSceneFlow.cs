using TMPro;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Comfort;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.UI;

/// <summary>Prepares the shared scene template as a hub or a laboratory on load.</summary>
public static class BrainLabSceneFlow
{
    const string HubScene = "BrainLab_Hub";
    const string LabScene = "BrainLab_Test";
    const string BoardName = "BestTimeBoard";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != HubScene && scene.name != LabScene)
            return;

        bool hub = scene.name == HubScene;
        var brainLab = GameObject.Find("BrainLab");
        var room = GameObject.Find("LabRoom");
        var rig = GameObject.Find("XR Origin (XR Rig)");
        var floor = GameObject.Find("Plane")?.GetComponent<BrainLabTeleportationArea>();
        if (floor != null && rig != null)
            floor.teleportationProvider = rig.GetComponentInChildren<TeleportationProvider>();
        if (rig != null)
            AddMovementVignette(rig);
        if (hub)
        {
            if (brainLab != null)
            {
                foreach (Transform child in brainLab.transform)
                    if (child.name != "StartMenu")
                        Object.Destroy(child.gameObject);
                var manager = brainLab.GetComponent<BrainLabSceneBootstrap>();
                if (manager != null) manager.enabled = false;
            }
            if (room != null)
            {
                foreach (Transform child in room.transform)
                    if (!child.name.StartsWith("StartRoom") && child.name != "EntranceRoomCeiling" && child.name != "Lab Light Learner" && child.name != "HubFrontWall")
                        Object.Destroy(child.gameObject);
                ClosePassage(room.transform, "HubFrontWall", "StartRoomBackWall", 1.6f);
            }
        }
        else
        {
            var menu = brainLab != null ? brainLab.transform.Find("StartMenu") : null;
            if (menu != null) Object.Destroy(menu.gameObject);
            if (room != null)
            {
                foreach (Transform child in room.transform)
                    if (child.name.StartsWith("StartRoom") || child.name == "EntranceRoomCeiling")
                        Object.Destroy(child.gameObject);
                ClosePassage(room.transform, "CorridorBackWall", "CorridorLeftWall", 2.1f);
            }
            if (rig != null) rig.transform.position = new Vector3(0f, 0f, -1.4f);
        }

        // Eyes at the start point of the scene, whatever the headset offset carried over from the last scene.
        BrainLabSpawn.Place(rig, hub ? new Vector3(0f, 0f, -5.45f) : new Vector3(0f, 0f, -1.4f), Vector3.forward);

        BrainLabAudio.EnsureExists();
        CreateBoard(hub);
        if (!hub)
            BrainLabPerformanceBoard.Create(new Vector3(-3.5f, 1.62f, 7.3f), new Vector3(0f, 1.62f, 7.3f)); // on the left wall of the hall
        BrainLabAtmosphere.Build(hub);
        AddButtonSounds();
    }

    static void AddButtonSounds()
    {
        foreach (var button in Object.FindObjectsByType<Button>(FindObjectsInactive.Include))
            button.onClick.AddListener(() => BrainLabAudio.PlayUi(BrainLabSound.Click));
    }

    static string BoardText()
    {
        var text = BrainLabBestTime.DisplayText() + "\n<size=75%>" + BrainLabProgress.SummaryText() + "</size>";
        if (SceneManager.GetActiveScene().name == HubScene)
            text += "\n\n<size=70%>" + BrainLabAchievements.ListText() + "</size>";
        return text;
    }

    static void AddMovementVignette(GameObject rig)
    {
        var camera = rig.GetComponent<XROrigin>()?.Camera;
        var move = rig.GetComponentInChildren<ContinuousMoveProvider>();
        if (camera == null || move == null || camera.GetComponentInChildren<TunnelingVignetteController>(true) != null)
            return;

        var prefab = Resources.Load<GameObject>("BrainLabMovementVignette");
        if (prefab == null)
        {
            Debug.LogWarning("Movement vignette prefab could not be loaded.");
            return;
        }

        var vignette = Object.Instantiate(prefab, camera.transform, false).GetComponent<TunnelingVignetteController>();
        vignette.locomotionVignetteProviders.Add(new LocomotionVignetteProvider { enabled = true, locomotionProvider = move });
    }

    /// <summary>Wall that closes the passage between the hub room and the corridor (baked into both scenes).</summary>
    public static void ClosePassage(Transform room, string wallName, string materialSource, float width)
    {
        if (room.Find(wallName) != null)
            return;
        var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = wallName;
        wall.transform.SetParent(room, false);
        wall.transform.position = new Vector3(0f, 1.525f, -2f);
        wall.transform.localScale = new Vector3(width, 3.05f, 0.12f);
        var existing = room.Find(materialSource)?.GetComponent<Renderer>();
        if (existing != null)
            wall.GetComponent<Renderer>().sharedMaterial = existing.sharedMaterial;
    }

    static void CreateBoard(bool hub)
    {
        var board = new GameObject(BoardName, typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster), typeof(TrackedDeviceGraphicRaycaster), typeof(Image));
        var rect = board.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(600f, hub ? 640f : 340f);
        rect.localScale = Vector3.one * 0.0015f;
        var eye = GameObject.Find("Main Camera");
        if (hub)
        {
            rect.position = new Vector3(1.25f, 1.5f, -3.9f);
            var toEye = (eye != null ? eye.transform.position : new Vector3(0f, 1.5f, -5.45f)) - rect.position;
            toEye.y = 0f;
            if (toEye.sqrMagnitude > 0.001f) rect.rotation = Quaternion.LookRotation(-toEye.normalized, Vector3.up);
        }
        else
        {
            // Mounted on the right wall of the hall, out of the way.
            rect.position = new Vector3(3.5f, 1.62f, 7.3f);
            rect.rotation = Quaternion.LookRotation(Vector3.right, Vector3.up);
        }
        var canvas = board.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = eye != null ? eye.GetComponent<Camera>() : Camera.main;
        board.GetComponent<Image>().color = new Color(0.08f, 0.16f, 0.25f, 0.96f);

        var existing = Object.FindAnyObjectByType<TextMeshProUGUI>();
        var label = new GameObject("BestTimeText", typeof(RectTransform), typeof(TextMeshProUGUI));
        label.transform.SetParent(board.transform, false);
        var labelRect = label.GetComponent<RectTransform>();
        labelRect.anchorMin = new Vector2(0.05f, hub ? 0.06f : 0.3f);
        labelRect.anchorMax = new Vector2(0.95f, 0.95f);
        labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
        var text = label.GetComponent<TextMeshProUGUI>();
        text.fontSize = 35;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        if (existing != null) text.font = existing.font;
        text.text = BoardText();

        if (!hub)
        {
            var buttonObject = new GameObject("ReturnToHub", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(board.transform, false);
            var buttonRect = buttonObject.GetComponent<RectTransform>();
            buttonRect.anchorMin = new Vector2(0.1f, 0.06f);
            buttonRect.anchorMax = new Vector2(0.9f, 0.26f);
            buttonRect.offsetMin = buttonRect.offsetMax = Vector2.zero;
            buttonObject.GetComponent<Image>().color = new Color(0.16f, 0.42f, 0.72f);
            buttonObject.GetComponent<Button>().onClick.AddListener(() => SceneManager.LoadScene(HubScene));
            var caption = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            caption.transform.SetParent(buttonObject.transform, false);
            var captionRect = caption.GetComponent<RectTransform>();
            captionRect.anchorMin = Vector2.zero;
            captionRect.anchorMax = Vector2.one;
            captionRect.offsetMin = captionRect.offsetMax = Vector2.zero;
            var captionText = caption.GetComponent<TextMeshProUGUI>();
            captionText.font = text.font;
            captionText.text = "ВЕРНУТЬСЯ В ХАБ";
            captionText.fontSize = 28;
            captionText.alignment = TextAlignmentOptions.Center;
            captionText.color = Color.white;
        }
    }

    public static void RefreshBoards()
    {
        var board = GameObject.Find(BoardName);
        var text = board != null ? board.transform.Find("BestTimeText") : null;
        if (text != null) text.GetComponent<TextMeshProUGUI>().text = BoardText();
    }
}
