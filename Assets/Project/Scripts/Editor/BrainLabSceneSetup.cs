#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

public static class BrainLabSceneSetup
{
    // Rebuilds the BrainLab_Test room, materials and find-task when the scene opens.
    // Rebuilds BrainLab_Test from the imported FBX and keeps each mesh material.
    const string ScenePath = "Assets/Project/Scenes/BrainLab_Test.unity";
    const string SetupPromptKey = "BrainAnatomy.BrainLabSetupPromptShown";
    const string RepairKey = "BrainAnatomy.BrainLabSourceMaterialRepair.v6";
    const string ReportPath = "Logs/BrainLabSetupReport.txt";

    // The learner starts in the entrance room and walks down the corridor to the brain hall.
    const float LearnerZ = -5.45f;
    static readonly Vector3 BrainCenter = new(0f, 1.12f, 7.55f);

    const string BrainModelPath = "Assets/Project/Models/blender-brain-opt.fbx";
    const string DatabasePath = "Assets/Project/Data/BrainStructureNameDatabase.asset";
    const string BrainHighlightMaterialPath = "Assets/Project/Materials/BrainHighlighted.mat";
    const string SourceMaterialFolder = "Assets/Project/Materials/Source";

    // Adult teaching model: longest renderer axis kept near life size so it sits in arm's reach.
    const float TargetLongestAxisMeters = 0.28f;

    static readonly StringBuilder ImportNotes = new();

    static readonly Dictionary<string, Color> FbxDiffuseColors = new()
    {
        ["01"] = new Color(0.6030f, 0.6627f, 1f, 1f),
        ["02"] = new Color(0.1137f, 0.5216f, 0.9098f, 1f),
        ["03"] = new Color(0.3294f, 0.9176f, 1f, 1f),
        ["04"] = new Color(0.4476f, 0.1730f, 1f, 1f),
        ["05"] = new Color(0.2824f, 1f, 0.5294f, 1f),
        ["06"] = new Color(1f, 0.6f, 0.9528f, 1f),
        ["Default"] = Color.white,
    };

    [InitializeOnLoadMethod]
    static void PromptSetupIfNeeded()
    {
        EditorApplication.delayCall += TryRepairOpenScene;
    }

