// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Nota DAW Team and contributors. See AUTHORS and LICENSES/.
//
// The Bevel, Gel and Glass surfaces (spec 161), after asanielofficial/Classic-Look (MIT,
// spec/THEMING.md). A built-in theme with a file in Theme/Chrome/ is drawn with that style's
// bevels, gradients, gloss and hover glow on top of the ordinary control styles; every other
// theme is left exactly as it was. The colours of the surfaces live in that file.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;

namespace Nota.UI;

/// <summary>Which classic surface style a theme is drawn with.</summary>
internal enum ChromeStyle { None, Bevel, Gel, Glass }

internal static class ClassicChrome
{
    private sealed record Palette(ChromeStyle Style, IReadOnlyDictionary<string, Color> Colours)
    {
        public Color this[string key] => Colours[key];
    }

    private static readonly Dictionary<string, Palette?> Cache = new();
    private static Styles? _worn;

    /// <summary>The style <paramref name="theme"/> is drawn with; <see cref="ChromeStyle.None"/> for most.</summary>
    public static ChromeStyle StyleOf(NotaColourTheme theme) => Find(theme)?.Style ?? ChromeStyle.None;

    private static Palette? Find(NotaColourTheme theme)
    {
        if (theme.Source != ThemeSource.BuiltIn) return null;
        if (!Cache.TryGetValue(theme.Id, out var p)) Cache[theme.Id] = p = Load(theme.Id);
        return p;
    }

    private static Palette? Load(string id)
    {
        using var s = typeof(ClassicChrome).Assembly.GetManifestResourceStream($"Nota.Chrome.{id}.json");
        if (s is null) return null;
        using var doc = JsonDocument.Parse(s);
        var style = Enum.Parse<ChromeStyle>(doc.RootElement.GetProperty("style").GetString()!, ignoreCase: true);
        var colours = doc.RootElement.EnumerateObject()
            .Where(p => p.Name != "style")
            .ToDictionary(p => p.Name, p => Color.FromUInt32(ThemeFile.ParseHex(p.Value.GetString()!)));
        return new Palette(style, colours);
    }

    /// <summary>The corners of a styled theme: square for Bevel, 3px for Gel and Glass.</summary>
    public static SkinGeometry Geometry(NotaColourTheme theme, SkinGeometry geometry)
    {
        var style = StyleOf(theme);
        if (style == ChromeStyle.None) return geometry;
        bool square = style == ChromeStyle.Bevel;
        var steps = Enum.GetValues<RadiusStep>().ToDictionary(step => step,
            step => square ? 0d : step == RadiusStep.Card ? 7d : step <= RadiusStep.Field ? 3d : 2d);
        return geometry with { Roundness = square ? 0 : 1, StepOverrides = steps, HasRadius = true };
    }

