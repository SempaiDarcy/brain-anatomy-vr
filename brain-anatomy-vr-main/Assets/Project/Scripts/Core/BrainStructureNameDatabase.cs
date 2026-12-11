using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "BrainStructureNameDatabase", menuName = "Brain Anatomy/Structure Name Database")]
public class BrainStructureNameDatabase : ScriptableObject
{
    public List<BrainStructureNameEntry> entries = new();

    readonly Dictionary<string, BrainStructureNameEntry> _lookup = new(StringComparer.Ordinal);

    void OnEnable() => RebuildLookup();

    public void RebuildLookup()
    {
        _lookup.Clear();
        foreach (var entry in entries)
        {
            if (entry == null || string.IsNullOrWhiteSpace(entry.technicalName))
                continue;

            _lookup[entry.technicalName] = entry;
        }
    }

    public bool TryGetEntry(string technicalName, out BrainStructureNameEntry entry)
    {
        if (_lookup.Count == 0)
            RebuildLookup();

        return _lookup.TryGetValue(technicalName, out entry);
    }

    public string GetDisplayName(string technicalName)
    {
        if (TryGetEntry(technicalName, out var entry) && !string.IsNullOrWhiteSpace(entry.russianName))
            return entry.russianName;

        return BrainStructureRussianNameMap.Resolve(technicalName);
    }
}
