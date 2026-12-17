using System.Collections.Generic;
using System.Linq;
using TMPro;
using System.IO;
using UnityEngine.TextCore.LowLevel;
using UnityEngine;

public static class UiFontProvider
{
    static TMP_FontAsset font;
    public static TMP_FontAsset FontAsset
    {
        get
        {
            if(font) return font;
            Resources.Load<Shader>("CampusText");
#if UNITY_WEBGL && !UNITY_EDITOR
            // Browsers cannot open an arbitrary OS font file by family name.
            var web=Resources.Load<Font>("CampusWeb");
            if(!web) throw new System.InvalidOperationException("Missing CampusWeb font. Build using BuildGame.Build.");
            font=TMP_FontAsset.CreateFontAsset(web);
            font.isMultiAtlasTexturesEnabled=true;
            font.atlasPopulationMode=AtlasPopulationMode.Dynamic;
#else
            font=Open(new[]{"Avenir Next","Segoe UI","Arial","Liberation Sans"},new[]{"Avenir Next.ttc","segoeui.ttf","Arial.ttf","LiberationSans-Regular.ttf"});
            var han=Open(new[]{"PingFang SC","Microsoft YaHei","SimHei","Heiti SC","Hiragino Sans GB","Noto Sans CJK SC"},new[]{"PingFang.ttc","msyh.ttc","STHeiti Medium.ttc","simhei.ttf","Hiragino Sans GB.ttc","NotoSansCJK-Regular.ttc","Arial Unicode.ttf"});
            font.fallbackFontAssetTable=new List<TMP_FontAsset>{han};
#endif
            return font;
        }
    }

    static TMP_FontAsset Open(string[] names,string[] files)
    {
        var installed=Font.GetOSInstalledFontNames();
        string[] faces=names.Where(installed.Contains).ToArray();
        var source=Font.CreateDynamicFontFromOSFont(faces.Length>0?faces:names,24);
        FontEngine.InitializeFontEngine();
        // Unity 2022 on macOS may return a dynamic wrapper with no font data
        // for TextCore. Reopen the installed face by path in that case.
        if(FontEngine.LoadFontFace(source,90)!=FontEngineError.Success)
        {
            var paths=Font.GetPathsToOSFonts();
            var path=files.Select(file=>paths.FirstOrDefault(p=>Path.GetFileName(p).Equals(file,
                System.StringComparison.OrdinalIgnoreCase))).FirstOrDefault(File.Exists);
            if(path==null) throw new System.InvalidOperationException("Missing local font "+string.Join(", ",names));
            source=new Font(path);
        }
        var asset=TMP_FontAsset.CreateFontAsset(source);
        if(!asset) throw new System.InvalidOperationException("Cannot load OS font "+string.Join(", ",names));
        asset.name=asset.faceInfo.familyName;
        asset.isMultiAtlasTexturesEnabled=true;
        asset.atlasPopulationMode=AtlasPopulationMode.Dynamic;
        Debug.Log("Campus UI font "+asset.name+" / "+asset.faceInfo.styleName);
        return asset;
    }
}
