using Microsoft.Win32;
using System.Runtime.InteropServices;
using System.Runtime.CompilerServices;

namespace ScreenPace.UI;

/// <summary>Colors and native styling shared by every window. Always dark; the accent follows the Windows accent color.</summary>
internal static class Theme
{
    [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);
    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] private static extern int SetWindowTheme(IntPtr hwnd, string subAppName, string subIdList);

    /// <summary>Windows high-contrast mode; read live so accessibility changes apply to open windows.</summary>
    public static bool HighContrast => SystemInformation.HighContrast;

    // Palette snapshots keep live accent updates consistent without converting colors while painting.
    public static Color Bg => HighContrast ? SystemColors.Window : _palette.Bg;
    public static Color Surface => HighContrast ? SystemColors.Window : _palette.Surface;
    public static Color SurfaceRaised => HighContrast ? SystemColors.ButtonFace : _palette.Raised;
    public static Color RaisedHover => HighContrast ? SystemColors.ButtonFace : _palette.RaisedHover;
    public static Color Input => HighContrast ? SystemColors.Window : SurfaceRaised;
    public static Color Border => HighContrast ? SystemColors.WindowText : _palette.Border;
    public static Color InputBorder => HighContrast ? SystemColors.WindowText : _palette.InputBorder;
    public static Color Track => HighContrast ? SystemColors.WindowText : _palette.Track;
    public static Color Text => HighContrast ? SystemColors.WindowText : _palette.Text;
    public static Color TextMuted => HighContrast ? SystemColors.WindowText : _palette.TextMuted;
    private static readonly Color SaverTone = FromOklch(0.82, 0.14, 155);
    private static readonly Color WarnTone = FromOklch(0.82, 0.14, 85);
    private static readonly Color DangerTone = FromOklch(0.52, 0.17, 27);
    private static readonly Color DangerTextTone = FromOklch(0.78, 0.13, 25);
    private static readonly Color LightTone = FromOklch(0.88, 0.07, 85);
    public static Color Saver => HighContrast ? SystemColors.WindowText : SaverTone;
    public static Color Warn => HighContrast ? SystemColors.WindowText : WarnTone;
    public static Color Light => HighContrast ? SystemColors.Highlight : LightTone;
    /// <summary>Fill for destructive buttons; pair with ReadableText.</summary>
    public static Color Danger => HighContrast ? SystemColors.ButtonFace : DangerTone;
    /// <summary>Danger color for text and icons on dark surfaces.</summary>
    public static Color DangerText => HighContrast ? SystemColors.WindowText : DangerTextTone;

    public static readonly string FontFamilyName = FontFamily.Families.Any(f => f.Name == "Segoe UI Variable Text")
        ? "Segoe UI Variable Text" : "Segoe UI";
    public static Font Font(float points = 10.5f, FontStyle style = FontStyle.Regular) => new(FontFamilyName, points, style);
    public static Color ReadableText(Color fill) => Contrast(fill, Color.White) >= Contrast(fill, Color.Black) ? Color.White : Color.Black;

    // ----- accent: follows Windows, so it can change while the app runs -----
    private static readonly Color FallbackAccent = FromOklch(0.68, 0.15, 258);
    private static volatile Palette _palette = CreatePalette(LoadAccent());

    public static Color Accent => HighContrast ? SystemColors.Highlight : _palette.Accent;
    /// <summary>White when it reads well on the accent (4.5:1), otherwise whichever of black and white reads better.</summary>
    public static Color AccentText => HighContrast ? SystemColors.HighlightText : ReadableText(Accent);

    /// <summary>Raised (on a system thread) after the Windows accent color changed. Marshal to the UI thread before touching controls.</summary>
    public static event Action AccentChanged;

    /// <summary>Starts listening for Windows accent changes. Call once at startup.</summary>
    public static void Watch()
    {
        bool highContrast = HighContrast;
        SystemEvents.UserPreferenceChanged += (_, e) =>
        {
            var now = LoadAccent();
            bool changed = highContrast != HighContrast || e.Category == UserPreferenceCategory.Color;
            highContrast = HighContrast;
            var palette = CreatePalette(now);
            if (palette == _palette && !changed) return;
            _palette = palette;
            AccentChanged?.Invoke();
        };
    }

    private static Color LoadAccent()
    {
        if (HighContrast) return SystemColors.Highlight;
        Color c = FallbackAccent;
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\DWM");
            if (key?.GetValue("AccentColor") is int abgr)   // stored as 0xAABBGGRR
                c = Color.FromArgb(abgr & 0xFF, (abgr >> 8) & 0xFF, (abgr >> 16) & 0xFF);
        }
        catch { }
        return c;
    }

    internal sealed record Palette(Color Accent, Color Bg, Color Surface, Color Raised, Color RaisedHover,
        Color Border, Color InputBorder, Color Track, Color TextMuted, Color Text);

    internal static Palette CreatePalette(Color accent)
    {
        double hue = ToOklch(accent).Hue;
        Color Neutral(double l, double c) => FromOklch(l, c, hue);
        Color raised = Neutral(0.300, 0.012);
        // The accent also labels normal-size text; verify against the highest text-bearing surface.
        for (int i = 0; i < 32 && Contrast(accent, raised) < 4.5; i++) accent = Shift(accent, 0.08f);
        return new(accent, Neutral(0.215, 0.010), Neutral(0.255, 0.011), raised,
            Neutral(0.345, 0.013), Neutral(0.385, 0.012), Neutral(0.620, 0.014),
            Neutral(0.570, 0.014), Neutral(0.780, 0.010), Neutral(0.950, 0.005));
    }

    internal static void SetAccent(Color accent) => _palette = CreatePalette(accent);

    internal static Color FromOklch(double lightness, double chroma, double hue)
    {
        double a = chroma * Math.Cos(hue * Math.PI / 180), b = chroma * Math.Sin(hue * Math.PI / 180);
        double l = Math.Pow(lightness + 0.3963377774 * a + 0.2158037573 * b, 3);
        double m = Math.Pow(lightness - 0.1055613458 * a - 0.0638541728 * b, 3);
        double s = Math.Pow(lightness - 0.0894841775 * a - 1.2914855480 * b, 3);
        static int Encode(double v) => (int)Math.Round(Math.Clamp(v <= 0.0031308 ? 12.92 * v : 1.055 * Math.Pow(v, 1 / 2.4) - 0.055, 0, 1) * 255);
        return Color.FromArgb(Encode(4.0767416621 * l - 3.3077115913 * m + 0.2309699292 * s),
            Encode(-1.2684380046 * l + 2.6097574011 * m - 0.3413193965 * s),
            Encode(-0.0041960863 * l - 0.7034186147 * m + 1.7076147010 * s));
    }

    internal static (double Lightness, double Chroma, double Hue) ToOklch(Color color)
    {
        static double Decode(byte v) { double c = v / 255.0; return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4); }
        double r = Decode(color.R), g = Decode(color.G), b = Decode(color.B);
        double l = Math.Cbrt(0.4122214708 * r + 0.5363325363 * g + 0.0514459929 * b);
        double m = Math.Cbrt(0.2119034982 * r + 0.6806995451 * g + 0.1073969566 * b);
        double s = Math.Cbrt(0.0883024619 * r + 0.2817188376 * g + 0.6299787005 * b);
        double a = 1.9779984951 * l - 2.4285922050 * m + 0.4505937099 * s;
        double bb = 0.0259040371 * l + 0.7827717662 * m - 0.8086757660 * s;
        double chroma = Math.Sqrt(a * a + bb * bb);
        return (0.2104542553 * l + 0.7936177850 * m - 0.0040720468 * s, chroma,
            chroma < 0.0001 ? 262 : (Math.Atan2(bb, a) * 180 / Math.PI + 360) % 360);
    }

    public static Color StatusTint(Color tone) => HighContrast ? SystemColors.Window
        : Color.FromArgb((int)Math.Round(Surface.R * 0.84 + tone.R * 0.16),
            (int)Math.Round(Surface.G * 0.84 + tone.G * 0.16), (int)Math.Round(Surface.B * 0.84 + tone.B * 0.16));

    private static double Luminance(Color c)
    {
        static double Lin(int v) { double x = v / 255.0; return x <= 0.03928 ? x / 12.92 : Math.Pow((x + 0.055) / 1.055, 2.4); }
        return 0.2126 * Lin(c.R) + 0.7152 * Lin(c.G) + 0.0722 * Lin(c.B);
    }

    /// <summary>WCAG contrast ratio between two colors (1 to 21).</summary>
    public static double Contrast(Color a, Color b)
    {
        double la = Luminance(a), lb = Luminance(b);
        return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
    }

    /// <summary>Asks Windows 11 for rounded corners and a themed border on a popup or window (ignored on older Windows).</summary>
    public static void RoundCorners(Control c)
    {
        void Apply()
        {
            int round = HighContrast ? 1 : 2;   // DWMWCP_DONOTROUND / ROUND
            DwmSetWindowAttribute(c.Handle, 33, ref round, sizeof(int));
            int border = Border.R | (Border.G << 8) | (Border.B << 16);   // COLORREF
            DwmSetWindowAttribute(c.Handle, 34, ref border, sizeof(int));
        }
        if (c.IsHandleCreated) Apply();
        if (!CornerWatches.TryGetValue(c, out _))
        {
            CornerWatches.Add(c, new object());
            c.HandleCreated += (_, _) => Apply();   // popups can recreate their handle
        }
    }

    private static readonly ConditionalWeakTable<Control, object> CornerWatches = new();

    /// <summary>Scales a 96-dpi pixel size for the control's current monitor.</summary>
    public static int Dp(Control c, int px) => (int)Math.Round(px * c.DeviceDpi / 96.0);

    /// <summary>Applies colors, the dark title bar and native dark controls to a form and everything on it.</summary>
    public static void Apply(Form form)
    {
        form.BackColor = Bg;
        form.ForeColor = Text;
        if (form.IsHandleCreated) TitleBar(form); else form.HandleCreated += (_, _) => TitleBar(form);
        Style(form);
    }

    private static void TitleBar(Form form)
    {
        int on = HighContrast ? 0 : 1;
        // 20 = DWMWA_USE_IMMERSIVE_DARK_MODE (19 on older Windows 10 builds)
        if (DwmSetWindowAttribute(form.Handle, 20, ref on, sizeof(int)) != 0)
            DwmSetWindowAttribute(form.Handle, 19, ref on, sizeof(int));
    }

    /// <summary>Styles a control and its children. Safe to call again for controls added later.</summary>
    public static void Style(Control control)
    {
        switch (control)
        {
            case Label l:
                l.ForeColor = l.Tag is "muted" ? TextMuted : l.Tag is "warning" ? Warn : l.Tag is "error" ? DangerText
                    : l.Tag is "light" ? (HighContrast ? Text : Light) : l.Tag is "saver" ? Saver : Text;
                if (l.Tag is "keycap") l.BackColor = SurfaceRaised;
                break;
            case CheckBox c:
                c.ForeColor = Text;
                break;
            case Button b when !(b.Tag is "styled"):
                StyleButton(b, b.Tag is "primary" ? Accent : SurfaceRaised);
                break;
            case ComboBox cb:
                cb.BackColor = Input; cb.ForeColor = Text;
                Native(cb, "DarkMode_CFD");
                break;
            case TrackBar tb:
                tb.BackColor = Surface;
                break;
            case NumericUpDown n:
                n.BackColor = Input; n.ForeColor = Text;
                Native(n, "DarkMode_Explorer");
                break;
            case TextBox t:
                t.BackColor = Input; t.ForeColor = Text;
                Native(t, "DarkMode_CFD");
                break;
            case FlowLayoutPanel or TableLayoutPanel or Panel:
                control.BackColor = control.Tag is "surface" ? Surface : control.Parent?.BackColor ?? Bg;
                if (((ScrollableControl)control).AutoScroll) Native(control, "DarkMode_Explorer");
                break;
        }
        foreach (Control child in control.Controls) Style(child);
    }

    public static void StyleButton(Button b, Color back)
    {
        b.Tag = "styled";
        b.FlatStyle = FlatStyle.Flat;
        b.FlatAppearance.BorderSize = 0;
        b.BackColor = back;
        b.ForeColor = back == Accent ? AccentText : back == Danger ? ReadableText(Danger) : Text;
        b.FlatAppearance.MouseOverBackColor = back == SurfaceRaised ? RaisedHover : Shift(back, 0.12f);
        b.FlatAppearance.MouseDownBackColor = Shift(back, -0.12f);
        b.UseVisualStyleBackColor = false;
        b.Cursor = Cursors.Hand;
    }

    public static Color Shift(Color c, float amount)
    {
        int Ch(int v) => Math.Clamp((int)(amount >= 0 ? v + (255 - v) * amount : v * (1 + amount)), 0, 255);
        return Color.FromArgb(Ch(c.R), Ch(c.G), Ch(c.B));
    }

    private static void Native(Control c, string theme)
    {
        if (c.IsHandleCreated) SetWindowTheme(c.Handle, HighContrast ? null : theme, null);
        else if (!(c.Tag is "native-themed"))
        {
            c.Tag = "native-themed";
            c.HandleCreated += (_, _) => SetWindowTheme(c.Handle, HighContrast ? null : theme, null);
        }
    }

    public static void FitWorkingArea(Form form)
    {
        var area = Screen.FromControl(form).WorkingArea;
        var bounds = form.Bounds;
        bounds.Size = new Size(Math.Min(bounds.Width, area.Width), Math.Min(bounds.Height, area.Height));
        bounds.X = Math.Clamp(bounds.X, area.Left, area.Right - bounds.Width);
        bounds.Y = Math.Clamp(bounds.Y, area.Top, area.Bottom - bounds.Height);
        form.Bounds = bounds;
    }
}
