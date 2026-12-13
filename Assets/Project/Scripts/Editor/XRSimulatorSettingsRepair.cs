#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>Assigns the XRI simulator prefab through Unity's asset database.</summary>
[InitializeOnLoad]
static class XRSimulatorSettingsRepair
{
    const string SettingsPath = "Assets/XRI/Settings/Resources/XRDeviceSimulatorSettings.asset";
    const string SimulatorPrefabPath = "Assets/Samples/XR Interaction Toolkit/3.6.1/XR Interaction Simulator/XR Interaction Simulator.prefab";

    static XRSimulatorSettingsRepair()
    {
        EditorApplication.delayCall += EnsureSettings;
    }

    static void EnsureSettings()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += EnsureSettings;
            return;
        }

        var settings = AssetDatabase.LoadAssetAtPath<Object>(SettingsPath);
        var simulatorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SimulatorPrefabPath);
        if (settings == null || simulatorPrefab == null)
        {
            Debug.LogError("XR Interaction Simulator settings or prefab could not be loaded. Check the XRI sample import.");
            return;
        }

        if (simulatorPrefab.GetComponent("XRInteractionSimulator") == null)
        {
            Debug.LogError($"The prefab at {SimulatorPrefabPath} does not contain XRInteractionSimulator.", simulatorPrefab);
            return;
        }

        var serializedSettings = new SerializedObject(settings);
        serializedSettings.FindProperty("m_AutomaticallyInstantiateSimulatorPrefab").boolValue = true;
        serializedSettings.FindProperty("m_AutomaticallyInstantiateInEditorOnly").boolValue = true;
        serializedSettings.FindProperty("m_UseClassic").boolValue = false;
        serializedSettings.FindProperty("m_SimulatorPrefab").objectReferenceValue = simulatorPrefab;
        serializedSettings.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssets();
    }
}
#endif
