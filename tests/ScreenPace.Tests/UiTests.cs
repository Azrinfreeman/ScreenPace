using ScreenPace.UI;
using ScreenPace.UI.Controls;
using Xunit;

namespace ScreenPace.Tests;

public class ThemeTests
{
    [Fact] public void ContrastOfBlackAndWhiteIs21() => Assert.Equal(21.0, Theme.Contrast(Color.White, Color.Black), 1);
    [Fact] public void ContrastOfSameColorIs1() => Assert.Equal(1.0, Theme.Contrast(Color.SteelBlue, Color.SteelBlue), 3);

    [Fact]
    public void AccentTextIsReadableOnAccent()
    {
        double ratio = Theme.Contrast(Theme.Accent, Theme.AccentText);
        Assert.True(ratio >= 4.5, $"contrast was {ratio:0.0}");
    }

    [Fact]
    public void AccentIsVisibleOnCards()
    {
        Assert.True(Theme.Contrast(Theme.Accent, Theme.SurfaceRaised) >= 4.5);
    }

    [Fact]
    public void ShiftLightensAndDarkens()
    {
        var c = Color.FromArgb(100, 100, 100);
        Assert.True(Theme.Shift(c, 0.2f).R > c.R);
        Assert.True(Theme.Shift(c, -0.2f).R < c.R);
    }

    [Fact]
    public void TextAndInputBoundariesRemainReadableAcrossSurfaces()
    {
        foreach (Color surface in new[] { Theme.Bg, Theme.Surface, Theme.SurfaceRaised })
        {
            Assert.True(Theme.Contrast(Theme.Text, surface) >= 4.5);
            Assert.True(Theme.Contrast(Theme.TextMuted, surface) >= 4.5);
            Assert.True(Theme.Contrast(Theme.InputBorder, surface) >= 3.0);
        }
    }

    [Fact]
    public void AccentLabelContrastSurvivesHoverAndPress()
    {
        foreach (float shift in new[] { -0.12f, 0f, 0.12f })
        {
            Color fill = Theme.Shift(Theme.Accent, shift);
            Assert.True(Theme.Contrast(Theme.ReadableText(fill), fill) >= 4.5);
        }
    }

