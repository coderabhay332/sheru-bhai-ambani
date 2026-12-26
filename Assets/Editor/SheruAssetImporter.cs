using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>Copies ripped prefabs and animator controllers into the project.</summary>
public static class SheruAssetImporter
{
    const string RippedRoot = "/root/sheru_ripped/ExportedProject/Assets";

    [MenuItem("Sheru Bhai/Import All Assets")]
    public static void ImportAll()
    {
        int a = CopyFiles(RippedRoot + "/GameObject", "Assets/Prefabs", "*.prefab");
        int b = CopyFiles(RippedRoot + "/AnimatorController", "Assets/AnimatorController", "*.controller");
        AssetDatabase.Refresh();
        Debug.Log($"[SheruAssetImporter] Copied {a} prefabs and {b} controllers (existing files are kept).");
    }

    static int CopyFiles(string srcDir, string dstDir, string pattern)
    {
        if (!Directory.Exists(srcDir))
        {
            Debug.LogWarning($"[SheruAssetImporter] Source not found or not readable: {srcDir}. Using files already in {dstDir}.");
            return 0;
        }
        Directory.CreateDirectory(dstDir);
        int count = 0;
        foreach (var src in Directory.GetFiles(srcDir, pattern))
        {
            string dst = Path.Combine(dstDir, Path.GetFileName(src));
            if (!File.Exists(dst)) { FileUtil.CopyFileOrDirectory(src, dst); count++; }
            // Keep the original .meta so GUID references between ripped assets survive.
            string srcMeta = src + ".meta", dstMeta = dst + ".meta";
            if (File.Exists(srcMeta) && !File.Exists(dstMeta)) FileUtil.CopyFileOrDirectory(srcMeta, dstMeta);
        }
        return count;
    }
}