    static void TryRepairOpenScene()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += TryRepairOpenScene;
            return;
        }

        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        var scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || scene.path != ScenePath)
            return;

        if (!SessionState.GetBool(RepairKey, false))
        {
            SessionState.SetBool(RepairKey, true);
            try
            {
                SetupBrainLabTestScene();
            }
            catch (System.Exception exception)
            {
                SessionState.SetBool(RepairKey, false);
                Debug.LogException(exception);
            }

            return;
        }

        if (GameObject.Find("MainBrain") != null)
            return;

        if (SessionState.GetBool(SetupPromptKey, false))
            return;

        SessionState.SetBool(SetupPromptKey, true);
        if (EditorUtility.DisplayDialog(
                "Настройка Brain Lab",
                "Сцена BrainLab_Test ещё не содержит модель мозга и интерактивные компоненты.\n\nЗапустить автоматическую настройку сейчас?",
                "Настроить",
                "Позже"))
        {
            SetupBrainLabTestScene();
        }
    }

    [MenuItem("Brain Anatomy/Setup Brain Lab Test Scene")]
    public static void SetupBrainLabTestScene()
    {
        var scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || scene.path != ScenePath)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        var brainModelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(BrainModelPath);
        if (brainModelAsset == null)
        {
            Debug.LogError($"Brain model not found at {BrainModelPath}");
            return;
        }

        EnsureConvexCollisionBaked();
        EnsureOutwardNormals(brainModelAsset);
        brainModelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(BrainModelPath);

        var nameDatabase = EnsureNameDatabase(brainModelAsset);
        var brainHighlight = AssetDatabase.LoadAssetAtPath<Material>(BrainHighlightMaterialPath);

        var labRoot = FindBestRoot("BrainLab");
        RemoveDuplicateComponents<BrainModelManager>(labRoot);
        RemoveDuplicateComponents<BrainLabSceneBootstrap>(labRoot);
        var manager = GetOrAddComponent<BrainModelManager>(labRoot);
        manager.ClearRegisteredParts();

        var mainBrain = FindOrCreateChild(labRoot.transform, "MainBrain");
        var brainInstance = EnsureBrainInstance(mainBrain.transform, brainModelAsset);
        ImportNotes.Clear();
        RestoreImportedTransformAndMaterials(brainInstance);

        BrainLabPartConfigurator.ConfigureStructureParts(mainBrain.transform, manager);

        PositionLearnerStart();
        var bounds = PlaceMainBrain(mainBrain.transform);

        var label = EnsureLabelUi(labRoot.transform);
        var returnButton = EnsureReturnButton(labRoot.transform, manager);
        var taskPanel = EnsureFindTask(labRoot.transform, manager, mainBrain.transform);
        if (bounds.HasValue)
            PlaceLabUi(label.transform, returnButton, taskPanel, bounds.Value);

        manager.AssignLabReferences(brainHighlight, nameDatabase, label);

        var bootstrap = GetOrAddComponent<BrainLabSceneBootstrap>(labRoot);
        var bootstrapSo = new SerializedObject(bootstrap);
        bootstrapSo.FindProperty("brainManager").objectReferenceValue = manager;
        bootstrapSo.FindProperty("mainBrainRoot").objectReferenceValue = mainBrain.transform;
        bootstrapSo.ApplyModifiedPropertiesWithoutUndo();

        ConfigureEnvironment(bounds);
        ConfigureLighting();
        EnsureDoorControl();
        EnsureStartMenu(labRoot.transform);
        EnsureChallengeMenu(labRoot.transform, taskPanel.GetComponent<BrainLabFindTask>());
        BrainLabHallLayout.ApplyToOpenScene();

        EditorUtility.SetDirty(manager);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        LogPlacementReport(mainBrain.transform, bounds);
    }

    [MenuItem("Brain Anatomy/Rebuild Structure Name Database")]
    public static void RebuildNameDatabaseMenu()
    {
        var brainModelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(BrainModelPath);
        if (brainModelAsset == null)
        {
            Debug.LogError($"Brain model not found at {BrainModelPath}");
            return;
        }

        EnsureNameDatabase(brainModelAsset);
        AssetDatabase.SaveAssets();
        Debug.Log("Structure name database rebuilt.");
    }

    static void EnsureConvexCollisionBaked()
    {
        var importer = AssetImporter.GetAtPath(BrainModelPath) as ModelImporter;
        if (importer == null)
            return;

        var serialized = new SerializedObject(importer);
        var property = FindSerializedProperty(serialized, "preBakeConvexCollisionMesh");
        if (property == null || property.propertyType != SerializedPropertyType.Boolean)
        {
            Debug.LogWarning("Could not find ModelImporter.preBakeConvexCollisionMesh. Convex meshes may still be cooked at runtime.");
            return;
        }

        if (property.boolValue)
            return;

        property.boolValue = true;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        importer.SaveAndReimport();
    }

    static SerializedProperty FindSerializedProperty(SerializedObject serialized, string propertyName)
    {
        var iterator = serialized.GetIterator();
        var enterChildren = true;
        while (iterator.Next(enterChildren))
        {
            enterChildren = true;
            if (iterator.name == propertyName)
                return iterator.Copy();
        }

        return null;
    }

    static GameObject EnsureBrainInstance(Transform mainBrain, GameObject brainModelAsset)
    {
        var matches = new List<GameObject>();
        for (var i = 0; i < mainBrain.childCount; i++)
        {
            var child = mainBrain.GetChild(i).gameObject;
            if (child.name == "BrainModel")
                matches.Add(child);
        }

        GameObject keep = null;
        foreach (var candidate in matches)
        {
            if (keep == null && PrefabUtility.GetCorrespondingObjectFromSource(candidate) != null)
                keep = candidate;
        }

        keep ??= matches.Count > 0 ? matches[0] : null;

        foreach (var extra in matches)
        {
            if (extra != keep)
                Object.DestroyImmediate(extra);
        }

        if (keep == null)
        {
            keep = (GameObject)PrefabUtility.InstantiatePrefab(brainModelAsset, mainBrain);
            keep.name = "BrainModel";
        }

        return keep;
    }

    static void RestoreImportedTransformAndMaterials(GameObject brainInstance)
    {
        var sourceTransform = PrefabUtility.GetCorrespondingObjectFromSource(brainInstance.transform) as Transform;
        if (sourceTransform != null)
        {
            brainInstance.transform.localPosition = sourceTransform.localPosition;
            brainInstance.transform.localRotation = sourceTransform.localRotation;
            brainInstance.transform.localScale = sourceTransform.localScale;
        }

        foreach (var renderer in brainInstance.GetComponentsInChildren<MeshRenderer>(true))
        {
            var sourceRenderer = PrefabUtility.GetCorrespondingObjectFromSource(renderer) as MeshRenderer;
            if (sourceRenderer != null && sourceRenderer.sharedMaterials != null && sourceRenderer.sharedMaterials.Length > 0)
                renderer.sharedMaterials = sourceRenderer.sharedMaterials;

            UpgradeUnusableMaterials(renderer);
        }
    }

    static void UpgradeUnusableMaterials(MeshRenderer renderer)
    {
        var materials = renderer.sharedMaterials;
        var changed = false;
        for (var i = 0; i < materials.Length; i++)
        {
            var source = materials[i];
            var sourceName = source != null ? source.name : "Default";
            ImportNotes.AppendLine($"{renderer.gameObject.name} <= {DescribeMaterial(source)}");
            // FBX Phong materials keep their colors, but the URP importer can leave them
            // transparent (alpha 0) or metallic. One corrected material per source name.
            if (IsExternalHealthyMaterial(source))
                continue;

            materials[i] = GetOrCreateSourceMaterial(sourceName, source);
            changed = true;
        }

        if (changed)
            renderer.sharedMaterials = materials;
    }

    static bool IsExternalHealthyMaterial(Material material)
    {
        if (!IsHealthyOpaqueMaterial(material))
            return false;

        var path = AssetDatabase.GetAssetPath(material);
        return !string.IsNullOrEmpty(path) && path.Replace('\\', '/').StartsWith(SourceMaterialFolder);
    }

    static bool IsHealthyOpaqueMaterial(Material material)
    {
        if (!IsPipelineMaterial(material) || !material.HasProperty("_BaseColor"))
            return false;

        var color = material.GetColor("_BaseColor");
        if (color.a < 0.9f || color.maxColorComponent < 0.05f)
            return false;

        if (material.HasProperty("_Surface") && material.GetFloat("_Surface") > 0.5f)
            return false;

        if (material.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT")
            || material.IsKeywordEnabled("_ALPHAPREMULTIPLY_ON")
            || material.IsKeywordEnabled("_ALPHABLEND_ON"))
            return false;

        if (material.HasProperty("_Metallic") && material.GetFloat("_Metallic") > 0.45f)
            return false;

        if (material.IsKeywordEnabled("_NORMALMAP") && material.GetTexture("_BumpMap") == null)
            return false;

        if (material.HasProperty("_Cull") && material.GetFloat("_Cull") > 0.5f)
            return false;

        return true;
    }

    static bool IsPipelineMaterial(Material material)
    {
        if (material == null || material.shader == null)
            return false;

        var shaderName = material.shader.name;
        if (shaderName == "Hidden/InternalErrorShader")
            return false;

        return shaderName.StartsWith("Universal Render Pipeline")
            || shaderName.StartsWith("Shader Graphs/");
    }

    static Material GetOrCreateSourceMaterial(string sourceName, Material broken)
    {
        Directory.CreateDirectory(SourceMaterialFolder);
        var safeName = string.IsNullOrWhiteSpace(sourceName) ? "Default" : sourceName.Replace('/', '_');
        var path = $"{SourceMaterialFolder}/{safeName}.mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (IsHealthyOpaqueMaterial(existing) && existing.name == safeName)
            return existing;

        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            Debug.LogError("URP Lit shader was not found. Source brain materials could not be upgraded.");
            return broken;
        }

        var material = existing != null ? existing : new Material(shader);
        material.shader = shader;
        material.name = safeName;
        var color = ReadSourceColor(sourceName, broken);
        color.a = 1f;
        ApplyOpaqueLit(material, color, 0.35f);

        if (existing == null)
            AssetDatabase.CreateAsset(material, path);
        else
            EditorUtility.SetDirty(material);

        return material;
    }

    static void ApplyOpaqueLit(Material material, Color color, float smoothness)
    {
        material.SetColor("_BaseColor", color);
        material.SetColor("_Color", color);
        material.SetFloat("_Metallic", 0f);
        material.SetFloat("_Smoothness", smoothness);
        material.SetFloat("_Surface", 0f);
        material.SetFloat("_ZWrite", 1f);
        // FBX materials are authored with culling off. Keep both sides visible.
        material.SetFloat("_Cull", 0f);
        material.SetFloat("_SrcBlend", 1f);
        material.SetFloat("_DstBlend", 0f);
        material.SetFloat("_AlphaClip", 0f);
        if (material.HasProperty("_BaseMap"))
            material.SetTexture("_BaseMap", null);
        if (material.HasProperty("_BumpMap"))
            material.SetTexture("_BumpMap", null);
        if (material.HasProperty("_EmissionColor"))
            material.SetColor("_EmissionColor", Color.black);

        material.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        material.DisableKeyword("_ALPHABLEND_ON");
        material.DisableKeyword("_ALPHATEST_ON");
        material.DisableKeyword("_NORMALMAP");
        material.DisableKeyword("_EMISSION");
        material.DisableKeyword("_METALLICSPECGLOSSMAP");
        material.SetOverrideTag("RenderType", "Opaque");
        material.renderQueue = -1;
        material.doubleSidedGI = true;
    }

    static Color ReadSourceColor(string sourceName, Material material)
    {
        if (material != null)
        {
            if (material.HasProperty("_BaseColor"))
            {
                var color = material.GetColor("_BaseColor");
                if (color.maxColorComponent > 0.01f)
                    return color;
            }

            if (material.HasProperty("_Color"))
            {
                var color = material.GetColor("_Color");
                if (color.maxColorComponent > 0.01f)
                    return color;
            }
        }

        if (FbxDiffuseColors.TryGetValue(sourceName, out var fbxColor))
            return fbxColor;

        return Color.white;
    }

    static Bounds? PlaceMainBrain(Transform mainBrain)
    {
        // The imported model faces -Z. Rotate it toward the learner, who approaches along +Z.
        mainBrain.localRotation = Quaternion.Euler(0f, 180f, 0f);
        mainBrain.localScale = Vector3.one;
        mainBrain.position = BrainCenter;

        if (!TryGetRendererBounds(mainBrain, out var bounds))
            return null;

        var longest = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
        if (longest > 0.0001f)
        {
            var factor = TargetLongestAxisMeters / longest;
            if (factor < 0.9f || factor > 1.1f)
                mainBrain.localScale = Vector3.one * factor;
        }

        if (!TryGetRendererBounds(mainBrain, out bounds))
            return null;

        mainBrain.position += BrainCenter - bounds.center;

        TryGetRendererBounds(mainBrain, out bounds);
        return bounds;
    }

    static void PlaceLabUi(Transform label, GameObject returnButton, GameObject taskPanel, Bounds brainBounds)
    {
        if (label != null)
            label.position = brainBounds.center + Vector3.up * (brainBounds.extents.y + 0.08f);

        var learnerEye = new Vector3(0f, 1.36f, LearnerZ);
        if (returnButton != null)
        {
            var buttonPosition = brainBounds.center + Vector3.right * (brainBounds.extents.x + 0.28f);
            buttonPosition.y = Mathf.Clamp(brainBounds.center.y - 0.02f, 0.95f, 1.35f);
            PlaceWorldCanvas(returnButton, buttonPosition, learnerEye);
        }

        if (taskPanel != null)
        {
            var panelPosition = new Vector3(-0.98f, 1.28f, brainBounds.center.z - 0.02f);
            PlaceWorldCanvas(taskPanel, panelPosition, learnerEye);
        }
    }

    static void PlaceWorldCanvas(GameObject canvasObject, Vector3 worldPosition, Vector3 viewerEye)
    {
        // A RectTransform under a normal Transform drops X/Y when the scene is saved.
        // Keep the canvas at local zero and move a plain anchor instead.
        var anchor = canvasObject.transform.parent;
        if (anchor == null || anchor.name != canvasObject.name + "Anchor")
        {
            var anchorObject = new GameObject(canvasObject.name + "Anchor");
            var lab = canvasObject.transform.parent;
            if (lab != null)
                anchorObject.transform.SetParent(lab, false);
            canvasObject.transform.SetParent(anchorObject.transform, false);
            anchor = anchorObject.transform;
        }

        var rect = canvasObject.GetComponent<RectTransform>();
        if (rect != null)
        {
            rect.localPosition = Vector3.zero;
            rect.localRotation = Quaternion.identity;
        }

        anchor.position = worldPosition;
        FaceWorldUi(anchor, viewerEye);
    }

    static void FaceWorldUi(Transform ui, Vector3 viewerEye)
    {
        var toViewer = viewerEye - ui.position;
        toViewer.y = 0f;
        if (toViewer.sqrMagnitude < 0.0001f)
            toViewer = Vector3.back;

        // World-space UI is readable from its -Z face, so aim that side at the learner.
        ui.rotation = Quaternion.LookRotation(-toViewer.normalized, Vector3.up);
    }

    static bool TryGetRendererBounds(Transform root, out Bounds bounds)
    {
        var renderers = root.GetComponentsInChildren<Renderer>(true);
        bounds = default;
        var found = false;
        foreach (var renderer in renderers)
        {
            if (!renderer.enabled)
                continue;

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

        return found;
    }

    static Transform FindEyeTransform()
    {
        var xrOrigin = GameObject.Find("XR Origin (XR Rig)");
        if (xrOrigin != null)
        {
            var camera = xrOrigin.GetComponentInChildren<Camera>(true);
            if (camera != null)
                return camera.transform;
        }

        return Camera.main != null ? Camera.main.transform : null;
    }

    static void LogPlacementReport(Transform mainBrain, Bounds? bounds)
    {
        var materialNames = new HashSet<string>();
        foreach (var renderer in mainBrain.GetComponentsInChildren<MeshRenderer>(true))
        {
            foreach (var material in renderer.sharedMaterials)
            {
                if (material == null)
                    materialNames.Add("<missing>");
                else
                    materialNames.Add($"{material.name} [{material.shader.name}]");
            }
        }

        var size = bounds.HasValue ? bounds.Value.size : Vector3.zero;
        var center = bounds.HasValue ? bounds.Value.center : Vector3.zero;
        var details = new StringBuilder();
        foreach (var renderer in mainBrain.GetComponentsInChildren<MeshRenderer>(true))
        {
            foreach (var material in renderer.sharedMaterials)
                details.AppendLine(DescribeMaterial(material));
        }

        var report =
            "Brain Lab Test scene setup complete. " +
            $"Bounds size={size} center={center} mainBrainScale={mainBrain.localScale} " +
            $"materials={string.Join(", ", materialNames.OrderBy(n => n))}\n" +
            "Imported:\n" + ImportNotes +
            "Assigned:\n" + details;
        Debug.Log(report);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ReportPath) ?? "Logs");
            File.WriteAllText(ReportPath, report);
        }
        catch (System.Exception exception)
        {
            Debug.LogWarning($"Could not write {ReportPath}: {exception.Message}");
        }
    }

    static string DescribeMaterial(Material material)
    {
        if (material == null || material.shader == null)
            return "<missing>";

        var color = material.HasProperty("_BaseColor") ? material.GetColor("_BaseColor") : Color.clear;
        var surface = material.HasProperty("_Surface") ? material.GetFloat("_Surface") : -1f;
        var metallic = material.HasProperty("_Metallic") ? material.GetFloat("_Metallic") : -1f;
        var cull = material.HasProperty("_Cull") ? material.GetFloat("_Cull") : -1f;
        return $"{material.name} shader={material.shader.name} rgba=({color.r:0.00},{color.g:0.00},{color.b:0.00},{color.a:0.00}) surface={surface} metallic={metallic} cull={cull}";
    }

    static BrainStructureNameDatabase EnsureNameDatabase(GameObject brainModelAsset)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(DatabasePath) ?? "Assets/Project/Data");

        var database = AssetDatabase.LoadAssetAtPath<BrainStructureNameDatabase>(DatabasePath);
        if (database == null)
        {
            database = ScriptableObject.CreateInstance<BrainStructureNameDatabase>();
            AssetDatabase.CreateAsset(database, DatabasePath);
        }

        var temp = Object.Instantiate(brainModelAsset);
        temp.hideFlags = HideFlags.HideAndDontSave;
        var names = temp.GetComponentsInChildren<MeshRenderer>(true)
            .Where(r => r.GetComponent<MeshFilter>() != null)
            .Select(r => r.gameObject.name)
            .Distinct()
            .OrderBy(n => n)
            .ToList();
        Object.DestroyImmediate(temp);

        database.entries.Clear();
        foreach (var technicalName in names)
        {
            var russian = BrainStructureRussianNameMap.Resolve(technicalName);
            database.entries.Add(new BrainStructureNameEntry
            {
                technicalName = technicalName,
                russianName = russian,
                needsReview = russian.StartsWith("[проверить]"),
            });
        }

        database.RebuildLookup();
        EditorUtility.SetDirty(database);
        return database;
    }

    static BrainStructureLabelDisplay EnsureLabelUi(Transform parent)
    {
        var displays = parent.GetComponentsInChildren<BrainStructureLabelDisplay>(true);
        BrainStructureLabelDisplay display = null;
        foreach (var candidate in displays)
        {
            if (display == null)
                display = candidate;
            else
                Object.DestroyImmediate(candidate.gameObject);
        }

        if (display == null)
        {
            var labelRoot = new GameObject("StructureLabel", typeof(RectTransform));
            labelRoot.transform.SetParent(parent, false);

            var canvas = labelRoot.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;

            var scaler = labelRoot.AddComponent<CanvasScaler>();
            scaler.dynamicPixelsPerUnit = 10f;

            var rect = labelRoot.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(400f, 80f);
            rect.localScale = Vector3.one * 0.0015f;

            var textGo = new GameObject("Text", typeof(RectTransform));
            textGo.transform.SetParent(labelRoot.transform, false);
            var textRect = textGo.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;

            var tmp = textGo.AddComponent<TextMeshProUGUI>();
            tmp.fontSize = 36;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.text = "Наведите на структуру";

            display = labelRoot.AddComponent<BrainStructureLabelDisplay>();
            var displaySo = new SerializedObject(display);
            displaySo.FindProperty("labelText").objectReferenceValue = tmp;
            displaySo.FindProperty("canvas").objectReferenceValue = canvas;
            displaySo.ApplyModifiedPropertiesWithoutUndo();
        }

        ApplyCyrillicFont(display.GetComponentInChildren<TextMeshProUGUI>(true));

        var existingCanvas = display.GetComponent<Canvas>();
        if (existingCanvas != null)
        {
            existingCanvas.renderMode = RenderMode.WorldSpace;
            existingCanvas.worldCamera = FindEyeCamera();
            existingCanvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1
                | AdditionalCanvasShaderChannels.Normal
                | AdditionalCanvasShaderChannels.Tangent;
        }

        return display;
    }

    static GameObject EnsureReturnButton(Transform parent, BrainModelManager manager)
    {
        var buttons = parent.GetComponentsInChildren<BrainLabReturnAllButton>(true);
        BrainLabReturnAllButton returnUi = null;
        foreach (var candidate in buttons)
        {
            if (returnUi == null)
                returnUi = candidate;
            else
                Object.DestroyImmediate(candidate.gameObject);
        }

        GameObject buttonRoot;
        Button button;
        if (returnUi == null)
        {
            buttonRoot = new GameObject("ReturnAllButton", typeof(RectTransform));
            buttonRoot.transform.SetParent(parent, false);

            var rect = buttonRoot.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(320f, 80f);
            rect.localScale = Vector3.one * 0.0015f;

            var canvas = buttonRoot.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;

            var image = buttonRoot.AddComponent<Image>();
            image.color = new Color(0.12f, 0.35f, 0.65f, 0.92f);
            button = buttonRoot.AddComponent<Button>();
            button.targetGraphic = image;

            var textGo = new GameObject("Text", typeof(RectTransform));
            textGo.transform.SetParent(buttonRoot.transform, false);
            var textRect = textGo.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;

            var tmp = textGo.AddComponent<TextMeshProUGUI>();
            tmp.fontSize = 28;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.text = "Вернуть все части";

            returnUi = buttonRoot.AddComponent<BrainLabReturnAllButton>();
        }
        else
        {
            buttonRoot = returnUi.gameObject;
            button = buttonRoot.GetComponent<Button>();
        }

        var buttonCanvas = GetOrAddComponent<Canvas>(buttonRoot);
        buttonCanvas.renderMode = RenderMode.WorldSpace;
        buttonCanvas.worldCamera = FindEyeCamera();
        buttonCanvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1
            | AdditionalCanvasShaderChannels.Normal
            | AdditionalCanvasShaderChannels.Tangent;
        GetOrAddComponent<GraphicRaycaster>(buttonRoot);
        GetOrAddComponent<TrackedDeviceGraphicRaycaster>(buttonRoot);

        ApplyCyrillicFont(buttonRoot.GetComponentInChildren<TextMeshProUGUI>(true));

        var returnSo = new SerializedObject(returnUi);
        returnSo.FindProperty("brainManager").objectReferenceValue = manager;
        returnSo.FindProperty("returnAllButton").objectReferenceValue = button;
        returnSo.ApplyModifiedPropertiesWithoutUndo();
        return buttonRoot;
    }

    static Camera FindEyeCamera()
    {
        var eye = FindEyeTransform();
        return eye != null ? eye.GetComponent<Camera>() : null;
    }

    static void PositionLearnerStart()
    {
        var origin = GameObject.Find("XR Origin (XR Rig)");
        if (origin == null)
            return;

        origin.transform.position = new Vector3(0f, 0f, LearnerZ);
        origin.transform.rotation = Quaternion.identity;
    }

    static void ConfigureEnvironment(Bounds? brainBounds)
    {
        const float width = 5.2f;
        const float depth = 19f;
        const float height = 3.05f;
        const float thick = 0.12f;
        var center = new Vector3(0f, 0f, 2f);

        var floor = GetOrCreateLabMaterial("LabFloor", new Color(0.84f, 0.86f, 0.88f), 0.18f);
        var wall = GetOrCreateLabMaterial("LabWall", new Color(0.94f, 0.95f, 0.96f), 0.08f);
        var ceiling = GetOrCreateLabMaterial("LabCeiling", new Color(0.90f, 0.92f, 0.94f), 0.06f);
        var accent = GetOrCreateLabMaterial("LabAccent", new Color(0.20f, 0.40f, 0.66f), 0.28f);
        var pedestal = GetOrCreateLabMaterial("LabPedestal", new Color(0.78f, 0.81f, 0.84f), 0.22f);

        var plane = GameObject.Find("Plane");
        if (plane != null)
        {
            plane.transform.position = new Vector3(center.x, 0f, center.z);
            plane.transform.rotation = Quaternion.identity;
            plane.transform.localScale = new Vector3(width / 10f, 1f, depth / 10f);
            var floorRenderer = plane.GetComponent<MeshRenderer>();
            if (floorRenderer != null)
                floorRenderer.sharedMaterial = floor;

            var floorCollider = plane.GetComponent<MeshCollider>();
            if (floorCollider != null)
            {
                floorCollider.convex = false;
                floorCollider.isTrigger = false;
            }
        }

        var room = FindBestRoot("LabRoom");
        for (var i = room.transform.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(room.transform.GetChild(i).gameObject);

        CreateBox(room.transform, "StartRoomBackWall", new Vector3(0f, height * 0.5f, -7f), new Vector3(width, height, thick), wall);
        CreateBox(room.transform, "StartRoomFrontLeft", new Vector3(-1.7f, height * 0.5f, -2f), new Vector3(1.8f, height, thick), wall);
        CreateBox(room.transform, "StartRoomFrontRight", new Vector3(1.7f, height * 0.5f, -2f), new Vector3(1.8f, height, thick), wall);
        CreateBox(room.transform, "StartRoomLeftWall", new Vector3(-2.6f, height * 0.5f, -4.5f), new Vector3(thick, height, 5f), wall);
        CreateBox(room.transform, "StartRoomRightWall", new Vector3(2.6f, height * 0.5f, -4.5f), new Vector3(thick, height, 5f), wall);
        CreateBox(room.transform, "CorridorLeftWall", new Vector3(-1.05f, height * 0.5f, 1.7f), new Vector3(thick, height, 7.4f), wall);
        CreateBox(room.transform, "CorridorRightWall", new Vector3(1.05f, height * 0.5f, 1.7f), new Vector3(thick, height, 7.4f), wall);
        CreateBox(room.transform, "BrainHallLeftWall", new Vector3(-2.6f, height * 0.5f, 8.2f), new Vector3(thick, height, 5.6f), wall);
        CreateBox(room.transform, "BrainHallRightWall", new Vector3(2.6f, height * 0.5f, 8.2f), new Vector3(thick, height, 5.6f), wall);
        CreateBox(room.transform, "BrainHallBackWall", new Vector3(0f, height * 0.5f, 11f), new Vector3(width, height, thick), wall);
        CreateBox(room.transform, "BrainHallDoorLeft", new Vector3(-1.75f, height * 0.5f, 5.4f), new Vector3(1.7f, height, thick), wall);
        CreateBox(room.transform, "BrainHallDoorRight", new Vector3(1.75f, height * 0.5f, 5.4f), new Vector3(1.7f, height, thick), wall);
        CreateBox(room.transform, "EntranceRoomCeiling", new Vector3(0f, height, -4.5f), new Vector3(width, thick, 5f), ceiling);
        CreateBox(room.transform, "CorridorCeiling", new Vector3(0f, height, 1.7f), new Vector3(2.1f, thick, 7.4f), ceiling);
        CreateBox(room.transform, "BrainHallCeiling", new Vector3(0f, height, 8.2f), new Vector3(width, thick, 5.6f), ceiling);
        CreateBox(room.transform, "AccentNorth", new Vector3(0f, 1.2f, 10.92f), new Vector3(width - 0.5f, 0.07f, 0.02f), accent);
        CreateBox(room.transform, "WindowPanel", new Vector3(0f, 1.85f, 10.91f), new Vector3(1.6f, 0.7f, 0.015f), accent);

        var marker = CreateBox(room.transform, "StartMark", new Vector3(0f, 0.008f, LearnerZ), new Vector3(0.46f, 0.012f, 0.46f), accent);
        var markerCollider = marker.GetComponent<Collider>();
        if (markerCollider != null)
            Object.DestroyImmediate(markerCollider);

        if (brainBounds.HasValue)
            BuildPedestal(room.transform, brainBounds.Value, pedestal, accent);
    }

    static void EnsureDoorControl()
    {
        var room = GameObject.Find("LabRoom");
        if (room == null)
            return;

        var oldDoor = room.transform.Find("BrainHallDoorPivot");
        if (oldDoor != null)
            Object.DestroyImmediate(oldDoor.gameObject);
        var oldButton = room.transform.Find("DoorButton");
        if (oldButton != null)
            Object.DestroyImmediate(oldButton.gameObject);

        var accent = AssetDatabase.LoadAssetAtPath<Material>("Assets/Project/Materials/Lab/LabAccent.mat");
        var pedestal = AssetDatabase.LoadAssetAtPath<Material>("Assets/Project/Materials/Lab/LabPedestal.mat");
        var pivot = new GameObject("BrainHallDoorPivot");
        pivot.transform.SetParent(room.transform, false);
        pivot.transform.position = new Vector3(-0.8f, 0f, 5.4f);
        var leaf = CreateBox(pivot.transform, "DoorLeaf", new Vector3(0f, 1.2f, 5.4f), new Vector3(1.6f, 2.4f, 0.12f), pedestal != null ? pedestal : accent);
        leaf.transform.SetParent(pivot.transform, false);
        leaf.transform.localPosition = new Vector3(0.8f, 1.2f, 0f);
        var doorCollider = leaf.GetComponent<BoxCollider>();
        if (doorCollider != null)
            doorCollider.isTrigger = false;
        var doorBody = leaf.AddComponent<Rigidbody>();
        doorBody.isKinematic = true;
        doorBody.useGravity = false;
        var door = pivot.AddComponent<BrainLabDoor>();
        var doorSerialized = new SerializedObject(door);
        doorSerialized.FindProperty("doorLeaf").objectReferenceValue = leaf.transform;
        doorSerialized.ApplyModifiedPropertiesWithoutUndo();

        var button = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        button.name = "DoorButton";
        button.transform.SetParent(room.transform, false);
        button.transform.position = new Vector3(-0.84f, 1.3f, 3.8f);
        button.transform.localScale = Vector3.one * 0.18f;
        if (button.GetComponent<Renderer>() != null && accent != null)
            button.GetComponent<Renderer>().sharedMaterial = accent;
        var interactable = button.AddComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRSimpleInteractable>();
        var body = button.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        var buttonAction = button.AddComponent<BrainLabDoorButton>();
        var buttonSerialized = new SerializedObject(buttonAction);
        buttonSerialized.FindProperty("door").objectReferenceValue = door;
        buttonSerialized.ApplyModifiedPropertiesWithoutUndo();
        interactable.enabled = true;
    }

    static void EnsureStartMenu(Transform parent)
    {
        var oldMenu = parent.Find("StartMenu");
        if (oldMenu != null)
            Object.DestroyImmediate(oldMenu.gameObject);

        var menu = new GameObject("StartMenu", typeof(RectTransform));
        menu.transform.SetParent(parent, false);
        menu.transform.position = new Vector3(0f, 1.55f, -4.15f);
        menu.transform.rotation = Quaternion.identity;
        menu.transform.localScale = Vector3.one * 0.002f;
        var canvas = menu.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = FindEyeCamera();
        canvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1
            | AdditionalCanvasShaderChannels.Normal | AdditionalCanvasShaderChannels.Tangent;
        menu.AddComponent<GraphicRaycaster>();
        menu.AddComponent<TrackedDeviceGraphicRaycaster>();
        var background = menu.AddComponent<Image>();
        background.color = new Color(0.06f, 0.10f, 0.16f, 0.96f);
        menu.GetComponent<RectTransform>().sizeDelta = new Vector2(720f, 440f);

        var titleObject = new GameObject("Title", typeof(RectTransform));
        titleObject.transform.SetParent(menu.transform, false);
        var titleRect = titleObject.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.08f, 0.52f);
        titleRect.anchorMax = new Vector2(0.92f, 0.92f);
        titleRect.offsetMin = Vector2.zero;
        titleRect.offsetMax = Vector2.zero;
        var title = titleObject.AddComponent<TextMeshProUGUI>();
        title.text = "АНАТОМИЧЕСКАЯ ЛАБОРАТОРИЯ";
        title.fontSize = 36;
        title.fontStyle = FontStyles.Bold;
        title.alignment = TextAlignmentOptions.Center;
        title.color = Color.white;
        ApplyCyrillicFont(title);

        var buttonObject = new GameObject("StartButton", typeof(RectTransform));
        buttonObject.transform.SetParent(menu.transform, false);
        var buttonRect = buttonObject.GetComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(0.2f, 0.16f);
        buttonRect.anchorMax = new Vector2(0.8f, 0.42f);
        buttonRect.offsetMin = Vector2.zero;
        buttonRect.offsetMax = Vector2.zero;
        var buttonImage = buttonObject.AddComponent<Image>();
        buttonImage.color = new Color(0.16f, 0.42f, 0.72f, 1f);
        var button = buttonObject.AddComponent<Button>();
        button.targetGraphic = buttonImage;

        var buttonTextObject = new GameObject("Text", typeof(RectTransform));
        buttonTextObject.transform.SetParent(buttonObject.transform, false);
        var buttonTextRect = buttonTextObject.GetComponent<RectTransform>();
        buttonTextRect.anchorMin = Vector2.zero;
        buttonTextRect.anchorMax = Vector2.one;
        buttonTextRect.offsetMin = Vector2.zero;
        buttonTextRect.offsetMax = Vector2.zero;
        var buttonText = buttonTextObject.AddComponent<TextMeshProUGUI>();
        buttonText.text = "НАЧАТЬ";
        buttonText.fontSize = 32;
        buttonText.fontStyle = FontStyles.Bold;
        buttonText.alignment = TextAlignmentOptions.Center;
        buttonText.color = Color.white;
        ApplyCyrillicFont(buttonText);

        var startMenu = menu.AddComponent<BrainLabStartMenu>();
        var serialized = new SerializedObject(startMenu);
        serialized.FindProperty("startButton").objectReferenceValue = button;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    static void EnsureChallengeMenu(Transform parent, BrainLabFindTask task)
    {
        var oldAnchor = parent.Find("ChallengeMenuAnchor");
        if (oldAnchor != null)
            Object.DestroyImmediate(oldAnchor.gameObject);
        var oldMenu = parent.Find("ChallengeMenu");
        if (oldMenu != null)
            Object.DestroyImmediate(oldMenu.gameObject);

        var menu = new GameObject("ChallengeMenu", typeof(RectTransform));
        menu.transform.SetParent(parent, false);
        var rect = menu.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(740f, 460f);
        rect.localScale = Vector3.one * 0.0013f;
        var canvas = menu.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = FindEyeCamera();
        canvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1
            | AdditionalCanvasShaderChannels.Normal | AdditionalCanvasShaderChannels.Tangent;
        menu.AddComponent<GraphicRaycaster>();
        menu.AddComponent<TrackedDeviceGraphicRaycaster>();
        var background = menu.AddComponent<Image>();
        background.color = new Color(0.96f, 0.97f, 0.99f, 0.98f);

        var title = CreateTmp("Title", menu.transform, 34, FontStyles.Bold, new Color(0.12f, 0.22f, 0.36f), TextAlignmentOptions.Center);
        SetAnchored(title.rectTransform, new Vector2(0.08f, 0.74f), new Vector2(0.92f, 0.92f));
        title.text = "ВЫБЕРИТЕ РЕЖИМ ПОИСКА";

        var description = CreateTmp("Description", menu.transform, 23, FontStyles.Normal, new Color(0.2f, 0.27f, 0.36f), TextAlignmentOptions.Center);
        SetAnchored(description.rectTransform, new Vector2(0.1f, 0.62f), new Vector2(0.9f, 0.73f));
        description.text = "Выберите части мозга с помощью контроллера.";

        var guidedButton = CreateChallengeButton(menu.transform, "GuidedButton", new Vector2(0.12f, 0.37f), new Vector2(0.88f, 0.56f),
            "ОБЫЧНЫЙ РЕЖИМ — 3 ЧАСТИ", new Color(0.18f, 0.40f, 0.66f));
        var speedButton = CreateChallengeButton(menu.transform, "SpeedButton", new Vector2(0.12f, 0.12f), new Vector2(0.88f, 0.31f),
            "НА СКОРОСТЬ — 5 ЧАСТЕЙ", new Color(0.13f, 0.58f, 0.42f));

        var challengeMenu = menu.AddComponent<BrainLabChallengeMenu>();
        var serialized = new SerializedObject(challengeMenu);
        serialized.FindProperty("task").objectReferenceValue = task;
        serialized.FindProperty("guidedButton").objectReferenceValue = guidedButton;
        serialized.FindProperty("speedButton").objectReferenceValue = speedButton;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        PlaceWorldCanvas(menu, new Vector3(0f, 1.42f, 6.35f), new Vector3(0f, 1.36f, LearnerZ));
    }

    static Button CreateChallengeButton(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, string label, Color color)
    {
        var buttonRect = CreateUiRect(name, parent, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
        var image = buttonRect.gameObject.AddComponent<Image>();
        image.color = color;
        var button = buttonRect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var text = CreateTmp("Text", buttonRect, 25, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
        Stretch(text.rectTransform);
        text.text = label;
        return button;
    }

    static void BuildPedestal(Transform room, Bounds brainBounds, Material pedestal, Material accent)
    {
        var top = brainBounds.min.y - 0.012f;
        var height = Mathf.Max(0.35f, top);
        var columnHeight = Mathf.Max(0.2f, height - 0.1f);
        var x = brainBounds.center.x;
        var z = brainBounds.center.z;

        CreateBox(room, "PedestalBase", new Vector3(x, 0.04f, z), new Vector3(0.56f, 0.08f, 0.56f), pedestal);
        CreateBox(room, "PedestalColumn", new Vector3(x, 0.08f + columnHeight * 0.5f, z), new Vector3(0.34f, columnHeight, 0.34f), pedestal);
        CreateBox(room, "PedestalTop", new Vector3(x, top - 0.012f, z), new Vector3(0.46f, 0.028f, 0.46f), accent);
    }

    static void ConfigureLighting()
    {
        var lightGo = GameObject.Find("Directional Light");
        if (lightGo != null)
        {
            var light = lightGo.GetComponent<Light>();
            if (light != null)
            {
                light.type = LightType.Directional;
                light.intensity = 1.05f;
                light.color = new Color(1f, 0.97f, 0.93f);
                // Shadows off so the closed room is not a black box. Interior lights add shape.
                light.shadows = LightShadows.None;
            }

            lightGo.transform.rotation = Quaternion.Euler(58f, -28f, 0f);
            if (light != null)
                RenderSettings.sun = light;
        }

        var fill = GameObject.Find("BrainLab Fill Light");
        if (fill == null)
            fill = new GameObject("BrainLab Fill Light");

        var fillLight = GetOrAddComponent<Light>(fill);
        fillLight.type = LightType.Directional;
        fillLight.intensity = 0.35f;
        fillLight.color = new Color(0.78f, 0.86f, 1f);
        fillLight.shadows = LightShadows.None;
        fill.transform.rotation = Quaternion.Euler(24f, 150f, 0f);

        var room = GameObject.Find("LabRoom");
        var roomTransform = room != null ? room.transform : null;
        CreateInteriorLight(roomTransform, "Lab Light Brain", new Vector3(0f, 2.55f, BrainCenter.z), new Color(1f, 0.97f, 0.92f), 6.5f);
        CreateInteriorLight(roomTransform, "Lab Light Learner", new Vector3(0f, 2.55f, LearnerZ + 0.35f), new Color(0.90f, 0.94f, 1f), 4.5f);

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.52f, 0.55f, 0.58f);
        RenderSettings.ambientIntensity = 1f;
        RenderSettings.reflectionIntensity = 0.35f;
        RenderSettings.fog = false;

        var skybox = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/Project/Materials/Skybox/Hub Skybox Blue 2.mat");
        if (skybox != null)
            RenderSettings.skybox = skybox;
    }

    static void CreateInteriorLight(Transform parent, string name, Vector3 position, Color color, float intensity)
    {
        Transform existing = null;
        if (parent != null)
            existing = parent.Find(name);

        var go = existing != null ? existing.gameObject : new GameObject(name);
        if (parent != null)
            go.transform.SetParent(parent, false);

        go.transform.position = position;
        var light = GetOrAddComponent<Light>(go);
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = 6.5f;
        light.shadows = LightShadows.Soft;
        light.shadowStrength = 0.45f;
    }

    static GameObject CreateBox(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, true);
        go.transform.position = position;
        go.transform.rotation = Quaternion.identity;
        go.transform.localScale = scale;
        var renderer = go.GetComponent<MeshRenderer>();
        if (renderer != null && material != null)
            renderer.sharedMaterial = material;
        return go;
    }

    static Material GetOrCreateLabMaterial(string name, Color color, float smoothness)
    {
        const string folder = "Assets/Project/Materials/Lab";
        Directory.CreateDirectory(folder);
        var path = $"{folder}/{name}.mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            return existing;

        var material = existing != null ? existing : new Material(shader);
        material.shader = shader;
        material.name = name;
        ApplyOpaqueLit(material, color, smoothness);
        material.SetFloat("_Cull", 2f);
        material.doubleSidedGI = false;

        if (existing == null)
            AssetDatabase.CreateAsset(material, path);
        else
            EditorUtility.SetDirty(material);

        return material;
    }

    static void EnsureOutwardNormals(GameObject brainAsset)
    {
        if (brainAsset == null)
            return;

        var inward = 0;
        var sampled = 0;
        foreach (var filter in brainAsset.GetComponentsInChildren<MeshFilter>(true))
        {
            var mesh = filter.sharedMesh;
            if (mesh == null)
                continue;

            sampled++;
            if (NormalsMostlyInward(mesh))
                inward++;
        }

        Debug.Log($"Brain normal check on imported asset: inward {inward}/{sampled}");
        if (sampled == 0 || inward * 2 < sampled)
            return;

        var importer = AssetImporter.GetAtPath(BrainModelPath) as ModelImporter;
        if (importer == null || importer.importNormals == ModelImporterNormals.Calculate)
            return;

        importer.importNormals = ModelImporterNormals.Calculate;
        importer.importTangents = ModelImporterTangents.CalculateMikk;
        importer.SaveAndReimport();
    }

    static bool NormalsMostlyInward(Mesh mesh)
    {
        if (!mesh.isReadable)
            return false;

        var normals = mesh.normals;
        var vertices = mesh.vertices;
        if (normals == null || vertices == null || normals.Length == 0 || normals.Length != vertices.Length)
            return false;

        var center = mesh.bounds.center;
        var step = Mathf.Max(1, vertices.Length / 300);
        var sum = 0f;
        var count = 0;
        for (var i = 0; i < vertices.Length; i += step)
        {
            var normal = normals[i];
            var fromCenter = vertices[i] - center;
            if (normal.sqrMagnitude < 1e-8f || fromCenter.sqrMagnitude < 1e-8f)
                continue;

            sum += Vector3.Dot(normal.normalized, fromCenter.normalized);
            count++;
        }

        return count > 8 && sum / count < -0.12f;
    }

    static GameObject EnsureFindTask(Transform parent, BrainModelManager manager, Transform brainRoot)
    {
        var existing = parent.GetComponentsInChildren<BrainLabFindTask>(true);
        for (var i = 0; i < existing.Length; i++)
            Object.DestroyImmediate(existing[i].gameObject);

        var staleAnchor = parent.Find("TaskPanelAnchor");
        if (staleAnchor != null)
            Object.DestroyImmediate(staleAnchor.gameObject);

        var steps = PickFindSteps(brainRoot, 3);
        var speedSteps = PickFindSteps(brainRoot, 5);
        var panel = CreateTaskPanel(parent, out var title, out var progress, out var prompt, out var feedback, out var button);
        var task = panel.AddComponent<BrainLabFindTask>();
        var serialized = new SerializedObject(task);
        serialized.FindProperty("brainManager").objectReferenceValue = manager;
        serialized.FindProperty("titleText").objectReferenceValue = title;
        serialized.FindProperty("progressText").objectReferenceValue = progress;
        serialized.FindProperty("promptText").objectReferenceValue = prompt;
        serialized.FindProperty("feedbackText").objectReferenceValue = feedback;
        serialized.FindProperty("restartButton").objectReferenceValue = button;
        serialized.FindProperty("taskCanvas").objectReferenceValue = panel.GetComponent<Canvas>();
        PopulateTaskSteps(serialized.FindProperty("steps"), steps);
        PopulateTaskSteps(serialized.FindProperty("speedSteps"), speedSteps);

        serialized.ApplyModifiedPropertiesWithoutUndo();
        return panel;
    }

    static void PopulateTaskSteps(SerializedProperty property, List<(string technicalBase, string russianName, string hint)> source)
    {
        property.arraySize = source.Count;
        for (var i = 0; i < source.Count; i++)
        {
            var element = property.GetArrayElementAtIndex(i);
            element.FindPropertyRelative("technicalBase").stringValue = source[i].technicalBase;
            element.FindPropertyRelative("russianName").stringValue = source[i].russianName;
            element.FindPropertyRelative("hint").stringValue = source[i].hint;
        }
    }

    static List<(string technicalBase, string russianName, string hint)> PickFindSteps(Transform brainRoot, int count)
    {
        var present = new HashSet<string>();
        if (brainRoot != null)
        {
            foreach (var renderer in brainRoot.GetComponentsInChildren<MeshRenderer>(true))
                present.Add(renderer.gameObject.name);
        }

        var candidates = new (string technicalBase, string russianName, string hint)[]
        {
            ("Frontal Lobe", "Лобная доля", "Она занимает переднюю часть полушария."),
            ("Cerebellum", "Мозжечок", "Он расположен сзади и ниже больших полушарий."),
            ("Temporal Lobe", "Височная доля", "Она находится на боковой поверхности, ниже лобной доли."),
            ("Parietal Lobe", "Теменная доля", "Она лежит на верхней поверхности, позади лобной доли."),
            ("Occipital Lobe", "Затылочная доля", "Она находится в задней части полушария."),
            ("Thalamus", "Таламус", "Он лежит в глубине, ближе к центру мозга."),
            ("Hippocampal Formation", "Гиппокампальная формация", "Она находится в медиальной части височной доли."),
        };

        var picked = new List<(string, string, string)>();
        foreach (var candidate in candidates)
        {
            var found = present.Count == 0 || present.Any(name => BrainLabFindTask.Matches(name, candidate.technicalBase));
            if (!found)
                continue;

            picked.Add(candidate);
            if (picked.Count == count)
                break;
        }

        return picked;
    }

    static GameObject CreateTaskPanel(
        Transform parent,
        out TextMeshProUGUI title,
        out TextMeshProUGUI progress,
        out TextMeshProUGUI prompt,
        out TextMeshProUGUI feedback,
        out Button button)
    {
        var panel = new GameObject("TaskPanel", typeof(RectTransform));
        panel.transform.SetParent(parent, false);
        var rect = panel.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(760f, 460f);
        rect.localScale = Vector3.one * 0.00115f;

        var canvas = panel.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = FindEyeCamera();
        canvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1
            | AdditionalCanvasShaderChannels.Normal
            | AdditionalCanvasShaderChannels.Tangent;
        panel.AddComponent<GraphicRaycaster>();
        panel.AddComponent<TrackedDeviceGraphicRaycaster>();

        var background = panel.AddComponent<Image>();
        background.color = new Color(0.96f, 0.97f, 0.98f, 0.96f);

        var header = CreateUiRect("Header", panel.transform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -78f), Vector2.zero);
        var headerImage = header.gameObject.AddComponent<Image>();
        headerImage.color = new Color(0.18f, 0.38f, 0.64f, 1f);
        title = CreateTmp("Title", header, 34, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
        Stretch(title.rectTransform);
        title.text = "Анатомическая лаборатория";

        progress = CreateTmp("Progress", panel.transform, 26, FontStyles.Normal, new Color(0.18f, 0.32f, 0.52f), TextAlignmentOptions.Center);
        SetAnchored(progress.rectTransform, new Vector2(0.06f, 0.62f), new Vector2(0.94f, 0.76f));
        progress.text = "Задание 1 из 3";

        prompt = CreateTmp("Prompt", panel.transform, 32, FontStyles.Bold, new Color(0.12f, 0.14f, 0.18f), TextAlignmentOptions.Center);
        SetAnchored(prompt.rectTransform, new Vector2(0.06f, 0.42f), new Vector2(0.94f, 0.62f));
        prompt.text = "Найдите: Лобная доля";

        feedback = CreateTmp("Feedback", panel.transform, 24, FontStyles.Normal, new Color(0.22f, 0.28f, 0.36f), TextAlignmentOptions.Center);
        SetAnchored(feedback.rectTransform, new Vector2(0.08f, 0.24f), new Vector2(0.92f, 0.42f));
        feedback.text = "Выберите структуру на модели.";

        var buttonGo = CreateUiRect("RestartButton", panel.transform, new Vector2(0.22f, 0.06f), new Vector2(0.78f, 0.2f), Vector2.zero, Vector2.zero);
        var buttonImage = buttonGo.gameObject.AddComponent<Image>();
        buttonImage.color = new Color(0.18f, 0.40f, 0.66f, 1f);
        button = buttonGo.gameObject.AddComponent<Button>();
        button.targetGraphic = buttonImage;
        var buttonLabel = CreateTmp("Text", buttonGo, 26, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
        Stretch(buttonLabel.rectTransform);
        buttonLabel.text = "Начать заново";
        return panel;
    }

    static RectTransform CreateUiRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
        return rect;
    }

    static TextMeshProUGUI CreateTmp(string name, Transform parent, float fontSize, FontStyles style, Color color, TextAlignmentOptions alignment)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.text = name;
        ApplyCyrillicFont(tmp);
        return tmp;
    }

    static void ApplyCyrillicFont(TextMeshProUGUI text)
    {
        if (text == null)
            return;

        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
            "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        if (font != null)
            text.font = font;
    }

    static void SetAnchored(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    static void Stretch(RectTransform rect)
    {
        SetAnchored(rect, Vector2.zero, Vector2.one);
    }

    static GameObject FindBestRoot(string name)
    {
        GameObject best = null;
        var extras = new List<GameObject>();
        foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            if (root.name != name)
                continue;

            if (best == null || root.transform.childCount > best.transform.childCount)
            {
                if (best != null)
                    extras.Add(best);
                best = root;
            }
            else
            {
                extras.Add(root);
            }
        }

        foreach (var extra in extras)
            Object.DestroyImmediate(extra);

        return best != null ? best : new GameObject(name);
    }

    static GameObject FindOrCreateChild(Transform parent, string name)
    {
        Transform found = null;
        var extras = new List<GameObject>();
        for (var i = 0; i < parent.childCount; i++)
        {
            var child = parent.GetChild(i);
            if (child.name != name)
                continue;

            if (found == null)
                found = child;
            else
                extras.Add(child.gameObject);
        }

        var strayRoots = new List<GameObject>();
        foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            if (root.name == name)
                strayRoots.Add(root);
        }

        foreach (var stray in strayRoots)
        {
            if (found == null)
            {
                stray.transform.SetParent(parent, false);
                found = stray.transform;
            }
            else
            {
                extras.Add(stray);
            }
        }

        foreach (var extra in extras)
            Object.DestroyImmediate(extra);

        if (found != null)
            return found.gameObject;

        var created = new GameObject(name);
        created.transform.SetParent(parent, false);
        return created;
    }

    static void RemoveDuplicateComponents<T>(GameObject go) where T : Component
    {
        var existing = go.GetComponents<T>();
        for (var i = 1; i < existing.Length; i++)
            Object.DestroyImmediate(existing[i]);
    }

    static T GetOrAddComponent<T>(GameObject go) where T : Component
    {
        var component = go.GetComponent<T>();
        return component != null ? component : go.AddComponent<T>();
    }
}
#endif

