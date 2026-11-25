namespace PZToolBox.Modules;

public record Settings
{
    public string Language { get; set; } = "zh";
    public string Theme { get; set; } = "Light";
    public string LastHashComputePath { get; set; } = string.Empty;
    public string LastQrcodePath { get; set; } = string.Empty;
}

public record LanguageItem
{
    public string Name { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
}

