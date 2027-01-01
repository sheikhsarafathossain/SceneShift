using SkiaSharp;
using SkiaSharp.HarfBuzz;

namespace SceneShift.Api.Services;

public sealed record ShotSpec(
    int PlateIndex,
    bool FlipHorizontal,
    int FocalCropMode, // 0 = full, 1 = left close-up, 2 = right close-up, 3 = upper sky, 4 = lower action
    float StartZoom,
    float EndZoom,
    float PanX,
    float PanY,
    float DutchTiltDeg,
    float ShakeIntensity,
    int ColorGradeIndex,
    int AtmosphereMode // 0 = dust/embers, 1 = rain streaks, 2 = mist wisps
);

public sealed class TrailerRecipe
{
    public required TrailerPalette Palette { get; init; }
    public required ShotSpec[] Shots { get; init; } // 7 shots: 3 main + 3 montage + 1 hero
    public required int PosterLayout { get; init; }  // 0=Classic, 1=DoubleExposure, 2=DiagonalSplit, 3=Triptych, 4=EditorialLeft, 5=CircularIris
    public required int TitleAnimStyle { get; init; }
    public required int[] Transitions { get; init; }
    public required float FlareIntensity { get; init; }
    public required int ParticleSeed { get; init; }
}

public static class TrailerSceneComposer
{
    private const int LayoutCount = 6;
    private const int TitleAnimCount = 5;
    private const int TransitionCount = 4;

    private static readonly float[][] ColorGradeMatrices =
    [
        // 0: Vivid Teal & Orange
        [1.18f, 0.05f, -0.08f, 0f, 0.02f,  0f, 1.04f, 0.04f, 0f, 0f,  -0.06f, 0.08f, 1.22f, 0f, 0.02f,  0f, 0f, 0f, 1f, 0f],
        // 1: High-Contrast Bleach Bypass
        [0.88f, 0.34f, 0.12f, 0f, -0.04f,  0.20f, 0.90f, 0.20f, 0f, -0.04f,  0.12f, 0.34f, 0.88f, 0f, -0.04f,  0f, 0f, 0f, 1f, 0f],
        // 2: Blade Neon Cyan/Magenta
        [1.12f, -0.04f, 0.16f, 0f, 0.02f,  0f, 0.98f, 0.08f, 0f, 0f,  0.10f, 0.06f, 1.28f, 0f, 0.04f,  0f, 0f, 0f, 1f, 0f],
        // 3: Golden Sunset Drama
        [1.26f, 0.10f, -0.06f, 0f, 0.04f,  0.05f, 1.06f, -0.04f, 0f, 0.02f,  -0.08f, 0f, 0.88f, 0f, -0.02f,  0f, 0f, 0f, 1f, 0f],
        // 4: Cold Arctic Steel
        [0.90f, 0.04f, 0.08f, 0f, -0.01f,  0.02f, 1.05f, 0.10f, 0f, 0.01f,  0.06f, 0.14f, 1.26f, 0f, 0.05f,  0f, 0f, 0f, 1f, 0f],
        // 5: Classic Noir Silver
        [0.36f, 0.64f, 0.16f, 0f, -0.03f,  0.36f, 0.64f, 0.16f, 0f, -0.03f,  0.36f, 0.64f, 0.16f, 0f, -0.03f,  0f, 0f, 0f, 1f, 0f],
        // 6: Emerald Matrix
        [0.84f, 0.08f, 0f, 0f, -0.01f,  0.04f, 1.22f, 0.06f, 0f, 0.02f,  0f, 0.08f, 0.96f, 0f, -0.01f,  0f, 0f, 0f, 1f, 0f],
        // 7: Crimson Action Ember
        [1.28f, 0.04f, 0f, 0f, 0.03f,  -0.04f, 0.92f, 0f, 0f, -0.01f,  0f, -0.04f, 0.98f, 0f, 0f,  0f, 0f, 0f, 1f, 0f]
    ];

