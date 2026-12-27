using System.Collections.Generic;
using UnityEngine;

/// <summary>One cheat/mod toggle (e.g. "Freeze NPC", "Unlimited Health").</summary>
[System.Serializable]
public class Mod
{
    public int index;
    public string name;
    public bool isActivated;
}

/// <summary>Asset listing every mod and whether it is switched on.</summary>
[CreateAssetMenu(fileName = "ModList", menuName = "ScriptableObjects/ModList", order = 2)]
public class ModList : ScriptableObject
{
    public List<Mod> mods = new List<Mod>();

    public bool IsActive(string modName)
    {
        foreach (var m in mods)
            if (m != null && m.isActivated && string.Equals(m.name, modName, System.StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    public bool IsActive(int index)
    {
        foreach (var m in mods)
            if (m != null && m.index == index) return m.isActivated;
        return false;
    }

    public void SetActive(string modName, bool on)
    {
        foreach (var m in mods)
            if (m != null && string.Equals(m.name, modName, System.StringComparison.OrdinalIgnoreCase)) { m.isActivated = on; return; }
        mods.Add(new Mod { index = mods.Count, name = modName, isActivated = on });
    }
}
