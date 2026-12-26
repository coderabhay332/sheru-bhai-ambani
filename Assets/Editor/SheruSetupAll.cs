using UnityEditor;

public static class SheruSetupAll
{
    [MenuItem("Sheru Bhai/Setup All (Full Run)")]
    public static void SetupAll()
    {
        SheruAssetImporter.ImportAll();
        SheruPrefabWirer.WireAll();
        SheruAudioWirer.WireAudio();
        SheruSceneBuilder.BuildScene();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }
}
