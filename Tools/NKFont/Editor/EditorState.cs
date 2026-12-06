// NeoKolors
// Copyright (c) 2026 KryKom

using System.Globalization;
using System.Text.Json;
using Metriks;
using NeoKolors.Common;
using NeoKolors.Console;
using NeoKolors.Tui.Core;
using NeoKolors.Tui.Elements;
using NeoKolors.Tui.Fonts.Xml.V3;

namespace NeoKolors.Tools.NKFont;

public enum EditorTab {
    CONFIG       = 0,
    GLYPH_MAP    = 1,
    GLYPH_EDITOR = 2,
    PREVIEW      = 3
}

public enum PreviewColorMode {
    SOLID = 0,
    HGRAD = 1,
    VGRAD = 2
}

public enum PendingProjectAction {
    NONE         = 0,
    EXIT         = 1,
    NEW_PROJECT  = 2,
    OPEN_PROJECT = 3
}

public enum ActiveInputField {
    NONE,
    CONFIG_NAME,
    CONFIG_AUTHOR,
    CONFIG_LICENSE_TYPE,
    CONFIG_LICENSE_FILE,
    CONFIG_ALIGN_MARKERS,
    CONFIG_MASK,
    MAP_FILTER,
    PREVIEW_TEXT,
    MODAL_NEW_SYMBOL,
    MODAL_NEW_FILE
}

public enum ConfigField {
    NAME            = 0,
    AUTHOR          = 1,
    LICENSE_TYPE    = 2,
    LICENSE_FILE    = 3,
    LEADING         = 4,
    LETTER_SPACING  = 5,
    LIGATURES       = 6,
    PROPORTION_MODE = 7,
    LETTER_WIDTH    = 8,
    LETTER_HEIGHT   = 9,
    KERNING         = 10,
    WORD_SPACING    = 11,
    ALIGN_MARKERS   = 12,
    MASK            = 13
}

public enum GlyphCategory {
    ALL,
    LETTERS_LOWER,
    LETTERS_UPPER,
    DIGITS,
    SPECIAL,
    LIGATURES,
    COMPOUNDS,
    EFFECTS
}

public enum ModalDialogType {
    NONE,
    NEW_GLYPH,
    NEW_FILE,
    NEW_PROJECT,
    OPEN_PROJECT,
    SAVE_AS,
    CONFIRM_EXIT,
    MESSAGE,
    ABOUT
}

public enum TopNavTab {
    NONE,
    FILE,
    EDIT,
    VIEW,
    HELP
}

/// <summary>
///     Lightweight focus host representing interactive non-button regions such as the glyph
///     map table
///     or the pixel editor canvas grid within pane-scoped keyboard traversal.
/// </summary>
public sealed class EditorFocusHost : IFocusableElement, IElementContainer {
    private readonly Signal<bool> _isFocused = new(false);

    public IElement? Child { get; set; }

    public bool HasFocus => _isFocused.Value;

    public Bindable<bool> IsFocused       => _isFocused;
    public bool           IsFocusable     { get; set; } = true;
    public int            TabIndex        { get; set; } = 0;
    public bool           CanReceiveFocus => IsFocusable;

    public IEnumerable<IElement> GetChildren() {
        if (Child != null)
            yield return Child;
    }

    public void Focus()                      => _isFocused.Value = true;
    public void Blur()                       => _isFocused.Value = false;
    public bool HandleKey(KeyEventArgs args) => false;

    public Size2D Measure(LayoutContext context) => Child?.Measure(context) ?? Size2D.Zero;

    public void Render(RenderContext context, Size2D parent) {
        Child?.Render(context, parent);
    }
}

public sealed class EditorState {
    private readonly string _recentProjectsPath;

    public FontProject Project { get; private set; }

    public TopNavTab ActiveTopNavTab        { get; private set; } = TopNavTab.NONE;
    public int       TopNavHighlightedIndex { get; set; }         = -1;

    private EditorTab _activeTab = EditorTab.CONFIG;

    public event Action<EditorTab>?          TabChanged;
    public event Action<IFocusableElement?>? RequestFocus;
    public event Action<string>?             FileActivated;

    public void SetFocus(IFocusableElement? element) => RequestFocus?.Invoke(element);

    public EditorTab ActiveTab {
        get => _activeTab;
        set {
            if (_activeTab != value) {
                _activeTab = value;
                TabChanged?.Invoke(value);
            }
        }
    }

    // Config Tab Text Inputs
    public TextInput ConfigNameInput        { get; }
    public TextInput ConfigAuthorInput      { get; }
    public TextInput ConfigLicenseTypeInput { get; }
    public TextInput ConfigLicenseFileInput { get; }

    // Config Tab Numeric Steppers
    public NumberInput LeadingInput         { get; }
    public NumberInput LetterSpacingInput   { get; }
    public NumberInput WordSpacingInput     { get; }
    public NumberInput MonoWordSpacingInput { get; }
    public NumberInput LetterWidthInput     { get; }
    public NumberInput LetterHeightInput    { get; }

    // Config Tab Defaults Inputs
    public TextInput DefaultAlignMarkersInput       { get; }
    public TextInput DefaultMaskInput               { get; }
    public Button    DefaultAlignDirectionButton    { get; }
    public TextInput DefaultAlignCustomCharInput    { get; }
    public Button    DefaultAlignReplaceModeButton  { get; }
    public TextInput DefaultAlignReplaceCustomInput { get; }

    // Config Tab Buttons & Selectors
    public Button LigaturesButton           { get; }
    public Button ProportionModeButton      { get; }
    public Button KerningButton             { get; }
    public Button AlignToGridButton         { get; }
    public Button MonoWordSpacingModeButton { get; }

    [Obsolete("Use ProportionModeButton instead")]
    public SelectionList<bool>? ProportionModeSelect => null;

    // Glyphs Map Tab
    private int _selectedGlyphIndex = 0;

    public int SelectedGlyphIndex {
        get => _selectedGlyphIndex;
        set {
            if (_selectedGlyphIndex != value) {
                _selectedGlyphIndex = value;
                SyncSelectedGlyphConfigInputs();
            }
        }
    }

    public string                       GlyphFilterText             { get; set; } = string.Empty;
    public GlyphCategory                CategoryFilter              { get; set; } = GlyphCategory.ALL;
    public Signal<bool>                 CategoryDropdownOpen        { get; }      = new(false);
    public Signal<AnsiString>           CategoryFilterLabel         { get; }      = new(new AnsiString("All"));
    public DropdownButton               CategoryFilterButton        { get; }
    public SelectionList<GlyphCategory> CategoryFilterList          { get; }
    public Signal<int>                  GlyphsScrollY               { get; set; } = new(0);
    public Signal<int>                  GlyphConfigScrollY          { get; }      = new(0);
    public ScrollViewer?                ActiveGlyphListScrollViewer { get; set; }
    public TextInput                    MapFilterInput              { get; }

    // Glyph Map Config Editor Controls
    private bool                                                                _isSyncingGlyphConfig;
    public  Button                                                              GlyphTypeButton               { get; }
    public  TextInput                                                           GlyphSymbolInput              { get; }
    public  TextInput                                                           GlyphIdInput                  { get; }
    public  Signal<bool>                                                        StylesDropdownOpen            { get; } = new(false);
    public  Signal<AnsiString>                                                  GlyphStylesLabel              { get; } = new(new AnsiString("None"));
    public  DropdownButton                                                      GlyphStylesButton             { get; }
    public  SelectionList<NKTextStyles>                                         GlyphStylesList               { get; }
    public  TextInput                                                           GlyphFileInput                { get; }
    public  NumberInput                                                         GlyphBaselineInput            { get; }
    public  Button                                                              GlyphAboveLettersButton       { get; }
    public  Button                                                              GlyphMaskSpaceButton          { get; }
    public  TextInput                                                           GlyphMaskCustomForgInput      { get; }
    public  TextInput                                                           GlyphMaskCustomBckgInput      { get; }
    public  TextInput                                                           GlyphAlignPointsInput         { get; }
    public  TextInput                                                           GlyphAlignPointMarkersInput   { get; }
    public  Button                                                              GlyphAlignReplaceModeButton   { get; }
    public  TextInput                                                           GlyphAlignReplaceCustomInput  { get; }
    public  TextInput                                                           GlyphCompoundMainInput        { get; }
    public  TextInput                                                           GlyphCompoundSecondaryInput   { get; }
    public  TextInput                                                           GlyphAutoCompoundBaseInput    { get; }
    public  Button                                                              GlyphIsBaseMainButton         { get; }
    public  Button                                                              GlyphSecondaryAfterBaseButton { get; }
    public  Button                                                              GlyphAlignDirectionButton     { get; }
    public  TextInput                                                           GlyphAlignCustomCharInput     { get; }
    public  Dictionary<XmlAutoCompoundApplicableGroup.ApplicableGroups, Button> GlyphApplicableGroupButtons   { get; } = new();
    public  TextInput                                                           GlyphApplicableCharsInput     { get; }

    // Glyph Editor Tab (File Tree + Shared Canvas)
    private bool                                        _isSyncingFileSize;
    public  string?                                     SelectedFilePath    { get; set; }
    public  HashSet<string>                             ExpandedDirectories { get; } = new(StringComparer.OrdinalIgnoreCase);
    public  Signal<int>                                 FileTreeActiveIndex { get; } = new(0);
    public  Signal<int>                                 FileTreeScrollY     { get; } = new(0);
    public  Signal<IReadOnlyList<TreeViewItem<string>>> FileTreeRoots       { get; } = new([]);
    public  TreeView<string>                            FileTreeView        { get; }
    public  NumberInput                                 EditorWidthInput    { get; }
    public  NumberInput                                 EditorHeightInput   { get; }
    public  NumberInput                                 EditorBaselineInput { get; }
    public  Point2D                                     CanvasCursor        { get; set; } = Point2D.Zero;

    public GlyphFileEntry? SelectedFile {
        get {
            if (!string.IsNullOrEmpty(SelectedFilePath) &&
                Project.Files.TryGetValue(FontProject.NormalizeRelativePath(SelectedFilePath), out var file))
                return file;

            var first = Project.Files.Values
                .OrderBy(f => f.RelativePath, StringComparer.OrdinalIgnoreCase)
                .FirstOrDefault();

            if (first != null)
                SelectedFilePath = first.RelativePath;

            return first;
        }
    }

    // Config Tab
    public ConfigField FocusedConfigField { get; set; } = ConfigField.NAME;
    public Signal<int> ConfigScrollY      { get; }      = new(0);

    // Active Text Input Field
    public ActiveInputField ActiveField { get; set; } = ActiveInputField.NONE;
    public string           InputBuffer { get; set; } = string.Empty;

    // Pane Focus State & Scopes
    public bool               MapConfigPaneFocused    { get; set; }
    public bool               EditorCanvasPaneFocused { get; set; } = true;
    public IElement?          MapLeftPaneRoot         { get; set; }
    public IElement?          MapRightPaneRoot        { get; set; }
    public IElement?          EditorLeftPaneRoot      { get; set; }
    public IElement?          EditorRightPaneRoot     { get; set; }
    public IFocusableElement? LastMapLeftFocus        { get; set; }
    public IFocusableElement? LastMapRightFocus       { get; set; }
    public IFocusableElement? LastEditorLeftFocus     { get; set; }
    public IFocusableElement? LastEditorRightFocus    { get; set; }
    public EditorFocusHost    MapListFocusHost        { get; } = new();
    public EditorFocusHost    EditorCanvasFocusHost   { get; } = new();

    public Dictionary<IFocusableElement, int> GlyphConfigFieldScrollOffsets { get; } = new();

    // Preview Tab
    private static readonly NKColor DEFAULT_GRADIENT_STOP_1 = NKColor.FromRgb(0,   255, 255);
    private static readonly NKColor DEFAULT_GRADIENT_STOP_2 = NKColor.FromRgb(255, 0,   255);

