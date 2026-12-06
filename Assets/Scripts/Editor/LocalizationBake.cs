using System.IO;
using UnityEditor;

internal sealed class LocalizationBake : AssetPostprocessor
{
    internal const string Source="Assets/Data/Localization_EN_ZH.json";
    internal const string Mirror="Assets/Resources/Localization_EN_ZH.json";

    static void OnPostprocessAllAssets(string[] imported,string[] deleted,string[] moved,string[] movedFrom)
    {
        if(System.Array.IndexOf(imported,Source)<0 || File.Exists(Mirror) && File.ReadAllText(Source)==File.ReadAllText(Mirror)) return;
        File.Copy(Source,Mirror,true);
        AssetDatabase.ImportAsset(Mirror);
    }
}
