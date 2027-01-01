using SkiaSharp;

namespace SceneShift.Api.Services;

public sealed record TrailerPalette(
    string MoodLabel,
    string PrimaryHex,
    string SecondaryHex,
    SKColor SkyTop,
    SKColor SkyBottom,
    SKColor Accent,
    SKColor SecondaryAccent,
    SKColor TextColor
);

public static class TrailerPaletteCatalog
{
    private static readonly TrailerPalette[] Palettes =
    [
        new("Iridescent Daylight", "#0EA5E9", "#EC4899", new SKColor(15, 23, 42), new SKColor(30, 58, 138), new SKColor(56, 189, 248), new SKColor(244, 114, 182), SKColors.White),
        new("Teal & Amber Noir", "#06B6D4", "#F59E0B", new SKColor(8, 28, 36), new SKColor(17, 62, 72), new SKColor(34, 211, 238), new SKColor(251, 191, 36), SKColors.White),
        new("Crimson Eclipse", "#EF4444", "#F97316", new SKColor(24, 10, 14), new SKColor(76, 15, 26), new SKColor(248, 113, 113), new SKColor(251, 146, 60), SKColors.White),
        new("Cyber Violet", "#8B5CF6", "#06B6D4", new SKColor(17, 12, 34), new SKColor(49, 24, 92), new SKColor(167, 139, 250), new SKColor(34, 211, 238), SKColors.White),
        new("Golden Horizon", "#F59E0B", "#E11D48", new SKColor(32, 20, 12), new SKColor(92, 46, 18), new SKColor(251, 191, 36), new SKColor(251, 113, 133), SKColors.White),
        new("Emerald Matrix", "#10B981", "#3B82F6", new SKColor(6, 26, 22), new SKColor(14, 64, 52), new SKColor(52, 211, 153), new SKColor(96, 165, 250), SKColors.White),
        new("Arctic Prism", "#38BDF8", "#A855F7", new SKColor(12, 22, 38), new SKColor(28, 52, 86), new SKColor(125, 211, 252), new SKColor(192, 132, 252), SKColors.White),
        new("Copper Industrial", "#D97706", "#64748B", new SKColor(22, 18, 16), new SKColor(56, 42, 34), new SKColor(245, 158, 11), new SKColor(148, 163, 184), SKColors.White),
        new("Magenta Synth", "#D946EF", "#3B82F6", new SKColor(26, 10, 34), new SKColor(72, 18, 84), new SKColor(232, 121, 249), new SKColor(96, 165, 250), SKColors.White),
        new("Cobalt Storm", "#2563EB", "#22D3EE", new SKColor(10, 18, 40), new SKColor(24, 48, 102), new SKColor(96, 165, 250), new SKColor(103, 232, 249), SKColors.White),
        new("Rose Dusk", "#F43F5E", "#FB923C", new SKColor(34, 14, 24), new SKColor(88, 28, 54), new SKColor(251, 113, 133), new SKColor(253, 186, 116), SKColors.White),
        new("Silver Monochrome", "#94A3B8", "#E2E8F0", new SKColor(14, 16, 20), new SKColor(42, 48, 58), new SKColor(226, 232, 240), new SKColor(148, 163, 184), SKColors.White)
    ];

    public static TrailerPalette SelectPalette(ulong trailerSeed) =>
        SelectPaletteWithIndex(trailerSeed).Palette;

    public static (int Index, TrailerPalette Palette) SelectPaletteWithIndex(ulong trailerSeed)
    {
        var rng = new SeededSequence(trailerSeed ^ 0x517CC1B727220A95UL);
        var idx = rng.NextInt(0, Palettes.Length);
        return (idx, Palettes[idx]);
    }
}
