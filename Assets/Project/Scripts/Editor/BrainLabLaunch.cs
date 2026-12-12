using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Opens the hub and plays it with the Game view filling the editor window:
/// menu Brain Anatomy → Play Fullscreen, or Unity.exe -executeMethod BrainLabLaunch.PlayFullscreen.
/// The XR Interaction Simulator works only in the editor, so this is how to try the app without a headset.
/// </summary>
public static class BrainLabLaunch
{
    const string HubScene = "Assets/Project/Scenes/BrainLab_Hub.unity";

    [MenuItem("Brain Anatomy/Play Fullscreen")]
    public static void PlayFullscreen()
    {
        if (EditorApplication.isPlaying)
            return;
        EditorSceneManager.OpenScene(HubScene, OpenSceneMode.Single);

        // Maximise the editor's main window, then the Game view inside it.
        var gameViewType = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
        var gameView = EditorWindow.GetWindow(gameViewType);
        gameView.maximized = true;
        gameView.Focus();
        EditorApplication.isPlaying = true;
    }
}