    public string                          PreviewText               { get; set; } = "Hello NeoKolors!";
    public TextInput                       PreviewTextInput          { get; }
    public NKColor                         PreviewColor              { get; set; } = NKColor.Cyan;
    public PreviewColorMode                PreviewColorMode          { get; set; } = PreviewColorMode.SOLID;
    public List<NKColor>                   PreviewGradientStops      { get; }      = [DEFAULT_GRADIENT_STOP_1, DEFAULT_GRADIENT_STOP_2];
    public int                             PreviewActiveStopIndex    { get; set; } = 0;
    public Signal<bool>                    PreviewModeDropdownOpen   { get; }      = new(false);
    public Signal<AnsiString>              PreviewModeLabel          { get; }      = new(new AnsiString("Solid"));
    public DropdownButton                  PreviewModeButton         { get; }
    public SelectionList<PreviewColorMode> PreviewModeList           { get; }
    public Signal<bool>                    PreviewAlignDropdownOpen  { get; } = new(false);
    public Signal<AnsiString>              PreviewAlignLabel         { get; } = new(new AnsiString("Left"));
    public DropdownButton                  PreviewAlignButton        { get; }
    public SelectionList<HorizontalAlign>  PreviewAlignList          { get; }
    public Signal<bool>                    PreviewColorsDropdownOpen { get; } = new(false);
    public Signal<AnsiString>              PreviewColorsLabel        { get; } = new(new AnsiString("Cyan"));
    public DropdownButton                  PreviewColorsButton       { get; }
    public SelectionList<NKColor>          PreviewColorPresetList    { get; }
    public TextInput                       PreviewRgbColorInput      { get; }
    public string?                         PreviewRgbError           { get; set; }
    public IElement?                       PreviewColorsDropdownMenu { get; set; }
    public HorizontalAlign                 PreviewAlign              { get; set; } = HorizontalAlign.LEFT;
    public bool                            PreviewAnsi               { get; set; } = true;
    public Button                          PreviewAnsiButton         { get; }

    public int PreviewGradMode {
        get => (int)PreviewColorMode;
        set {
            PreviewColorMode = (PreviewColorMode)Math.Clamp(value, 0, 2);

            if (PreviewColorMode != PreviewColorMode.SOLID)
                EnsureGradientStopsValid();

            UpdatePreviewDropdownLabels();
        }
    }

    // Status bar
    public string StatusMessage { get; set; } = "Ready";
    public bool   StatusIsError { get; set; }

    // Modals & Project Switching
    private bool                  _modalFileCustomized;
    private bool                  _modalProjectNameCustomized;
    private bool                  _isSyncingModalInputs;
    private bool                  _isSyncingPreviewRgb;
    private bool                  _isSyncingConfigInputs;
    public  ModalDialogType       Modal                    { get; set; } = ModalDialogType.NONE;
    public  PendingProjectAction  PendingAfterConfirm      { get; set; } = PendingProjectAction.NONE;
    public  int                   ConfirmExitSelectedIndex { get; set; } = 0;
    public  string                ModalInput1              { get; set; } = string.Empty;
    public  string                ModalInput2              { get; set; } = string.Empty;
    public  bool                  ModalBool1               { get; set; }
    public  string                ModalMessage             { get; set; } = string.Empty;
    public  string?               ModalProjectError        { get; set; }
    public  TextInput             ModalNewSymbolInput      { get; }
    public  TextInput             ModalNewFileInput        { get; }
    public  Button                ModalNewTypeButton       { get; }
    public  TextInput             ModalProjectPathInput    { get; }
    public  TextInput             ModalProjectNameInput    { get; }
    public  List<string>          RecentProjects           { get; private set; } = [];
    public  SelectionList<string> RecentProjectsList       { get; private set; } = null!;

    public GlyphItem? SelectedGlyph {
        get {
            var filtered = GetFilteredGlyphs();

            if (filtered.Count == 0)
                return null;

            if (SelectedGlyphIndex < 0)
                SelectedGlyphIndex = 0;

            if (SelectedGlyphIndex >= filtered.Count)
                SelectedGlyphIndex = filtered.Count - 1;

            return filtered[SelectedGlyphIndex];
        }
    }

    private static readonly AnsiString ENABLED_STRING = new(
        "[✓]",
        new AnsiString.StyleMarker(0, new NKStyle(NKColor.White)),
        new AnsiString.StyleMarker(1, new NKStyle(NKColor.White)),
        new AnsiString.StyleMarker(2, new NKStyle(NKColor.White))
    );

    private static readonly AnsiString DISABLED_STRING = new(
        "[✗]",
        new AnsiString.StyleMarker(0, new NKStyle(NKColor.White)),
        new AnsiString.StyleMarker(1, new NKStyle(NKColor.DarkGray)),
        new AnsiString.StyleMarker(2, new NKStyle(NKColor.White))
    );

    public EditorState(FontProject project, string? recentProjectsFilePath = null) {
        Project = project;

        _recentProjectsPath = recentProjectsFilePath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "NeoKolors",
            "NKFont",
            "recent-projects.json"
        );

        var focusedStyle = new NKStyle(NKColor.White, styles: NKTextStyles.UNDERLINE);

        ConfigNameInput = new TextInput(
            project.Name,
            "(font name)",
            onTextChanged: text => {
                if (_isSyncingConfigInputs)
                    return;

                Project.Name = text;
                Project.MarkConfigDirty();
            },
            onSubmit: text => {
                if (_isSyncingConfigInputs)
                    return;

                Project.Name = text;
                Project.MarkConfigDirty();
            }
        ) {
            FocusedStyle = focusedStyle,
            BorderStyle  = NKBorderStyle.Borderless
        };

        ConfigAuthorInput = new TextInput(
            project.Author,
            "(author name)",
            onTextChanged: text => {
                if (_isSyncingConfigInputs)
                    return;

                Project.Author = text;
                Project.MarkConfigDirty();
            },
            onSubmit: text => {
                if (_isSyncingConfigInputs)
                    return;

                Project.Author = text;
                Project.MarkConfigDirty();
            }
        ) {
            Sizing       = new Sizing(Dimension.GrowTrack(), 1),
            FocusedStyle = focusedStyle,
            BorderStyle  = NKBorderStyle.Borderless
        };

        ConfigLicenseTypeInput = new TextInput(
            project.LicenseType,
            "(license type)",
            onTextChanged: text => {
                if (_isSyncingConfigInputs)
                    return;

                Project.LicenseType = text;
                Project.MarkConfigDirty();
            },
            onSubmit: text => {
                if (_isSyncingConfigInputs)
                    return;

                Project.LicenseType = text;
                Project.MarkConfigDirty();
            }
        ) {
            Sizing       = new Sizing(Dimension.GrowTrack(), 1),
            FocusedStyle = focusedStyle,
            BorderStyle  = NKBorderStyle.Borderless
        };

        ConfigLicenseFileInput = new TextInput(
            project.LicenseFile,
            "(license file)",
            onTextChanged: text => {
                if (_isSyncingConfigInputs)
                    return;

                Project.LicenseFile = text;
                Project.MarkConfigDirty();
            },
            onSubmit: text => {
                if (_isSyncingConfigInputs)
                    return;

                Project.LicenseFile = text;
                Project.MarkConfigDirty();
            }
        ) {
            Sizing       = new Sizing(Dimension.GrowTrack(), 1),
            FocusedStyle = focusedStyle,
            BorderStyle  = NKBorderStyle.Borderless
        };

        var stepperStyle = NumberInputStyle.Split with {
            InputStyle = TextInputStyle.Borderless,
            ButtonNormalStyle = new NKStyle(NKColor.White,  NKColor.Default),
            ButtonHoverStyle = new NKStyle(NKColor.Black,   NKColor.Gray),
            ButtonPressedStyle = new NKStyle(NKColor.Black, NKColor.White)
        };

        LeadingInput = new NumberInput(
            project.Leading,
            0,
            step: 1,
            style: stepperStyle,
            onValueChanged: val => {
                if (_isSyncingConfigInputs)
                    return;

                Project.Leading = (int)val;
                Project.MarkConfigDirty();
            }
        );

        LetterSpacingInput = new NumberInput(
            project.LetterSpacing,
            0,
            step: 1,
            style: stepperStyle,
            onValueChanged: val => {
                if (_isSyncingConfigInputs)
                    return;

                Project.LetterSpacing = (int)val;
                Project.MarkConfigDirty();
                UpdateMonoWordSpacingButton();
            }
        );

        WordSpacingInput = new NumberInput(
            project.WordSpacing,
            0,
            step: 1,
            style: stepperStyle,
            onValueChanged: val => {
                if (_isSyncingConfigInputs)
                    return;

                Project.WordSpacing = (int)val;
                Project.MarkConfigDirty();
            }
        );

        MonoWordSpacingInput = new NumberInput(
            project.MonoWordSpacing ?? project.LetterWidth + project.LetterSpacing + 1,
            0,
            step: 1,
            style: stepperStyle,
            onValueChanged: val => {
                if (_isSyncingConfigInputs)
                    return;

                Project.MonoWordSpacing = (int)val;
                Project.MarkConfigDirty();
                UpdateMonoWordSpacingButton();
            }
        );

        LetterWidthInput = new NumberInput(
            project.LetterWidth,
            1,
            step: 1,
            style: stepperStyle,
            onValueChanged: val => {
                if (_isSyncingConfigInputs)
                    return;

                Project.LetterWidth = (int)val;
                Project.MarkConfigDirty();
                UpdateMonoWordSpacingButton();
            }
        );

        LetterHeightInput = new NumberInput(
            project.LetterHeight,
            1,
            step: 1,
            style: stepperStyle,
            onValueChanged: val => {
                if (_isSyncingConfigInputs)
                    return;

                Project.LetterHeight = (int)val;
                Project.MarkConfigDirty();
            }
        );

        DefaultAlignMarkersInput = new TextInput(
            project.AlignPointMarkers,
            "(align markers)",
            onTextChanged: text => {
                if (_isSyncingConfigInputs)
                    return;

                Project.AlignPointMarkers = text;
                Project.MarkConfigDirty();
            },
            onSubmit: text => {
                if (_isSyncingConfigInputs)
                    return;

                Project.AlignPointMarkers = text;
                Project.MarkConfigDirty();
            }
        ) {
            Sizing       = new Sizing(Dimension.GrowTrack(), 1),
            FocusedStyle = focusedStyle,
            BorderStyle  = NKBorderStyle.Borderless
        };

        DefaultMaskInput = new TextInput(
            project.Mask,
            "(mask)",
            onTextChanged: text => {
                if (_isSyncingConfigInputs)
                    return;

                Project.Mask = text;
                Project.MarkConfigDirty();
            },
            onSubmit: text => {
                if (_isSyncingConfigInputs)
                    return;

                Project.Mask = text;
                Project.MarkConfigDirty();
            }
        ) {
            Sizing       = new Sizing(Dimension.GrowTrack(), 1),
            FocusedStyle = focusedStyle,
            BorderStyle  = NKBorderStyle.Borderless
        };

        DefaultAlignCustomCharInput = new TextInput(
            ExtractCustomAlignChar(project.DefaultAlign),
            "(char)",
            onTextChanged: text => {
                if (_isSyncingConfigInputs)
                    return;

                Project.DefaultAlign = string.IsNullOrEmpty(text) ? null : $"custom: {text[0]}";
                Project.MarkConfigDirty();
                UpdateDefaultAlignButton();
            },
            onSubmit: text => {
                if (_isSyncingConfigInputs)
                    return;

                Project.DefaultAlign = string.IsNullOrEmpty(text) ? null : $"custom: {text[0]}";
                Project.MarkConfigDirty();
                UpdateDefaultAlignButton();
            }
        ) {
            FocusedStyle = focusedStyle,
            BorderStyle  = NKBorderStyle.Borderless
        };

        DefaultAlignDirectionButton = Button.FromText(
            "(None)",
            _ => {
                Project.DefaultAlign = CycleAlignValue(Project.DefaultAlign, DefaultAlignCustomCharInput.Text.AsT);
                Project.MarkConfigDirty();
                UpdateDefaultAlignButton();
            },
            borderStyle: NKBorderStyle.Borderless,
            focusStyle: NKStyle.Inherit
        );

        DefaultAlignReplaceCustomInput = new TextInput(
            StripReplaceDefault(project.DefaultAlignPointReplace),
            "e.g. custom: '+' ' '",
            onTextChanged: text => {
                if (_isSyncingConfigInputs)
                    return;

                Project.DefaultAlignPointReplace = ComposeAlignReplaceValue(
                    ExtractReplaceDefault(Project.DefaultAlignPointReplace),
                    text
                );

                Project.MarkConfigDirty();
                UpdateDefaultAlignReplaceButton();
            },
            onSubmit: text => {
                if (_isSyncingConfigInputs)
                    return;

                Project.DefaultAlignPointReplace = ComposeAlignReplaceValue(
                    ExtractReplaceDefault(Project.DefaultAlignPointReplace),
                    text
                );

                Project.MarkConfigDirty();
                UpdateDefaultAlignReplaceButton();
            }
        ) {
            Sizing       = new Sizing(Dimension.GrowTrack(), 1),
            FocusedStyle = focusedStyle,
            BorderStyle  = NKBorderStyle.Borderless
        };

