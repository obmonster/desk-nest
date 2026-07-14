using System.Windows;
using DeskNest.Models;
using DeskNest.Services;

namespace DeskNest;

public partial class App : Application
{
    private readonly SettingsService _settingsService = new();
    private DeskNestSettings _settings = new();

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _settings = _settingsService.Load();
        if (_settings.SchemaVersion != DeskNestSettings.CurrentSchemaVersion
            || _settings.Groups is null
            || _settings.Groups.Count != 2)
        {
            _settings = CreateDefaultSettings();
            _settingsService.Save(_settings);
        }

        foreach (var group in _settings.Groups)
        {
            group.PinnedItems ??= [];
            group.ItemOrder ??= [];
            var window = new MainWindow(group, SaveSettings);
            MainWindow ??= window;
            window.Show();
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        SaveSettings();
        base.OnExit(e);
    }

    private void SaveSettings()
    {
        _settingsService.Save(_settings);
    }

    private static DeskNestSettings CreateDefaultSettings()
    {
        var desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        var workArea = SystemParameters.WorkArea;
        var left = workArea.Left + 48;
        var top = workArea.Top + 28;
        const double width = 570;
        const double programsHeight = 310;
        const double filesHeight = 220;
        const double gap = 18;

        return new DeskNestSettings
        {
            SchemaVersion = DeskNestSettings.CurrentSchemaVersion,
            Groups =
            [
                new GroupSettings
                {
                    Name = "程序",
                    Kind = GroupKind.Programs,
                    FolderPath = desktopPath,
                    Left = left,
                    Top = top,
                    Width = width,
                    Height = programsHeight,
                    ExpandedHeight = programsHeight
                },
                new GroupSettings
                {
                    Name = "文件夹",
                    Kind = GroupKind.Files,
                    FolderPath = desktopPath,
                    Left = left,
                    Top = Math.Min(
                        top + programsHeight + gap,
                        Math.Max(workArea.Top, workArea.Bottom - filesHeight - 24)),
                    Width = width,
                    Height = filesHeight,
                    ExpandedHeight = filesHeight
                }
            ]
        };
    }
}
