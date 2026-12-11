using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>Runs an environment action when the player selects this XRI object.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(XRSimpleInteractable))]
public sealed class EnvironmentToggleInteractable : MonoBehaviour
{
    [SerializeField] GameObject target;
    [SerializeField] Renderer indicator;
    [SerializeField] Color activeColor = new(0.25f, 0.9f, 0.55f);
    [SerializeField] Color inactiveColor = new(0.25f, 0.3f, 0.38f);
    [SerializeField] UnityEvent onActivated = new();
    [SerializeField] UnityEvent onDeactivated = new();

    XRSimpleInteractable _interactable;
    bool _isOn;

    void Awake()
    {
        _interactable = GetComponent<XRSimpleInteractable>();
        _interactable.selectEntered.AddListener(Toggle);
        _isOn = target != null && target.activeSelf;
        RefreshIndicator();
    }

    void OnDestroy()
    {
        if (_interactable != null)
            _interactable.selectEntered.RemoveListener(Toggle);
    }

    void Toggle(SelectEnterEventArgs _)
    {
        _isOn = !_isOn;
        if (target != null)
            target.SetActive(_isOn);

        RefreshIndicator();
        if (_isOn)
            onActivated.Invoke();
        else
            onDeactivated.Invoke();
    }

    void RefreshIndicator()
    {
        if (indicator != null)
            indicator.material.color = _isOn ? activeColor : inactiveColor;
    }
}
