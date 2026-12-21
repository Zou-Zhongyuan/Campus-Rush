#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

public static class LocalizationAuditTool
{
    private const string DataCatalogPath = "Assets/Data/Localization_EN_ZH.json";
    private const string ResourceCatalogPath = "Assets/Resources/Localization_EN_ZH.json";
    private static readonly Regex PlaceholderRegex = new Regex(@"\{(\d+)(?:[^}]*)\}", RegexOptions.Compiled);

    [Serializable]
    private sealed class LocalizationEntry
    {
        public string key = "";
        public string value = "";
    }

    [Serializable]
    private sealed class LocalizationCatalog
    {
        public LocalizationEntry[] en = Array.Empty<LocalizationEntry>();
        public LocalizationEntry[] zh = Array.Empty<LocalizationEntry>();
    }

    [MenuItem("Campus Rush/Audit Localization & UI Contrast")]
    public static void Audit()
    {
        if (!File.Exists(DataCatalogPath))
            throw new InvalidOperationException($"Missing source localization catalog: {DataCatalogPath}");
        if (!File.Exists(ResourceCatalogPath))
            throw new InvalidOperationException($"Missing runtime localization mirror: {ResourceCatalogPath}");

        byte[] dataBytes = File.ReadAllBytes(DataCatalogPath);
        byte[] resourceBytes = File.ReadAllBytes(ResourceCatalogPath);
        if (!BytesEqual(dataBytes, resourceBytes))
            throw new InvalidOperationException($"Localization mirror mismatch: {DataCatalogPath} and {ResourceCatalogPath} differ.");

        string json = File.ReadAllText(DataCatalogPath);
        LocalizationCatalog catalog = JsonUtility.FromJson<LocalizationCatalog>(json);
        if (catalog == null || catalog.en == null || catalog.zh == null)
            throw new InvalidOperationException("Failed to deserialize Localization_EN_ZH.json.");

        Dictionary<string, string> enMap = ValidateLanguageTable("en", catalog.en);
        Dictionary<string, string> zhMap = ValidateLanguageTable("zh", catalog.zh);

        var enKeys = new HashSet<string>(enMap.Keys, StringComparer.Ordinal);
        var zhKeys = new HashSet<string>(zhMap.Keys, StringComparer.Ordinal);
        if (!enKeys.SetEquals(zhKeys))
        {
            enKeys.SymmetricExceptWith(zhKeys);
            throw new InvalidOperationException($"EN/ZH key set mismatch ({enKeys.Count} differing keys).");
        }

        int placeholderKeysChecked = 0;
        foreach (KeyValuePair<string, string> pair in enMap)
        {
            string key = pair.Key;
            string enValue = pair.Value;
            string zhValue = zhMap[key];

            HashSet<int> enPlaceholders = ExtractPlaceholderIndices(enValue, "en", key);
            HashSet<int> zhPlaceholders = ExtractPlaceholderIndices(zhValue, "zh", key);
            if (!enPlaceholders.SetEquals(zhPlaceholders))
            {
                throw new InvalidOperationException(
                    $"Placeholder mismatch for key '{key}': EN has [{FormatIndices(enPlaceholders)}], ZH has [{FormatIndices(zhPlaceholders)}].");
            }

            if (enPlaceholders.Count > 0)
                placeholderKeysChecked++;
        }

        Color32 darkGlassBg = new Color32(18, 25, 34, 255);
        var toneReport = new List<string>();
        foreach (DispatchAccessibility.DeliveryStatusTone tone in Enum.GetValues(typeof(DispatchAccessibility.DeliveryStatusTone)))
        {
            Color32 fg = DispatchAccessibility.GetStatusColor(tone, true);
            float ratio = DispatchAccessibility.ContrastRatio(fg, darkGlassBg);
            if (!DispatchAccessibility.MeetsWcagAA(fg, darkGlassBg, false))
            {
                throw new InvalidOperationException(
                    $"High-contrast tone {tone} failed WCAG AA against dark glass (ratio {ratio:F2}:1 < 4.50:1).");
            }

            toneReport.Add($"{tone}={ratio:F2}:1");
        }

        DispatchAccessibility.ShortcutBinding[] shortcuts = DispatchAccessibility.Shortcuts;
        if (shortcuts == null || shortcuts.Length == 0)
            throw new InvalidOperationException("DispatchAccessibility.Shortcuts must not be empty.");

        Rect safeRect = DispatchAccessibility.ComputeSafeHudRect(1280f, 800f, 16f);
        if (safeRect.x < 0f || safeRect.y < 0f || safeRect.width <= 0f || safeRect.height <= 0f ||
            safeRect.xMax > 1280f || safeRect.yMax > 800f)
        {
            throw new InvalidOperationException($"Invalid safe HUD rect returned: {safeRect}");
        }

        Debug.Log(
            $"[LocalizationAuditTool] PASS | Keys: {enMap.Count} (mirrored, {placeholderKeysChecked} with placeholders) | " +
            $"Shortcuts: {shortcuts.Length} | SafeHUD(1280x800): {safeRect.width:0}x{safeRect.height:0} | " +
            $"WCAG AA High-Contrast: {string.Join(", ", toneReport)}");
    }

    private static Dictionary<string, string> ValidateLanguageTable(string lang, LocalizationEntry[] entries)
    {
        if (entries.Length == 0)
            throw new InvalidOperationException($"Localization table '{lang}' is empty.");

        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        for (int i = 0; i < entries.Length; i++)
        {
            LocalizationEntry entry = entries[i];
            if (entry == null || string.IsNullOrWhiteSpace(entry.key) || string.IsNullOrWhiteSpace(entry.value))
                throw new InvalidOperationException($"Empty key or value in '{lang}' at index {i}.");

            if (map.ContainsKey(entry.key))
                throw new InvalidOperationException($"Duplicate key '{entry.key}' in '{lang}'.");

            map.Add(entry.key, entry.value);
        }

        return map;
    }

    private static HashSet<int> ExtractPlaceholderIndices(string text, string lang, string key)
    {
        string stripped = text.Replace("{{", string.Empty).Replace("}}", string.Empty);
        int depth = 0;
        for (int i = 0; i < stripped.Length; i++)
        {
            char ch = stripped[i];
            if (ch == '{')
            {
                depth++;
                if (depth > 1)
                    throw new InvalidOperationException($"Nested '{{' in '{lang}' key '{key}'.");
            }
            else if (ch == '}')
            {
                depth--;
                if (depth < 0)
                    throw new InvalidOperationException($"Unmatched '}}' in '{lang}' key '{key}'.");
            }
        }

        if (depth != 0)
            throw new InvalidOperationException($"Unclosed '{{' in '{lang}' key '{key}'.");

        var indices = new HashSet<int>();
        MatchCollection matches = PlaceholderRegex.Matches(stripped);
        foreach (Match match in matches)
        {
            if (int.TryParse(match.Groups[1].Value, out int index))
                indices.Add(index);
        }

        return indices;
    }

    private static string FormatIndices(HashSet<int> indices)
    {
        var list = new List<int>(indices);
        list.Sort();
        return string.Join(", ", list);
    }

    private static bool BytesEqual(byte[] a, byte[] b)
    {
        if (a.Length != b.Length)
            return false;

        for (int i = 0; i < a.Length; i++)
        {
            if (a[i] != b[i])
                return false;
        }

        return true;
    }
}
#endif