    public static TrailerRecipe BuildRecipe(ulong trailerSeed, int plateCount = 10)
    {
        var rng = new SeededSequence(trailerSeed);
        var palette = TrailerPaletteCatalog.SelectPalette(trailerSeed);
        var poolSize = Math.Max(7, plateCount);

        var plateOrder = Enumerable.Range(0, poolSize).ToArray();
        for (var i = plateOrder.Length - 1; i > 0; i--)
        {
            var j = rng.NextInt(0, i + 1);
            (plateOrder[i], plateOrder[j]) = (plateOrder[j], plateOrder[i]);
        }

        var baseGrade = rng.NextInt(0, ColorGradeMatrices.Length);
        var shots = new ShotSpec[7];
        for (var s = 0; s < 7; s++)
        {
            var isMontage = s is >= 3 and <= 5;
            var isHero = s == 6;
            shots[s] = new ShotSpec(
                PlateIndex: plateOrder[s % plateOrder.Length],
                FlipHorizontal: rng.NextDouble() > 0.5,
                FocalCropMode: isHero ? rng.NextInt(0, 5) : rng.NextInt(0, 5),
                StartZoom: isHero ? 1.04f : rng.NextRange(1.02f, 1.14f),
                EndZoom: isHero ? 1.16f : rng.NextRange(1.18f, 1.36f),
                PanX: rng.NextRange(-0.07f, 0.07f),
                PanY: rng.NextRange(-0.04f, 0.04f),
                DutchTiltDeg: isMontage ? rng.NextRange(-3.5f, 3.5f) : rng.NextRange(-1.5f, 1.5f),
                ShakeIntensity: isMontage ? rng.NextRange(3.0f, 6.5f) : (s == 1 ? 2.2f : 0.6f),
                ColorGradeIndex: isHero ? baseGrade : rng.NextInt(0, ColorGradeMatrices.Length),
                AtmosphereMode: rng.NextInt(0, 3)
            );
        }

        return new TrailerRecipe
        {
            Palette = palette,
            Shots = shots,
            PosterLayout = rng.NextInt(0, LayoutCount),
            TitleAnimStyle = rng.NextInt(0, TitleAnimCount),
            Transitions = [rng.NextInt(0, TransitionCount), rng.NextInt(0, TransitionCount), rng.NextInt(0, TransitionCount)],
            FlareIntensity = rng.NextRange(0.60f, 1.0f),
            ParticleSeed = rng.NextInt(1000, 999999)
        };
    }

    public static byte[] RenderFreezeFrameJpeg(
        MovieCoreData core,
        ITrailerPlateRepository plates,
        int width,
        int height)
    {
        var recipe = BuildRecipe(core.TrailerSeed, Math.Max(10, plates.Count));
        using var surface = SKSurface.Create(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul));
        var canvas = surface.Canvas;

        DrawComposedHeroBackdrop(canvas, width, height, plates, recipe, shotProgress: 0.72f, globalTime: 6.2f);
        DrawCinemascopeBars(canvas, width, height);
        DrawHeroTitleByLayout(canvas, width, height, core, recipe, p: 0.92f, alpha: 255);

