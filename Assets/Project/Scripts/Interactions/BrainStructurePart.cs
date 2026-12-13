using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[DisallowMultipleComponent]
[RequireComponent(typeof(MeshRenderer))]
[RequireComponent(typeof(MeshCollider))]
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(XRGrabInteractable))]
public class BrainStructurePart : MonoBehaviour
{
    const float ReturnDistanceThreshold = 0.2f;
    const float ReturnAnimationDuration = 1f;

    BrainModelManager _manager;
    MeshRenderer _meshRenderer;
    XRGrabInteractable _grabInteractable;

    Transform _originalParent;
    Vector3 _originalLocalPosition;
    Vector3 _originalLocalScale;
    Quaternion _originalLocalRotation;
    Material _originalMaterial;

    bool _inReturnAnimation;
    bool _isDetached;

    public string TechnicalName => gameObject.name;
    public Transform LabelAnchor => transform;

    /// <summary>Taken out of the brain, or still flying back to its place.</summary>
    public bool IsAway => _isDetached || _inReturnAnimation;

    public void Initialize(BrainModelManager manager)
    {
        _manager = manager;
    }

    void Awake()
    {
        _meshRenderer = GetComponent<MeshRenderer>();
        _grabInteractable = GetComponent<XRGrabInteractable>();

        CacheHomeTransform();
        _originalMaterial = _meshRenderer.sharedMaterial;

        _grabInteractable.selectEntered.AddListener(OnSelectEntered);
        _grabInteractable.selectExited.AddListener(OnSelectExited);
        _grabInteractable.hoverEntered.AddListener(OnHoverEntered);
        _grabInteractable.hoverExited.AddListener(OnHoverExited);
    }

    void OnDestroy()
    {
        if (_grabInteractable == null)
            return;

        _grabInteractable.selectEntered.RemoveListener(OnSelectEntered);
        _grabInteractable.selectExited.RemoveListener(OnSelectExited);
        _grabInteractable.hoverEntered.RemoveListener(OnHoverEntered);
        _grabInteractable.hoverExited.RemoveListener(OnHoverExited);
    }

    void CacheHomeTransform()
    {
        _originalParent = transform.parent;
        _originalLocalPosition = transform.localPosition;
        _originalLocalScale = transform.localScale;
        _originalLocalRotation = transform.localRotation;
    }

    void OnHoverEntered(HoverEnterEventArgs args)
    {
        if (!_grabInteractable.isSelected)
            BrainLabAudio.PlayAt(BrainLabSound.Hover, transform.position, 0.5f);
        _manager?.SetHighlightedPart(this);
        _manager?.ShowLabelFor(this);
    }

    void OnHoverExited(HoverExitEventArgs args)
    {
        if (_grabInteractable.isSelected)
            return;

        _manager?.ClearHighlight();
        _manager?.HideLabel();
    }

    void OnSelectEntered(SelectEnterEventArgs args)
    {
        StopReturnAnimation();
        DetachForGrab();
        BrainLabAudio.PlayAt(BrainLabSound.Grab, transform.position);
        BrainLabProgress.MarkStudied(TechnicalName);
        _manager?.SetHighlightedPart(this);
        _manager?.ShowLabelFor(this);
        _manager?.NotifyPartChosen(this);
    }

    void OnSelectExited(SelectExitEventArgs args)
    {
        BrainLabAudio.PlayAt(BrainLabSound.Release, transform.position, 0.6f);
        if (ShouldAutoReturn())
            StartReturnAnimation();
        else
            _manager?.HideLabel();
    }

    bool ShouldAutoReturn()
    {
        if (_originalParent == null)
            return false;

        var homeWorld = _originalParent.TransformPoint(_originalLocalPosition);
        return Vector3.Distance(transform.position, homeWorld) < ReturnDistanceThreshold;
    }

    void DetachForGrab()
    {
        if (_isDetached)
            return;

        transform.SetParent(null, true);
        _isDetached = true;
    }

    /// <summary>The structure glows softly in its own colour scheme, keeping its shape and shading.</summary>
    public void ApplyHighlight()
    {
        var glow = BrainLabBrainColors.HighlightOf(_originalMaterial);
        if (glow == null && _manager != null)
            glow = _manager.HighlightMaterial;
        if (glow != null)
            _meshRenderer.sharedMaterial = glow;
    }

    /// <summary>New resting material (colour scheme switch); shown at once, or in its highlighted form.</summary>
    public void SetBaseMaterial(Material material, bool highlighted)
    {
        if (material == null)
            return;
        _originalMaterial = material;
        if (highlighted)
            ApplyHighlight();
        else
            _meshRenderer.sharedMaterial = material;
    }

    public void RestoreOriginalMaterial()
    {
        if (_originalMaterial != null)
            _meshRenderer.sharedMaterial = _originalMaterial;
    }

    public void StopReturnAnimation()
    {
        StopAllCoroutines();
        _inReturnAnimation = false;
    }

    public void QuickReset()
    {
        StopReturnAnimation();
        gameObject.SetActive(true);

        if (_originalParent != null)
            transform.SetParent(_originalParent, false);

        transform.localPosition = _originalLocalPosition;
        transform.localScale = _originalLocalScale;
        transform.localRotation = _originalLocalRotation;
        _isDetached = false;
        RestoreOriginalMaterial();
    }

    public void StartReturnAnimation()
    {
        if (_inReturnAnimation)
            return;

        StartCoroutine(ReturnRoutine());
    }

    IEnumerator ReturnRoutine()
    {
        if (_originalParent == null)
            yield break;

        var homeWorldPos = _originalParent.TransformPoint(_originalLocalPosition);
        if (!_isDetached || Vector3.Distance(transform.position, homeWorldPos) < 0.001f)
        {
            QuickReset();
            yield break;
        }

        _inReturnAnimation = true;

        var startPos = transform.position;
        var startRot = transform.rotation;
        // Detached, so localScale is the world scale; aim for the size the part has inside the (scaled) brain.
        var startScale = transform.localScale;
        var targetWorldRot = _originalParent.rotation * _originalLocalRotation;
        var targetWorldScale = Vector3.Scale(_originalParent.lossyScale, _originalLocalScale);

        var elapsed = 0f;
        while (elapsed < ReturnAnimationDuration)
        {
            elapsed += Time.deltaTime;
            var t = Mathf.Clamp01(elapsed / ReturnAnimationDuration);

            transform.position = Vector3.Lerp(startPos, homeWorldPos, t);
            transform.rotation = Quaternion.Slerp(startRot, targetWorldRot, t);
            transform.localScale = Vector3.Lerp(startScale, targetWorldScale, t);
            yield return null;
        }

        QuickReset();
        _inReturnAnimation = false;
        _manager?.HideLabel();
    }
}
