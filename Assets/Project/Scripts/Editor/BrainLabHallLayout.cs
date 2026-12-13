using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// The anatomy hall at its final size: 7.2 m wide and 7.6 m deep instead of 5.2 by 5.6.
/// The training brain moves away from the door, so the swinging door never touches anything,
/// and the free-standing stands get walkways between them. The showcase brain at the back wall
/// is created at run time (BrainLabExhibit).
/// Safe to run again: every position is absolute.
/// Menu Brain Anatomy → Enlarge Brain Hall, or -executeMethod BrainLabHallLayout.Apply.
/// </summary>
public static class BrainLabHallLayout
{
    public const float HalfWidth = 3.6f;
    public const float Front = 5.4f;
    public const float Back = 13f;
    public const float PedestalZ = 8.4f;
    const float Height = 3.05f;
    const float Thick = 0.12f;
    const string ScenePath = "Assets/Project/Scenes/BrainLab_Test.unity";

    /// <summary>Where a learner stands to look at the training brain; stands face this point when the scene opens.</summary>
    static readonly Vector3 Viewer = new(0f, 1.5f, 6.9f);

    [MenuItem("Brain Anatomy/Enlarge Brain Hall")]
    public static void Apply()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        ApplyToOpenScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("BrainLabHallLayout: hall enlarged");
    }

    public static void ApplyToOpenScene()
    {
        var all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include);
        Transform Find(string name) => all.FirstOrDefault(t => t.name == name);

        void Box(string name, Vector3 position, Vector3 size)
        {
            var t = Find(name);
            if (t == null)
                return;
            t.position = position;
            t.localScale = size;
        }

        var depth = Back - Front;
        var midZ = (Front + Back) * 0.5f;
        var width = HalfWidth * 2f;
        Box("BrainHallLeftWall", new Vector3(-HalfWidth, Height * 0.5f, midZ), new Vector3(Thick, Height, depth));
        Box("BrainHallRightWall", new Vector3(HalfWidth, Height * 0.5f, midZ), new Vector3(Thick, Height, depth));
        Box("BrainHallBackWall", new Vector3(0f, Height * 0.5f, Back), new Vector3(width, Height, Thick));
        // The doorway stays 1.8 m wide; the wall pieces either side reach the new side walls.
        var piece = HalfWidth - 0.9f;
        Box("BrainHallDoorLeft", new Vector3(-0.9f - piece * 0.5f, Height * 0.5f, Front), new Vector3(piece, Height, Thick));
        Box("BrainHallDoorRight", new Vector3(0.9f + piece * 0.5f, Height * 0.5f, Front), new Vector3(piece, Height, Thick));
        Box("BrainHallCeiling", new Vector3(0f, Height, midZ), new Vector3(width, Thick, depth));
        Box("AccentNorth", new Vector3(0f, 1.2f, Back - 0.08f), new Vector3(width - 0.5f, 0.07f, 0.02f));
        Box("WindowPanel", new Vector3(0f, 1.85f, Back - 0.09f), new Vector3(1.6f, 0.7f, 0.015f));

        // Floor plane (10 x 10 units at scale 1) from the entrance room to the new back wall.
        var plane = Find("Plane");
        if (plane != null)
        {
            plane.position = new Vector3(0f, 0f, (-7f + Back) * 0.5f);
            plane.localScale = new Vector3(width / 10f, 1f, (Back + 7f) / 10f);
        }

        // Training brain, pedestal, its light and label move back together.
        var pedestal = Find("PedestalBase");
        if (pedestal != null)
        {
            var shift = new Vector3(0f, 0f, PedestalZ - pedestal.position.z);
            foreach (var name in new[] { "PedestalBase", "PedestalColumn", "PedestalTop", "MainBrain", "Lab Light Brain" })
            {
                var t = Find(name);
                if (t != null)
                    t.position += shift;
            }
        }

        // Free-standing stands: tasks on the left of the brain, model controls on the right,
        // the challenge choice by the entrance on the right (outside the door's swing).
        Stand(Find("TaskPanelAnchor"), new Vector3(-1.3f, 1.32f, PedestalZ));
        Stand(Find("ReturnAllButtonAnchor"), new Vector3(1.15f, 1.18f, PedestalZ));
        Stand(Find("ChallengeMenuAnchor"), new Vector3(1.95f, 1.45f, 6.75f));
    }

    static void Stand(Transform anchor, Vector3 position)
    {
        if (anchor == null)
            return;
        anchor.position = position;
        var toViewer = Viewer - position;
        toViewer.y = 0f;
        if (toViewer.sqrMagnitude > 0.0001f)
            anchor.rotation = Quaternion.LookRotation(-toViewer.normalized, Vector3.up);
    }
}
