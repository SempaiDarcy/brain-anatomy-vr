#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Turns the initial scene copy into an independently editable hub once.</summary>
[InitializeOnLoad]
public static class BrainLabHubSceneSetup
{
    const string HubPath = "Assets/Project/Scenes/BrainLab_Hub.unity";

    static BrainLabHubSceneSetup()
    {
        EditorSceneManager.sceneOpened += OnSceneOpened;
        EditorApplication.delayCall += PrepareCurrentHub;
    }

    static void OnSceneOpened(Scene scene, OpenSceneMode mode)
    {
        if (scene.path == HubPath)
            PrepareHub(scene);
    }

    static void PrepareCurrentHub()
    {
        if (!EditorApplication.isPlayingOrWillChangePlaymode)
            PrepareHub(SceneManager.GetActiveScene());
    }

    static void PrepareHub(Scene scene)
    {
        if (!scene.IsValid() || scene.path != HubPath || EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        GameObject lab = null;
        GameObject room = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name == "BrainLab") lab = root;
            if (root.name == "LabRoom") room = root;
        }

        // The copied lab contains MainBrain; its absence marks an already prepared hub.
        if (lab == null || lab.transform.Find("MainBrain") == null)
            return;

        for (var i = lab.transform.childCount - 1; i >= 0; --i)
        {
            var child = lab.transform.GetChild(i);
            if (child.name != "StartMenu") Object.DestroyImmediate(child.gameObject);
        }
        var bootstrap = lab.GetComponent<BrainLabSceneBootstrap>();
        if (bootstrap != null) Object.DestroyImmediate(bootstrap);
        var manager = lab.GetComponent<BrainModelManager>();
        if (manager != null) Object.DestroyImmediate(manager);

        if (room != null)
        {
            for (var i = room.transform.childCount - 1; i >= 0; --i)
            {
                var child = room.transform.GetChild(i);
                if (!child.name.StartsWith("StartRoom") && child.name != "EntranceRoomCeiling" && child.name != "Lab Light Learner")
                    Object.DestroyImmediate(child.gameObject);
            }
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }
}
#endif