    /// <summary>Adds the Chrome.* values every theme publishes, and replaces the depth shadows
    /// of a styled theme, so custom-drawn grooves and sections follow too.</summary>
    public static void Resources(NotaColourTheme theme, Dictionary<string, object> res)
    {
        // Device card titles: the header slot and ordinary ink, unless a style says otherwise.
        res["Chrome.Title"] = NotaPalette.DeviceHeader;
        res["Chrome.TitleText"] = NotaPalette.TextPrimary;
        res["Chrome.TitleSub"] = NotaPalette.TextTertiary;
        // The title and window overlays: clear.
        res["Chrome.TitleGloss"] = Brushes.Transparent;
        res["Chrome.TitleStreak"] = Brushes.Transparent;
        res["Chrome.WindowGradient"] = Brushes.Transparent;
        res["Chrome.WindowSheen"] = Brushes.Transparent;
        if (Find(theme) is not { } p) return;

        res["Chrome.Title"] = Title(p);
        res["Chrome.TitleText"] = new SolidColorBrush(p["titleText"]);
        res["Chrome.TitleSub"] = new SolidColorBrush(p["titleText"]);
        var raised = Raised(p);
        var sunken = Sunken(p);
        res["Shadow.Card"] = raised;
        res["Shadow.Lifted"] = raised;
        res["Shadow.Section"] = sunken;
        res["Shadow.Groove"] = sunken;
        res["Shadow.Sunken"] = sunken;
        if (p.Style == ChromeStyle.Bevel) return;

        // Strengths after Classic-Look's effects table; reflections are halved on dark themes.
        bool glass = p.Style == ChromeStyle.Glass, dark = theme.IsDark;
        Color White(double a) => Alpha(p["gloss"], a);
        res["Chrome.TitleGloss"] = glass
            ? Vertical((White(dark ? .08 : .33), 0), (White(dark ? .08 : .33), .5), (White(0), .5), (White(0), 1))
            : Vertical((White(dark ? .09 : .18), 0), (White(0), .45), (White(0), 1));
        res["Chrome.WindowGradient"] = Vertical((White(glass ? .06 : .03), 0), (White(0), .6), (White(0), 1));
        if (!glass) return;
        double k = dark ? .5 : 1;
        res["Chrome.TitleStreak"] = Slant(1, 12,
            (White(0), 0), (White(0), .24), (White(.25 * k), .30), (White(0), .38),
            (White(0), .63), (White(.15 * k), .70), (White(0), .77), (White(0), 1));
        res["Chrome.WindowSheen"] = Slant(.38, .38, (White(.22 * k), 0), (White(0), 1));
    }

    /// <summary>The knob cap of a Gel or Glass theme, a gradient like its buttons; null otherwise.</summary>
    public static IBrush? KnobCap { get; private set; }

    private static Color Alpha(Color c, double a) => Color.FromArgb((byte)Math.Round(a * 255), c.R, c.G, c.B);

