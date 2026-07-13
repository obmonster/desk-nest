namespace DesktopGroups.Models;

public sealed class FileItem
{
    public required string Name { get; init; }

    public required string FullPath { get; init; }

    public required bool IsDirectory { get; init; }

    public string Kind => IsDirectory ? "文件夹" : "文件";
}