        DefaultAlignReplaceModeButton = Button.FromText(
            "(Default)",
            _ => {
                Project.DefaultAlignPointReplace = CycleAlignReplaceValue(
                    Project.DefaultAlignPointReplace,
                    DefaultAlignReplaceCustomInput.Text.AsT
                );

                Project.MarkConfigDirty();
                UpdateDefaultAlignReplaceButton();
            },
            borderStyle: NKBorderStyle.Borderless,
            focusStyle: NKStyle.Inherit
        );

        LigaturesButton = Button.FromText(
            project.Ligatures
                ? ENABLED_STRING
                : DISABLED_STRING,
            _ => {
                Project.Ligatures = !Project.Ligatures;
                Project.MarkConfigDirty();
                UpdateLigaturesButton();
            },
            borderStyle: NKBorderStyle.Borderless,
            focusStyle: NKStyle.Inherit
        );

        ProportionModeButton = Button.FromText(
            new AnsiString(
                project.IsMonospace ? MONOSPACED_TEXT : VARIABLE_TEXT,
                new NKStyle(NKColor.White, styles: NKTextStyles.BOLD)
            ),
            _ => {
                Project.IsMonospace = !Project.IsMonospace;
                Project.MarkConfigDirty();
                UpdateProportionModeButton();
            },
            borderStyle: NKBorderStyle.Borderless,
            focusStyle: NKStyle.Inherit
        );

        KerningButton = Button.FromText(
            project.Kerning
                ? ENABLED_STRING
                : DISABLED_STRING,
            _ => {
                Project.Kerning = !Project.Kerning;
                Project.MarkConfigDirty();
                UpdateKerningButton();
            },
            borderStyle: NKBorderStyle.Borderless,
            focusStyle: NKStyle.Inherit
        );

        AlignToGridButton = Button.FromText(
            project.AlignToGrid
                ? ENABLED_STRING
                : DISABLED_STRING,
            _ => {
                Project.AlignToGrid = !Project.AlignToGrid;
                Project.MarkConfigDirty();
                UpdateAlignToGridButton();
            },
            borderStyle: NKBorderStyle.Borderless,
            focusStyle: NKStyle.Inherit
        );

        MonoWordSpacingModeButton = Button.FromText(
            "Auto",
            _ => {
                if (Project.MonoWordSpacing.HasValue) {
                    Project.MonoWordSpacing = null;
                }
                else {
                    var fallback = Math.Max(0, Project.LetterWidth + Project.LetterSpacing + 1);
                    Project.MonoWordSpacing = fallback;
                    _isSyncingConfigInputs  = true;

                    try {
                        MonoWordSpacingInput.SetValue(fallback);
                    }
                    finally {
                        _isSyncingConfigInputs = false;
                    }
                }

                Project.MarkConfigDirty();
                UpdateMonoWordSpacingButton();
            },
            borderStyle: NKBorderStyle.Borderless,
            focusStyle: NKStyle.Inherit
        );

        UpdateMonoWordSpacingButton();
        UpdateDefaultAlignButton();
        UpdateDefaultAlignReplaceButton();

        // Glyph Map Config Editor Inputs (preserving ConfigView borderless + focusedStyle aesthetics)
        TextInput MakeGlyphText(string placeholder, Action<GlyphItem, string> apply) {
            return new TextInput(
                string.Empty,
                placeholder,
                onTextChanged: text => {
                    if (_isSyncingGlyphConfig || SelectedGlyph is not { } g)
                        return;

                    apply(g, text);
                    g.IsModified = true;
                },
                onSubmit: text => {
                    if (_isSyncingGlyphConfig || SelectedGlyph is not { } g)
                        return;

                    apply(g, text);
                    g.IsModified = true;
                }
            ) {
                FocusedStyle = focusedStyle,
                BorderStyle  = NKBorderStyle.Borderless
            };
        }

        GlyphTypeButton = Button.FromText(
            "Component",
            _ => {
                if (SelectedGlyph is not { } g)
                    return;

                var values = Enum.GetValues<GlyphDefinitionType>();
                var next   = values[(Array.IndexOf(values, g.Type) + 1) % values.Length];
                g.Type       = next;
                g.IsModified = true;

                if (g.HasFile && !string.IsNullOrWhiteSpace(g.FilePath))
                    Project.BindGlyphToFile(g);

                UpdateGlyphConfigButtonLabels();
            },
            borderStyle: NKBorderStyle.Borderless,
            focusStyle: NKStyle.Inherit
        );

        GlyphSymbolInput = MakeGlyphText("(symbol / char)", (g, t) => g.Symbol = t);
        GlyphIdInput     = MakeGlyphText("(optional id)",   (g, t) => g.Id     = string.IsNullOrWhiteSpace(t) ? null : t.Trim());

        var monochromeListHover  = new NKStyle(NKColor.White, NKColor.FromRgb(45, 45, 50));
        var monochromeListActive = new NKStyle(NKColor.White, NKColor.FromRgb(55, 55, 60));

        var categoryListStyle = SelectionListStyle.Radio with {
            BorderStyle = null,
            SelectedIndicator = "● ",
            UnselectedIndicator = "  ",
            CursorIndicator = "> ",
            SelectedIndicatorStyle = new NKStyle(NKColor.White,      NKColor.Black, NKTextStyles.BOLD),
            UnselectedIndicatorStyle = new NKStyle(NKColor.DarkGray, NKColor.Black),
            ItemNormalStyle = new NKStyle(NKColor.Gray,              NKColor.Black),
            ItemSelectedStyle = new NKStyle(NKColor.White,           NKColor.Black, NKTextStyles.BOLD),
            ItemHoverStyle = monochromeListHover,
            ItemActiveStyle = monochromeListActive,
            ItemSelectedActiveStyle = monochromeListActive with { Styles = NKTextStyles.BOLD },
            CursorStyle = new NKStyle(NKColor.White, NKColor.Black, NKTextStyles.BOLD)
        };

        GlyphCategory[] categoryValues = [
            GlyphCategory.ALL,
            GlyphCategory.LETTERS_LOWER,
            GlyphCategory.LETTERS_UPPER,
            GlyphCategory.DIGITS,
            GlyphCategory.SPECIAL,
            GlyphCategory.LIGATURES,
            GlyphCategory.COMPOUNDS,
            GlyphCategory.EFFECTS
        ];

        CategoryFilterList = new SelectionList<GlyphCategory>(
            categoryValues.Select(c => new SelectionItem<GlyphCategory>(c, new AnsiString(FormatCategoryLabel(c)))),
            SelectionMode.SINGLE,
            style: categoryListStyle,
            selectedItem: CategoryFilter,
            onSelectionChanged: cat => {
                SetCategoryFilter(cat);
                SetFocus(CategoryFilterButton);
            },
            autoFocusOnClick: false
        );

        CategoryFilterButton = new DropdownButton {
            Label       = CategoryFilterLabel,
            IsOpen      = CategoryDropdownOpen,
            BorderStyle = (IBorderStyle?)null,
            Padding     = Spacing.Zero,
            NormalStyle = new NKStyle(NKColor.White),
            HoverStyle  = monochromeListHover,
            FocusStyle  = focusedStyle,
            OnClick = (Action<ElementMouseEventArgs>)(_ => {
                if (CategoryDropdownOpen.Value) {
                    StylesDropdownOpen.Value = false;
                    SetFocus(CategoryFilterList);
                }
            })
        };

        NKTextStyles[] styleFlags = [
            NKTextStyles.BOLD,
            NKTextStyles.FAINT,
            NKTextStyles.ITALIC,
            NKTextStyles.UNDERLINE,
            NKTextStyles.BLINK,
            NKTextStyles.NEGATIVE,
            NKTextStyles.INVISIBLE,
            NKTextStyles.STRIKETHROUGH
        ];

        var stylesListStyle = SelectionListStyle.Checkbox with {
            BorderStyle = null,
            SelectedIndicator = "[✓] ",
            UnselectedIndicator = "[ ] ",
            CursorIndicator = "> ",
            SelectedIndicatorStyle = new NKStyle(NKColor.White,      NKColor.Black, NKTextStyles.BOLD),
            UnselectedIndicatorStyle = new NKStyle(NKColor.DarkGray, NKColor.Black),
            ItemNormalStyle = new NKStyle(NKColor.Gray,              NKColor.Black),
            ItemSelectedStyle = new NKStyle(NKColor.White,           NKColor.Black, NKTextStyles.BOLD),
            ItemHoverStyle = monochromeListHover,
            ItemActiveStyle = monochromeListActive,
            ItemSelectedActiveStyle = monochromeListActive with { Styles = NKTextStyles.BOLD },
            CursorStyle = new NKStyle(NKColor.White, NKColor.Black, NKTextStyles.BOLD)
        };

        GlyphStylesList = new SelectionList<NKTextStyles>(
            styleFlags.Select(f => new SelectionItem<NKTextStyles>(f, new AnsiString(FormatStyleFlagName(f)))),
            SelectionMode.MULTIPLE,
            style: stylesListStyle,
            onItemToggled: (flag, isSelected) => {
                if (_isSyncingGlyphConfig || SelectedGlyph is not { } g)
                    return;

                if (isSelected)
                    g.Styles |= flag;
                else
                    g.Styles &= ~flag;

                g.IsModified = true;
                UpdateGlyphConfigButtonLabels();
            },
            autoFocusOnClick: false
        );

        GlyphStylesButton = new DropdownButton {
            Label       = GlyphStylesLabel,
            IsOpen      = StylesDropdownOpen,
            BorderStyle = NKBorderStyle.Borderless,
            Padding     = new Spacing(0, 1),
            NormalStyle = new NKStyle(NKColor.White),
            HoverStyle  = monochromeListHover,
            FocusStyle  = focusedStyle,
            OnClick = (Action<ElementMouseEventArgs>)(_ => {
                if (StylesDropdownOpen.Value) {
                    CategoryDropdownOpen.Value = false;
                    SetFocus(GlyphStylesList);
                }
            })
        };

        GlyphFileInput = MakeGlyphText(
            "(relative .nkg path)",
            (g, t) => {
                g.FilePath = FontProject.NormalizeRelativePath(t);

                if (!string.IsNullOrWhiteSpace(g.FilePath))
                    Project.BindGlyphToFile(g);
            }
        );

        GlyphBaselineInput = new NumberInput(
            0,
            -64,
            64,
            1,
            style: stepperStyle,
            onValueChanged: val => {
                if (_isSyncingGlyphConfig || SelectedGlyph is not { } g)
                    return;

                g.Baseline   = (int)val;
                g.IsModified = true;
            }
        );

        GlyphAboveLettersButton = Button.FromText(
            "[✗] False",
            _ => {
                if (SelectedGlyph is not { } g)
                    return;

                g.AboveLetters = !g.AboveLetters;
                g.IsModified   = true;
                UpdateGlyphConfigButtonLabels();
            },
            borderStyle: NKBorderStyle.Borderless,
            focusStyle: NKStyle.Inherit
        );

        GlyphMaskSpaceButton = Button.FromText(
            "(Default)",
            _ => {
                if (SelectedGlyph is not { } g)
                    return;

                CycleMaskSpaceMode(g);
                g.IsModified = true;
                UpdateGlyphConfigButtonLabels();
            },
            borderStyle: NKBorderStyle.Borderless,
            focusStyle: NKStyle.Inherit
        );

        GlyphMaskCustomForgInput = MakeGlyphText("(chars)", (g, _) => ComposeGlyphMask(g));
        GlyphMaskCustomBckgInput = MakeGlyphText("(chars)", (g, _) => ComposeGlyphMask(g));

        GlyphAlignPointsInput       = MakeGlyphText("e.g. a(1, 2), b(3, 4)", (g, t) => g.AlignPoints       = string.IsNullOrWhiteSpace(t) ? null : t);
        GlyphAlignPointMarkersInput = MakeGlyphText("(override markers)",    (g, t) => g.AlignPointMarkers = string.IsNullOrEmpty(t) ? null : t);

        GlyphAlignReplaceModeButton = Button.FromText(
            "(Inherit)",
            _ => {
                if (SelectedGlyph is not { } g)
                    return;

                CycleAlignReplaceMode(g);
                g.IsModified = true;
                UpdateGlyphConfigButtonLabels();
            },
            borderStyle: NKBorderStyle.Borderless,
            focusStyle: NKStyle.Inherit
        );

        GlyphAlignReplaceCustomInput = MakeGlyphText("e.g. custom: '+' ' '", (g, _) => ComposeAlignReplace(g));

        GlyphCompoundMainInput      = MakeGlyphText("(main symbol or id)",      (g, t) => g.Main      = t);
        GlyphCompoundSecondaryInput = MakeGlyphText("(secondary symbol or id)", (g, t) => g.Secondary = t);

