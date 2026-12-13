using UnityEngine;

/// <summary>
/// Registers brain structure parts when entering Play Mode.
/// Materials stay on the imported FBX assignments; this does not replace them.
/// </summary>
[DefaultExecutionOrder(-50)]
public class BrainLabSceneBootstrap : MonoBehaviour
{
    [SerializeField] BrainModelManager brainManager;
    [SerializeField] Transform mainBrainRoot;

    void Start()
    {
        if (brainManager == null || mainBrainRoot == null)
            return;

        var existing = mainBrainRoot.GetComponentsInChildren<BrainStructurePart>(true);
        if (existing.Length > 0)
        {
            foreach (var part in existing)
                brainManager.RegisterPart(part);
            UpdateStructureTotal();
            SetUpExhibit();
            return;
        }

        BrainLabPartConfigurator.ConfigureStructureParts(mainBrainRoot, brainManager);
        UpdateStructureTotal();
        SetUpExhibit();
    }

    // Still, larger training brain; a separate turning showcase copy; solid-looking structures;
    // colour scheme and its button.
    void SetUpExhibit()
    {
        BrainLabExhibit.EnlargeTrainingBrain(mainBrainRoot);
        BrainLabExhibit.CreateShowcase(mainBrainRoot);
        BrainLabSolidParts.MakeSolid(mainBrainRoot);
        BrainLabSolidParts.MakeSolid(BrainLabExhibit.ShowcaseModel);
        BrainLabBrainColors.ApplyTo(brainManager);
        BrainLabStand.AddColorButton(brainManager);
    }

    void UpdateStructureTotal()
    {
        var names = new System.Collections.Generic.List<string>();
        foreach (var part in brainManager.Parts)
            if (part != null)
                names.Add(part.TechnicalName);
        BrainLabProgress.SetTotalStructures(BrainLabProgress.CountStructures(names));
    }
}