        using var snapshot = surface.Snapshot();
        using var encoded = snapshot.Encode(SKEncodedImageFormat.Jpeg, 90);
        return encoded.ToArray();
    }

    public static void RenderFrame(
        SKCanvas canvas,
        int width,
        int height,
        MovieCoreData core,
        TrailerRecipe recipe,
        ITrailerPlateRepository plates,
        float timeSeconds,
        float totalDuration)
    {
        var n = Math.Clamp(timeSeconds / Math.Max(0.1f, totalDuration), 0f, 1f);

        if (n is >= 0.22f and < 0.25f || n is >= 0.77f and < 0.80f)
        {
            canvas.DrawColor(SKColors.Black);
            DrawCinemascopeBars(canvas, width, height);
            return;
        }

        if (n is >= 0.47f and < 0.49f)
        {
            var flashAlpha = (byte)(180 * (1f - (n - 0.47f) / 0.02f));
            canvas.DrawColor(SKColors.Black);
            canvas.DrawColor(recipe.Palette.Accent.WithAlpha(flashAlpha), SKBlendMode.SrcOver);
            DrawCinemascopeBars(canvas, width, height);
            return;
        }

        var (shotIdx, progress, textKind) = ResolveBeat(n);

        if (shotIdx == 6)
        {
            DrawComposedHeroBackdrop(canvas, width, height, plates, recipe, progress, timeSeconds);
        }
        else
        {
            DrawCinemaShot(canvas, width, height, plates, recipe, recipe.Shots[shotIdx], progress, timeSeconds, overlayAlpha: 22);
        }

        DrawCinemascopeBars(canvas, width, height);

        if (shotIdx is >= 3 and <= 5 && progress < 0.22f)
        {
            var flash = (byte)((1f - progress / 0.22f) * 185);
            canvas.DrawColor(SKColors.White.WithAlpha(flash), SKBlendMode.SrcOver);
        }

        if (shotIdx is 0 or 1 && progress > 0.86f)
        {
            var strength = (progress - 0.86f) / 0.14f;
            DrawTransitionOverlay(canvas, width, height, recipe.Transitions[shotIdx], strength, recipe.Palette);
        }

        DrawBeatTypography(canvas, width, height, core, recipe, textKind, progress);

        if (timeSeconds < 0.30f)
        {
            canvas.DrawColor(new SKColor(0, 0, 0, (byte)(255 * (1f - timeSeconds / 0.30f))), SKBlendMode.SrcOver);
        }
        else if (totalDuration - timeSeconds < 0.45f)
        {
            canvas.DrawColor(new SKColor(0, 0, 0, (byte)(255 * (1f - Math.Max(0f, totalDuration - timeSeconds) / 0.45f))), SKBlendMode.SrcOver);
        }
    }

    private static (int shotIdx, float progress, int textKind) ResolveBeat(float n)
    {
        if (n < 0.22f) return (0, n / 0.22f, 0);
        if (n < 0.47f) return (1, (n - 0.25f) / 0.22f, 1);
        if (n < 0.65f) return (2, (n - 0.49f) / 0.16f, 2);
        if (n < 0.69f) return (3, (n - 0.65f) / 0.04f, -1);
        if (n < 0.73f) return (4, (n - 0.69f) / 0.04f, -1);
        if (n < 0.77f) return (5, (n - 0.73f) / 0.04f, -1);
        return (6, (n - 0.80f) / 0.20f, 3);
    }

    private static void DrawComposedHeroBackdrop(
        SKCanvas canvas,
        int width,
        int height,
        ITrailerPlateRepository plates,
        TrailerRecipe recipe,
        float shotProgress,
        float globalTime)
    {
        var hero = recipe.Shots[6];
        var secondary = recipe.Shots[0];
        var tertiary = recipe.Shots[1];

        switch (recipe.PosterLayout % LayoutCount)
        {
            case 1: // Double-Exposure Duotone (Plate A + Plate B Screen-blended + Color Wash)
                DrawCinemaShot(canvas, width, height, plates, recipe, hero, shotProgress, globalTime, overlayAlpha: 30);
                var plateB = plates.GetPlate(secondary.PlateIndex);
                if (plateB is not null)
                {
                    using var blendPaint = new SKPaint
                    {
                        IsAntialias = true,
                        BlendMode = SKBlendMode.Screen,
                        Color = SKColors.White.WithAlpha(140),
                        ColorFilter = SKColorFilter.CreateColorMatrix(ColorGradeMatrices[secondary.ColorGradeIndex % ColorGradeMatrices.Length])
                    };
                    var rectB = ComputeFocalRect(plateB.Width, plateB.Height, width, height, secondary.FocalCropMode, 1.15f);
                    canvas.DrawImage(plateB, rectB, new SKSamplingOptions(SKFilterMode.Linear), blendPaint);
                }
                using (var tint = new SKPaint
                {
                    Shader = SKShader.CreateLinearGradient(
                        new SKPoint(0, 0),
                        new SKPoint(width, height),
                        [recipe.Palette.Accent.WithAlpha(75), SKColors.Transparent, recipe.Palette.SecondaryAccent.WithAlpha(85)],
                        SKShaderTileMode.Clamp)
                })
                {
                    canvas.DrawRect(0, 0, width, height, tint);
                }
                break;

            case 2: // Diagonal Action Split (Plate A top-left, Plate B bottom-right with glowing slash)
                DrawCinemaShot(canvas, width, height, plates, recipe, hero, shotProgress, globalTime, overlayAlpha: 25);
                var splitPlate = plates.GetPlate(secondary.PlateIndex);
                if (splitPlate is not null)
                {
                    canvas.Save();
                    using var clip = new SKPath();
                    clip.MoveTo(width * 0.58f, 0);
                    clip.LineTo(width, 0);
                    clip.LineTo(width, height);
                    clip.LineTo(width * 0.34f, height);
                    clip.Close();
                    canvas.ClipPath(clip, antialias: true);

                    using var spPaint = new SKPaint
                    {
                        IsAntialias = true,
                        ColorFilter = SKColorFilter.CreateColorMatrix(ColorGradeMatrices[secondary.ColorGradeIndex % ColorGradeMatrices.Length])
                    };
                    var rectS = ComputeFocalRect(splitPlate.Width, splitPlate.Height, width, height, secondary.FocalCropMode, 1.12f);
                    canvas.DrawImage(splitPlate, rectS, new SKSamplingOptions(SKFilterMode.Linear), spPaint);
                    canvas.Restore();

                    using var slash = new SKPaint
                    {
                        IsAntialias = true,
                        StrokeWidth = 5f,
                        Color = recipe.Palette.Accent.WithAlpha(220),
                        MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Solid, 4f)
                    };
                    canvas.DrawLine(width * 0.58f, 0, width * 0.34f, height, slash);
                }
                canvas.DrawColor(new SKColor(4, 6, 12, 65), SKBlendMode.SrcOver);
                break;

            case 3: // Three-Panel Triptych
                canvas.DrawColor(SKColors.Black);
                ShotSpec[] panels = [hero, secondary, tertiary];
                var panelW = width / 3f;
                for (var p = 0; p < 3; p++)
                {
                    var img = plates.GetPlate(panels[p].PlateIndex);
                    if (img is null) continue;
                    canvas.Save();
                    var px = p * panelW;
                    canvas.ClipRect(new SKRect(px + 2f, 0, px + panelW - 2f, height));
                    using var panelPaint = new SKPaint
                    {
                        IsAntialias = true,
                        ColorFilter = SKColorFilter.CreateColorMatrix(ColorGradeMatrices[panels[p].ColorGradeIndex % ColorGradeMatrices.Length])
                    };
                    var zoom = 1.06f + 0.08f * shotProgress;
                    var dest = ComputeFocalRect(img.Width, img.Height, width, height, panels[p].FocalCropMode, zoom);
                    dest.Offset((p - 1) * panelW * 0.45f, 0);
                    canvas.DrawImage(img, dest, new SKSamplingOptions(SKFilterMode.Linear), panelPaint);
                    canvas.Restore();
                }
                canvas.DrawColor(new SKColor(4, 6, 12, 75), SKBlendMode.SrcOver);
                DrawAnamorphicFlare(canvas, width, height, recipe.Palette, shotProgress, recipe.FlareIntensity);
                break;

            case 4: // Asymmetric Prestige Left-Aligned (Zoomed right-focal subject + dark left vignette)
                var rightFocusShot = hero with { FocalCropMode = 2, StartZoom = 1.25f, EndZoom = 1.38f };
                DrawCinemaShot(canvas, width, height, plates, recipe, rightFocusShot, shotProgress, globalTime, overlayAlpha: 18);
                using (var leftGrad = new SKPaint
                {
                    Shader = SKShader.CreateLinearGradient(
                        new SKPoint(0, 0),
                        new SKPoint(width * 0.72f, 0),
                        [new SKColor(4, 6, 14, 225), new SKColor(4, 6, 14, 155), SKColors.Transparent],
                        [0f, 0.55f, 1f],
                        SKShaderTileMode.Clamp)
                })
                {
                    canvas.DrawRect(0, 0, width, height, leftGrad);
                }
                break;

            case 5: // Circular Iris / Eclipse Focus
                var darkBackdrop = hero with { ColorGradeIndex = 5 };
                DrawCinemaShot(canvas, width, height, plates, recipe, darkBackdrop, shotProgress, globalTime, overlayAlpha: 120);
                var irisImg = plates.GetPlate(secondary.PlateIndex);
                if (irisImg is not null)
                {
                    var cx = width * 0.5f;
                    var cy = height * 0.48f;
                    var radius = height * 0.34f;
                    canvas.Save();
                    using var circle = new SKPath();
                    circle.AddCircle(cx, cy, radius);
                    canvas.ClipPath(circle, antialias: true);
                    using var irisPaint = new SKPaint
                    {
                        IsAntialias = true,
                        ColorFilter = SKColorFilter.CreateColorMatrix(ColorGradeMatrices[secondary.ColorGradeIndex % ColorGradeMatrices.Length])
                    };
                    var irisRect = ComputeFocalRect(irisImg.Width, irisImg.Height, width, height, secondary.FocalCropMode, 1.15f + 0.08f * shotProgress);
                    canvas.DrawImage(irisImg, irisRect, new SKSamplingOptions(SKFilterMode.Linear), irisPaint);
                    canvas.Restore();

                    using var ring = new SKPaint
                    {
                        IsAntialias = true,
                        Style = SKPaintStyle.Stroke,
                        StrokeWidth = 3f,
                        Color = recipe.Palette.Accent.WithAlpha(210)
                    };
                    canvas.DrawCircle(cx, cy, radius, ring);
                    canvas.DrawColor(new SKColor(4, 6, 12, 55), SKBlendMode.SrcOver);
                }
                break;

            default: // Classic Full-Frame Blockbuster
                DrawCinemaShot(canvas, width, height, plates, recipe, hero, shotProgress, globalTime, overlayAlpha: 45);
                break;
        }
    }

    private static void DrawCinemaShot(
        SKCanvas canvas,
        int width,
        int height,
        ITrailerPlateRepository plates,
        TrailerRecipe recipe,
        ShotSpec shot,
        float shotProgress,
        float globalTime,
        byte overlayAlpha)
    {
        canvas.DrawColor(SKColors.Black);
        var plate = plates.GetPlate(shot.PlateIndex);

        var zoom = shot.StartZoom + (shot.EndZoom - shot.StartZoom) * shotProgress;
        var panPxX = shot.PanX * shotProgress * width;
        var panPxY = shot.PanY * shotProgress * height;
        var shakeX = MathF.Sin(globalTime * 47.0f + shot.PlateIndex) * shot.ShakeIntensity;
        var shakeY = MathF.Cos(globalTime * 53.0f + shot.PlateIndex) * shot.ShakeIntensity * 0.7f;

        canvas.Save();
        canvas.Translate(width * 0.5f + panPxX + shakeX, height * 0.5f + panPxY + shakeY);
        canvas.RotateDegrees(shot.DutchTiltDeg * (0.4f + 0.6f * shotProgress));
        canvas.Scale(shot.FlipHorizontal ? -1f : 1f, 1f);
        canvas.Translate(-width * 0.5f, -height * 0.5f);

        using var platePaint = new SKPaint
        {
            IsAntialias = true,
            ColorFilter = SKColorFilter.CreateColorMatrix(ColorGradeMatrices[shot.ColorGradeIndex % ColorGradeMatrices.Length])
        };

        if (plate is not null)
        {
            var destRect = ComputeFocalRect(plate.Width, plate.Height, width, height, shot.FocalCropMode, zoom);
            canvas.DrawImage(plate, destRect, new SKSamplingOptions(SKFilterMode.Linear), platePaint);
        }
        else
        {
            using var fallback = new SKPaint
            {
                Shader = SKShader.CreateLinearGradient(
                    new SKPoint(0, 0),
                    new SKPoint(0, height),
                    [recipe.Palette.SkyTop, recipe.Palette.SkyBottom],
                    SKShaderTileMode.Clamp)
            };
            canvas.DrawRect(0, 0, width, height, fallback);
        }
        canvas.Restore();

        canvas.DrawColor(new SKColor(4, 6, 12, overlayAlpha), SKBlendMode.SrcOver);

        DrawAtmosphere(canvas, width, height, shot.AtmosphereMode, recipe.Palette, globalTime, recipe.ParticleSeed + shot.PlateIndex * 31);
        DrawAnamorphicFlare(canvas, width, height, recipe.Palette, shotProgress, recipe.FlareIntensity * 0.65f);
        DrawVignetteAndGrain(canvas, width, height, globalTime);
    }

    private static SKRect ComputeFocalRect(int srcW, int srcH, int dstW, int dstH, int focalMode, float zoom)
    {
        var baseScale = Math.Max((float)dstW / srcW, (float)dstH / srcH);
        var extraZoom = focalMode == 0 ? zoom : zoom * 1.24f;
        var w = srcW * baseScale * extraZoom;
        var h = srcH * baseScale * extraZoom;

        var offsetX = (dstW - w) * 0.5f;
        var offsetY = (dstH - h) * 0.5f;
        var maxShiftX = (w - dstW) * 0.38f;
        var maxShiftY = (h - dstH) * 0.38f;

        switch (focalMode % 5)
        {
            case 1: offsetX += maxShiftX; break;  // Left third focus
            case 2: offsetX -= maxShiftX; break;  // Right third focus
            case 3: offsetY += maxShiftY; break;  // Upper horizon focus
            case 4: offsetY -= maxShiftY; break;  // Lower action focus
        }

        return new SKRect(offsetX, offsetY, offsetX + w, offsetY + h);
    }

    private static void DrawAtmosphere(
        SKCanvas canvas,
        int w,
        int h,
        int mode,
        TrailerPalette p,
        float t,
        int seed)
    {
        var rng = new Random(seed);
        switch (mode % 3)
        {
            case 1:
                using (var rain = new SKPaint { Color = SKColors.White.WithAlpha(70), StrokeWidth = 1.2f, IsAntialias = true })
                {
                    for (var i = 0; i < 60; i++)
                    {
                        var rx = ((float)rng.NextDouble() * w + t * 85f) % w;
                        var ry = ((float)rng.NextDouble() * h + t * 480f) % h;
                        canvas.DrawLine(rx, ry, rx - 7f, ry + 20f, rain);
                    }
                }
                break;
            case 2:
                using (var fog = new SKPaint { MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 24f) })
                {
                    for (var i = 0; i < 4; i++)
                    {
                        var fx = ((float)rng.NextDouble() * w + t * (28f + i * 9f)) % (w + 160f) - 80f;
                        var fy = h * (0.58f + (i % 3) * 0.12f);
                        fog.Color = SKColors.White.WithAlpha(22);
                        canvas.DrawOval(fx, fy, 140f, 32f, fog);
                    }
                }
                break;
            default:
                using (var ember = new SKPaint { IsAntialias = true })
                {
                    for (var i = 0; i < 38; i++)
                    {
                        var ex = ((float)rng.NextDouble() * w + MathF.Sin(t * 2.1f + i) * 26f + w) % w;
                        var ey = ((float)rng.NextDouble() * h - t * (32f + (i % 5) * 14f) + h * 12f) % h;
                        ember.Color = (i % 3 == 0 ? p.SecondaryAccent : p.Accent).WithAlpha((byte)(80 + (i % 4) * 35));
                        canvas.DrawCircle(ex, ey, 1.3f + (i % 3) * 0.9f, ember);
                    }
                }
                break;
        }
    }

    private static void DrawAnamorphicFlare(SKCanvas canvas, int w, int h, TrailerPalette p, float progress, float intensity)
    {
        var x = w * (0.18f + 0.64f * progress);
        var y = h * 0.50f;
        var alpha = (byte)(Math.Clamp(intensity, 0.2f, 1f) * 85);

        using var streak = new SKPaint
        {
            Shader = SKShader.CreateLinearGradient(
                new SKPoint(0, y),
                new SKPoint(w, y),
                [SKColors.Transparent, p.Accent.WithAlpha(alpha), SKColors.White.WithAlpha((byte)(alpha + 30)), p.Accent.WithAlpha(alpha), SKColors.Transparent],
                [0f, 0.35f, 0.5f, 0.65f, 1f],
                SKShaderTileMode.Clamp)
        };
        canvas.DrawRect(0, y - 2f, w, 4f, streak);

        using var orb = new SKPaint
        {
            Shader = SKShader.CreateRadialGradient(
                new SKPoint(x, y),
                w * 0.14f,
                [SKColors.White.WithAlpha((byte)(alpha * 0.65f)), p.Accent.WithAlpha((byte)(alpha / 3)), SKColors.Transparent],
                SKShaderTileMode.Clamp)
        };
        canvas.DrawCircle(x, y, w * 0.14f, orb);
    }

    private static void DrawVignetteAndGrain(SKCanvas canvas, int w, int h, float t)
    {
        using var vignette = new SKPaint
        {
            Shader = SKShader.CreateRadialGradient(
                new SKPoint(w * 0.5f, h * 0.5f),
                w * 0.72f,
                [SKColors.Transparent, new SKColor(0, 0, 0, 145)],
                SKShaderTileMode.Clamp)
        };
        canvas.DrawRect(0, 0, w, h, vignette);

        var frameHash = (int)(t * 24f) * 7919;
        var rng = new Random(frameHash);
        using var grain = new SKPaint();
        for (var i = 0; i < 40; i++)
        {
            grain.Color = (i % 2 == 0 ? SKColors.White : SKColors.Black).WithAlpha(16);
            canvas.DrawRect((float)rng.NextDouble() * w, (float)rng.NextDouble() * h, 1.5f, 1.5f, grain);
        }
    }

    private static void DrawCinemascopeBars(SKCanvas canvas, int w, int h)
    {
        var barH = h * 0.095f;
        using var barPaint = new SKPaint { Color = SKColors.Black };
        canvas.DrawRect(0, 0, w, barH, barPaint);
        canvas.DrawRect(0, h - barH, w, barH, barPaint);
    }

    private static void DrawTransitionOverlay(SKCanvas canvas, int w, int h, int style, float strength, TrailerPalette p)
    {
        switch (style % TransitionCount)
        {
            case 0:
                canvas.DrawColor(SKColors.White.WithAlpha((byte)(strength * 195)), SKBlendMode.SrcOver);
                break;
            case 1:
                using (var wipe = new SKPaint { Color = SKColors.Black.WithAlpha((byte)(strength * 240)) })
                {
                    canvas.DrawRect(0, 0, w * 0.5f * strength, h, wipe);
                    canvas.DrawRect(w - w * 0.5f * strength, 0, w * 0.5f * strength, h, wipe);
                }
                break;
            case 2:
                canvas.DrawColor(p.Accent.WithAlpha((byte)(strength * 145)), SKBlendMode.SrcOver);
                break;
            default:
                canvas.DrawColor(new SKColor(0, 0, 0, (byte)(strength * 235)), SKBlendMode.SrcOver);
                break;
        }
    }

    private static void DrawBeatTypography(
        SKCanvas canvas,
        int w,
        int h,
        MovieCoreData core,
        TrailerRecipe recipe,
        int textKind,
        float p)
    {
        if (textKind < 0) return;

        var palette = recipe.Palette;
        var alpha = textKind == 3
            ? (byte)(Math.Clamp(p * 3.8f, 0f, 1f) * 255)
            : (byte)(Math.Clamp(MathF.Sin(p * MathF.PI) * 1.55f, 0f, 1f) * 255);

        switch (textKind)
        {
            case 0:
                DrawAlignedText(canvas, core.DirectorPrefix, w * 0.5f, h * 0.44f, h * 0.038f, palette.Accent.WithAlpha(alpha), SKTextAlign.Center, w * 0.85f, letterTrack: true);
                DrawAlignedText(canvas, core.Director.ToUpperInvariant(), w * 0.5f, h * 0.54f, h * 0.066f, SKColors.White.WithAlpha(alpha), SKTextAlign.Center, w * 0.85f, bold: true);
                break;
            case 1:
                var scale = 0.94f + 0.10f * p;
                canvas.Save();
                canvas.Translate(w * 0.5f, h * 0.50f);
                canvas.Scale(scale);
                DrawAlignedText(canvas, core.Tagline, 0, h * 0.02f, h * 0.074f, SKColors.White.WithAlpha(alpha), SKTextAlign.Center, w * 0.85f, bold: true, glowColor: palette.Accent);
                canvas.Restore();
                break;
            case 2:
                var castLine = string.Join("   •   ", core.Actors.Take(2).Select(a => a.ToUpperInvariant()));
                DrawAlignedText(canvas, core.BillingPrefix, w * 0.5f, h * 0.44f, h * 0.038f, palette.SecondaryAccent.WithAlpha(alpha), SKTextAlign.Center, w * 0.85f, letterTrack: true);
                DrawAlignedText(canvas, castLine, w * 0.5f, h * 0.54f, h * 0.056f, SKColors.White.WithAlpha(alpha), SKTextAlign.Center, w * 0.85f, bold: true);
                break;
            default:
                DrawHeroTitleByLayout(canvas, w, height: h, core, recipe, p, alpha);
                break;
        }
    }

    private static void DrawHeroTitleByLayout(
        SKCanvas canvas,
        int w,
        int height,
        MovieCoreData core,
        TrailerRecipe recipe,
        float p,
        byte alpha)
    {
        var palette = recipe.Palette;
        var typeBadge = core.MediaType == "series"
            ? $"{core.MediaTypeLabel.ToUpperInvariant()} ({core.Seasons.Count} {core.SeriesLabels.SeasonsPluralLabel.ToUpperInvariant()})"
            : core.MediaTypeLabel.ToUpperInvariant();
        var metaLine = $"{typeBadge}  •  {core.Genre.ToUpperInvariant()}  •  {core.Year}";
        var billing = $"{core.DirectorPrefix} {core.Director.ToUpperInvariant()}   •   {core.BillingPrefix} {string.Join("  ", core.Actors.Take(3).Select(a => a.ToUpperInvariant()))}";
        var subAlpha = (byte)(Math.Clamp((p - 0.12f) * 2.6f, 0f, 1f) * 255);

        if (recipe.PosterLayout == 4)
        {
            // Left-aligned prestige editorial lockup
            var leftX = w * 0.07f;
            using var barPaint = new SKPaint { Color = palette.Accent.WithAlpha(alpha) };
            canvas.DrawRect(leftX - 12f, height * 0.28f, 4.5f, height * 0.40f, barPaint);

            DrawAlignedText(canvas, metaLine, leftX, height * 0.34f, height * 0.033f, palette.Accent.WithAlpha(subAlpha), SKTextAlign.Left, w * 0.55f);
            DrawAlignedText(canvas, core.Title.ToUpperInvariant(), leftX, height * 0.49f, height * 0.105f, SKColors.White.WithAlpha(alpha), SKTextAlign.Left, w * 0.56f, bold: true, glowColor: palette.Accent);
            DrawAlignedText(canvas, core.ComingLabel, leftX, height * 0.62f, height * 0.032f, SKColors.White.WithAlpha((byte)(subAlpha * 0.9f)), SKTextAlign.Left, w * 0.55f, letterTrack: true);
            DrawAlignedText(canvas, billing, leftX, height * 0.84f, height * 0.023f, SKColors.White.WithAlpha((byte)(subAlpha * 0.65f)), SKTextAlign.Left, w * 0.86f);
            return;
        }

        if (recipe.PosterLayout == 3)
        {
            // Lower-third triptych lockup so all 3 cinema slices shine cleanly above
            using var lowerWash = new SKPaint
            {
                Shader = SKShader.CreateLinearGradient(
                    new SKPoint(0, height * 0.45f),
                    new SKPoint(0, height),
                    [SKColors.Transparent, new SKColor(4, 6, 12, 220)],
                    SKShaderTileMode.Clamp)
            };
            canvas.DrawRect(0, height * 0.45f, w, height * 0.55f, lowerWash);

            DrawAlignedText(canvas, core.Title.ToUpperInvariant(), w * 0.5f, height * 0.67f, height * 0.098f, SKColors.White.WithAlpha(alpha), SKTextAlign.Center, w * 0.88f, bold: true, glowColor: palette.Accent);
            DrawAlignedText(canvas, metaLine, w * 0.5f, height * 0.77f, height * 0.034f, palette.Accent.WithAlpha(subAlpha), SKTextAlign.Center, w * 0.88f);
            DrawAlignedText(canvas, billing, w * 0.5f, height * 0.85f, height * 0.023f, SKColors.White.WithAlpha((byte)(subAlpha * 0.7f)), SKTextAlign.Center, w * 0.88f);
            return;
        }

        // Centered layouts (0, 1, 2, 5) with kinetic title animation
        var titleSize = core.Title.Length > 24 ? height * 0.086f : height * 0.110f;
        canvas.Save();
        switch (recipe.TitleAnimStyle % TitleAnimCount)
        {
            case 0:
                var slam = p < 0.28f ? 1.44f - 0.44f * (p / 0.28f) : 1.0f + 0.025f * p;
                canvas.Translate(w * 0.5f, height * 0.47f);
                canvas.Scale(slam);
                DrawAlignedText(canvas, core.Title.ToUpperInvariant(), 0, 0, titleSize, SKColors.White.WithAlpha(alpha), SKTextAlign.Center, w * 0.86f, bold: true, glowColor: palette.Accent);
                break;
            case 1:
                var offset = p < 0.35f ? (1f - p / 0.35f) * 12f : 0f;
                if (offset > 0.5f)
                {
                    DrawAlignedText(canvas, core.Title.ToUpperInvariant(), w * 0.5f - offset, height * 0.47f, titleSize, palette.Accent.WithAlpha((byte)(alpha * 0.65f)), SKTextAlign.Center, w * 0.86f, bold: true);
                    DrawAlignedText(canvas, core.Title.ToUpperInvariant(), w * 0.5f + offset, height * 0.47f, titleSize, palette.SecondaryAccent.WithAlpha((byte)(alpha * 0.65f)), SKTextAlign.Center, w * 0.86f, bold: true);
                }
                DrawAlignedText(canvas, core.Title.ToUpperInvariant(), w * 0.5f, height * 0.47f, titleSize, SKColors.White.WithAlpha(alpha), SKTextAlign.Center, w * 0.86f, bold: true, glowColor: palette.Accent);
                break;
            case 2:
                var revealW = w * Math.Clamp(p * 2.5f, 0.05f, 1f);
                canvas.ClipRect(new SKRect((w - revealW) * 0.5f, 0, (w + revealW) * 0.5f, height));
                DrawAlignedText(canvas, core.Title.ToUpperInvariant(), w * 0.5f, height * 0.47f, titleSize, SKColors.White.WithAlpha(alpha), SKTextAlign.Center, w * 0.86f, bold: true, glowColor: palette.Accent);
                break;
            default:
                var yOffset = (1f - Math.Clamp(p * 2.4f, 0f, 1f)) * 18f;
                DrawAlignedText(canvas, core.Title.ToUpperInvariant(), w * 0.5f, height * 0.47f + yOffset, titleSize, SKColors.White.WithAlpha(alpha), SKTextAlign.Center, w * 0.86f, bold: true, glowColor: palette.Accent);
                break;
        }
        canvas.Restore();

        DrawAlignedText(canvas, metaLine, w * 0.5f, height * 0.59f, height * 0.036f, palette.Accent.WithAlpha(subAlpha), SKTextAlign.Center, w * 0.86f);
        DrawAlignedText(canvas, core.ComingLabel, w * 0.5f, height * 0.69f, height * 0.033f, SKColors.White.WithAlpha((byte)(subAlpha * 0.9f)), SKTextAlign.Center, w * 0.86f, letterTrack: true);
        DrawAlignedText(canvas, billing, w * 0.5f, height * 0.84f, height * 0.024f, SKColors.White.WithAlpha((byte)(subAlpha * 0.68f)), SKTextAlign.Center, w * 0.88f);
    }

    private static bool ContainsCjk(string text) =>
        text.Any(ch => ch is >= '\u4E00' and <= '\u9FFF');

    private static bool ContainsArabic(string text) =>
        text.Any(ch => ch is >= '\u0600' and <= '\u06FF' or >= '\u0750' and <= '\u077F');

    private static bool ContainsComplexScript(string text) =>
        text.Any(ch => ch is (>= '\u0600' and <= '\u06FF')
                          or (>= '\u0750' and <= '\u077F')
                          or (>= '\u0980' and <= '\u09FF')
                          or (>= '\u4E00' and <= '\u9FFF'));

    private static string PreserveDigitsInHarfBuzzRtl(string text)
    {
        // SKShaper shapes an entire buffer uniformly without BiDi, reversing embedded LTR digit runs.
        if (!ContainsArabic(text)) return text;

        var chars = text.ToCharArray();
        var i = 0;
        while (i < chars.Length)
        {
            if (char.IsAsciiDigit(chars[i]))
            {
                var start = i;
                while (i < chars.Length && char.IsAsciiDigit(chars[i])) i++;
                Array.Reverse(chars, start, i - start);
            }
            else
            {
                i++;
            }
        }
        return new string(chars);
    }

    private static SKTypeface ResolveTypeface(string text, SKFontStyle style)
    {
        if (ContainsCjk(text))
        {
            var cjkFont = SKTypeface.FromFamilyName("Microsoft YaHei UI", style)
                          ?? SKTypeface.FromFamilyName("Microsoft YaHei", style)
                          ?? SKTypeface.FromFamilyName("Noto Sans CJK SC", style)
                          ?? SKTypeface.FromFamilyName("Noto Sans SC", style);
            if (cjkFont is not null) return cjkFont;
        }

        var sampleChar = text.FirstOrDefault(char.IsLetter, 'A');
        return SKFontManager.Default.MatchCharacter(null, style, null, sampleChar)
               ?? SKTypeface.FromFamilyName("Segoe UI", style)
               ?? SKTypeface.FromFamilyName("Noto Sans", style)
               ?? SKTypeface.Default;
    }

    private static void DrawAlignedText(
        SKCanvas canvas,
        string text,
        float x,
        float y,
        float fontSize,
        SKColor color,
        SKTextAlign align,
        float maxAllowedWidth,
        bool bold = false,
        bool letterTrack = false,
        SKColor? glowColor = null)
    {
        if (string.IsNullOrWhiteSpace(text)) return;

        var useLetterTrack = letterTrack && !ContainsComplexScript(text);
        var rawDisplay = useLetterTrack ? string.Join(" ", text.ToCharArray()) : text;
        var display = PreserveDigitsInHarfBuzzRtl(rawDisplay);
        var style = bold ? SKFontStyle.Bold : SKFontStyle.Normal;

        using var typeface = ResolveTypeface(rawDisplay, style);
        using var font = new SKFont(typeface, fontSize);
        using var shaper = new SKShaper(typeface);

        var shaped = shaper.Shape(display, font);
        if (shaped.Width > maxAllowedWidth && shaped.Width > 0)
        {
            font.Size = fontSize * (maxAllowedWidth / shaped.Width);
            shaped = shaper.Shape(display, font);
        }

        var drawX = align switch
        {
            SKTextAlign.Center => x - shaped.Width * 0.5f,
            SKTextAlign.Right => x - shaped.Width,
            _ => x
        };

        if (glowColor.HasValue)
        {
            using var glowPaint = new SKPaint
            {
                IsAntialias = true,
                Color = glowColor.Value.WithAlpha((byte)(color.Alpha * 0.55f)),
                MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 9f)
            };
            canvas.DrawShapedText(shaper, display, drawX, y, font, glowPaint);
        }

        using var shadowPaint = new SKPaint
        {
            IsAntialias = true,
            Color = new SKColor(0, 0, 0, (byte)(color.Alpha * 0.85f))
        };
        canvas.DrawShapedText(shaper, display, drawX + 2f, y + 2f, font, shadowPaint);

        using var textPaint = new SKPaint
        {
            IsAntialias = true,
            Color = color
        };
        canvas.DrawShapedText(shaper, display, drawX, y, font, textPaint);
    }
}