        GlyphAutoCompoundBaseInput = MakeGlyphText("(base symbol or id)", (g, t) => g.Base = t);

        GlyphIsBaseMainButton = Button.FromText(
            "[✗] False",
            _ => {
                if (SelectedGlyph is not { } g)
                    return;

                g.IsBaseMain = !g.IsBaseMain;
                g.IsModified = true;
                UpdateGlyphConfigButtonLabels();
            },
            borderStyle: NKBorderStyle.Borderless,
            focusStyle: NKStyle.Inherit
        );

        GlyphSecondaryAfterBaseButton = Button.FromText(
            "[✗] False",
            _ => {
                if (SelectedGlyph is not { } g)
                    return;

                g.SecondaryAfterBase = !g.SecondaryAfterBase;
                g.IsModified         = true;
                UpdateGlyphConfigButtonLabels();
            },
            borderStyle: NKBorderStyle.Borderless,
            focusStyle: NKStyle.Inherit
        );

        GlyphAlignDirectionButton = Button.FromText(
            "(Default)",
            _ => {
                if (SelectedGlyph is not { } g)
                    return;

                CycleAlignDirection(g);
                g.IsModified = true;
                UpdateGlyphConfigButtonLabels();
            },
            borderStyle: NKBorderStyle.Borderless,
            focusStyle: NKStyle.Inherit
        );

        GlyphAlignCustomCharInput = MakeGlyphText(
            "(char)",
            (g, t) => {
                g.Align = string.IsNullOrEmpty(t) ? null : $"custom: {t[0]}";
                UpdateGlyphConfigButtonLabels();
            }
        );

        XmlAutoCompoundApplicableGroup.ApplicableGroups[] appGroups = [
            XmlAutoCompoundApplicableGroup.ApplicableGroups.BASIC_VOWELS_UPPER,
            XmlAutoCompoundApplicableGroup.ApplicableGroups.BASIC_VOWELS_LOWER,
            XmlAutoCompoundApplicableGroup.ApplicableGroups.EXTENDED_VOWELS_UPPER,
            XmlAutoCompoundApplicableGroup.ApplicableGroups.EXTENDED_VOWELS_LOWER,
            XmlAutoCompoundApplicableGroup.ApplicableGroups.BASIC_CONSONANTS_UPPER,
            XmlAutoCompoundApplicableGroup.ApplicableGroups.BASIC_CONSONANTS_LOWER,
            XmlAutoCompoundApplicableGroup.ApplicableGroups.EXTENDED_CONSONANTS_UPPER,
            XmlAutoCompoundApplicableGroup.ApplicableGroups.EXTENDED_CONSONANTS_LOWER,
            XmlAutoCompoundApplicableGroup.ApplicableGroups.NUMBERS
        ];

        foreach (var grp in appGroups) {
            var captured = grp;

            GlyphApplicableGroupButtons[captured] = Button.FromText(
                $"[ ] {FormatGroupName(captured)}",
                _ => {
                    if (SelectedGlyph is not { } g)
                        return;

                    ToggleApplicableGroup(g, captured);
                    g.IsModified = true;
                    UpdateGlyphConfigButtonLabels();
                },
                borderStyle: NKBorderStyle.Borderless,
                focusStyle: NKStyle.Inherit
            );
        }

        GlyphApplicableCharsInput = MakeGlyphText("(characters)", (g, t) => g.ApplicableChars = string.IsNullOrEmpty(t) ? null : t);

        MapFilterInput = new TextInput(
            string.Empty,
            "(filter symbol / file)",
            onTextChanged: text => {
                GlyphFilterText     = text;
                SelectedGlyphIndex  = 0;
                GlyphsScrollY.Value = 0;
            },
            onSubmit: text => {
                GlyphFilterText     = text;
                SelectedGlyphIndex  = 0;
                GlyphsScrollY.Value = 0;
            }
        ) {
            FocusedStyle = focusedStyle,
            BorderStyle  = NKBorderStyle.Borderless
        };

        PreviewTextInput = new TextInput(
            PreviewText,
            "(enter preview text)",
            onTextChanged: text => PreviewText = text,
            onSubmit: text => PreviewText      = text
        ) {
            FocusedStyle = focusedStyle,
            BorderStyle  = NKBorderStyle.Borderless
        };

        PreviewModeList = new SelectionList<PreviewColorMode>(
            [
                new SelectionItem<PreviewColorMode>(PreviewColorMode.SOLID, new AnsiString("Solid")),
                new SelectionItem<PreviewColorMode>(PreviewColorMode.HGRAD, new AnsiString("H-Gradient")),
                new SelectionItem<PreviewColorMode>(PreviewColorMode.VGRAD, new AnsiString("V-Gradient"))
            ],
            SelectionMode.SINGLE,
            style: categoryListStyle,
            selectedItem: PreviewColorMode,
            onSelectionChanged: mode => {
                SetPreviewColorMode(mode);
                SetFocus(PreviewModeButton);
            },
            autoFocusOnClick: false
        );

        PreviewModeButton = new DropdownButton {
            Label       = PreviewModeLabel,
            IsOpen      = PreviewModeDropdownOpen,
            BorderStyle = (IBorderStyle?)null,
            Padding     = Spacing.Zero,
            NormalStyle = new NKStyle(NKColor.White),
            HoverStyle  = monochromeListHover,
            FocusStyle  = focusedStyle,
            OnClick = (Action<ElementMouseEventArgs>)(_ => {
                if (PreviewModeDropdownOpen.Value) {
                    PreviewAlignDropdownOpen.Value  = false;
                    PreviewColorsDropdownOpen.Value = false;
                    SetFocus(PreviewModeList);
                }
            })
        };

        PreviewAlignList = new SelectionList<HorizontalAlign>(
            [
                new SelectionItem<HorizontalAlign>(HorizontalAlign.LEFT,   new AnsiString("Left")),
                new SelectionItem<HorizontalAlign>(HorizontalAlign.CENTER, new AnsiString("Center")),
                new SelectionItem<HorizontalAlign>(HorizontalAlign.RIGHT,  new AnsiString("Right"))
            ],
            SelectionMode.SINGLE,
            style: categoryListStyle,
            selectedItem: PreviewAlign,
            onSelectionChanged: align => {
                SetPreviewAlign(align);
                SetFocus(PreviewAlignButton);
            },
            autoFocusOnClick: false
        );

        PreviewAlignButton = new DropdownButton {
            Label       = PreviewAlignLabel,
            IsOpen      = PreviewAlignDropdownOpen,
            BorderStyle = (IBorderStyle?)null,
            Padding     = Spacing.Zero,
            NormalStyle = new NKStyle(NKColor.White),
            HoverStyle  = monochromeListHover,
            FocusStyle  = focusedStyle,
            OnClick = (Action<ElementMouseEventArgs>)(_ => {
                if (PreviewAlignDropdownOpen.Value) {
                    PreviewModeDropdownOpen.Value   = false;
                    PreviewColorsDropdownOpen.Value = false;
                    SetFocus(PreviewAlignList);
                }
            })
        };

        NKColor[] previewPalette = [
            NKColor.White,
            NKColor.Gray,
            NKColor.Cyan,
            NKColor.Magenta,
            NKColor.Yellow,
            NKColor.Green,
            NKColor.Red,
            NKColor.Blue,
            NKColor.DarkCyan,
            NKColor.DarkMagenta
        ];

        PreviewColorPresetList = new SelectionList<NKColor>(
            previewPalette.Select(
                c => new SelectionItem<NKColor>(
                    c,
                    new AnsiString(
                        $"■ {FormatColorName(c)}",
                        new AnsiString.StyleMarker(0, new NKStyle(c)),
                        new AnsiString.StyleMarker(1, NKStyle.Inherit)
                    )
                )
            ),
            SelectionMode.SINGLE,
            style: categoryListStyle,
            selectedItem: PreviewColor,
            onSelectionChanged: color => ApplyPresetColorSelection(color),
            autoFocusOnClick: false
        );

        PreviewRgbColorInput = new TextInput(
            FormatColorName(PreviewColor),
            "#RRGGBB / R,G,B",
            onTextChanged: text => {
                if (_isSyncingPreviewRgb)
                    return;

                var parsedOk = PreviewColorMode == PreviewColorMode.SOLID
                    ? TryParseRgbOrNamedColor(text, out var parsed)
                    : TryParseRgbColor(text, out parsed);

                if (parsedOk) {
                    PreviewRgbError = null;
                    ApplyParsedColor(parsed);
                }
                else if (!string.IsNullOrWhiteSpace(text)) {
                    PreviewRgbError = PreviewColorMode == PreviewColorMode.SOLID
                        ? "Invalid color"
                        : "Use RGB (#RRGGBB or R,G,B)";
                }
            },
            onSubmit: text => {
                var parsedOk = PreviewColorMode == PreviewColorMode.SOLID
                    ? TryParseRgbOrNamedColor(text, out var parsed)
                    : TryParseRgbColor(text, out parsed);

                if (parsedOk) {
                    PreviewRgbError = null;
                    ApplyParsedColor(parsed);
                }
                else {
                    PreviewRgbError = PreviewColorMode == PreviewColorMode.SOLID
                        ? "Use #RRGGBB, R,G,B, or color name"
                        : "Gradient stops require RGB (#RRGGBB or R,G,B)";
                }
            }
        ) {
            FocusedStyle = focusedStyle,
            BorderStyle  = NKBorderStyle.Borderless
        };

        PreviewColorsButton = new DropdownButton {
            Label       = PreviewColorsLabel,
            IsOpen      = PreviewColorsDropdownOpen,
            BorderStyle = (IBorderStyle?)null,
            Padding     = Spacing.Zero,
            NormalStyle = new NKStyle(NKColor.White),
            HoverStyle  = monochromeListHover,
            FocusStyle  = focusedStyle,
            OnClick = (Action<ElementMouseEventArgs>)(_ => {
                if (PreviewColorsDropdownOpen.Value) {
                    PreviewModeDropdownOpen.Value  = false;
                    PreviewAlignDropdownOpen.Value = false;
                    SyncPreviewRgbInput();
                    SetFocus(PreviewColorMode == PreviewColorMode.SOLID ? PreviewColorPresetList : PreviewRgbColorInput);
                }
            })
        };

        UpdatePreviewDropdownLabels();

        ModalProjectPathInput = new TextInput(
            string.Empty,
            "/path/to/font-folder",
            onTextChanged: text => {
                ModalProjectError = null;

                if (_isSyncingModalInputs || Modal != ModalDialogType.NEW_PROJECT)
                    return;

                if (!_modalProjectNameCustomized && !string.IsNullOrWhiteSpace(text)) {
                    var trimmed = text.Trim().TrimEnd('/', '\\');
                    var leaf    = Path.GetFileName(trimmed);

                    if (!string.IsNullOrWhiteSpace(leaf)) {
                        _isSyncingModalInputs = true;
                        ModalProjectNameInput!.SetText(leaf);
                        _isSyncingModalInputs = false;
                    }
                }
            }
        ) {
            FocusedStyle = focusedStyle,
            BorderStyle  = NKBorderStyle.Borderless
        };

        ModalProjectNameInput = new TextInput(
            string.Empty,
            "NewFont",
            onTextChanged: text => {
                ModalProjectError = null;

                if (_isSyncingModalInputs)
                    return;

                _modalProjectNameCustomized = !string.IsNullOrWhiteSpace(text);
            }
        ) {
            FocusedStyle = focusedStyle,
            BorderStyle  = NKBorderStyle.Borderless
        };

        LoadRecentProjects();
        RecordRecentProject(project.FontDirectory);
        RebuildRecentProjectsList();

        ModalNewSymbolInput = new TextInput(
            string.Empty,
            "A",
            onTextChanged: text => {
                if (_isSyncingModalInputs)
                    return;

                ModalInput1 = text;

                if (!_modalFileCustomized && !string.IsNullOrWhiteSpace(text)) {
                    var suggested = ModalsView.SuggestFilePath(text.Trim());
                    ModalInput2           = suggested;
                    _isSyncingModalInputs = true;
                    ModalNewFileInput!.SetText(suggested);
                    _isSyncingModalInputs = false;
                }
            }
        ) {
            FocusedStyle = focusedStyle,
            BorderStyle  = NKBorderStyle.Borderless
        };

        ModalNewFileInput = new TextInput(
            string.Empty,
            "lowercase/a.nkg",
            onTextChanged: text => {
                if (_isSyncingModalInputs)
                    return;

                ModalInput2          = text;
                _modalFileCustomized = !string.IsNullOrWhiteSpace(text);
            }
        ) {
            FocusedStyle = focusedStyle,
            BorderStyle  = NKBorderStyle.Borderless
        };

