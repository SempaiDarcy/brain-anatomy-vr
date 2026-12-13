using System.Collections.Generic;
using UnityEngine;

public class BrainModelManager : MonoBehaviour
{
    [SerializeField] Material highlightMaterial;
    [SerializeField] BrainStructureNameDatabase nameDatabase;
    [SerializeField] BrainStructureLabelDisplay labelDisplay;

    readonly List<BrainStructurePart> _parts = new();
    BrainStructurePart _highlightedPart;

    public event System.Action<BrainStructurePart> PartChosen;

    public Material HighlightMaterial => highlightMaterial;
    public BrainStructureNameDatabase NameDatabase => nameDatabase;
    public BrainStructureLabelDisplay LabelDisplay => labelDisplay;
    public IReadOnlyList<BrainStructurePart> Parts => _parts;
    public BrainStructurePart HighlightedPart => _highlightedPart;

    /// <summary>Raised by "Вернуть все части".</summary>
    public event System.Action PartsReturned;

    /// <summary>Someone is pointing at a part, holding one, or a part is on its way back.</summary>
    public bool IsBusy
    {
        get
        {
            if (_highlightedPart != null)
                return true;
            foreach (var part in _parts)
                if (part != null && part.IsAway)
                    return true;
            return false;
        }
    }

    public void AssignLabReferences(Material highlight, BrainStructureNameDatabase database, BrainStructureLabelDisplay label)
    {
        highlightMaterial = highlight;
        nameDatabase = database;
        labelDisplay = label;
    }

    public void ClearRegisteredParts() => _parts.Clear();

    public void RegisterPart(BrainStructurePart part)
    {
        if (part == null || _parts.Contains(part))
            return;

        _parts.Add(part);
        part.Initialize(this);
    }

    public string GetDisplayName(string technicalName)
    {
        if (nameDatabase != null)
            return nameDatabase.GetDisplayName(technicalName);

        return BrainStructureRussianNameMap.Resolve(technicalName);
    }

    public void SetHighlightedPart(BrainStructurePart part)
    {
        if (_highlightedPart == part)
            return;

        ClearHighlight();
        _highlightedPart = part;

        if (_highlightedPart != null)
            _highlightedPart.ApplyHighlight();
    }

    public void ClearHighlight()
    {
        if (_highlightedPart == null)
            return;

        _highlightedPart.RestoreOriginalMaterial();
        _highlightedPart = null;
    }

    public void NotifyPartChosen(BrainStructurePart part)
    {
        if (part != null)
            PartChosen?.Invoke(part);
    }

    /// <summary>The info card beside the brain (or beside the part, while it is held).</summary>
    public void ShowLabelFor(BrainStructurePart part)
    {
        if (labelDisplay == null || part == null)
            return;

        var renderer = part.GetComponent<Renderer>();
        if (renderer == null)
            return;
        labelDisplay.ShowStructure(part.TechnicalName, GetDisplayName(part.TechnicalName), renderer, ModelBounds(), part.IsAway);
    }

    /// <summary>Bounds of the assembled brain (parts that are out of it do not count).</summary>
    public Bounds ModelBounds()
    {
        var found = false;
        var bounds = default(Bounds);
        foreach (var part in _parts)
        {
            if (part == null || part.IsAway)
                continue;
            var renderer = part.GetComponent<Renderer>();
            if (renderer == null || !renderer.enabled)
                continue; // hidden for a question about a deeper structure
            if (!found)
            {
                bounds = renderer.bounds;
                found = true;
            }
            else
            {
                bounds.Encapsulate(renderer.bounds);
            }
        }
        return found ? bounds : new Bounds(transform.position, Vector3.one * 0.3f);
    }

    public void HideLabel()
    {
        labelDisplay?.Hide();
    }

    public void PutBackAllParts()
    {
        ClearHighlight();
        HideLabel();

        foreach (var part in _parts)
        {
            if (part == null)
                continue;

            part.StopReturnAnimation();
            part.StartReturnAnimation();
        }

        PartsReturned?.Invoke();
    }
}