    [Theory]
    [InlineData(0x0055FF)]
    [InlineData(0xFF0000)]
    [InlineData(0xFFFF00)]
    [InlineData(0x000510)]
    [InlineData(0xFFFFFF)]
    [InlineData(0x000000)]
    public void ExtremeAccentsKeepTextControlsAndNeutralRampReadable(int rgb)
    {
        var accent = Color.FromArgb((rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255);
        var palette = Theme.CreatePalette(accent);
        foreach (Color surface in new[] { palette.Bg, palette.Surface, palette.Raised, palette.RaisedHover })
        {
            Assert.True(Theme.Contrast(palette.Text, surface) >= 4.5);
            Assert.True(Theme.Contrast(palette.TextMuted, surface) >= 4.5);
            Assert.True(Theme.Contrast(palette.InputBorder, surface) >= 3);
            Assert.True(Theme.Contrast(palette.Accent, surface) >= 3);
        }
        Assert.True(Theme.Contrast(palette.Accent, palette.Raised) >= 4.5);
        Assert.True(Theme.Contrast(palette.Track, palette.Raised) >= 3);
        var surfaces = new[] { palette.Bg, palette.Surface, palette.Raised, palette.RaisedHover };
        var lightness = surfaces.Select(c => Theme.ToOklch(c).Lightness).ToArray();
        for (int i = 1; i < lightness.Length; i++) Assert.InRange(lightness[i] - lightness[i - 1], 0.035, 0.05);
        double hue = Theme.ToOklch(accent).Hue;
        foreach (Color surface in surfaces)
        {
            var lch = Theme.ToOklch(surface);
            Assert.InRange(lch.Chroma, 0.007, 0.016);
            double distance = Math.Abs(hue - lch.Hue);
            Assert.InRange(Math.Min(distance, 360 - distance), 0, 12);
        }
        foreach (float shift in new[] { -0.12f, 0f, 0.12f })
        {
            Color fill = Theme.Shift(palette.Accent, shift);
            Assert.True(Theme.Contrast(Theme.ReadableText(fill), fill) >= 4.5);
        }
    }

    [Fact]
    public void MeaningColorsAndTintedStatusTextStayReadable()
    {
        foreach (Color tone in new[] { Theme.Saver, Theme.Warn, Theme.DangerText, Theme.Light })
        {
            Assert.True(Theme.Contrast(tone, Theme.SurfaceRaised) >= 4.5);
            Assert.True(Theme.Contrast(Theme.Text, Theme.StatusTint(tone)) >= 4.5);
        }
        foreach (float shift in new[] { -0.12f, 0f, 0.12f })
        {
            Color fill = Theme.Shift(Theme.Danger, shift);
            Assert.True(Theme.Contrast(Theme.ReadableText(fill), fill) >= 4.5);
        }
    }

    [Theory]
    [InlineData(0.255, 0.011, 262, 0x202328)]
    [InlineData(0.88, 0.07, 85, 0xEDD5A3)]
    public void OklchConvertsToKnownSrgbValues(double l, double c, double h, int rgb)
    {
        Assert.Equal(rgb, Theme.FromOklch(l, c, h).ToArgb() & 0xFFFFFF);
    }
}

public class TrayIconTests
{
    [Theory]
    [InlineData(16)]
    [InlineData(32)]
    public void PauseHasAHollowMarkerWhileOtherStatesHaveFilledMarkers(int size)
    {
        int center = (int)Math.Round(size * 0.82);
        using var paused = TrayIconRenderer.Render("240", Theme.Warn, true, size);
        using var saver = TrayIconRenderer.Render("240", Theme.Saver, false, size);
        using var profile = TrayIconRenderer.Render("240", Theme.Accent, false, size);
        Assert.Equal(Theme.Bg.ToArgb(), paused.GetPixel(center, center).ToArgb());
        Assert.Equal(Theme.Saver.ToArgb(), saver.GetPixel(center, center).ToArgb());
        Assert.Equal(Theme.Accent.ToArgb(), profile.GetPixel(center, center).ToArgb());
    }
}

public class NumberBoxTests
{
    [Fact]
    public void ValueIsClampedToRange()
    {
        var box = new NumberBox { Minimum = 1, Maximum = 10 };
        box.Value = 99;
        Assert.Equal(10, box.Value);
        box.Value = -5;
        Assert.Equal(1, box.Value);
    }

    [Fact]
    public void ShrinkingTheRangeClampsTheValue()
    {
        var box = new NumberBox { Minimum = 0, Maximum = 100 };
        box.Value = 80;
        box.Maximum = 50;
        Assert.Equal(50, box.Value);
    }

    [Fact]
    public void ValueChangedFiresOnlyWhenTheValueChanges()
    {
        var box = new NumberBox { Minimum = 0, Maximum = 100 };
        int fired = 0;
        box.ValueChanged += (_, _) => fired++;
        box.Value = 5;
        box.Value = 5;
        box.Value = 6;
        Assert.Equal(2, fired);
    }
}

public class ThemedSliderTests
{
    [Fact]
    public void ValueIsClampedToRange()
    {
        var s = new ThemedSlider { Minimum = 20, Maximum = 100 };
        s.Value = 5;
        Assert.Equal(20, s.Value);
        s.Value = 500;
        Assert.Equal(100, s.Value);
    }

    [Fact]
    public void RaisingTheMinimumPullsTheValueUp()
    {
        var s = new ThemedSlider { Minimum = 0, Maximum = 100 };
        s.Value = 10;
        s.Minimum = 20;
        Assert.Equal(20, s.Value);
    }

    [Fact]
    public void AccessibleValueUsesTheUserChangeAndCommitPath()
    {
        using var slider = new ThemedSlider { Minimum = 20, Maximum = 100, Value = 50 };
        int changes = 0, commits = 0;
        slider.Scroll += (_, _) => changes++;
        slider.InteractionCompleted += (_, _) => commits++;
        slider.AccessibilityObject.Value = "5";
        Assert.Equal(20, slider.Value);
        Assert.Equal(1, changes);
        Assert.Equal(1, commits);
        slider.Enabled = false;
        slider.AccessibilityObject.Value = "80";
        Assert.Equal(20, slider.Value);
        Assert.Equal(1, commits);
    }
}

public class NavigationAndLayoutTests
{
    [Fact]
    public void RatesExposeSelectionSeparatelyFromButtonActions()
    {
        using var group = new ChipGroup();
        using var rate = new PillButton { Text = "120 Hz", Selected = true };
        group.Controls.Add(rate);
        int applied = 0;
        rate.Click += (_, _) => applied++;
        Assert.Equal(AccessibleRole.RadioButton, rate.AccessibilityObject.Role);
        Assert.True(rate.AccessibilityObject.State.HasFlag(AccessibleStates.Checked));
        rate.AccessibilityObject.DoDefaultAction();
        Assert.Equal(1, applied);
        rate.Selected = false;
        Assert.False(rate.AccessibilityObject.State.HasFlag(AccessibleStates.Checked));
        using var preset = new PillButton { Text = "Gaming 120 Hz" };
        Assert.Equal(AccessibleRole.PushButton, preset.AccessibilityObject.Role);
    }

