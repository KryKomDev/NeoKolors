// //
// NeoKolors
// Copyright (c) 2026 KryKom
// //

using System.Text.RegularExpressions;
using System.Xml.Serialization;

namespace NeoKolors.Tui.Fonts.Xml.V3;

[XmlRoot("FontConfig")]
public class XmlFontConfig {

    private string _name;

    public string Name {
        get => _name;
        set =>
            _name = !string.IsNullOrWhiteSpace(value) && Regex.IsMatch(value, @"(\w|\.|_|-|)+")
                ? value
                : throw FontSerializerException.InvalidFontName(value ?? string.Empty);
    }

    public bool    Ligatures   { get; set; }
    public string? Author      { get; set; }
    public string? LicenseType { get; set; }
    public string? LicenseFile { get; set; }

    [XmlIgnore] public string? LicenseContent { get; set; }
    public             int     Leading        { get; set; }
    public             int     LetterSpacing  { get; set; }

    [XmlElement("Monospace", typeof(XmlMonospacedFontConfig))]
    [XmlElement("Variable",  typeof(XmlVariableFontConfig))]
    public XmlFontSpacing FontSpacing { get; set; }

    public XmlDefaultFontConfig Defaults { get; set; }

    public XmlFontConfig() {
        _name       = null!;
        FontSpacing = null!;
        Defaults    = new XmlDefaultFontConfig();
    }
}