using System;
using TMPro;
using UnityEditor;
using UnityEngine;

internal static class CampusTypography
{
    public static void Bake()
    {
        const string path="Assets/Resources/TMP Settings.asset";
        if(!AssetDatabase.LoadAssetAtPath<TMP_Settings>(path))
        {
            var settings=ScriptableObject.CreateInstance<TMP_Settings>();
            AssetDatabase.CreateAsset(settings,path);
            var data=new SerializedObject(settings);
            data.FindProperty("m_defaultFontSize").floatValue=18;
            data.FindProperty("m_defaultAutoSizeMinRatio").floatValue=.65f;
            data.FindProperty("m_defaultAutoSizeMaxRatio").floatValue=1;
            void Rules(string key,string chars)
            {
                var rules=new TextAsset(chars){name=key};
                AssetDatabase.AddObjectToAsset(rules,settings);
                data.FindProperty(key).objectReferenceValue=rules;
            }
            Rules("m_leadingCharacters","。！？、，：）】");
            Rules("m_followingCharacters","（【");
            data.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }
        Verify();
    }

    public static void Verify()
    {
        if(!Resources.Load<TMP_Settings>("TMP Settings")) throw new InvalidOperationException("Missing TMP settings");
        var font=UiFontProvider.FontAsset;
        foreach(char c in "Campus Rush 305 · 简体中文骑手订单")
            if(!font.HasCharacter(c,true,true)) throw new InvalidOperationException("Missing OS glyph "+c);
        Debug.Log("Verified dynamic Latin and Simplified Chinese glyphs.");
    }
}
