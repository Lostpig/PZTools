using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PZToolBox.Modules;

namespace PZToolBox;

public class TranslationsManager
{
    private static string _current = "";

    public static readonly List<LanguageItem> Languages = new();
    public static void Initialize(string? lang)
    {
        var defaultLang = LoadLanguageList();
        if (lang is null)
        {
            lang = defaultLang;
        }

        LoadTranslationSet(lang);
    }
    public static void ChangeLanguage(string lang)
    {
        if (lang == _current)
        {
            return; // no change
        }

        LoadTranslationSet(lang);
        _current = lang;
    }

    private static string LoadLanguageList()
    {
        string rootPath = App.BasePath;
        string listFile = Path.Join(rootPath, "Translations", $"languages.json");

        if (!File.Exists(listFile))
        {
            Debug.Assert(false, "languages.json not found in Translations folder");
            return "";
        }

        string json = File.ReadAllText(listFile, Encoding.UTF8);
        JObject jobj = JObject.Parse(json);

        var langs = jobj["languages"]!.Children().ToList();
        foreach (var lang in langs)
        {
            var name = lang.Value<string>("name");
            var value = lang.Value<string>("value");
            if (name != null && value != null)
            {
                Languages.Add(new LanguageItem { Name = name, Value = value });
            }
        }

        return jobj.Value<string>("default") ?? "";
    }
    private static void LoadTranslationSet(string lang)
    {
        string rootPath = App.BasePath;
        string langPath = Path.Join(rootPath, "Translations", $"{lang}.json");
        Dictionary<string, string>? map;
        if (File.Exists(langPath))
        {
            string langJson = File.ReadAllText(langPath, Encoding.UTF8);
            map = JsonConvert.DeserializeObject<Dictionary<string, string>>(langJson);
        }
        else
        {
            map = null;
            Debug.Assert(false, $"language file {lang}.json not found");
        }

        UpdateLanguage(map);
    }
    private static void UpdateLanguage(Dictionary<string, string>? languageMap)
    {
        Type t = typeof(Translations);
        foreach (PropertyInfo pi in t.GetProperties())
        {
            Attribute? attr = pi.GetCustomAttribute(typeof(TranslateBindAttribute));
            if (attr is TranslateBindAttribute trans)
            {
                pi.SetValue(null, getText(trans.Key));
                Translations.NotifyPropertyChanged(pi.Name);
            }
        }

        string getText(string key)
        {
            if (languageMap != null && languageMap.ContainsKey(key))
            {
                return languageMap[key];
            }
            return key;
        }
    }
}

public partial class Translations
{
    public static void NotifyPropertyChanged(string propertyName)
    {
        StaticPropertyChanged?.Invoke(null, new PropertyChangedEventArgs(propertyName));
    }
    public static event EventHandler<PropertyChangedEventArgs>? StaticPropertyChanged;
}

[AttributeUsage(AttributeTargets.Property)]
internal class TranslateBindAttribute : Attribute
{
    public string Key { get; private set; }
    public TranslateBindAttribute(string key)
    {
        Key = key;
    }
}