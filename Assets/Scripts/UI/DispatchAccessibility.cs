using System;
using UnityEngine;

public static class DispatchAccessibility
{
    public enum DeliveryStatusTone
    {
        OnTime,
        Tight,
        Late,
        BridgeWarning
    }

    public readonly struct ShortcutBinding
    {
        public readonly string KeyLabel;
        public readonly string ActionEn;
        public readonly string ActionZh;

        public ShortcutBinding(string keyLabel, string actionEn, string actionZh)
        {
            KeyLabel = keyLabel;
            ActionEn = actionEn;
            ActionZh = actionZh;
        }
    }

    public static readonly Color32 DarkGlassBackground = new Color32(18, 25, 34, 255);

    private static readonly ShortcutBinding[] DefaultShortcuts =
    {
        new ShortcutBinding("1-9 / 0 / - / +", "Select or toggle order #1-#12 (also Numpad 0-9, -, +)", "选择或取消第 1–12 号订单（支持小键盘）"),
        new ShortcutBinding("Q", "Cycle pending pickup hubs", "切换待取餐点"),
        new ShortcutBinding("Tab", "Cycle active courier", "切换当前骑手"),
        new ShortcutBinding("R", "Swap drop-off stop order", "交换站点送达顺序"),
        new ShortcutBinding("Space", "Start shift or send selected dispatch", "开始班次或确认派送"),
        new ShortcutBinding("Left Shift", "Trigger courier dash boost", "触发骑手冲刺加速"),
        new ShortcutBinding("F", "Toggle Focus slow-motion (0.35x)", "切换专注慢动作（0.35×）"),
        new ShortcutBinding("M", "Toggle sector / campus overview", "切换分区 / 校园总览视角"),
        new ShortcutBinding("?", "Toggle Field Guide / Help", "打开或关闭玩法指南"),
        new ShortcutBinding("Esc", "Pause shift or go back", "暂停班次或返回上一级"),
        new ShortcutBinding("Z / X / C", "Pick Endless / Arcade perk card", "在词条选择界面选取第 1–3 张卡片")
    };

    public static ShortcutBinding[] Shortcuts
    {
        get
        {
            var copy = new ShortcutBinding[DefaultShortcuts.Length];
            Array.Copy(DefaultShortcuts, copy, DefaultShortcuts.Length);
            return copy;
        }
    }

    public static float RelativeLuminance(Color32 color)
    {
        float r = LinearizeChannel(color.r / 255f);
        float g = LinearizeChannel(color.g / 255f);
        float b = LinearizeChannel(color.b / 255f);
        return 0.2126f * r + 0.7152f * g + 0.0722f * b;
    }

    public static float ContrastRatio(Color32 foreground, Color32 background)
    {
        float l1 = RelativeLuminance(foreground);
        float l2 = RelativeLuminance(background);
        float lighter = Mathf.Max(l1, l2);
        float darker = Mathf.Min(l1, l2);
        return (lighter + 0.05f) / (darker + 0.05f);
    }

    public static bool MeetsWcagAA(Color32 foreground, Color32 background, bool largeText = false)
    {
        float threshold = largeText ? 3.0f : 4.5f;
        return ContrastRatio(foreground, background) >= threshold;
    }

    public static Color32 GetStatusColor(DeliveryStatusTone tone, bool highContrast)
    {
        if (highContrast)
        {
            switch (tone)
            {
                case DeliveryStatusTone.OnTime:
                    return new Color32(102, 232, 186, 255);
                case DeliveryStatusTone.Tight:
                    return new Color32(255, 214, 70, 255);
                case DeliveryStatusTone.Late:
                    return new Color32(255, 134, 122, 255);
                case DeliveryStatusTone.BridgeWarning:
                    return new Color32(120, 206, 255, 255);
                default:
                    return new Color32(240, 244, 248, 255);
            }
        }

        switch (tone)
        {
            case DeliveryStatusTone.OnTime:
                return new Color32(78, 205, 162, 255);
            case DeliveryStatusTone.Tight:
                return new Color32(244, 190, 58, 255);
            case DeliveryStatusTone.Late:
                return new Color32(236, 108, 96, 255);
            case DeliveryStatusTone.BridgeWarning:
                return new Color32(94, 178, 236, 255);
            default:
                return new Color32(226, 232, 240, 255);
        }
    }

    public static Rect ComputeSafeHudRect(float screenWidth, float screenHeight, float marginPx = 16f)
    {
        float safeWidth = Mathf.Max(0f, screenWidth);
        float safeHeight = Mathf.Max(0f, screenHeight);
        float clampedMargin = Mathf.Max(0f, marginPx);

        float maxMarginX = safeWidth * 0.45f;
        float maxMarginY = safeHeight * 0.45f;
        float marginX = Mathf.Min(clampedMargin, maxMarginX);
        float marginY = Mathf.Min(clampedMargin, maxMarginY);

        return new Rect(
            marginX,
            marginY,
            Mathf.Max(0f, safeWidth - marginX * 2f),
            Mathf.Max(0f, safeHeight - marginY * 2f)
        );
    }

    private static float LinearizeChannel(float c)
    {
        return c <= 0.04045f ? c / 12.92f : Mathf.Pow((c + 0.055f) / 1.055f, 2.4f);
    }
}
