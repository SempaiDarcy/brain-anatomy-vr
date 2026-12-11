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
            BrainLabProgress.SetTotalStructures(brainManager.Parts.Count);
            return;
        }

        BrainLabPartConfigurator.ConfigureStructureParts(mainBrainRoot, brainManager);
        BrainLabProgress.SetTotalStructures(brainManager.Parts.Count);
    }
}