    private static LinearGradientBrush Slant(double x, double y, params (Color Colour, double At)[] stops)
    {
        var b = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(x, y, RelativeUnit.Relative),
        };
        foreach (var (colour, at) in stops) b.GradientStops.Add(new GradientStop(colour, at));
        return b;
    }

    private static BoxShadow Line(Color colour, double offset) =>
        new() { IsInset = true, OffsetX = offset, OffsetY = offset, Color = colour };

    // Avalonia paints inset shadows in list order, so the outer ring comes last.
    private static BoxShadows Raised(Palette p) => p.Style == ChromeStyle.Bevel
        ? new BoxShadows(Line(p["shadow"], -2), new[] { Line(p["light"], 2), Line(p["dark"], -1), Line(p["edge"], 1) })
        : new BoxShadows(Line(p["rim"], 1));

    private static BoxShadows Sunken(Palette p) => p.Style == ChromeStyle.Bevel
        ? new BoxShadows(Line(p["light"], -2), new[] { Line(p["dark"], 2), Line(p["edge"], -1), Line(p["shadow"], 1) })
        : new BoxShadows(new BoxShadow { IsInset = true, Spread = 1, Color = p["border"] });

    private static LinearGradientBrush Vertical(params (Color Colour, double At)[] stops)
    {
        var b = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
        };
        foreach (var (colour, at) in stops) b.GradientStops.Add(new GradientStop(colour, at));
        return b;
    }

    private static Color Mix(Color a, Color b, double t)
    {
        byte Ch(byte x, byte y) => (byte)Math.Round(x + (y - x) * t);
        return Color.FromArgb(Ch(a.A, b.A), Ch(a.R, b.R), Ch(a.G, b.G), Ch(a.B, b.B));
    }

    // Gel fades from a lighter top; Glass breaks sharply at the middle; Bevel is flat.
    private static IBrush Surface(Palette p, Color top, Color bottom)
    {
        Color gloss = p["gloss"], clear = p["glossClear"];
        Color Lit(Color c, double t) => Mix(c, Color.FromRgb(gloss.R, gloss.G, gloss.B), t);
        double k = gloss.A / 255.0;
        return p.Style switch
        {
            ChromeStyle.Gel => Vertical((Lit(top, k * .7), 0), (Mix(top, bottom, .5), .55), (Mix(bottom, clear, 0), 1)),
            ChromeStyle.Glass => Vertical((Lit(top, k * .5), 0), (Mix(top, p["shade"], .04), .48), (bottom, .52), (bottom, 1)),
            _ => new SolidColorBrush(top),
        };
    }

    // Bevel's title fades left to right, Gel's and Glass's top to bottom.
    private static IBrush Title(Palette p) => p.Style == ChromeStyle.Bevel
        ? Slant(1, 0, (p["title1"], 0), (p["title2"], 1))
        : Vertical((p["title1"], 0), (p["title2"], 1));

    /// <summary>Swaps the control styles for <paramref name="theme"/>'s, or takes them off.</summary>
    public static void Wear(Application app, NotaColourTheme theme)
    {
        if (_worn is not null) app.Styles.Remove(_worn);
        var palette = Find(theme);
        _worn = palette is { } p ? Build(p, theme) : null;
        KnobCap = palette is { Style: not ChromeStyle.Bevel } g ? Surface(g, g["buttonTop"], g["buttonBottom"]) : null;
        // Added last, so a plain style here wins over the plain style in NotaTheme; class and
        // pseudo-class styles (record, solo, ghost…) keep their own fills.
        if (_worn is not null) app.Styles.Add(_worn);
    }

    private const string Presenter = "PART_ContentPresenter";

    private static readonly string[] OwnFill = { ":checked", ":disabled", "primary", "ghost", "flat", "playing", "lit", "pill", "cell" };

    private static Styles Build(Palette p, NotaColourTheme theme)
    {
        Color accent = theme["Accent"];
        var fill = Surface(p, p["buttonTop"], p["buttonBottom"]);
        var picked = Surface(p, Mix(accent, p["rim"], p.Style == ChromeStyle.Bevel ? 0 : .12), Mix(accent, p["shade"], .12));
        var line = new SolidColorBrush(p.Style == ChromeStyle.Bevel ? p["glossClear"] : p["buttonLine"]);
        var edge = new Thickness(p.Style == ChromeStyle.Bevel ? 0 : 1);
        var raised = Raised(p);
        var sunken = Sunken(p);

        var styles = new Styles();
        void Add(Func<Selector?, Selector> selector, params Setter[] setters)
        {
            var style = new Style(selector);
            foreach (var s in setters) style.Setters.Add(s);
            styles.Add(style);
        }

        // Buttons and toggles: the raised face.
        Add(x => x.OfType<Button>(), new Setter(TemplatedControl.BackgroundProperty, fill));
        Add(x => x.OfType<ToggleButton>(), new Setter(TemplatedControl.BackgroundProperty, fill));
        foreach (var type in new[] { typeof(Button), typeof(ToggleButton) })
        {
            Add(x => x.OfType(type).Template().OfType<ContentPresenter>().Name(Presenter),
                new Setter(ContentPresenter.BoxShadowProperty, raised),
                new Setter(ContentPresenter.BorderBrushProperty, line),
                new Setter(ContentPresenter.BorderThicknessProperty, edge));
            Add(x => x.OfType(type).Class(":pressed").Template().OfType<ContentPresenter>().Name(Presenter),
                new Setter(ContentPresenter.BoxShadowProperty, sunken));
            // The hover glow of Gel and Glass; Bevel has none.
            if (p.Style != ChromeStyle.Bevel)
                Add(x => x.OfType(type).Class(":pointerover").Template().OfType<ContentPresenter>().Name(Presenter),
                    new Setter(ContentPresenter.BoxShadowProperty,
                        new BoxShadows(new BoxShadow { Blur = 6, Color = p["hover"] },
                            new[] { new BoxShadow { IsInset = true, Spread = 1, Color = p["hover"] } })));
        }
        // Hover keeps the raised face. Buttons whose class gives them a fill of their own, and
        // checked toggles, keep NotaTheme's hover.
        var lit = Surface(p, Mix(p["buttonTop"], p["rim"], .2), p["buttonBottom"]);
        foreach (var type in new[] { typeof(Button), typeof(ToggleButton) })
            Add(x =>
            {
                Selector selector = x.OfType(type).Class(":pointerover");
                foreach (var own in OwnFill) selector = selector.Not(y => y.Class(own));
                return selector.Template().OfType<ContentPresenter>().Name(Presenter);
            }, new Setter(ContentPresenter.BackgroundProperty, lit));
        Add(x => x.OfType<ToggleButton>().Class(":checked").Template().OfType<ContentPresenter>().Name(Presenter),
            new Setter(ContentPresenter.BoxShadowProperty, sunken));

        // The picked cell of a segment strip is filled with the selection colour.
        Add(x => x.OfType<ToggleButton>().Class("seg").Class(":checked").Template().OfType<ContentPresenter>().Name(Presenter),
            new Setter(ContentPresenter.BackgroundProperty, picked),
            new Setter(ContentPresenter.ForegroundProperty, new SolidColorBrush(theme["TextOnAccent"])));

        // Fields are sunken.
        Add(x => x.OfType<TextBox>().Class("field").Template().OfType<Border>().Name("PART_BorderElement"),
            new Setter(Border.BoxShadowProperty, sunken));
        Add(x => x.OfType<ComboBox>().Template().OfType<Border>().Name(nameof(Border.Background)),
            new Setter(Border.BoxShadowProperty, raised));

        // Selected rows and the menu highlight are drawn like the picked segment.
        var ink = new SolidColorBrush(theme["TextOnAccent"]);
        foreach (var list in new[] { "browser", "plugin-table" })
        {
            Selector Row(Selector? x) => x.OfType<ListBox>().Class(list).Descendant().OfType<ListBoxItem>().Class(":selected");
            Add(x => Row(x).Template().OfType<ContentPresenter>().Name(Presenter),
                new Setter(ContentPresenter.BackgroundProperty, picked));
            Add(Row, new Setter(TemplatedControl.ForegroundProperty, ink));
            // Names, tags and icons carry their own ink, so they are told too.
            Add(x => Row(x).Descendant().OfType<TextBlock>(), new Setter(TextBlock.ForegroundProperty, ink));
            Add(x => Row(x).Descendant().OfType<Glyph>(), new Setter(Glyph.ForegroundProperty, ink));
        }
        Add(x => x.OfType<ComboBoxItem>().Class(":selected").Template().OfType<ContentPresenter>(),
            new Setter(ContentPresenter.BackgroundProperty, picked),
            new Setter(ContentPresenter.ForegroundProperty, ink));
        Add(x => x.OfType<MenuItem>().Class(":selected").Not(y => y.Class("inline")).Not(y => y.Class(":disabled"))
                .Template().OfType<Border>().Name("PART_LayoutRoot"),
            new Setter(Border.BackgroundProperty, picked));
        // The menu bar's own triggers keep their quiet highlight.
        Add(x => x.OfType<Menu>().Child().OfType<MenuItem>().Class(":selected").Template().OfType<Border>().Name("PART_LayoutRoot"),
            new Setter(Border.BackgroundProperty, NotaPalette.SurfaceRaised));

        // Gel and Glass tabs carry an accent line on top, drawn as a shadow so nothing moves.
        if (p.Style != ChromeStyle.Bevel)
        {
            Add(x => x.OfType<Border>().Class("tabOn"),
                new Setter(Border.BoxShadowProperty, new BoxShadows(new BoxShadow { IsInset = true, OffsetY = 3, Color = accent })));
            Add(x => x.OfType<TabItem>().Template().OfType<Border>().Name("PART_SelectedPipe"),
                new Setter(Layoutable.VerticalAlignmentProperty, VerticalAlignment.Top),
                new Setter(Border.BackgroundProperty, new SolidColorBrush(accent)));
        }
        return styles;
    }
}
