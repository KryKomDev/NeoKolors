namespace NeoKolors.Common.Tests;

public class NKPaletteResolverTests {
    [Fact]
    public void Defaults_ContainStandardCampbellColors() {
        // Assert standard Campbell colors
        var (r0, g0, b0) = NKPaletteResolver.GetRgbComponents(NKConsoleColor.BLACK);
        Assert.Equal(0x0c, r0);
        Assert.Equal(0x0c, g0);
        Assert.Equal(0x0c, b0);

        var (r9, g9, b9) = NKPaletteResolver.GetRgbComponents(NKConsoleColor.RED);
        Assert.Equal(0xe7, r9);
        Assert.Equal(0x48, g9);
        Assert.Equal(0x56, b9);

        var (r14, g14, b14) = NKPaletteResolver.GetRgbComponents(NKConsoleColor.CYAN);
        Assert.Equal(0x61, r14);
        Assert.Equal(0xd6, g14);
        Assert.Equal(0xd6, b14);

        var (r15, g15, b15) = NKPaletteResolver.GetRgbComponents(NKConsoleColor.WHITE);
        Assert.Equal(0xf2, r15);
        Assert.Equal(0xf2, g15);
        Assert.Equal(0xf2, b15);
    }

    [Fact]
    public void Defaults_ContainColorCubeAndGrayscale() {
        // Index 16 is black in 6x6x6 color cube
        Assert.Equal(0x000000u, NKPaletteResolver.GetRgb(16).AsRgb);

        // Index 231 is white in 6x6x6 color cube (5,5,5 -> 255,255,255)
        Assert.Equal(0xffffffu, NKPaletteResolver.GetRgb(231).AsRgb);

        // Index 232 is grayscale 0 (8, 8, 8)
        Assert.Equal(0x080808u, NKPaletteResolver.GetRgb(232).AsRgb);

        // Index 255 is grayscale 23 (238, 238, 238)
        Assert.Equal(0xeeeeeeu, NKPaletteResolver.GetRgb(255).AsRgb);
    }

    [Fact]
    public void SetColor_And_ResetToDefaults() {
        try {
            // Set custom color for index 1
            NKPaletteResolver.SetColor(1, 0x123456u);
            Assert.Equal(0x123456u, NKPaletteResolver.GetRgb(1).AsRgb);

            var (r, g, b) = NKPaletteResolver.GetRgbComponents(NKConsoleColor.DARK_RED);
            Assert.Equal(0x12, r);
            Assert.Equal(0x34, g);
            Assert.Equal(0x56, b);

            // Reset back to defaults
            NKPaletteResolver.ResetToDefaults();
            Assert.Equal(0xc50f1fu, NKPaletteResolver.GetRgb(1).AsRgb);
        }
        finally {
            NKPaletteResolver.ResetToDefaults();
        }
    }

    [Fact]
    public void SetColors_Batch_UpdatesMultipleColors() {
        try {
            var updates = new[] {
                (2, 0x112233u),
                (3, 0x445566u)
            };

            NKPaletteResolver.SetColors(updates);

            Assert.Equal(0x112233u, NKPaletteResolver.GetRgb(2).AsRgb);
            Assert.Equal(0x445566u, NKPaletteResolver.GetRgb(3).AsRgb);
        }
        finally {
            NKPaletteResolver.ResetToDefaults();
        }
    }

    [Fact]
    public void NKColor_ToRgbComponents_ResolvesBothRgbAndPalette() {
        // RGB
        var rgbColor = NKColor.FromRgb(120, 130, 140);
        var (r, g, b) = rgbColor.ToRgbComponents();
        Assert.Equal(120, r);
        Assert.Equal(130, g);
        Assert.Equal(140, b);

        // Palette
        NKColor paletteColor = NKConsoleColor.RED;
        var (pr, pg, pb) = paletteColor.ToRgbComponents();
        Assert.Equal(0xe7, pr);
        Assert.Equal(0x48, pg);
        Assert.Equal(0x56, pb);
    }
}