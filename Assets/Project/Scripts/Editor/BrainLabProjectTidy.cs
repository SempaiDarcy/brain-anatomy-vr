using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// One-off project housekeeping, run from the menu or in batch mode
/// (Unity -batchmode -executeMethod BrainLabProjectTidy.Run):
/// removes template content that neither scene uses and saves the main scene objects as prefabs.
/// </summary>
public static class BrainLabProjectTidy
{
    const string PrefabFolder = "Assets/Project/Prefabs";
    static readonly string[] Scenes = { "Assets/Project/Scenes/BrainLab_Hub.unity", "Assets/Project/Scenes/BrainLab_Test.unity" };
    static readonly string[] TemplateFolders = { "Assets/VRTemplateAssets", "Assets/Scenes" };

    [MenuItem("Brain Anatomy/Tidy Project (remove unused template, make prefabs)")]
    public static void Run()
    {
        RemoveUnusedTemplateAssets();
        BakeSceneLayout();
        MakePrefabs();
        AssetDatabase.SaveAssets();
        Debug.Log("BrainLabProjectTidy: done");
    }

    static void RemoveUnusedTemplateAssets()
    {
        // Everything the two scenes and our own assets need, directly or indirectly.
        var roots = new List<string>(Scenes);
        roots.AddRange(AssetDatabase.FindAssets("", new[] { "Assets/Project" }).Select(AssetDatabase.GUIDToAssetPath));
        var used = new HashSet<string>(AssetDatabase.GetDependencies(roots.ToArray(), true));

        var removed = 0;
        foreach (var folder in TemplateFolders)
        {
            if (!AssetDatabase.IsValidFolder(folder))
                continue;
            foreach (var path in AssetDatabase.FindAssets("", new[] { folder }).Select(AssetDatabase.GUIDToAssetPath).Distinct().ToList())
            {
                if (AssetDatabase.IsValidFolder(path) || used.Contains(path))
                    continue;
                // Template scripts go too when no scene object uses them (checked afterwards by compiling).
                if (path.EndsWith(".asmdef") || path.EndsWith(".asmref"))
                    continue;
                if (AssetDatabase.DeleteAsset(path))
                    removed++;
            }
        }
        RemoveEmptyFolders("Assets/VRTemplateAssets");
        RemoveEmptyFolders("Assets/Scenes");

        // The template scene is no longer in the build list either.
        EditorBuildSettings.scenes = EditorBuildSettings.scenes.Where(scene => File.Exists(scene.path)).ToArray();
        Debug.Log($"BrainLabProjectTidy: removed {removed} unused template assets");
    }

    static void RemoveEmptyFolders(string folder)
    {
        if (!AssetDatabase.IsValidFolder(folder))
            return;
        foreach (var sub in AssetDatabase.GetSubFolders(folder))
            RemoveEmptyFolders(sub);
        if (AssetDatabase.FindAssets("", new[] { folder }).Length == 0)
            AssetDatabase.DeleteAsset(folder);
    }

    /// <summary>
    /// Saves into the scene files what BrainLabSceneFlow used to cut away at start-up, so each scene
    /// looks in the editor the way it plays: the hub without the laboratory, the laboratory without the hub room.
    /// </summary>
    [MenuItem("Brain Anatomy/Bake Hub and Lab Layout Into Scenes")]
    public static void BakeSceneLayout()
    {
        var hub = EditorSceneManager.OpenScene(Scenes[0], OpenSceneMode.Single);
        var room = FindInScene(hub, "LabRoom");
        var brainLab = FindInScene(hub, "BrainLab");
        if (brainLab != null)
        {
            foreach (var child in brainLab.Cast<Transform>().Where(c => c.name != "StartMenu").ToList())
                Object.DestroyImmediate(child.gameObject);
            if (brainLab.TryGetComponent<BrainLabSceneBootstrap>(out var bootstrap))
                Object.DestroyImmediate(bootstrap);
        }
        if (room != null)
        {
            foreach (var child in room.Cast<Transform>().Where(c => !c.name.StartsWith("StartRoom") && c.name != "EntranceRoomCeiling" && c.name != "Lab Light Learner").ToList())
                Object.DestroyImmediate(child.gameObject);
            BrainLabSceneFlow.ClosePassage(room, "HubFrontWall", "StartRoomBackWall", 1.6f);
        }
        EditorSceneManager.SaveScene(hub);

        var lab = EditorSceneManager.OpenScene(Scenes[1], OpenSceneMode.Single);
        room = FindInScene(lab, "LabRoom");
        brainLab = FindInScene(lab, "BrainLab");
        var menu = brainLab != null ? brainLab.Find("StartMenu") : null;
        if (menu != null)
            Object.DestroyImmediate(menu.gameObject);
        if (room != null)
        {
            foreach (var child in room.Cast<Transform>().Where(c => c.name.StartsWith("StartRoom") || c.name == "EntranceRoomCeiling").ToList())
                Object.DestroyImmediate(child.gameObject);
            BrainLabSceneFlow.ClosePassage(room, "CorridorBackWall", "CorridorLeftWall", 2.1f);
        }
        var rig = FindInScene(lab, "XR Origin (XR Rig)");
        if (rig != null)
            rig.position = new Vector3(0f, 0f, -1.4f);
        EditorSceneManager.SaveScene(lab);
    }

    static Transform FindInScene(UnityEngine.SceneManagement.Scene scene, string name) =>
        scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).FirstOrDefault(t => t.name == name);

    static void MakePrefabs()
    {
        if (!AssetDatabase.IsValidFolder(PrefabFolder))
            AssetDatabase.CreateFolder("Assets/Project", "Prefabs");

        // Scene objects that make sense as reusable pieces; the scenes keep using them as prefab instances.
        SavePrefabs(Scenes[0], "StartMenu");
        SavePrefabs(Scenes[1], "ChallengeMenu", "TaskPanel", "StructureLabel", "ReturnAllButton", "BrainHallDoorPivot", "DoorButton");
    }

    static void SavePrefabs(string scenePath, params string[] names)
    {
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        var all = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToList();
        foreach (var name in names)
        {
            var target = all.FirstOrDefault(t => t.name == name);
            if (target == null)
            {
                Debug.LogWarning($"BrainLabProjectTidy: {name} not found in {scenePath}");
                continue;
            }
            if (PrefabUtility.IsPartOfPrefabInstance(target.gameObject))
                continue;
            PrefabUtility.SaveAsPrefabAssetAndConnect(target.gameObject, $"{PrefabFolder}/{name}.prefab", InteractionMode.AutomatedAction);
        }
        EditorSceneManager.SaveScene(scene);
    }
}
