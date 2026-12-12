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

    /// <summary>Start point in the hub on the first launch: facing the start menu and the lab doorway.</summary>
    public static readonly Vector3 HubStart = new(0f, 0f, -5.45f);

    /// <summary>Start point in the hub after the laboratory: just out of the doorway, facing into the room.</summary>
    public static readonly Vector3 HubReturn = new(-1.65f, 0f, -3.5f);

    /// <summary>Start point in the laboratory: in front of the doorway from the hub, facing down the corridor.</summary>
    public static readonly Vector3 LabStart = new(0f, 0f, -0.75f);

    /// <summary>The last switch went from the laboratory to the hub, so the learner comes out of the hub doorway.</summary>
    public static bool ArrivedFromLab { get; set; }

    /// <summary>To the laboratory through a fade; the learner appears in front of the doorway from the hub.</summary>
    public static void GoToLab()
    {
        ArrivedFromLab = false;
        BrainLabFade.LoadScene(LabScene);
    }

    /// <summary>Back to the hub through a fade; the learner steps out of the hub's doorway to the laboratory.</summary>
    public static void GoToHub()
    {
        ArrivedFromLab = true;
        BrainLabFade.LoadScene(HubScene);
    }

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
            if (rig != null) rig.transform.position = LabStart;
        }

        // Eyes at the start point of the scene, whatever the headset offset carried over from the last scene:
        // back from the laboratory the learner steps out of the hub doorway, otherwise starts at the menu.
        CreateSafetyGround();
        if (hub && ArrivedFromLab)
            BrainLabSpawn.Place(rig, HubReturn, new Vector3(0.75f, 0f, -1f));
        else
            BrainLabSpawn.Place(rig, hub ? HubStart : LabStart, Vector3.forward);
        ArrivedFromLab = false;

        BrainLabAudio.EnsureExists();
        CreateBoard(hub);
        if (!hub)
            BrainLabPerformanceBoard.Create(new Vector3(-3.5f, 1.62f, 7.3f), new Vector3(0f, 1.62f, 7.3f)); // on the left wall of the hall
        BrainLabAtmosphere.Build(hub);
        AddButtonSounds();
    }

    /// <summary>
    /// A wide invisible ground just under the floor: whatever happens to the floor colliders or the head offset,
    /// the body always has something to stand on. On Ignore Raycast, so it never takes a teleport or UI ray.
    /// </summary>
    static void CreateSafetyGround()
    {
        if (GameObject.Find("SafetyGround") != null)
            return;
        var ground = new GameObject("SafetyGround", typeof(BoxCollider));
        ground.layer = 2;
        ground.transform.position = new Vector3(0f, -0.55f, 3f);
        ((BoxCollider)ground.GetComponent<Collider>()).size = new Vector3(80f, 1f, 80f);
    }

    static void AddButtonSounds()
    {
        foreach (var button in Object.FindObjectsByType<Button>(FindObjectsInactive.Include))
            button.onClick.AddListener(() => BrainLabAudio.PlayUi(BrainLabSound.Click));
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
        if (hub)
        {
            // On a stand to the right of the menu (clear of it from the start point), turned to the start point.
            var position = new Vector3(1.8f, 1.5f, -3.8f);
            var toEye = HubStart + Vector3.up * 1.6f - position;
            toEye.y = 0f;
            BrainLabProgressBoard.Create(true, position, Quaternion.LookRotation(-toEye.normalized, Vector3.up));
        }
        else
        {
            // Mounted on the right wall of the hall, out of the way, readable from the brain.
            BrainLabProgressBoard.Create(false, new Vector3(3.5f, 1.68f, 7.3f), Quaternion.LookRotation(Vector3.right, Vector3.up));
        }
    }

    public static void RefreshBoards()
    {
        foreach (var board in Object.FindObjectsByType<BrainLabProgressBoard>())
            board.Refresh();
    }
}
