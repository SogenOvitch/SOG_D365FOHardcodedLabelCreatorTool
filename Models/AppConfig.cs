using System;
using System.IO;
using WpfKit.Settings;
using WpfKit.Windows;

namespace D365LabelCreator.Models;

/// <summary>
/// Persisted user settings, stored per-user under %AppData%\D365LabelCreator\config.json through WpfKit: a corrupt or
/// unreadable file gives the defaults, a failed save is ignored. A new setting is a new property.
/// </summary>
public sealed class AppConfig
{
    public string? PackagesLocalDirectory { get; set; }
    public string? ProjectsDirectory { get; set; }

    /// <summary>Prefix forced onto defaulted label ids; kept between validations and sessions.</summary>
    public string? IdPrefix { get; set; }

    /// <summary>The main window's size and position; null until the tool was closed once.</summary>
    public WindowPlacement? Window { get; set; }

    /// <summary>The config file (named config.json since the first version, not WpfKit's settings.json).</summary>
    public static JsonSettingsStore<AppConfig> Open() => new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "D365LabelCreator", "config.json"));
}
