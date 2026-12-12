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
            BrainLabTurntable.Create(mainBrainRoot, brainManager);
            return;
        }

        BrainLabPartConfigurator.ConfigureStructureParts(mainBrainRoot, brainManager);
        UpdateStructureTotal();
        BrainLabTurntable.Create(mainBrainRoot, brainManager);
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
