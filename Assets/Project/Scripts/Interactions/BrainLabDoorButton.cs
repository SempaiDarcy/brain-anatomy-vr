using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>The door handle: point at it and press grab (G in the simulator) to open or close the door.</summary>
[RequireComponent(typeof(XRSimpleInteractable))]
public sealed class BrainLabDoorButton : MonoBehaviour
{
    [SerializeField] BrainLabDoor door;
    XRSimpleInteractable _interactable;
    Transform[] _levers = System.Array.Empty<Transform>();

    public XRSimpleInteractable Interactable => _interactable;

    /// <summary>Lever pivots that tilt down when the handle is pressed.</summary>
    public void SetLevers(params Transform[] levers) => _levers = levers;

    void Awake()
    {
        _interactable = GetComponent<XRSimpleInteractable>();
        _interactable.selectEntered.AddListener(OnPressed);
    }

    void OnDestroy()
    {
        if (_interactable != null)
            _interactable.selectEntered.RemoveListener(OnPressed);
    }

    void OnPressed(SelectEnterEventArgs _)
    {
        StopAllCoroutines();
        StartCoroutine(PressLevers());
        door?.ToggleDoor();
    }

    IEnumerator PressLevers()
    {
        const float duration = 0.45f;
        var elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            // The lever points at the hinge (local -X): a positive turn about Z takes its free end down, like a real handle.
            var angle = 35f * Mathf.Sin(Mathf.Clamp01(elapsed / duration) * Mathf.PI);
            foreach (var lever in _levers)
                if (lever != null)
                    lever.localRotation = Quaternion.Euler(0f, 0f, angle);
            yield return null;
        }
        foreach (var lever in _levers)
            if (lever != null)
                lever.localRotation = Quaternion.identity;
    }
}
