using System.IO;
using Newtonsoft.Json;
using PZToolBox.Modules;

namespace PZToolBox.Services;

public class SettingsService
{
    private Settings _settings;
    private readonly string _file;

    public SettingsService()
    {
        var root = Path.GetDirectoryName(AppContext.BaseDirectory);
        _file = Path.Combine(root!, "settings.json");
        _settings = LoadSettingsFile();
    }

    private Settings LoadSettingsFile()
    {
        if (!File.Exists(_file))
        {
            return new Settings();
        }

        var text = File.ReadAllText(_file);
        var settings = JsonConvert.DeserializeObject<Settings>(text);
        return settings ?? new Settings();
    }
    private void SaveSettingsFile()
    {
        var text = JsonConvert.SerializeObject(_settings);
        File.WriteAllText(_file, text);
    }

    #region Settings Fields
    public string LastHashComputePath
    {
        get => _settings.LastHashComputePath;
        set
        {
            if (_settings.LastHashComputePath != value)
            {
                _settings.LastHashComputePath = value;
                SaveSettingsFile();
            }
        }
    }
    public string LastQrcodePath
    {
        get => _settings.LastQrcodePath;
        set
        {
            if (_settings.LastQrcodePath != value)
            {
                _settings.LastQrcodePath = value;
                SaveSettingsFile();
            }
        }
    }
    public string Language
    {
        get => _settings.Language;
        set
        {
            if (_settings.Language != value)
            {
                _settings.Language = value;
                SaveSettingsFile();
            }
        }
    }
    public string Theme
    {
        get => _settings.Theme;
        set
        {
            if (_settings.Theme != value)
            {
                _settings.Theme = value;
                SaveSettingsFile();
            }
        }
    }
    #endregion
}
