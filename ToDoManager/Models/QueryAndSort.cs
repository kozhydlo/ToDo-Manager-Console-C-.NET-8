namespace TodoManager.Models;

public enum SortMode
{
    Deadline = 1,
    Priority = 2,
    CreatedAt = 3
}

public sealed class TaskQuery
{
    public Guid UserId { get; init; }

    public bool IncludeArchived { get; private set; } = false;
    public bool IncludeDeleted { get; private set; } = false;

    public bool OnlyArchivedFlag { get; private set; } = false;

    public bool FilterActive { get; private set; } = false;
    public bool FilterCompleted { get; private set; } = false;
    public bool FilterOverdue { get; private set; } = false;

    private TaskQuery(Guid userId) => UserId = userId;

    public static TaskQuery ForUser(Guid userId) => new(userId);

    public TaskQuery ExcludeArchived() { IncludeArchived = false; OnlyArchivedFlag = false; return this; }
    public TaskQuery ExcludeDeleted() { IncludeDeleted = false; return this; }
    public TaskQuery OnlyArchived() { OnlyArchivedFlag = true; IncludeArchived = true; return this; }

    public TaskQuery AllStatuses() { FilterActive = FilterCompleted = FilterOverdue = false; return this; }
    public TaskQuery OnlyActive() { FilterActive = true; FilterCompleted = FilterOverdue = false; return this; }
    public TaskQuery OnlyCompleted() { FilterCompleted = true; FilterActive = FilterOverdue = false; return this; }
    public TaskQuery OnlyOverdue() { FilterOverdue = true; FilterActive = FilterCompleted = false; return this; }
}