using System.Collections.Concurrent;
using System.Numerics;
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.Text;

namespace LittleHearts;

// Display-only: shaping is checked with the same font used to draw avatar emoji.
internal static class AvatarEmoji
{
    private static readonly ConcurrentDictionary<string, bool> Cache = new();

    public static bool CanDisplay(string? value) => !string.IsNullOrEmpty(value) && Cache.GetOrAdd(value, Check);

    private static bool Check(string value)
    {
        try
        {
            using var format = new CanvasTextFormat { FontFamily = "Segoe UI Emoji", FontSize = 100, WordWrapping = CanvasWordWrapping.NoWrap };
            using var layout = new CanvasTextLayout(CanvasDevice.GetSharedDevice(), value, format, 0, 0);
            var renderer = new ShapingInspector();
            layout.DrawToTextRenderer(renderer, 0, 0);
            return !renderer.MissingGlyph && renderer.AdvancingClusters == 1;
        }
        catch (Exception)
        {
            // If DirectWrite is unavailable, preserve the existing display behavior.
            return true;
        }
    }

    private sealed class ShapingInspector : ICanvasTextRenderer
    {
        public int AdvancingClusters
        {
            get; private set;
        }
        public bool MissingGlyph
        {
            get; private set;
        }
        public float Dpi => 96;
        public bool PixelSnappingDisabled => true;
        public Matrix3x2 Transform => Matrix3x2.Identity;

        public void DrawGlyphRun(Vector2 point, CanvasFontFace fontFace, float fontSize, CanvasGlyph[] glyphs,
            bool isSideways, uint bidiLevel, object brush, CanvasTextMeasuringMode measuringMode,
            string localeName, string textString, int[] clusterMapIndices, uint characterIndex, CanvasGlyphOrientation glyphOrientation)
        {
            MissingGlyph |= glyphs.Any(glyph => glyph.Index == 0);
            // Supported compositions can have multiple glyphs and zero-advance clusters.
            // Count only clusters that advance, allowing overlaid components.
            var starts = clusterMapIndices.Distinct().Order().ToArray();
            for (var i = 0; i < starts.Length; i++)
            {
                var end = i + 1 < starts.Length ? starts[i + 1] : glyphs.Length;
                if (glyphs.Skip(starts[i]).Take(end - starts[i]).Any(glyph => glyph.Advance > 0))
                    AdvancingClusters++;
            }
        }

        public void DrawInlineObject(Vector2 point, ICanvasTextInlineObject inlineObject, bool isSideways, bool isRightToLeft, object brush, CanvasGlyphOrientation glyphOrientation)
        {
        }
        public void DrawUnderline(Vector2 point, float width, float thickness, float offset, float runHeight, CanvasTextDirection direction, object brush, CanvasTextMeasuringMode mode, string locale, CanvasGlyphOrientation orientation)
        {
        }
        public void DrawStrikethrough(Vector2 point, float width, float thickness, float offset, CanvasTextDirection direction, object brush, CanvasTextMeasuringMode mode, string locale, CanvasGlyphOrientation orientation)
        {
        }
    }
}

