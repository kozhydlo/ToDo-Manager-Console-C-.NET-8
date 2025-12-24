using System.Text.Json;
using TodoManager.Models;

namespace TodoManager.Services;

public class TaskStorage
{
    private readonly string _filePath;

    public TaskStorage(string filePath)
    {
        _filePath = filePath;
    }

    public AppDb Load()
    {
        if (!File.Exists(_filePath))
            return new AppDb();

        var json = File.ReadAllText(_filePath);
        if (string.IsNullOrWhiteSpace(json))
            return new AppDb();

        var db = JsonSerializer.Deserialize<AppDb>(json);
        return db ?? new AppDb();
    }

    public void Save(AppDb db)
    {
        BackupIfExists();

        var options = new JsonSerializerOptions
        {
            WriteIndented = true
        };

        var json = JsonSerializer.Serialize(db, options);
        File.WriteAllText(_filePath, json);
    }

    private void BackupIfExists()
    {
        if (!File.Exists(_filePath)) return;

        var dir = Path.GetDirectoryName(_filePath)!;
        var name = Path.GetFileNameWithoutExtension(_filePath);
        var ext = Path.GetExtension(_filePath);

        var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        var backupPath = Path.Combine(dir, $"{name}.backup_{timestamp}{ext}");

        File.Copy(_filePath, backupPath, overwrite: true);
    }
}