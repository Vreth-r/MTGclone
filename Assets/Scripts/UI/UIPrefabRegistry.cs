using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ScriptableObject that maps string keys to UI prefabs.
/// Create via: Assets > Create > CardGameUI > Prefab Registry
/// </summary>
[CreateAssetMenu(menuName = "CardGameUI/Prefab Registry", fileName = "UIPrefabRegistry")]
public class UIPrefabRegistry : ScriptableObject
{
    [Serializable]
    public struct Entry
    {
        public string Key;
        public GameObject Prefab;
    }

    [SerializeField] private List<Entry> _entries = new();

    private Dictionary<string, GameObject> _lookup;

    private void OnEnable() => BuildLookup();

    private void BuildLookup()
    {
        _lookup = new Dictionary<string, GameObject>(_entries.Count);
        foreach (var e in _entries)
        {
            if (string.IsNullOrEmpty(e.Key) || e.Prefab == null) continue;
            if (!_lookup.TryAdd(e.Key, e.Prefab))
                Debug.LogWarning($"[UIRegistry] Duplicate key: {e.Key}");
        }
    }

    public bool TryGet(string key, out GameObject prefab)
    {
        if (_lookup == null) BuildLookup();
        return _lookup.TryGetValue(key, out prefab);
    }

    public GameObject Get(string key)
    {
        if (!TryGet(key, out var prefab))
            throw new KeyNotFoundException($"[UIRegistry] No prefab registered for key '{key}'");
        return prefab;
    }

    public bool Has(string key)
    {
        if (_lookup == null) BuildLookup();
        return _lookup.ContainsKey(key);
    }

#if UNITY_EDITOR
        // Convenience for editor tooling
        public void Register(string key, GameObject prefab)
        {
            _entries.RemoveAll(e => e.Key == key);
            _entries.Add(new Entry { Key = key, Prefab = prefab });
            BuildLookup();
            UnityEditor.EditorUtility.SetDirty(this);
        }
#endif
}