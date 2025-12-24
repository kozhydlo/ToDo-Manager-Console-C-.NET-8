namespace TodoManager.Models;

public class AppDb
{
    public List<User> Users { get; set; } = new();
    public List<TaskItem> Tasks { get; set; } = new();
    public AppSettings Settings { get; set; } = new();
}

public class AppSettings
{
    public SortMode DefaultSort { get; set; } = SortMode.Deadline;
}