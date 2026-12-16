using System;
using UnityEngine;

public struct GMUITheme
{
    public Color Shade, Window, Inset, Grain, Frame, Heading, Accent, Body, Muted, Positive, Negative, Selection, FullGlass, SpentGlass;
    public static readonly Color Frost = RGB(0x8FD7FF), Hex = RGB(0xB18DF7),
        Blood = RGB(0xDA8DA3), Bone = RGB(0xF2E6C4);
    public static readonly Color Life = RGB(0xB3261E);

    internal enum PathLayout { SideBySide, Stacked }
    internal enum PouchLayout { StoneStrip, NamePlates }
    internal static PathLayout Paths = PathLayout.Stacked;   // owner picked A2 (15 Dec)
    internal static PouchLayout Pouch = PouchLayout.NamePlates;   // owner picked B2 (15 Dec)
#if GM_DEBUG || DEVELOPMENT_BUILD
    static GMUITheme()
    {
        if (LaunchOption("-uiPaths") == "A1") Paths = PathLayout.SideBySide;
        if (LaunchOption("-uiPouch") == "B1") Pouch = PouchLayout.StoneStrip;
    }
#endif

    internal bool IsOriginal { get; private set; }
    internal Color Gold => IsOriginal ? Selection : Heading;
    internal Color PlateTrim => IsOriginal ? RGB(0x95908C) : Frame;
    internal Color Empty => IsOriginal ? RGB(0x3D3F46) : Inset;
    internal Color Recess => IsOriginal ? RGB(0x2A2C31) : Inset;
    internal Color Track => IsOriginal ? RGB(0x333339) : Frame;
    internal Color Disabled => IsOriginal ? RGB(0x565556) : Muted;
    internal Color ButtonBacking => IsOriginal ? RGB(0x1C232B) : Window;
    internal Color ButtonPressed => IsOriginal ? RGB(0x32240F) : Color.Lerp(Window, Selection, .12f);
    internal Color ButtonHot => IsOriginal ? RGB(0x4A3513) : Color.Lerp(Window, Selection, .22f);
    internal Color ButtonDisabled => IsOriginal ? RGB(0x1B1C1F) : Inset;
    internal Color Rule => IsOriginal ? RGB(0x72706A, 190) : Accent;

    public static readonly GMUITheme Original = new()
    {
        IsOriginal = true,
        Shade = RGB(0x080A0E, 239),
        Window = RGB(0x191B1E),
        Inset = RGB(0x111316),
        Grain = RGB(0x303338, 62),
        Frame = RGB(0x75797F),
        Heading = RGB(0xF1E3C2),
        Accent = RGB(0xB98C58),
        Body = RGB(0xF1E3C2),
        Muted = RGB(0xBDB7AA),
        Positive = RGB(0x8FD6A6),
        Negative = RGB(0xE5DAC0),
        Selection = RGB(0xF2C25A),
        FullGlass = Life,
        SpentGlass = RGB(0x2A1716),
    };

    public static readonly GMUITheme A = new()
    {
        Shade = RGB(0x0E0B10, 184),
        Window = RGB(0x1D151B),
        Inset = RGB(0x140E13),
        Grain = RGB(0x5A3F2A, 77),
        Frame = RGB(0xB79A62),
        Heading = RGB(0xE9C46A),
        Accent = RGB(0xC9A24A),
        Body = RGB(0xEDE1C8),
        Muted = RGB(0x9C8C76),
        Positive = RGB(0x7FD69A),
        Negative = RGB(0xE2604F),
        Selection = RGB(0xF2B040),
        FullGlass = RGB(0xB3261E),
        SpentGlass = RGB(0x2A1716),
    };

    public static readonly GMUITheme B = new()
    {
        Shade = RGB(0x070C14, 184),
        Window = RGB(0x131C2B),
        Inset = RGB(0x0C131F),
        Grain = RGB(0x2C4568, 77),
        Frame = RGB(0x9A7B4C),
        Heading = RGB(0xD4A860),
        Accent = RGB(0xB08A4A),
        Body = RGB(0xDDD6C4),
        Muted = RGB(0x8493A6),
        Positive = RGB(0x6FD0B0),
        Negative = RGB(0xE0685A),
        Selection = RGB(0x3FB8A8),
        FullGlass = RGB(0xB3261E),
        SpentGlass = RGB(0x161E2A),
    };

    public static readonly GMUITheme C = new()
    {
        Shade = RGB(0x120808, 184),
        Window = RGB(0x2A1012),
        Inset = RGB(0x1B0A0C),
        Grain = RGB(0x6A2A26, 77),
        Frame = RGB(0xA89C88),
        Heading = RGB(0xD8CBB0),
        Accent = RGB(0xB8913F),
        Body = RGB(0xE6DAC2),
        Muted = RGB(0xA08878),
        Positive = RGB(0x9CCB7A),
        Negative = RGB(0xF0A040),
        Selection = RGB(0xD8443A),
        FullGlass = RGB(0xC22A20),
        SpentGlass = RGB(0x241010),
    };

#if GM_DEBUG || DEVELOPMENT_BUILD
    static string LaunchOption(string flag)
    {
        var args = Environment.GetCommandLineArgs();
        int i = Array.FindIndex(args, a => a.Equals(flag, StringComparison.OrdinalIgnoreCase));
        return i >= 0 && i + 1 < args.Length ? args[i + 1].ToUpperInvariant() : "";
    }
#endif
#if GM_DEBUG
    internal static readonly string LaunchPalette = LaunchOption("-uiTheme") switch
    {
        "A" => "A", "B" => "B", "C" => "C", _ => nameof(Original)
    };
    public static GMUITheme Current { get; } = LaunchPalette switch { "A" => A, "B" => B, "C" => C, _ => Original };
#else
    internal const string LaunchPalette = nameof(Original);
    public static GMUITheme Current { get; } = Original;
#endif

    static Color32 RGB(int rgb, byte alpha = 255) =>
        new((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, alpha);
}