        ModalNewTypeButton = Button.FromText(
            new AnsiString("Single Component", new NKStyle(NKColor.White)),
            _ => {
                ModalBool1 = !ModalBool1;
                UpdateModalTypeButtonLabel();
            },
            borderStyle: NKBorderStyle.Borderless,
            focusStyle: NKStyle.Inherit
        );

        EditorWidthInput = new NumberInput(
            1,
            1,
            60,
            1,
            style: stepperStyle,
            onValueChanged: val => {
                if (_isSyncingFileSize || SelectedFile is not { } f)
                    return;

                var targetW = Math.Clamp((int)val, 1, 60);

                if (f.Width != targetW) {
                    f.Resize(targetW, f.Height);
                    Project.IsDirty = true;
                }
            }
        ) {
            // Sizing = new Sizing(Dimension.Chars(7), Dimension.Chars(1))
        };

        EditorHeightInput = new NumberInput(
            1,
            1,
            40,
            1,
            style: stepperStyle,
            onValueChanged: val => {
                if (_isSyncingFileSize || SelectedFile is not { } f)
                    return;

                var targetH = Math.Clamp((int)val, 1, 40);

                if (f.Height == targetH)
                    return;

                f.Resize(f.Width, targetH);
                Project.IsDirty = true;
            }
        ) {
            // Sizing = new Sizing(Dimension.Chars(7), Dimension.Chars(1))
        };

        EditorBaselineInput = new NumberInput(
            0,
            -64,
            64,
            1,
            style: stepperStyle,
            onValueChanged: val => {
                if (_isSyncingFileSize || SelectedFile is not { } f)
                    return;

                var primary = Project.GetLinkedGlyphs(f.RelativePath).FirstOrDefault(g => g.HasFile);

                if (primary == null)
                    return;

                var targetBase = Math.Clamp((int)val, -64, 64);

                if (primary.Baseline == targetBase)
                    return;

                primary.Baseline   = targetBase;
                primary.IsModified = true;
                Project.IsDirty    = true;

                if (ReferenceEquals(SelectedGlyph, primary))
                    SyncSelectedGlyphConfigInputs();
            }
        ) {
            // Sizing = new Sizing(Dimension.Chars(7), Dimension.Chars(1))
        };

        // Initialize Glyph Editor File Tree
        FileTreeView = new TreeView<string>(
            FileTreeRoots,
            TreeViewStyle.FileTree,
            FileTreeActiveIndex,
            FileTreeScrollY,
            isItemExpanded: item => ExpandedDirectories.Contains(item.Value),
            isItemSelected: item => !item.IsBranch      &&
                !string.IsNullOrEmpty(SelectedFilePath) &&
                FontProject.NormalizeRelativePath(SelectedFilePath)
                    .Equals(item.Value, StringComparison.OrdinalIgnoreCase),
            onBranchToggled: (item, expanded) => {
                if (expanded)
                    ExpandedDirectories.Add(item.Value);
                else
                    ExpandedDirectories.Remove(item.Value);
            },
            onSelectionChanged: item => {
                if (!item.IsBranch)
                    SelectFile(item.Value);
            },
            onItemActivated: item => {
                if (!item.IsBranch) {
                    SelectFile(item.Value);
                    FileActivated?.Invoke(item.Value);
                }
            }
        ) {
            SelectOnMove = true
        };

        // Expand top-level directories by default
        foreach (var rel in project.Files.Keys) {
            var slash = rel.IndexOf('/');

            if (slash > 0)
                ExpandedDirectories.Add(rel[..slash]);
        }

        var initialFile = project.Glyphs.FirstOrDefault(g => g.HasFile && !string.IsNullOrWhiteSpace(g.FilePath))?.FilePath
            ?? project.Files.Keys.OrderBy(k => k, StringComparer.OrdinalIgnoreCase).FirstOrDefault();

        if (initialFile != null)
            SelectedFilePath = FontProject.NormalizeRelativePath(initialFile);

        RefreshFileTree();
        SyncSelectedGlyphConfigInputs();
        SyncSelectedFileSizeInputs();
        
