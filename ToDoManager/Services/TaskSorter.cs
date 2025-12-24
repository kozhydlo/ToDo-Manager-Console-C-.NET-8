using TodoManager.Models;

namespace TodoManager.Services;

public static class TaskSorter
{
    public static IEnumerable<TaskItem> Sort(IEnumerable<TaskItem> tasks, SortMode mode)
    {
        return mode switch
        {
            SortMode.Priority => tasks
                .OrderByDescending(t => t.Priority)   // High first
                .ThenBy(t => t.Deadline),

            SortMode.CreatedAt => tasks
                .OrderByDescending(t => t.CreatedAt),

            _ => tasks
                .OrderBy(t => t.Deadline)
        };
    }
}