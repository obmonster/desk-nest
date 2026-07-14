namespace DeskNest.Models;

[Serializable]
public sealed record DeskNestDragPayload(string GroupId, string ItemPath);