    [Fact]
    public void NavigationExposesEachPageAndItsSelection()
    {
        using var rail = new NavRail();
        rail.Add("Display", "");
        rail.Add("Automation", "");
        var accessible = rail.AccessibilityObject;
        Assert.Equal(2, accessible.GetChildCount());
        var automation = accessible.GetChild(1);
        Assert.Equal("Automation", automation.Name);
        automation.DoDefaultAction();
        Assert.Equal(1, rail.SelectedIndex);
        Assert.True(automation.State.HasFlag(AccessibleStates.Selected));
        Assert.False(accessible.GetChild(0).State.HasFlag(AccessibleStates.Selected));
    }

    [Theory]
    [InlineData(580)]
    [InlineData(380)]
    public void StacksWrapLongLabelsAndKeepChildrenWithinTheirContentWidth(int width)
    {
        using var stack = new LayoutStack { AutoSize = false, Size = new Size(width, 220), Padding = new Padding(24), AutoScroll = true };
        var label = MainForm.TextLabel(new string('W', 160));
        var nested = new LayoutStack();
        nested.Controls.Add(MainForm.Setting("Restore brightness at startup", new Toggle { Text = "" }));
        stack.Controls.Add(label);
        stack.Controls.Add(nested);
        stack.PerformLayout();
        Assert.True(label.Height > label.Font.Height);
        foreach (Control child in stack.Controls)
            Assert.True(child.Right <= stack.ClientSize.Width - stack.Padding.Right, $"Child {child.GetType().Name} overflowed: {child.Bounds}");
    }
}

public class DesktopWidthTests
{
    [Fact]
    public void DetectionListsKeepEnoughHeightToEditMultipleLines()
    {
        using var dialog = new SettingsForm(new ScreenPace.Services.Settings(), [60, 120, 240]);
        dialog.PerformLayout();
        static IEnumerable<Control> Descendants(Control root) => root.Controls.Cast<Control>()
            .SelectMany(c => new[] { c }.Concat(Descendants(c)));
        var fields = Descendants(dialog).OfType<TextBox>().Where(t => t.Multiline).ToArray();
        Assert.Equal(3, fields.Length);
        foreach (var field in fields) Assert.True(field.Height >= 72, $"{field.AccessibleName}: bounds {field.Bounds}, min {field.MinimumSize}, max {field.MaximumSize}, auto {field.AutoSize}, parent {field.Parent.Bounds}, preferred {field.PreferredSize}");
    }

