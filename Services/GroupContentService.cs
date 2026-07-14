using System.IO;
using DeskNest.Models;

namespace DeskNest.Services;

public static class GroupContentService
{
    private static readonly string[] ProgramExtensions =
    [
        ".lnk", ".url", ".exe", ".appref-ms", ".bat", ".cmd", ".msi"
    ];

    public static IReadOnlyList<GroupSource> GetSources(GroupSettings settings)
    {
        if (settings.Kind == GroupKind.Programs)
        {
            return NormalizeSources(
            [
                Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory)
            ]);
        }

        return NormalizeSources([settings.FolderPath]);
    }

    public static IReadOnlyList<FileItem> Discover(GroupSettings settings)
    {
        var items = new Dictionary<string, FileItem>(StringComparer.OrdinalIgnoreCase);

        foreach (var source in GetSources(settings))
        {
            DirectoryInfo directory;
            try
            {
                directory = new DirectoryInfo(source.Path);
                foreach (var entry in directory.EnumerateFileSystemInfos())
                {
                    AddEntry(settings.Kind, items, entry);
                }
            }
            catch (Exception exception) when (
                exception is DirectoryNotFoundException
                or UnauthorizedAccessException
                or IOException)
            {
                // Other sources can still be displayed.
            }
        }

        return items.Values
            .OrderByDescending(item => item.IsDirectory)
            .ThenBy(item => item.DisplayName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    private static void AddEntry(
        GroupKind kind,
        IDictionary<string, FileItem> items,
        FileSystemInfo entry)
    {
        if (entry.Attributes.HasFlag(FileAttributes.Hidden)
            || entry.Attributes.HasFlag(FileAttributes.System))
        {
            return;
        }

        var isProgram = IsProgram(entry, out var shortcutTarget);
        if ((kind == GroupKind.Programs && !isProgram)
            || (kind == GroupKind.Files && isProgram))
        {
            return;
        }

        var key = shortcutTarget is null
            ? entry.FullName
            : $"{shortcutTarget.Path}|{shortcutTarget.Arguments}";
        items.TryAdd(key, new FileItem
        {
            Name = entry.Name,
            FullPath = entry.FullName,
            IsDirectory = entry is DirectoryInfo
                || shortcutTarget is not null && Directory.Exists(shortcutTarget.Path),
            Icon = ShellIconService.GetIcon(entry.FullName)
        });
    }

    private static bool IsProgram(FileSystemInfo entry, out ShortcutTarget? shortcutTarget)
    {
        shortcutTarget = null;
        if (entry is DirectoryInfo)
        {
            return false;
        }

        var extension = Path.GetExtension(entry.Name);
        if (!ProgramExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
        {
            return false;
        }

        if (extension.Equals(".lnk", StringComparison.OrdinalIgnoreCase))
        {
            shortcutTarget = ShortcutService.Resolve(entry.FullName);
            if (shortcutTarget is not null && Directory.Exists(shortcutTarget.Path))
            {
                return false;
            }
        }

        return true;
    }

    private static IReadOnlyList<GroupSource> NormalizeSources(IEnumerable<string> paths)
    {
        return paths
            .Where(path => !string.IsNullOrWhiteSpace(path) && Directory.Exists(path))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(path => new GroupSource(Path.GetFullPath(path)))
            .ToList();
    }
}

public sealed record GroupSource(string Path);
