using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;

/// <summary>Short controller vibration patterns for task feedback.</summary>
public static class BrainLabHaptics
{
    public static void Pulse(Transform interactor, float amplitude, float duration)
    {
        var player = interactor != null ? interactor.GetComponentInParent<HapticImpulsePlayer>() : null;
        if (player != null)
            player.SendHapticImpulse(amplitude, duration);
        else
            HapticsUtility.SendHapticImpulse(amplitude, duration, HapticsUtility.Controller.Both);
    }

    public static void Success() => HapticsUtility.SendHapticImpulse(0.45f, 0.12f, HapticsUtility.Controller.Both);

    public static void Error() => HapticsUtility.SendHapticImpulse(0.8f, 0.25f, HapticsUtility.Controller.Both);
}
