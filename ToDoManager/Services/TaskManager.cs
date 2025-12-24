using TodoManager.Models;

namespace TodoManager.Services;

public sealed class TaskManager
{
    private readonly AppDb _db;

    public TaskManager(AppDb db) => _db = db;

    public void Add(TaskItem task)
    {
        // validation
        if (string.IsNullOrWhiteSpace(task.Title)) throw new ArgumentException("Title is required.");
        if (task.Deadline < DateTime.Now) throw new ArgumentException("Deadline cannot be in the past.");

        _db.Tasks.Add(task);
    }

    public TaskItem? FindByShortId(string shortId, Guid userId)
    {
        return _db.Tasks.FirstOrDefault(t =>
            t.UserId == userId &&
            t.Id.ToString("N").StartsWith(shortId, StringComparison.OrdinalIgnoreCase));
    }

    public IEnumerable<TaskItem> Query(TaskQuery q)
    {
        IEnumerable<TaskItem> tasks = _db.Tasks.Where(t => t.UserId == q.UserId);

        if (!q.IncludeDeleted) tasks = tasks.Where(t => !t.IsDeleted);
        if (!q.IncludeArchived) tasks = tasks.Where(t => !t.IsArchived);

        if (q.OnlyArchivedFlag) tasks = tasks.Where(t => t.IsArchived);

        if (q.FilterOverdue)
            tasks = tasks.Where(t => t.IsOverdue);

        else if (q.FilterActive)
            tasks = tasks.Where(t => !t.IsDeleted && !t.IsArchived && t.Status == TodoStatus.Active && !t.IsOverdue);

        else if (q.FilterCompleted)
            tasks = tasks.Where(t => !t.IsDeleted && !t.IsArchived && t.Status == TodoStatus.Completed);

        return tasks;
    }

    public IEnumerable<TaskItem> Search(Guid userId, string query)
    {
        query = query.Trim();
        if (query.Length == 0) return Enumerable.Empty<TaskItem>();

        return _db.Tasks.Where(t =>
            t.UserId == userId &&
            !t.IsDeleted &&
            !t.IsArchived &&
            (t.Title.Contains(query, StringComparison.OrdinalIgnoreCase) ||
             t.Description.Contains(query, StringComparison.OrdinalIgnoreCase)));
    }

    public bool Update(Guid taskId, string? title, string? description, DateTime? deadline, TaskPriority? priority, List<string>? tags, RecurrenceType? recurrence)
    {
        var t = _db.Tasks.FirstOrDefault(x => x.Id == taskId);
        if (t == null) return false;
        if (t.IsDeleted || t.IsArchived) return false;

        if (title != null)
        {
            if (string.IsNullOrWhiteSpace(title)) return false;
            t.Title = title.Trim();
        }

        if (description != null)
            t.Description = description.Trim();

        if (deadline.HasValue)
        {
            if (deadline.Value < DateTime.Now) return false;
            t.Deadline = deadline.Value;
        }

        if (priority.HasValue)
            t.Priority = priority.Value;

        if (tags != null)
            t.Tags = tags;

        if (recurrence.HasValue)
            t.Recurrence = recurrence.Value;

        return true;
    }

    public bool CompleteByShortId(string shortId, Guid userId)
    {
        var t = FindByShortId(shortId, userId);
        if (t == null) return false;
        if (t.IsDeleted || t.IsArchived) return false;
        if (t.Status == TodoStatus.Completed) return false;

        t.Status = TodoStatus.Completed;
        t.CompletedAt = DateTime.Now;

        // recurrence: create next
        if (t.Recurrence != RecurrenceType.None)
        {
            var nextDeadline = t.Recurrence switch
            {
                RecurrenceType.Daily => t.Deadline.AddDays(1),
                RecurrenceType.Weekly => t.Deadline.AddDays(7),
                _ => t.Deadline
            };

            // ensure next is in future relative to now; if task was scheduled in past/far past, move forward
            while (nextDeadline < DateTime.Now)
                nextDeadline = t.Recurrence == RecurrenceType.Daily ? nextDeadline.AddDays(1) : nextDeadline.AddDays(7);

            var next = new TaskItem
            {
                UserId = t.UserId,
                Title = t.Title,
                Description = t.Description,
                CreatedAt = DateTime.Now,
                Deadline = nextDeadline,
                Priority = t.Priority,
                Tags = new List<string>(t.Tags),
                Recurrence = t.Recurrence,
                Status = TodoStatus.Active
            };

            _db.Tasks.Add(next);
        }

        return true;
    }

    public bool DeleteByShortId(string shortId, Guid userId)
    {
        var t = FindByShortId(shortId, userId);
        if (t == null) return false;
        if (t.IsArchived) return false;

        t.IsDeleted = true;
        t.DeletedAt = DateTime.Now;
        return true;
    }

    public int ArchiveOld(Guid userId, TimeSpan olderThan)
    {
        var now = DateTime.Now;
        var threshold = now - olderThan;

        var candidates = _db.Tasks.Where(t =>
            t.UserId == userId &&
            !t.IsArchived &&
            (
                (t.IsDeleted && t.DeletedAt.HasValue && t.DeletedAt.Value < threshold) ||
                (t.Status == TodoStatus.Completed && t.CompletedAt.HasValue && t.CompletedAt.Value < threshold)
            )).ToList();

        foreach (var t in candidates)
        {
            t.IsArchived = true;
            t.ArchivedAt = now;
        }

        return candidates.Count;
    }

    public StatsSnapshot GetStats(Guid userId, DateTime from, DateTime to)
    {
        var tasks = _db.Tasks.Where(t => t.UserId == userId).ToList();

        var completed = tasks.Count(t =>
            t.CompletedAt.HasValue &&
            t.CompletedAt.Value >= from &&
            t.CompletedAt.Value <= to);

        var created = tasks.Count(t => t.CreatedAt >= from && t.CreatedAt <= to);

        var overdueNow = tasks.Count(t => t.IsOverdue);
        var activeNow = tasks.Count(t => !t.IsDeleted && !t.IsArchived && t.Status == TodoStatus.Active && !t.IsOverdue);

        var activeHigh = tasks.Count(t => !t.IsDeleted && !t.IsArchived && t.Status == TodoStatus.Active && !t.IsOverdue && t.Priority == TaskPriority.High);
        var activeMedium = tasks.Count(t => !t.IsDeleted && !t.IsArchived && t.Status == TodoStatus.Active && !t.IsOverdue && t.Priority == TaskPriority.Medium);
        var activeLow = tasks.Count(t => !t.IsDeleted && !t.IsArchived && t.Status == TodoStatus.Active && !t.IsOverdue && t.Priority == TaskPriority.Low);

        return new StatsSnapshot
        {
            CompletedLast7Days = completed,
            CreatedLast7Days = created,
            OverdueNow = overdueNow,
            ActiveNow = activeNow,
            ActiveHigh = activeHigh,
            ActiveMedium = activeMedium,
            ActiveLow = activeLow
        };
    }
}

public sealed class StatsSnapshot
{
    public int CompletedLast7Days { get; set; }
    public int CreatedLast7Days { get; set; }
    public int OverdueNow { get; set; }
    public int ActiveNow { get; set; }
    public int ActiveHigh { get; set; }
    public int ActiveMedium { get; set; }
    public int ActiveLow { get; set; }
}