        PreviewAnsiButton = Button.FromText(
            PreviewAnsi
                ? ENABLED_STRING
                : DISABLED_STRING,
            _ => {
                PreviewAnsi = !PreviewAnsi;
                UpdatePreviewAnsiButton();
            },
            borderStyle: NKBorderStyle.Borderless,
            focusStyle: NKStyle.Inherit
        );
    }

    private void UpdatePreviewAnsiButton() {
        PreviewAnsiButton.Content = new Text(
            PreviewAnsi
                ? ENABLED_STRING
                : DISABLED_STRING
        );
    }

    public void OpenNewGlyphModal(string? presetFilePath = null) {
        CancelFieldEditing();
        ModalInput1          = string.Empty;
        ModalInput2          = presetFilePath ?? string.Empty;
        ModalBool1           = false;
        _modalFileCustomized = !string.IsNullOrWhiteSpace(presetFilePath);

        _isSyncingModalInputs = true;
        ModalNewSymbolInput.SetText(string.Empty);
        ModalNewFileInput.SetText(ModalInput2);
        _isSyncingModalInputs = false;
        UpdateModalTypeButtonLabel();

        Modal = ModalDialogType.NEW_GLYPH;
        SetFocus(ModalNewSymbolInput);
    }

    public void OpenNewFileModal(string? presetPath = null) {
        CancelFieldEditing();
        var initial = presetPath ?? "new.nkg";
        ModalInput2          = initial;
        _modalFileCustomized = true;

        _isSyncingModalInputs = true;
        ModalNewFileInput.SetText(initial);
        _isSyncingModalInputs = false;

        Modal = ModalDialogType.NEW_FILE;
        SetFocus(ModalNewFileInput);
    }

    private void UpdateModalTypeButtonLabel() {
        ModalNewTypeButton.Content = new Text(
            ModalBool1
                ? new AnsiString("[Ligature]",  new NKStyle(NKColor.White, styles: NKTextStyles.BOLD))
                : new AnsiString("[Component]", new NKStyle(NKColor.White))
        );
    }

    public void RefreshFileTree() {
        FileTreeRoots.Value = Project.BuildFileTreeNodes();
    }

    public void SelectFile(string relativePath) {
        var norm = FontProject.NormalizeRelativePath(relativePath);

        if (string.IsNullOrEmpty(norm))
            return;

        SelectedFilePath = norm;
        CanvasCursor     = Point2D.Zero;
        SyncSelectedFileSizeInputs();

        // Expand all ancestor directories so the selected file is visible
        var parts = norm.Split('/');
        var acc   = string.Empty;

        for (var i = 0; i < parts.Length - 1; i++) {
            acc = string.IsNullOrEmpty(acc) ? parts[i] : $"{acc}/{parts[i]}";
            ExpandedDirectories.Add(acc);
        }

        RefreshFileTree();
    }

    public void SyncSelectedGlyphConfigInputs() {
        var g = SelectedGlyph;
        _isSyncingGlyphConfig = true;

        try {
            if (g == null) {
                GlyphSymbolInput.SetText(string.Empty);
                GlyphIdInput.SetText(string.Empty);
                GlyphFileInput.SetText(string.Empty);
                GlyphBaselineInput.SetValue(0);
                GlyphMaskCustomForgInput.SetText(string.Empty);
                GlyphMaskCustomBckgInput.SetText(string.Empty);
                GlyphAlignPointsInput.SetText(string.Empty);
                GlyphAlignPointMarkersInput.SetText(string.Empty);
                GlyphAlignReplaceCustomInput.SetText(string.Empty);
                GlyphCompoundMainInput.SetText(string.Empty);
                GlyphCompoundSecondaryInput.SetText(string.Empty);
                GlyphAutoCompoundBaseInput.SetText(string.Empty);
                GlyphAlignCustomCharInput.SetText(string.Empty);
                GlyphApplicableCharsInput.SetText(string.Empty);
                GlyphStylesList.SetSelectedItems([]);
                GlyphStylesLabel.Value = new AnsiString("None");
                UpdateGlyphConfigButtonLabels();

                return;
            }

            GlyphSymbolInput.SetText(g.Symbol);
            GlyphIdInput.SetText(g.Id ?? string.Empty);
            GlyphFileInput.SetText(g.FilePath);
            GlyphBaselineInput.SetValue(g.Baseline);
            GlyphAlignPointsInput.SetText(g.AlignPoints             ?? string.Empty);
            GlyphAlignPointMarkersInput.SetText(g.AlignPointMarkers ?? string.Empty);
            GlyphCompoundMainInput.SetText(g.Main);
            GlyphCompoundSecondaryInput.SetText(g.Secondary);
            GlyphAutoCompoundBaseInput.SetText(g.Base);
            GlyphApplicableCharsInput.SetText(g.ApplicableChars ?? string.Empty);

            // Sync Mask custom inputs
            if (!string.IsNullOrWhiteSpace(g.Mask) && XmlGlyphMask.TryParse(g.Mask, out var parsedMask)) {
                GlyphMaskCustomForgInput.SetText(new string(parsedMask.Value.MapForg));
                GlyphMaskCustomBckgInput.SetText(new string(parsedMask.Value.MapBckg));
            }
            else {
                GlyphMaskCustomForgInput.SetText(string.Empty);
                GlyphMaskCustomBckgInput.SetText(string.Empty);
            }

            // Sync Align custom char
            if (!string.IsNullOrWhiteSpace(g.Align) && g.Align.StartsWith("custom: ", StringComparison.OrdinalIgnoreCase) && g.Align.Length >= 9)
                GlyphAlignCustomCharInput.SetText(g.Align[8].ToString());
            else
                GlyphAlignCustomCharInput.SetText(string.Empty);

            // Sync AlignPointReplace custom suffix
            var replaceCustom = StripReplaceDefault(g.AlignPointReplace);
            GlyphAlignReplaceCustomInput.SetText(replaceCustom);

            UpdateGlyphConfigButtonLabels();
        }
        finally {
            _isSyncingGlyphConfig = false;
        }
    }

    public void SyncSelectedFileSizeInputs() {
        var f = SelectedFile;
        _isSyncingFileSize = true;

        try {
            if (f == null) {
                EditorWidthInput.SetValue(1);
                EditorHeightInput.SetValue(1);
                EditorBaselineInput.SetValue(0);
            }
            else {
                EditorWidthInput.SetValue(Math.Clamp(f.Width,   1, 60));
                EditorHeightInput.SetValue(Math.Clamp(f.Height, 1, 40));

                var primary = Project.GetLinkedGlyphs(f.RelativePath).FirstOrDefault(g => g.HasFile);
                EditorBaselineInput.SetValue(primary != null ? Math.Clamp(primary.Baseline, -64, 64) : 0);
            }
        }
        finally {
            _isSyncingFileSize = false;
        }
    }

    public void SetCategoryFilter(GlyphCategory category) {
        CategoryFilter            = category;
        CategoryFilterLabel.Value = new AnsiString(FormatCategoryLabel(category));
        CategoryFilterList.SetSelectedItem(category);
        SelectedGlyphIndex         = 0;
        GlyphsScrollY.Value        = 0;
        CategoryDropdownOpen.Value = false;
        SyncSelectedGlyphConfigInputs();
    }

    public void CloseDropdowns() {
        CategoryDropdownOpen.Value      = false;
        StylesDropdownOpen.Value        = false;
        PreviewModeDropdownOpen.Value   = false;
        PreviewAlignDropdownOpen.Value  = false;
        PreviewColorsDropdownOpen.Value = false;
    }

    public void SetPreviewColorMode(PreviewColorMode mode) {
        PreviewColorMode              = mode;
        PreviewModeDropdownOpen.Value = false;
        PreviewRgbError               = null;
        PreviewModeList.SetSelectedItem(mode);

        if (mode != PreviewColorMode.SOLID)
            EnsureGradientStopsValid();

        SyncPreviewRgbInput();
        UpdatePreviewDropdownLabels();
    }

    public void SetPreviewAlign(HorizontalAlign align) {
        PreviewAlign                   = align;
        PreviewAlignDropdownOpen.Value = false;
        PreviewAlignList.SetSelectedItem(align);
        UpdatePreviewDropdownLabels();
    }

    public void SelectGradientStop(int index) {
        EnsureGradientStopsValid();
        PreviewActiveStopIndex = Math.Clamp(index, 0, PreviewGradientStops.Count - 1);
        SyncPreviewRgbInput();
        UpdatePreviewDropdownLabels();
    }

    public bool AddGradientStop(NKColor? initialColor = null) {
        EnsureGradientStopsValid();

        NKColor nextColor;

        if (initialColor.HasValue) {
            if (!initialColor.Value.IsRgb) {
                PreviewRgbError = "Gradient stops require RGB colors.";

                return false;
            }

            nextColor = initialColor.Value;
        }
        else {
            NKColor[] cycle = [
                NKColor.FromRgb(255, 255, 0),
                NKColor.FromRgb(0,   255, 0),
                NKColor.FromRgb(255, 0,   0),
                NKColor.FromRgb(0,   128, 255),
                NKColor.FromRgb(0,   255, 255),
                NKColor.FromRgb(255, 0,   255),
                NKColor.FromRgb(255, 255, 255)
            ];

            nextColor = cycle[PreviewGradientStops.Count % cycle.Length];
        }

        PreviewGradientStops.Add(nextColor);
        PreviewActiveStopIndex = PreviewGradientStops.Count - 1;
        PreviewRgbError        = null;
        SyncPreviewRgbInput();
        UpdatePreviewDropdownLabels();

        return true;
    }

    public void RemoveGradientStop(int index) {
        if (PreviewGradientStops.Count <= 2)
            return;

        if (index < 0 || index >= PreviewGradientStops.Count)
            return;

        PreviewGradientStops.RemoveAt(index);
        EnsureGradientStopsValid();
        PreviewActiveStopIndex = Math.Clamp(PreviewActiveStopIndex, 0, PreviewGradientStops.Count - 1);
        PreviewRgbError        = null;
        SyncPreviewRgbInput();
        UpdatePreviewDropdownLabels();
    }

    public void MoveGradientStop(int index, int delta) {
        var target = index + delta;

        if (index < 0 || index >= PreviewGradientStops.Count || target < 0 || target >= PreviewGradientStops.Count)
            return;

        (PreviewGradientStops[index], PreviewGradientStops[target]) = (PreviewGradientStops[target], PreviewGradientStops[index]);

        if (PreviewActiveStopIndex == index)
            PreviewActiveStopIndex = target;
        else if (PreviewActiveStopIndex == target)
            PreviewActiveStopIndex = index;

        UpdatePreviewDropdownLabels();
    }

    public void EnsureGradientStopsValid() {
        for (var i = PreviewGradientStops.Count - 1; i >= 0; i--)
            if (!PreviewGradientStops[i].IsRgb)
                PreviewGradientStops.RemoveAt(i);

        if (PreviewGradientStops.Count == 0)
            PreviewGradientStops.Add(DEFAULT_GRADIENT_STOP_1);

        if (PreviewGradientStops.Count == 1)
            PreviewGradientStops.Add(DEFAULT_GRADIENT_STOP_2);
    }

    private void ApplyPresetColorSelection(NKColor color) {
        if (PreviewColorMode != PreviewColorMode.SOLID)
            return;

        PreviewRgbError                 = null;
        PreviewColor                    = color;
        PreviewColorsDropdownOpen.Value = false;
        SyncPreviewRgbInput();
        UpdatePreviewDropdownLabels();
        SetFocus(PreviewColorsButton);
    }

    private void ApplyParsedColor(NKColor color) {
        if (PreviewColorMode == PreviewColorMode.SOLID) {
            PreviewColor = color;
        }
        else {
            if (!color.IsRgb) {
                PreviewRgbError = "Gradient stops require RGB colors.";

                return;
            }

            EnsureGradientStopsValid();
            var idx = Math.Clamp(PreviewActiveStopIndex, 0, PreviewGradientStops.Count - 1);
            PreviewGradientStops[idx] = color;
        }

        UpdatePreviewDropdownLabels();
    }

    public void SyncPreviewRgbInput() {
        var active = PreviewColorMode == PreviewColorMode.SOLID
            ? PreviewColor
            : PreviewGradientStops.Count > 0
                ? PreviewGradientStops[Math.Clamp(PreviewActiveStopIndex, 0, PreviewGradientStops.Count - 1)]
                : PreviewColor;

        _isSyncingPreviewRgb = true;

        try {
            PreviewRgbColorInput.SetText(FormatColorName(active));
        }
        finally {
            _isSyncingPreviewRgb = false;
        }
    }

    public void UpdatePreviewDropdownLabels() {
        PreviewModeLabel.Value = new AnsiString(
            PreviewColorMode switch {
                PreviewColorMode.HGRAD => "H-Gradient",
                PreviewColorMode.VGRAD => "V-Gradient",
                _                      => "Solid"
            }
        );

        PreviewAlignLabel.Value = new AnsiString(
            PreviewAlign switch {
                HorizontalAlign.CENTER => "Center",
                HorizontalAlign.RIGHT  => "Right",
                _                      => "Left"
            }
        );

        if (PreviewColorMode == PreviewColorMode.SOLID) {
            PreviewColorsLabel.Value = new AnsiString(
                $"■ {FormatColorName(PreviewColor)}",
                new AnsiString.StyleMarker(0, new NKStyle(PreviewColor)),
                new AnsiString.StyleMarker(1, NKStyle.Inherit)
            );
        }
        else {
            EnsureGradientStopsValid();

            var sb      = new System.Text.StringBuilder();
            var markers = new List<AnsiString.StyleMarker>();

            for (var i = 0; i < PreviewGradientStops.Count; i++) {
                markers.Add(new AnsiString.StyleMarker(sb.Length, new NKStyle(PreviewGradientStops[i])));
                sb.Append('■');
            }

            markers.Add(new AnsiString.StyleMarker(sb.Length, NKStyle.Inherit));
            sb.Append($" ({PreviewGradientStops.Count} stops)");

            PreviewColorsLabel.Value = new AnsiString(sb.ToString(), [.. markers]);
        }
    }

    public static string FormatColorName(NKColor color) {
        if (color.IsRgb) {
            var raw = color.AsRgb;
            var r   = (byte)((raw >> 16) & 0xff);
            var g   = (byte)((raw >> 8)  & 0xff);
            var b   = (byte)(raw         & 0xff);

            return $"#{r:X2}{g:X2}{b:X2}";
        }

        if (color.IsPalette)
            return color.AsPalette.ToString();

        return color.ToString();
    }

    public static bool TryParseRgbColor(string? raw, out NKColor color) {
        color = NKColor.Default;

        if (string.IsNullOrWhiteSpace(raw))
            return false;

        var trimmed = raw.Trim();

        // Support #RRGGBB hex
        if (trimmed.StartsWith('#') && trimmed.Length == 7) {
            var hex = trimmed.AsSpan(1);

            if (byte.TryParse(hex[..2],  NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var r) &&
                byte.TryParse(hex[2..4], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var g) &&
                byte.TryParse(hex[4..6], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var b)) {
                color = NKColor.FromRgb(r, g, b);

                return true;
            }
        }

        // Support #RGB short hex cleanly
        if (trimmed.StartsWith('#') && trimmed.Length == 4) {
            var hex = trimmed[1..];

            if (byte.TryParse(new string(hex[0], 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var r) &&
                byte.TryParse(new string(hex[1], 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var g) &&
                byte.TryParse(new string(hex[2], 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var b)) {
                color = NKColor.FromRgb(r, g, b);

                return true;
            }
        }

        // Support rgb(r, g, b) or r,g,b numeric triplets
        var body = trimmed;

        if (body.StartsWith("rgb(", StringComparison.OrdinalIgnoreCase) && body.EndsWith(')'))
            body = body[4..^1];

        var parts = body.Split(',', StringSplitOptions.TrimEntries);

        if (parts.Length == 3                                                                       &&
            byte.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var rr) &&
            byte.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var gg) &&
            byte.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var bb)) {
            color = NKColor.FromRgb(rr, gg, bb);

            return true;
        }

        return false;
    }

    public static bool TryParseRgbOrNamedColor(string? raw, out NKColor color) {
        if (TryParseRgbColor(raw, out color))
            return true;

        if (string.IsNullOrWhiteSpace(raw)) {
            color = NKColor.Default;

            return false;
        }

        return NKColor.TryParse(raw.Trim(), CultureInfo.InvariantCulture, out color);
    }

    public void OpenNewProjectModal() {
        CancelFieldEditing();
        ModalProjectError           = null;
        _modalProjectNameCustomized = false;

        var baseDir = !string.IsNullOrWhiteSpace(Project.FontDirectory)
            ? Path.GetDirectoryName(Project.FontDirectory.TrimEnd('/', '\\')) ?? Directory.GetCurrentDirectory()
            : Directory.GetCurrentDirectory();

        var defaultPath = Path.Combine(baseDir, "NewFont");
        var suffix      = 1;

        while (Directory.Exists(defaultPath) && Directory.EnumerateFileSystemEntries(defaultPath).Any()) {
            suffix++;
            defaultPath = Path.Combine(baseDir, $"NewFont{suffix}");
        }

        var defaultName = Path.GetFileName(defaultPath);

        _isSyncingModalInputs = true;
        ModalProjectPathInput.SetText(defaultPath);
        ModalProjectNameInput.SetText(defaultName);
        _isSyncingModalInputs = false;

        Modal = ModalDialogType.NEW_PROJECT;
        SetFocus(ModalProjectPathInput);
    }

    public void OpenOpenProjectModal() {
        CancelFieldEditing();
        ModalProjectError = null;
        LoadRecentProjects();
        RebuildRecentProjectsList();

        var initialPath = RecentProjects.FirstOrDefault(p => !string.Equals(p, Project.FontDirectory, StringComparison.OrdinalIgnoreCase))
            ?? Project.FontDirectory;

        _isSyncingModalInputs = true;
        ModalProjectPathInput.SetText(initialPath);
        _isSyncingModalInputs = false;

        Modal = ModalDialogType.OPEN_PROJECT;
        SetFocus(ModalProjectPathInput);
    }

    public void OpenSaveAsModal() {
        CancelFieldEditing();
        ModalProjectError = null;

        var curDir      = Project.FontDirectory.TrimEnd('/', '\\');
        var defaultPath = string.IsNullOrEmpty(curDir) ? Path.Combine(Directory.GetCurrentDirectory(), "FontCopy") : $"{curDir}_copy";

        _isSyncingModalInputs = true;
        ModalProjectPathInput.SetText(defaultPath);
        _isSyncingModalInputs = false;

        Modal = ModalDialogType.SAVE_AS;
        SetFocus(ModalProjectPathInput);
    }

    public void RecordRecentProject(string? projectDirectory) {
        if (string.IsNullOrWhiteSpace(projectDirectory))
            return;

        var full = Path.GetFullPath(projectDirectory.Trim()).TrimEnd('/', '\\');

        if (string.IsNullOrEmpty(full))
            return;

        RecentProjects.RemoveAll(p => string.Equals(p.TrimEnd('/', '\\'), full, StringComparison.OrdinalIgnoreCase));
        RecentProjects.Insert(0, full);

        if (RecentProjects.Count > 10)
            RecentProjects.RemoveRange(10, RecentProjects.Count - 10);

        SaveRecentProjects();
        RebuildRecentProjectsList();
    }

    public void ClearRecentProjects() {
        RecentProjects.Clear();
        SaveRecentProjects();
        RebuildRecentProjectsList();
    }

    private void LoadRecentProjects() {
        RecentProjects = [];

        try {
            if (!File.Exists(_recentProjectsPath))
                return;

            var json = File.ReadAllText(_recentProjectsPath);
            var list = JsonSerializer.Deserialize<List<string>>(json);

            if (list == null)
                return;

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var raw in list) {
                if (string.IsNullOrWhiteSpace(raw))
                    continue;

                var full = Path.GetFullPath(raw.Trim()).TrimEnd('/', '\\');

                if (seen.Add(full))
                    RecentProjects.Add(full);
            }
        }
        catch {
            // Ignore malformed recent projects store cleanly
        }
    }

    private void SaveRecentProjects() {
        try {
            var dir = Path.GetDirectoryName(_recentProjectsPath);

            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            var json = JsonSerializer.Serialize(RecentProjects);
            File.WriteAllText(_recentProjectsPath, json);
        }
        catch {
            // Non-fatal persistence failure
        }
    }

    private void RebuildRecentProjectsList() {
        var items = RecentProjects.Select(
            path => {
                var folder = Path.GetFileName(path.TrimEnd('/', '\\'));
                var label  = string.IsNullOrEmpty(folder) ? path : $"{folder} — {path}";
                var valid  = FontProject.LooksLikeProjectDirectory(path);
                var style  = valid ? new NKStyle(NKColor.Gray) : new NKStyle(NKColor.DarkGray);

                return new SelectionItem<string>(path, new AnsiString(label, style));
            }
        );

        var monoHover  = new NKStyle(NKColor.White, NKColor.FromRgb(45, 45, 50));
        var monoActive = new NKStyle(NKColor.White, NKColor.FromRgb(55, 55, 60));

        RecentProjectsList = new SelectionList<string>(
            items,
            SelectionMode.SINGLE,
            style: SelectionListStyle.Default with {
                BorderStyle = null,
                CursorIndicator = "> ",
                ItemNormalStyle = new NKStyle(NKColor.Gray),
                ItemSelectedStyle = new NKStyle(NKColor.White, styles: NKTextStyles.BOLD),
                ItemHoverStyle = monoHover,
                ItemActiveStyle = monoActive,
                ItemSelectedActiveStyle = monoActive with { Styles = NKTextStyles.BOLD },
                CursorStyle = new NKStyle(NKColor.White, styles: NKTextStyles.BOLD)
            },
            onSelectionChanged: path => {
                if (string.IsNullOrEmpty(path))
                    return;

                _isSyncingModalInputs = true;
                ModalProjectPathInput?.SetText(path);
                _isSyncingModalInputs = false;
                ModalProjectError     = null;
            },
            onSubmit: _ => ModalRecentSubmitted?.Invoke(),
            autoFocusOnClick: true
        );
    }

    public event Action? ModalRecentSubmitted;

    public void LoadProject(FontProject newProject, bool recordRecent = true) {
        Project = newProject;

        _isSyncingConfigInputs = true;

        try {
            ConfigNameInput.SetText(newProject.Name);
            ConfigAuthorInput.SetText(newProject.Author);
            ConfigLicenseTypeInput.SetText(newProject.LicenseType);
            ConfigLicenseFileInput.SetText(newProject.LicenseFile);
            LeadingInput.SetValue(newProject.Leading);
            LetterSpacingInput.SetValue(newProject.LetterSpacing);
            WordSpacingInput.SetValue(newProject.WordSpacing);
            MonoWordSpacingInput.SetValue(newProject.MonoWordSpacing ?? newProject.LetterWidth + newProject.LetterSpacing + 1);
            LetterWidthInput.SetValue(newProject.LetterWidth);
            LetterHeightInput.SetValue(newProject.LetterHeight);
            DefaultAlignMarkersInput.SetText(newProject.AlignPointMarkers);
            DefaultMaskInput.SetText(newProject.Mask);
            DefaultAlignCustomCharInput.SetText(ExtractCustomAlignChar(newProject.DefaultAlign));
            DefaultAlignReplaceCustomInput.SetText(StripReplaceDefault(newProject.DefaultAlignPointReplace));
            UpdateLigaturesButton();
            UpdateProportionModeButton();
            UpdateKerningButton();
            UpdateAlignToGridButton();
            UpdateMonoWordSpacingButton();
            UpdateDefaultAlignButton();
            UpdateDefaultAlignReplaceButton();
        }
        finally {
            _isSyncingConfigInputs = false;
        }

        GlyphFilterText = string.Empty;
        MapFilterInput.SetText(string.Empty);
        SetCategoryFilter(GlyphCategory.ALL);
        _selectedGlyphIndex      = 0;
        GlyphsScrollY.Value      = 0;
        GlyphConfigScrollY.Value = 0;
        ConfigScrollY.Value      = 0;

        ExpandedDirectories.Clear();

        foreach (var rel in newProject.Files.Keys) {
            var slash = rel.IndexOf('/');

            if (slash > 0)
                ExpandedDirectories.Add(rel[..slash]);
        }

        SelectedFilePath = newProject.Glyphs.FirstOrDefault(g => g.HasFile && !string.IsNullOrWhiteSpace(g.FilePath))?.FilePath
            ?? newProject.Files.Keys.OrderBy(k => k, StringComparer.OrdinalIgnoreCase).FirstOrDefault();

        if (SelectedFilePath != null)
            SelectedFilePath = FontProject.NormalizeRelativePath(SelectedFilePath);

        FileTreeActiveIndex.Value = 0;
        FileTreeScrollY.Value     = 0;
        CanvasCursor              = Point2D.Zero;
        LastMapLeftFocus          = null;
        LastMapRightFocus         = null;
        LastEditorLeftFocus       = null;
        LastEditorRightFocus      = null;

        RefreshFileTree();
        SyncSelectedGlyphConfigInputs();
        SyncSelectedFileSizeInputs();

        if (recordRecent)
            RecordRecentProject(newProject.FontDirectory);
    }

    private static string FormatCategoryLabel(GlyphCategory category) =>
        category switch {
            GlyphCategory.ALL           => "All",
            GlyphCategory.LETTERS_LOWER => "Lowercase (a-z)",
            GlyphCategory.LETTERS_UPPER => "Uppercase (A-Z)",
            GlyphCategory.DIGITS        => "Digits (0-9)",
            GlyphCategory.SPECIAL       => "Symbols",
            GlyphCategory.LIGATURES     => "Ligatures",
            GlyphCategory.COMPOUNDS     => "Compounds",
            GlyphCategory.EFFECTS       => "Effects",
            _                           => "All"
        };

    private static string FormatStylesSummary(NKTextStyles styles) {
        if (styles == NKTextStyles.NONE)
            return "None";

        var active = new List<string>(4);

        foreach (
            var item in (NKTextStyles[]) [
                NKTextStyles.BOLD,
                NKTextStyles.FAINT,
                NKTextStyles.ITALIC,
                NKTextStyles.UNDERLINE,
                NKTextStyles.BLINK,
                NKTextStyles.NEGATIVE,
                NKTextStyles.INVISIBLE,
                NKTextStyles.STRIKETHROUGH
            ]
        )
            if (styles.HasFlag(item))
                active.Add(FormatStyleFlagName(item));

        return active.Count switch {
            0    => "None",
            <= 2 => string.Join(", ", active),
            _    => $"{active.Count} selected ({active[0]}, {active[1]}…)"
        };
    }

    public void UpdateGlyphConfigButtonLabels() {
        var g = SelectedGlyph;

        if (g == null)
            return;

        var typeLabel = g.Type switch {
            GlyphDefinitionType.COMPONENT     => "Component",
            GlyphDefinitionType.LIGATURE      => "Ligature",
            GlyphDefinitionType.COMPOUND      => "Compound",
            GlyphDefinitionType.AUTO_COMPOUND => "AutoCompound",
            GlyphDefinitionType.UNDERLINE     => "Underline",
            GlyphDefinitionType.STRIKETHROUGH => "Strikethrough",
            _                                 => "Component"
        };

        GlyphTypeButton.Content = new Text(new AnsiString(typeLabel, new NKStyle(NKColor.White, styles: NKTextStyles.BOLD)));

        var activeStyleFlags = new List<NKTextStyles>(4);

        foreach (var item in GlyphStylesList.Items)
            if (g.Styles.HasFlag(item.Value))
                activeStyleFlags.Add(item.Value);

        var prevSync = _isSyncingGlyphConfig;
        _isSyncingGlyphConfig = true;

        try {
            GlyphStylesList.SetSelectedItems(activeStyleFlags);
        }
        finally {
            _isSyncingGlyphConfig = prevSync;
        }

        GlyphStylesLabel.Value = new AnsiString(FormatStylesSummary(g.Styles));

        GlyphAboveLettersButton.Content = new Text(
            g.AboveLetters
                ? ENABLED_STRING
                : DISABLED_STRING
        );

        GlyphIsBaseMainButton.Content = new Text(
            g.IsBaseMain
                ? ENABLED_STRING
                : DISABLED_STRING
        );

        GlyphSecondaryAfterBaseButton.Content = new Text(
            g.SecondaryAfterBase
                ? ENABLED_STRING
                : DISABLED_STRING
        );

        var maskMode = ExtractMaskSpaceMode(g.Mask);

        GlyphMaskSpaceButton.Content = new Text(
            new AnsiString(string.IsNullOrEmpty(maskMode) ? "(Default)" : maskMode, new NKStyle(NKColor.White))
        );

        var repMode = ExtractReplaceDefault(g.AlignPointReplace);

        GlyphAlignReplaceModeButton.Content = new Text(
            new AnsiString(string.IsNullOrEmpty(repMode) ? "(Inherit)" : repMode, new NKStyle(NKColor.White))
        );

        var alignDisplay = string.IsNullOrWhiteSpace(g.Align)
            ? "(Default)"
            : g.Align.StartsWith("custom: ", StringComparison.OrdinalIgnoreCase)
                ? "custom"
                : g.Align;

        GlyphAlignDirectionButton.Content = new Text(
            new AnsiString(alignDisplay, new NKStyle(NKColor.White))
        );

        var activeGroups = ParseApplicableGroups(g.ApplicableGroups);

        foreach (var (grp, btn) in GlyphApplicableGroupButtons) {
            var active = activeGroups.HasFlag(grp);

            btn.Content = new Text(
                active
                    ? new AnsiString($"[✓] {FormatGroupName(grp)}", new NKStyle(NKColor.White, styles: NKTextStyles.BOLD))
                    : new AnsiString($"[ ] {FormatGroupName(grp)}", new NKStyle(NKColor.DarkGray))
            );
        }
    }

    private static string FormatStyleFlagName(NKTextStyles flag) =>
        flag switch {
            NKTextStyles.BOLD          => "Bold",
            NKTextStyles.FAINT         => "Faint",
            NKTextStyles.ITALIC        => "Italic",
            NKTextStyles.UNDERLINE     => "Underline",
            NKTextStyles.BLINK         => "Blink",
            NKTextStyles.NEGATIVE      => "Negative",
            NKTextStyles.INVISIBLE     => "Invisible",
            NKTextStyles.STRIKETHROUGH => "Strike",
            _                          => flag.ToString()
        };

    private static string FormatGroupName(XmlAutoCompoundApplicableGroup.ApplicableGroups grp) =>
        grp switch {
            XmlAutoCompoundApplicableGroup.ApplicableGroups.BASIC_VOWELS_UPPER        => "Basic Vowels Upper",
            XmlAutoCompoundApplicableGroup.ApplicableGroups.BASIC_VOWELS_LOWER        => "Basic Vowels Lower",
            XmlAutoCompoundApplicableGroup.ApplicableGroups.EXTENDED_VOWELS_UPPER     => "Ext Vowels Upper",
            XmlAutoCompoundApplicableGroup.ApplicableGroups.EXTENDED_VOWELS_LOWER     => "Ext Vowels Lower",
            XmlAutoCompoundApplicableGroup.ApplicableGroups.BASIC_CONSONANTS_UPPER    => "Basic Cons Upper",
            XmlAutoCompoundApplicableGroup.ApplicableGroups.BASIC_CONSONANTS_LOWER    => "Basic Cons Lower",
            XmlAutoCompoundApplicableGroup.ApplicableGroups.EXTENDED_CONSONANTS_UPPER => "Ext Cons Upper",
            XmlAutoCompoundApplicableGroup.ApplicableGroups.EXTENDED_CONSONANTS_LOWER => "Ext Cons Lower",
            XmlAutoCompoundApplicableGroup.ApplicableGroups.NUMBERS                   => "Numbers",
            _                                                                         => grp.ToString()
        };

    private static string ExtractMaskSpaceMode(string? mask) {
        if (string.IsNullOrWhiteSpace(mask))
            return string.Empty;

        if (XmlGlyphMask.TryParse(mask, out var parsed))
            return parsed.Value.SpaceConf switch {
                XmlSpaceMask.SPACE_CHAR => "space",
                XmlSpaceMask.FOREGROUND => "forg",
                XmlSpaceMask.BACKGROUND => "bckg",
                _                       => string.Empty
            };

        return mask.Contains("forg")
            ? "forg"
            : mask.Contains("bckg")
                ? "bckg"
                : mask.Contains("space")
                    ? "space"
                    : string.Empty;
    }

    private void CycleMaskSpaceMode(GlyphItem g) {
        string[] modes = [string.Empty, "space", "forg", "bckg"];
        var      cur   = ExtractMaskSpaceMode(g.Mask);
        var      next  = modes[(Array.IndexOf(modes, cur) + 1) % modes.Length];
        ComposeGlyphMask(g, next);
    }

    private void ComposeGlyphMask(GlyphItem g, string? overrideSpaceMode = null) {
        var spaceMode  = overrideSpaceMode ?? ExtractMaskSpaceMode(g.Mask);
        var customForg = GlyphMaskCustomForgInput.Text.AsT;
        var customBckg = GlyphMaskCustomBckgInput.Text.AsT;

        var parts = new List<string>(3);

        if (!string.IsNullOrEmpty(customForg))
            parts.Add($"custom-forg: '{customForg}'");

        if (!string.IsNullOrEmpty(customBckg))
            parts.Add($"custom-bckg: '{customBckg}'");

        if (!string.IsNullOrEmpty(spaceMode))
            parts.Add(spaceMode);

        g.Mask = parts.Count > 0 ? string.Join(", ", parts) : null;
    }

    private static string ExtractReplaceDefault(string? replace) {
        if (string.IsNullOrWhiteSpace(replace))
            return string.Empty;

        foreach (var raw in replace.Split(',')) {
            var p = raw.Trim().ToLowerInvariant();

            if (p is "forg" or "bckg" or "none")
                return p;
        }

        return string.Empty;
    }

    private static string StripReplaceDefault(string? replace) {
        if (string.IsNullOrWhiteSpace(replace))
            return string.Empty;

        var kept = replace.Split(',')
            .Select(p => p.Trim())
            .Where(p => !string.IsNullOrEmpty(p) && p.ToLowerInvariant() is not ("forg" or "bckg" or "none"))
            .ToList();

        return string.Join(", ", kept);
    }

    private static string ExtractCustomAlignChar(string? align) =>
        !string.IsNullOrWhiteSpace(align) && align.StartsWith("custom: ", StringComparison.OrdinalIgnoreCase) && align.Length >= 9
            ? align[8].ToString()
            : string.Empty;

    private static string FormatAlignButtonLabel(string? align, string emptyLabel) =>
        string.IsNullOrWhiteSpace(align)
            ? emptyLabel
            : align.StartsWith("custom: ", StringComparison.OrdinalIgnoreCase)
                ? "custom"
                : align;

    private static string? ComposeAlignReplaceValue(string? mode, string customRaw) {
        var custom = customRaw.Trim();

        if (!string.IsNullOrEmpty(custom) && !string.IsNullOrEmpty(mode))
            return $"{custom}, {mode}";

        if (!string.IsNullOrEmpty(custom))
            return custom;

        return !string.IsNullOrEmpty(mode) ? mode : null;
    }

    private static string? CycleAlignReplaceValue(string? current, string customRaw) {
        string[] modes = [string.Empty, "forg", "bckg", "none"];
        var      cur   = ExtractReplaceDefault(current);
        var      next  = modes[(Array.IndexOf(modes, cur) + 1) % modes.Length];

        return ComposeAlignReplaceValue(next, customRaw);
    }

    private static string? CycleAlignValue(string? current, string customCharText) {
        var dirs = Enum.GetValues<XmlGlyphAlignDirection>()
            .Select(d => d.ToString().ToLowerInvariant().Replace('_', '-'))
            .Prepend(string.Empty)
            .Append("custom")
            .ToList();

        var cur = string.IsNullOrWhiteSpace(current)
            ? string.Empty
            : current.StartsWith("custom: ", StringComparison.OrdinalIgnoreCase)
                ? "custom"
                : current.Trim().ToLowerInvariant();

        var idx  = dirs.IndexOf(cur);
        var next = dirs[(idx + 1) % dirs.Count];

        if (string.IsNullOrEmpty(next))
            return null;

        if (next == "custom")
            return string.IsNullOrEmpty(customCharText) ? "custom: +" : $"custom: {customCharText[0]}";

        return next;
    }

    private void CycleAlignReplaceMode(GlyphItem g) {
        g.AlignPointReplace = CycleAlignReplaceValue(g.AlignPointReplace, GlyphAlignReplaceCustomInput.Text.AsT);
    }

    private void ComposeAlignReplace(GlyphItem g, string? overrideDefaultMode = null) {
        var mode = overrideDefaultMode ?? ExtractReplaceDefault(g.AlignPointReplace);
        g.AlignPointReplace = ComposeAlignReplaceValue(mode, GlyphAlignReplaceCustomInput.Text.AsT);
    }

    private void CycleAlignDirection(GlyphItem g) {
        g.Align = CycleAlignValue(g.Align, GlyphAlignCustomCharInput.Text.AsT);
    }

    private static XmlAutoCompoundApplicableGroup.ApplicableGroups ParseApplicableGroups(string? raw) {
        if (string.IsNullOrWhiteSpace(raw))
            return XmlAutoCompoundApplicableGroup.ApplicableGroups.NONE;

        return XmlAutoCompoundApplicableGroup.TryParse(raw.Trim(), out var parsed)
            ? parsed.Value
            : XmlAutoCompoundApplicableGroup.ApplicableGroups.NONE;
    }

    private static void ToggleApplicableGroup(GlyphItem g, XmlAutoCompoundApplicableGroup.ApplicableGroups flag) {
        var current = ParseApplicableGroups(g.ApplicableGroups);
        current ^= flag;

        g.ApplicableGroups = current == XmlAutoCompoundApplicableGroup.ApplicableGroups.NONE
            ? null
            : current.ToString().ToLowerInvariant().Replace('_', '-');
    }

    public void UpdateLigaturesButton() {
        LigaturesButton.Content = new Text(
            Project.Ligatures
                ? ENABLED_STRING
                : DISABLED_STRING
        );
    }

    public void UpdateKerningButton() {
        KerningButton.Content = new Text(
            Project.Kerning
                ? ENABLED_STRING
                : DISABLED_STRING
        );
    }

    public void UpdateAlignToGridButton() {
        AlignToGridButton.Content = new Text(
            Project.AlignToGrid
                ? ENABLED_STRING
                : DISABLED_STRING
        );
    }

    public void UpdateMonoWordSpacingButton() {
        var isCustom = Project.MonoWordSpacing.HasValue;
        var autoVal  = Math.Max(0, Project.LetterWidth + Project.LetterSpacing + 1);
        var label    = isCustom ? "[Custom]" : $"[Auto ({autoVal})]";

        MonoWordSpacingModeButton.Content = new Text(
            new AnsiString(
                label,
                new NKStyle(isCustom ? NKColor.White : NKColor.Gray, styles: isCustom ? NKTextStyles.BOLD : NKTextStyles.NONE)
            )
        );
    }

    public void UpdateDefaultAlignButton() {
        DefaultAlignDirectionButton.Content = new Text(
            new AnsiString(FormatAlignButtonLabel(Project.DefaultAlign, "(None)"), new NKStyle(NKColor.White))
        );
    }

    public void UpdateDefaultAlignReplaceButton() {
        var mode = ExtractReplaceDefault(Project.DefaultAlignPointReplace);

        DefaultAlignReplaceModeButton.Content = new Text(
            new AnsiString(string.IsNullOrEmpty(mode) ? "(Default)" : mode, new NKStyle(NKColor.White))
        );
    }

    private const string MONOSPACED_TEXT = "Monospaced";
    private const string VARIABLE_TEXT   = "Variable";

    public void UpdateProportionModeButton() {
        ProportionModeButton.Content = new Text(
            new AnsiString(
                Project.IsMonospace ? MONOSPACED_TEXT : VARIABLE_TEXT,
                new NKStyle(NKColor.White, styles: NKTextStyles.BOLD)
            )
        );
    }

    public List<GlyphItem> GetFilteredGlyphs() {
        return [
            .. Project.Glyphs.Where(
                g => {
                    if (!string.IsNullOrWhiteSpace(GlyphFilterText)) {
                        var symMatch  = g.Symbol.Contains(GlyphFilterText, StringComparison.OrdinalIgnoreCase);
                        var idMatch   = g.Id?.Contains(GlyphFilterText, StringComparison.OrdinalIgnoreCase) ?? false;
                        var fileMatch = g.FilePath.Contains(GlyphFilterText, StringComparison.OrdinalIgnoreCase);

                        var refMatch = g.Main.Contains(GlyphFilterText, StringComparison.OrdinalIgnoreCase) ||
                            g.Secondary.Contains(GlyphFilterText, StringComparison.OrdinalIgnoreCase)       ||
                            g.Base.Contains(GlyphFilterText, StringComparison.OrdinalIgnoreCase);

                        if (!symMatch && !idMatch && !fileMatch && !refMatch)
                            return false;
                    }

                    return CategoryFilter switch {
                        GlyphCategory.LETTERS_LOWER => g.Type == GlyphDefinitionType.COMPONENT && g.Symbol.Length == 1 && char.IsLower(g.Symbol[0]),
                        GlyphCategory.LETTERS_UPPER => g.Type == GlyphDefinitionType.COMPONENT && g.Symbol.Length == 1 && char.IsUpper(g.Symbol[0]),
                        GlyphCategory.DIGITS        => g.Type == GlyphDefinitionType.COMPONENT && g.Symbol.Length == 1 && char.IsDigit(g.Symbol[0]),
                        GlyphCategory.SPECIAL       => g.Type == GlyphDefinitionType.COMPONENT && g.Symbol.Length == 1 && !char.IsLetterOrDigit(g.Symbol[0]),
                        GlyphCategory.LIGATURES     => g.Type == GlyphDefinitionType.LIGATURE || (g.Type == GlyphDefinitionType.COMPONENT && g.Symbol.Length > 1),
                        GlyphCategory.COMPOUNDS     => g.Type is GlyphDefinitionType.COMPOUND or GlyphDefinitionType.AUTO_COMPOUND,
                        GlyphCategory.EFFECTS       => g.Type is GlyphDefinitionType.UNDERLINE or GlyphDefinitionType.STRIKETHROUGH,
                        _                           => true
                    };
                }
            )
        ];
    }

    public void SetStatus(string message, bool isError = false) {
        StatusMessage = message;
        StatusIsError = isError;
    }

    public void StartFieldEditing(ActiveInputField field, string initialValue) {
        ActiveField = field;
        InputBuffer = initialValue;
    }

    public void CommitFieldEditing() {
        switch (ActiveField) {
            case ActiveInputField.CONFIG_NAME:
                Project.Name = InputBuffer.Trim();
                Project.MarkConfigDirty();

                break;
            case ActiveInputField.CONFIG_AUTHOR:
                Project.Author = InputBuffer.Trim();
                Project.MarkConfigDirty();

                break;
            case ActiveInputField.CONFIG_LICENSE_TYPE:
                Project.LicenseType = InputBuffer.Trim();
                Project.MarkConfigDirty();

                break;
            case ActiveInputField.CONFIG_LICENSE_FILE:
                Project.LicenseFile = InputBuffer.Trim();
                Project.MarkConfigDirty();

                break;
            case ActiveInputField.CONFIG_ALIGN_MARKERS:
                Project.AlignPointMarkers = InputBuffer;
                Project.MarkConfigDirty();

                break;
            case ActiveInputField.CONFIG_MASK:
                Project.Mask = InputBuffer;
                Project.MarkConfigDirty();

                break;
            case ActiveInputField.MAP_FILTER:
                GlyphFilterText    = InputBuffer;
                SelectedGlyphIndex = 0;

                break;
            case ActiveInputField.PREVIEW_TEXT:     PreviewText = InputBuffer; break;
            case ActiveInputField.MODAL_NEW_SYMBOL: ModalInput1 = InputBuffer; break;
            case ActiveInputField.MODAL_NEW_FILE:   ModalInput2 = InputBuffer; break;
        }

        ActiveField = ActiveInputField.NONE;
        InputBuffer = string.Empty;
    }

    public void CancelFieldEditing() {
        ActiveField = ActiveInputField.NONE;
        InputBuffer = string.Empty;
    }

    public void OpenTopNav(TopNavTab tab, bool byKeyboard = false) {
        ActiveTopNavTab        = tab;
        TopNavHighlightedIndex = byKeyboard ? 0 : -1;
    }

    public void CloseTopNav() {
        ActiveTopNavTab        = TopNavTab.NONE;
        TopNavHighlightedIndex = -1;
    }

    public void MoveTopNavTab(int delta) {
        if (ActiveTopNavTab == TopNavTab.NONE)
            return;

        var tabs       = new[] { TopNavTab.FILE, TopNavTab.EDIT, TopNavTab.VIEW, TopNavTab.HELP };
        var currentIdx = Array.IndexOf(tabs, ActiveTopNavTab);

        if (currentIdx < 0)
            currentIdx = 0;

        var nextIdx = (currentIdx + delta) % tabs.Length;

        if (nextIdx < 0)
            nextIdx += tabs.Length;

        ActiveTopNavTab        = tabs[nextIdx];
        TopNavHighlightedIndex = 0;
    }

    public void MoveTopNavHighlight(int delta, int itemCount) {
        if (itemCount <= 0) {
            TopNavHighlightedIndex = -1;

            return;
        }

        if (TopNavHighlightedIndex < 0) {
            TopNavHighlightedIndex = delta > 0 ? 0 : itemCount - 1;
        }
        else {
            var next = (TopNavHighlightedIndex + delta) % itemCount;

            if (next < 0)
                next += itemCount;

            TopNavHighlightedIndex = next;
        }
    }
}