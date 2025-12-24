using System.Text;
using TodoManager.Models;

namespace TodoManager.Services;

public static class CsvIO
{
    // CSV columns:
    // Title,Description,Deadline,Priority,Tags,Recurrence
    public static void Export(string path, IEnumerable<TaskItem> tasks)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        var sb = new StringBuilder();
        sb.AppendLine("Title,Description,Deadline,Priority,Tags,Recurrence");

        foreach (var t in tasks)
        {
            var title = Escape(t.Title);
            var desc = Escape(t.Description);
            var deadline = Escape(t.Deadline.ToString("yyyy-MM-dd HH:mm"));
            var priority = ((int)t.Priority).ToString();
            var tags = Escape(string.Join(";", t.Tags)); // tags inside one csv cell
            var recurrence = ((int)t.Recurrence).ToString();

            sb.AppendLine($"{title},{desc},{deadline},{priority},{tags},{recurrence}");
        }

        File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
    }

    public static List<TaskItem> Import(string path, Guid userId)
    {
        var lines = File.ReadAllLines(path, Encoding.UTF8).ToList();
        if (lines.Count == 0) return new List<TaskItem>();

        // skip header if present
        var start = 0;
        if (lines[0].StartsWith("Title,", StringComparison.OrdinalIgnoreCase))
            start = 1;

        var result = new List<TaskItem>();

        for (var i = start; i < lines.Count; i++)
        {
            var line = lines[i];
            if (string.IsNullOrWhiteSpace(line)) continue;

            var cols = SplitCsvLine(line);
            if (cols.Count < 6) continue;

            var title = cols[0].Trim();
            var desc = cols[1].Trim();

            if (!DateTime.TryParse(cols[2].Trim(), out var deadline)) continue;

            var pr = ParseInt(cols[3].Trim());
            var priority = pr switch
            {
                1 => TaskPriority.Low,
                2 => TaskPriority.Medium,
                3 => TaskPriority.High,
                _ => TaskPriority.Medium
            };

            var tags = cols[4].Trim();
            var tagList = tags.Length == 0
                ? new List<string>()
                : tags.Split(';', StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim()).Where(x => x.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

            var recInt = ParseInt(cols[5].Trim());
            var recurrence = recInt switch
            {
                1 => RecurrenceType.Daily,
                2 => RecurrenceType.Weekly,
                _ => RecurrenceType.None
            };

            result.Add(new TaskItem
            {
                UserId = userId,
                Title = title,
                Description = desc,
                CreatedAt = DateTime.Now,
                Deadline = deadline,
                Priority = priority,
                Tags = tagList,
                Recurrence = recurrence
            });
        }

        return result;
    }

    private static int ParseInt(string s) => int.TryParse(s, out var x) ? x : 0;

    private static string Escape(string s)
    {
        s ??= "";
        var needsQuotes = s.Contains(',') || s.Contains('"') || s.Contains('\n') || s.Contains('\r');
        if (!needsQuotes) return s;

        return "\"" + s.Replace("\"", "\"\"") + "\"";
    }

    // Minimal CSV splitter supporting quotes
    private static List<string> SplitCsvLine(string line)
    {
        var res = new List<string>();
        var sb = new StringBuilder();
        var inQuotes = false;

        for (int i = 0; i < line.Length; i++)
        {
            var c = line[i];

            if (inQuotes)
            {
                if (c == '"')
                {
                    // escaped quote
                    if (i + 1 < line.Length && line[i + 1] == '"')
                    {
                        sb.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    sb.Append(c);
                }
            }
            else
            {
                if (c == ',')
                {
                    res.Add(sb.ToString());
                    sb.Clear();
                }
                else if (c == '"')
                {
                    inQuotes = true;
                }
                else
                {
                    sb.Append(c);
                }
            }
        }

        res.Add(sb.ToString());
        return res;
    }
}