    [Theory]
    [InlineData(580)]
    [InlineData(380)]
    public void AutosizedSectionsAndRowsFillTheStackInsteadOfCollapsingToTheirContents(int width)
    {
        using var window = new Form { ClientSize = new Size(width, 560) };
        var page = new LayoutStack { Dock = DockStyle.Fill, AutoSize = false, AutoScroll = true, Padding = new Padding(24) };
        var surface = new Card();
        var heading = MainForm.Heading("Refresh rate", MainForm.TextLabel("240 Hz", size: 22));
        var brightness = new TableLayoutPanel { AutoSize = true, ColumnCount = 3 };
        brightness.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        brightness.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        brightness.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        brightness.Controls.Add(new PillButton { Text = "-" });
        var slider = new ThemedSlider { Dock = DockStyle.Fill };
        brightness.Controls.Add(slider);
        brightness.Controls.Add(new PillButton { Text = "+" });
        surface.Controls.Add(heading);
        surface.Controls.Add(brightness);
        page.Controls.Add(surface);
        window.Controls.Add(page);
        window.CreateControl();
        foreach (int viewport in new[] { width, width - 80, width })
        {
            window.ClientSize = new Size(viewport, 560);
            window.PerformLayout();
            page.PerformLayout();
            surface.PerformLayout();
            Assert.Equal(page.ClientSize.Width - page.Padding.Horizontal - surface.Margin.Horizontal, surface.Width);
            Assert.Equal(surface.ClientSize.Width - surface.Padding.Horizontal - heading.Margin.Horizontal, heading.Width);
            Assert.Equal(surface.ClientSize.Width - surface.Padding.Horizontal - brightness.Margin.Horizontal, brightness.Width);
            Assert.True(slider.Width >= 100, $"Brightness slider collapsed to {slider.Width}px");
            Assert.True(heading.Controls[0].Width >= 90, "Heading was squeezed by its action");
        }
    }
}

public class DialogLayoutTests
{
    [Fact]
    public void EditorInstructionsWrapWithinTheDialogWidth()
    {
        using var dialog = new ProfilesForm(new ScreenPace.Services.Settings(), [60, 120, 240]);
        dialog.PerformLayout();
        var intro = dialog.Controls.OfType<Label>().Single(l => l.Text.StartsWith("Choose an app"));
        foreach (int width in new[] { 680, 400, 680 })
        {
            dialog.ClientSize = new Size(width, dialog.ClientSize.Height);
            dialog.PerformLayout();
            int contentWidth = dialog.ClientSize.Width - intro.Padding.Horizontal;
            int textHeight = TextRenderer.MeasureText(intro.Text, intro.Font, new Size(contentWidth, int.MaxValue), TextFormatFlags.WordBreak).Height;
            Assert.True(intro.Height >= textHeight + intro.Padding.Vertical,
                $"Instructions clipped: height {intro.Height}, needed {textHeight + intro.Padding.Vertical}");
        }
    }

    private sealed class ProbeDialog : DialogShell
    {
        public ProbeDialog() : base("Editor", new Size(580, 360))
        {
            Body.Controls.Add(new Panel { Size = new Size(400, 1200) });
            LeftActions.Controls.Add(new PillButton { Text = "Add item" });
            Finish();
        }

        public Control Save => SaveButton;
        public Control Cancel => CancelButtonControl;
        public Control Content => Body;
        protected override bool OnSave() => false;
    }

    [Fact]
    public void DialogKeepsActionsOutsideTheScrollingBodyAndSaveOnTheRight()
    {
        using var dialog = new ProbeDialog();
        dialog.PerformLayout();
        var footer = dialog.Save.Parent.Parent;
        Assert.True(footer.Height < 90, $"Footer unexpectedly occupies {footer.Height} pixels");
        Assert.True(dialog.Content.Bottom <= footer.Top);
        Assert.True(dialog.Save.Left > dialog.Cancel.Left);
        Assert.True(dialog.Save.Right <= dialog.Save.Parent.ClientSize.Width);
        dialog.ClientSize = new Size(500, 240);
        dialog.PerformLayout();
        Assert.True(footer.Bottom <= dialog.ClientSize.Height);
        Assert.True(dialog.Content.Bottom <= footer.Top);
    }
}

public class ShortcutCaptureTests
{
    [Theory]
    [InlineData(Keys.Tab)]
    [InlineData(Keys.Shift | Keys.Tab)]
    [InlineData(Keys.Escape)]
    [InlineData(Keys.Enter)]
    public void RecordingDoesNotTrapDialogNavigation(Keys key)
    {
        using var field = new TextBox { Text = "Ctrl+Alt+1" };
        var input = new KeyEventArgs(key);
        HotkeysForm.CaptureKey(field, input);
        Assert.False(input.SuppressKeyPress);
        Assert.Equal("Ctrl+Alt+1", field.Text);
    }

    [Fact]
    public void RecordingStillCapturesModifiedKeysAndClearsWithBackspace()
    {
        using var field = new TextBox();
        var input = new KeyEventArgs(Keys.Control | Keys.Alt | Keys.D2);
        HotkeysForm.CaptureKey(field, input);
        Assert.True(input.SuppressKeyPress);
        Assert.Equal("Ctrl+Alt+2", field.Text);
        HotkeysForm.CaptureKey(field, new KeyEventArgs(Keys.Back));
        Assert.Empty(field.Text);
    }
}
