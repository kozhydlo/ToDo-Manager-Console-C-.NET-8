namespace TodoManager.Models;

public enum TaskPriority
{
    Low = 1,
    Medium = 2,
    High = 3
}

public enum TodoStatus
{
    Active = 1,
    Completed = 2
}

public enum RecurrenceType
{
    None = 0,
    Daily = 1,
    Weekly = 2
}

public class TaskItem
{
    public Guid Id { get; set; } = Guid.NewGuid();

    // multi-users
    public Guid UserId { get; set; }

    // data
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime Deadline { get; set; }
    public TaskPriority Priority { get; set; }

    // tags/categories
    public List<string> Tags { get; set; } = new();

    // status
    public TodoStatus Status { get; set; } = TodoStatus.Active;
    public DateTime? CompletedAt { get; set; }

    // recurrence
    public RecurrenceType Recurrence { get; set; } = RecurrenceType.None;

    // soft delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }

    // archive (completed/deleted older than N days)
    public bool IsArchived { get; set; }
    public DateTime? ArchivedAt { get; set; }

    public string ShortId => Id.ToString("N")[..8];
    public bool IsOverdue => !IsArchived && !IsDeleted && Status == TodoStatus.Active && DateTime.Now > Deadline;
}