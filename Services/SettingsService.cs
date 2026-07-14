using System.IO;
using System.Text.Json;
using DeskNest.Models;

namespace DeskNest.Services;

public sealed class SettingsService
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true
    };

    private readonly string _settingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "DeskNest",
        "settings.json");

    public DeskNestSettings Load()
    {
        try
        {
            if (File.Exists(_settingsPath))
            {
                var json = File.ReadAllText(_settingsPath);
                return JsonSerializer.Deserialize<DeskNestSettings>(json, SerializerOptions)
                    ?? new DeskNestSettings();
            }
        }
        catch (IOException)
        {
            // A broken or unavailable settings file should never prevent startup.
        }
        catch (UnauthorizedAccessException)
        {
            // Fall back to defaults when the profile cannot be read.
        }
        catch (JsonException)
        {
            // Recreate defaults when a previous version left invalid JSON behind.
        }

        return new DeskNestSettings();
    }

    public void Save(DeskNestSettings settings)
    {
        try
        {
            var directory = Path.GetDirectoryName(_settingsPath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var json = JsonSerializer.Serialize(settings, SerializerOptions);
            File.WriteAllText(_settingsPath, json);
        }
        catch (IOException)
        {
            // Settings are a convenience; a locked profile must not block closing.
        }
        catch (UnauthorizedAccessException)
        {
            // Closing should still succeed for a read-only profile.
        }
    }
}
