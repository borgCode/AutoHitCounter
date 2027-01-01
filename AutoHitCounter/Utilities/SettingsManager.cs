//

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Reflection;

namespace AutoHitCounter.Utilities;

public class SettingsManager
{
    private static SettingsManager _default;
    public static SettingsManager Default => _default ??= Load();

    private static string SettingsPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "AutoHitCounter",
        "settings.txt");

    [DefaultValue(true)] public bool EnableUpdateChecks { get; set; }

    [DefaultValue("Dark Souls Remastered")]
    public string LastSelectedGame { get; set; }

    public string LastSelectedProfile { get; set; }
    public double MainWindowLeft { get; set; }
    public double MainWindowTop { get; set; }
    public string HotkeyActionIds { get; set; } = "";
    public bool EnableHotkeys { get; set; }
    public bool GlobalHotkeys { get; set; }
    public bool BlockHotkeysFromGame { get; set; }
    public bool AlwaysOnTop { get; set; }
    [DefaultValue(0)] public int NotesDisplayMode { get; set; }
    public bool PracticeMode { get; set; }
    public bool AutoResetOnNewGameStart { get; set; }
    public bool IsUnlocked { get; set; }
    public bool DS3NoLogo { get; set; }
    public bool DS3StutterFix { get; set; }
    public bool DS3NoOnlineInvasions { get; set; }
    public bool ERNoLogo { get; set; }
    public bool ERStutterFix { get; set; }
    public bool ERDisableAchievements { get; set; }
    public bool SKNoLogo { get; set; }
    public bool SKNoTutorials { get; set; }
    public bool DS2NoBabyJump { get; set; }
    public bool DS2SkipCredits { get; set; }
    public bool DS2DisableDoubleClick { get; set; }
    public bool DS2RtaNoLoad { get; set; }
    public bool NRNoLogo { get; set; }
    public bool BBNoLogo { get; set; }
    public bool DSNoLogo { get; set; }
    public bool DSRNoLogo { get; set; }
    public bool ExternalIntegrationEnabled { get; set; }
    public string ExternalIntegrationEndpointUrl { get; set; }
    public string ExternalIntegrationUserIdentifier { get; set; }

    public string LastImportExportPath { get; set; }

    public double EventLogWindowLeft { get; set; }
    public double EventLogWindowTop { get; set; }
    public bool EventLogWindowAlwaysOnTop { get; set; }

    [DefaultValue("Default")] public string SelectedOverlayProfile { get; set; }

    public string CustomGames { get; set; } = "";

    [DefaultValue(0)] public int MigrationVersion { get; set; }
    
    [DefaultValue(2)] public int ThemeMode { get; set; }
    [DefaultValue(false)] public bool HideAdded { get; set; }
    [DefaultValue(false)] public bool AllowDuplicates { get; set; }
    [DefaultValue("")] public string DeletedDefaultProfiles { get; set; } = "";
    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
            var lines = new List<string>();

            foreach (var prop in GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                var value = prop.GetValue(this);
                var stringValue = value switch
                {
                    double d => d.ToString(CultureInfo.InvariantCulture),
                    float f => f.ToString(CultureInfo.InvariantCulture),
                    _ => value?.ToString() ?? ""
                };
                lines.Add($"{prop.Name}={stringValue}");
            }

            File.WriteAllLines(SettingsPath, lines);
        }
        catch (Exception ex)
        {
            Console.WriteLine($@"Error saving settings: {ex.Message}");
        }
    }

    private static SettingsManager Load()
    {
        var settings = new SettingsManager();

        foreach (var prop in typeof(SettingsManager).GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            var defaultAttr = prop.GetCustomAttribute<DefaultValueAttribute>();
            if (defaultAttr != null)
                prop.SetValue(settings, defaultAttr.Value);
        }

        if (!File.Exists(SettingsPath))
            return settings;

        try
        {
            var props = new Dictionary<string, PropertyInfo>();
            foreach (var prop in typeof(SettingsManager).GetProperties(BindingFlags.Public | BindingFlags.Instance))
                props[prop.Name] = prop;

            foreach (var line in File.ReadAllLines(SettingsPath))
            {
                var parts = line.Split(['='], 2);
                if (parts.Length != 2) continue;

                var key = parts[0];
                var value = parts[1];

                if (!props.TryGetValue(key, out var prop)) continue;

                object parsed = prop.PropertyType switch
                {
                    { } t when t == typeof(double) =>
                        double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d : 0.0,
                    { } t when t == typeof(float) =>
                        float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var f) ? f : 0f,
                    { } t when t == typeof(int) =>
                        int.TryParse(value, out var i) ? i : (object)null,
                    { } t when t == typeof(bool) =>
                        bool.TryParse(value, out var b) && b,
                    { } t when t == typeof(string) => value,
                    _ => null
                };

                if (parsed != null)
                    prop.SetValue(settings, parsed);
            }
        }
        catch
        {
            // Return default settings on error
        }

        return settings;
    }
}
