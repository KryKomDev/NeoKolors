// NeoKolors
// Copyright (c) 2026 KryKom

using Metriks;
using NeoKolors.Common;
using NeoKolors.Tui.Core;
using NeoKolors.Tui.Elements;

namespace NeoKolors.Tools.NKFont;

public static class ConfigView {

    private static readonly NKStyle HEADER_STYLE = new(NKColor.White, styles: NKTextStyles.BOLD);

    public static IElement Build(EditorState state) {
        var p = state.Project;

        // Card 1: Font Metadata

        var metaHeader = new Text(
            new AnsiString(" GENERAL", HEADER_STYLE)
        );

        List2D<IElement> metaTableRows = [
            [
                BuildLabel("Name:",         state.ConfigNameInput,        state),
                BuildLabel("Author:",       state.ConfigAuthorInput,      state),
                BuildLabel("License Type:", state.ConfigLicenseTypeInput, state),
                BuildLabel("License File:", state.ConfigLicenseFileInput, state)
            ],
            [
                state.ConfigNameInput,
                state.ConfigAuthorInput,
                state.ConfigLicenseTypeInput,
                state.ConfigLicenseFileInput
            ]
        ];

        var metaTable = new Table(
            metaTableRows,
            style: NKTableStyle.Borderless,
            margin: Spacing.Zero
        );

        var metaCard = new Flex(
            direction: FlexDirection.COLUMN,

            // gap: 1,
            children: new IElement[] { metaHeader, metaTable }
        );

        // Card 2: Metrics
        var metricsHeader = new Text(
            new AnsiString(" TYPOGRAPHY", HEADER_STYLE)
        );

        List2D<IElement> metricsTableRows = [
            [
                BuildLabel("Line Leading:",   state.LeadingInput,       state),
                BuildLabel("Letter Spacing:", state.LetterSpacingInput, state),
                BuildLabel("Ligatures:",      state.LigaturesButton,    state)
            ],
            [
                state.LeadingInput,
                state.LetterSpacingInput,
                state.LigaturesButton
            ]
        ];

        var metricsTable = new Table(
            metricsTableRows,
            style: NKTableStyle.Borderless,
            margin: Spacing.Zero
        );

        var metricsCard = new Flex(
            direction: FlexDirection.COLUMN,

            // gap: 1,
            children: new IElement[] { metricsHeader, metricsTable }
        );

        // Card 3: Proportions (Monospace vs Variable)
        var propHeader = new Text(
            new AnsiString(" PROPORTIONS", HEADER_STYLE)
        );

        IElement monoWordSpacingControl = p.MonoWordSpacing.HasValue
            ? new Flex(
                direction: FlexDirection.ROW,
                gap: 1,
                alignItems: FlexAlign.CENTER,
                children: new IElement[] { state.MonoWordSpacingModeButton, state.MonoWordSpacingInput }
            )
            : state.MonoWordSpacingModeButton;

        IFocusableElement monoWordSpacingFocusTarget = p.MonoWordSpacing.HasValue
            ? state.MonoWordSpacingInput
            : state.MonoWordSpacingModeButton;

        List2D<IElement> propTableRows = [
            p.IsMonospace
                ? [
                    BuildLabel("Type:",          state.ProportionModeButton, state),
                    BuildLabel("Letter Width:",  state.LetterWidthInput,     state),
                    BuildLabel("Letter Height:", state.LetterHeightInput,    state),
                    BuildLabel("Align To Grid:", state.AlignToGridButton,    state),
                    BuildLabel("Word Spacing:",  monoWordSpacingFocusTarget, state)
                ]
                : [
                    BuildLabel("Type:",          state.ProportionModeButton, state),
                    BuildLabel("Kerning Pairs:", state.KerningButton,        state),
                    BuildLabel("Word Spacing:",  state.WordSpacingInput,     state)
                ],
            p.IsMonospace
                ? [
                    state.ProportionModeButton,
                    state.LetterWidthInput,
                    state.LetterHeightInput,
                    state.AlignToGridButton,
                    monoWordSpacingControl
                ]
                : [
                    state.ProportionModeButton,
                    state.KerningButton,
                    state.WordSpacingInput
                ]
        ];

        var propTable = new Table(
            propTableRows,
            style: NKTableStyle.Borderless,
            margin: Spacing.Zero
        );

        var propCard = new Flex(
            direction: FlexDirection.COLUMN,

            // gap: 1,
            children: new IElement[] { propHeader, propTable }
        );

        // Card 4: Defaults
        var defHeader = new Text(
            new AnsiString(" PARSING", HEADER_STYLE)
        );

        var isCustomDefaultAlign = !string.IsNullOrWhiteSpace(p.DefaultAlign) &&
            p.DefaultAlign.StartsWith("custom: ", StringComparison.OrdinalIgnoreCase);

        IElement defaultAlignControl = isCustomDefaultAlign
            ? new Flex(
                direction: FlexDirection.ROW,
                gap: 1,
                alignItems: FlexAlign.CENTER,
                children: new IElement[] { state.DefaultAlignDirectionButton, state.DefaultAlignCustomCharInput }
            )
            : state.DefaultAlignDirectionButton;

        IElement defaultAlignReplaceControl = new Flex(
            direction: FlexDirection.ROW,
            gap: 1,
            alignItems: FlexAlign.CENTER,
            children: new IElement[] { state.DefaultAlignReplaceModeButton, state.DefaultAlignReplaceCustomInput }
        );

        List2D<IElement> defTableRows = [
            [
                BuildLabel("Align Markers:", state.DefaultAlignMarkersInput,      state),
                BuildLabel("Default Mask:",  state.DefaultMaskInput,              state),
                BuildLabel("Default Align:", state.DefaultAlignDirectionButton,   state),
                BuildLabel("Align Replace:", state.DefaultAlignReplaceModeButton, state)
            ],
            [
                state.DefaultAlignMarkersInput,
                state.DefaultMaskInput,
                defaultAlignControl,
                defaultAlignReplaceControl
            ]
        ];

        var defTable = new Table(
            defTableRows,
            style: NKTableStyle.Borderless,
            margin: Spacing.Zero
        );

        var defaultsCard = new Flex(
            direction: FlexDirection.COLUMN,

            // gap: 1,
            children: new IElement[] { defHeader, defTable }
        );

        return new Border(
            new ScrollViewer(
                new Flex(
                    direction: FlexDirection.COLUMN,
                    gap: 1,

                    // padding: new Spacing(0, 2),
                    children: new IElement[] { metaCard, metricsCard, propCard, defaultsCard }
                ),
                scrollY: state.ConfigScrollY
            ),
            style: NKBorderStyle.GetNormal(),
            padding: new Spacing(0, 1)
        );
    }

    private static IElement BuildLabel(string text, IFocusableElement field, EditorState state) {
        var isFocused = field.HasFocus;
        var style     = new NKStyle(isFocused ? NKColor.White : NKColor.Gray);

        var labelText = new Text(new AnsiString(isFocused ? $"> {text}" : $"┊ {text}", style));

        return new MouseRegion(
            labelText,
            _ => state.SetFocus(field)
        );
    }
}