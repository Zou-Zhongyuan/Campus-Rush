using System;
using System.Collections.Generic;
using UnityEngine;

public static class Localization
{
    public const string ResourceName="Localization_EN_ZH";
    const string Preference="dispatch.language";
    [Serializable] sealed class Entry { public string key="", value=""; }
    [Serializable] sealed class Catalog { public Entry[] en=Array.Empty<Entry>(), zh=Array.Empty<Entry>(); }
    static Dictionary<string,string> english, chinese;
    static bool useChinese;

    static Dictionary<string,string> Index(Entry[] entries)
    {
        var result=new Dictionary<string,string>(StringComparer.Ordinal);
        foreach(var entry in entries)
        {
            if(entry==null || string.IsNullOrWhiteSpace(entry.key) || string.IsNullOrWhiteSpace(entry.value))
                throw new InvalidOperationException("Empty localization key or value.");
            result.Add(entry.key,entry.value);
        }
        return result;
    }

    public static void Load()
    {
        var asset=Resources.Load<TextAsset>(ResourceName);
        if(!asset) throw new InvalidOperationException("Missing runtime localization catalog.");
        var catalog=JsonUtility.FromJson<Catalog>(asset.text);
        var en=Index(catalog.en);
        var zh=Index(catalog.zh);
        if(en.Count==0 || !new HashSet<string>(en.Keys).SetEquals(zh.Keys))
            throw new InvalidOperationException("English and Chinese localization keys differ.");
        english=en;
        chinese=zh;
        useChinese=PlayerPrefs.GetString(Preference,"en")=="zh";
    }

    public static int Count => english.Count;
    public static bool Chinese { get { if(english==null) Load(); return useChinese; } }

    public static void SetChinese(bool enabled, bool persist=true)
    {
        if(english==null) Load();
        useChinese=enabled;
        if(!persist) return;
        PlayerPrefs.SetString(Preference,enabled?"zh":"en");
        PlayerPrefs.Save();
    }

    public static string Text(string key)
    {
        var table=Chinese?chinese:english;
        return key!=null && table.TryGetValue(key,out string value)?value:key;
    }

    public static string Format(FormattableString message)
    {
        var args=message.GetArguments();
        for(int i=0;i<args.Length;i++)
            if(args[i] is string label) args[i]=Text(label);
        return string.Format(Text(message.Format),args);
    }
}

public partial class Dispatch
{
    static string T(string key) => Localization.Text(key);
    static string F(FormattableString value) => Localization.Format(value);
    string DisplayShiftName => simulation.endless==null?T(simulation.ShiftName):F($"Endless · Wave {simulation.endless.Wave}");
}
