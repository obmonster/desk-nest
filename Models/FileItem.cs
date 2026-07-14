using System.IO;
using System.Windows;
using System.Windows.Media;

namespace DeskNest.Models;

public sealed class FileItem
{
    public required string Name { get; init; }

    public required string FullPath { get; init; }

    public required bool IsDirectory { get; init; }

    public string? LaunchFileName { get; init; }

    public string? LaunchArguments { get; init; }

    public ImageSource? Icon { get; init; }

    public string DisplayName
    {
        get
        {
            var extension = Path.GetExtension(Name);
            var displayName = extension.Equals(".lnk", StringComparison.OrdinalIgnoreCase)
                || extension.Equals(".url", StringComparison.OrdinalIgnoreCase)
                || extension.Equals(".appref-ms", StringComparison.OrdinalIgnoreCase)
                    ? Path.GetFileNameWithoutExtension(Name)
                    : Name;
            return displayName.Length > 22
                ? $"{displayName[..20]}…"
                : displayName;
        }
    }

    public Visibility FallbackVisibility => Icon is null
        ? Visibility.Visible
        : Visibility.Collapsed;

    public string Kind => IsDirectory ? "文件夹" : "文件";

    public string Glyph => IsDirectory ? "\uE8B7" : "\uE8A5";

    public Brush AccentBrush => IsDirectory
        ? new SolidColorBrush(Color.FromRgb(255, 204, 102))
        : new SolidColorBrush(Color.FromRgb(142, 202, 255));
}
