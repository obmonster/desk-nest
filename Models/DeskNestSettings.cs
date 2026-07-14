namespace DeskNest.Models;

public sealed class DeskNestSettings
{
    public const int CurrentSchemaVersion = 3;

    public int SchemaVersion { get; set; }

    public List<GroupSettings> Groups { get; set; } = [];
}

public sealed class GroupSettings
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    public string Name { get; set; } = "新分组";

    public GroupKind Kind { get; set; } = GroupKind.All;

    public string FolderPath { get; set; } = Environment.GetFolderPath(
        Environment.SpecialFolder.DesktopDirectory);

    public List<string> PinnedItems { get; set; } = [];

    public List<string> ItemOrder { get; set; } = [];

    public double Left { get; set; }

    public double Top { get; set; }

    public double Width { get; set; } = 570;

    public double Height { get; set; } = 280;

    public double ExpandedHeight { get; set; } = 280;

    public bool IsCollapsed { get; set; }
}

public enum GroupKind
{
    All,
    Programs,
    Files
}
