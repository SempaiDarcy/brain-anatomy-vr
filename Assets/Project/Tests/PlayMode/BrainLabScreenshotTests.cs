using System.Collections;
using System.IO;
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
    }

    [UnityTest]
    public IEnumerator Capture_Lab()
    {
        SceneManager.LoadScene("BrainLab_Test");
        yield return Settle(20);
        yield return Shot("lab_corridor", new Vector3(0f, 1.6f, -1.6f), new Vector3(0f, 1.5f, 5.4f));

        yield return Shot("lab_door_handle", new Vector3(0.35f, 1.35f, 4.55f), new Vector3(0.67f, 1.02f, 5.33f));

        var door = Object.FindAnyObjectByType<BrainLabDoor>();
        if (door != null)
            door.SetOpen(true);
        yield return new WaitForSeconds(7.5f);

        yield return Shot("lab_door_open", new Vector3(0.4f, 1.6f, 3.4f), new Vector3(-0.3f, 1.3f, 6.6f));
        yield return Shot("lab_hall_entrance", new Vector3(0f, 1.6f, 5.9f), new Vector3(0f, 1.2f, 10.5f));
        yield return Shot("lab_back_wall", new Vector3(0f, 1.6f, 7.9f), new Vector3(0f, 1.6f, 11f));
        yield return Shot("lab_brain", new Vector3(0.45f, 1.45f, 6.85f), new Vector3(0f, 1.12f, 7.55f));
        yield return Shot("lab_left_side", new Vector3(1.2f, 1.6f, 7.2f), new Vector3(-2.5f, 1.1f, 9.4f));
        yield return Shot("lab_right_side", new Vector3(-1.2f, 1.6f, 7.4f), new Vector3(2.5f, 1.1f, 8.4f));
        yield return Shot("lab_back_to_door", new Vector3(0f, 1.6f, 10.2f), new Vector3(0f, 1.6f, 5.4f));
    }

    static IEnumerator Settle(int frames)
    {
        for (var i = 0; i < frames; i++)
            yield return null;
    }

    static IEnumerator Shot(string name, Vector3 eye, Vector3 target)
    {
        var camera = Camera.main;
        Assert.IsNotNull(camera);
        // Without a headset the tracked pose drivers (or the editor XR simulator) would move the camera back.
        foreach (var behaviour in camera.GetComponents<Behaviour>())
            if (behaviour.GetType().Name.Contains("TrackedPoseDriver"))
                behaviour.enabled = false;
        camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye, Vector3.up));
        camera.fieldOfView = 70f;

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
