using TodoManager.Models;
using TodoManager.Services;

var dataDir = Path.Combine(AppContext.BaseDirectory, "Data");
Directory.CreateDirectory(dataDir);

var filePath = Path.Combine(dataDir, "db.json");

var storage = new TaskStorage(filePath);
var db = storage.Load();
var app = new TodoApp(db, storage);

app.Run();

namespace TodoManager.Services
{
    using TodoManager.Models;

    public sealed class TodoApp
    {
        private readonly AppDb _db;
        private readonly TaskStorage _storage;
        private readonly TaskManager _manager;

        private Guid? _currentUserId;

        public TodoApp(AppDb db, TaskStorage storage)
        {
            _db = db;
            _storage = storage;
            _manager = new TaskManager(_db);
            EnsureDefaultUser();
        }

        public void Run()
        {
            while (true)
            {
                Ui.Title($"ToDo Manager  |  User: {CurrentUserDisplay()}");

                Console.WriteLine("=== Users ===");
                Console.WriteLine("U1) Створити користувача");
                Console.WriteLine("U2) Обрати користувача");
                Console.WriteLine();

                Console.WriteLine("=== Tasks ===");
                Console.WriteLine("1) Додати задачу");
                Console.WriteLine("2) Показати всі");
                Console.WriteLine("3) Показати активні");
                Console.WriteLine("4) Показати завершені");
                Console.WriteLine("5) Показати прострочені");
                Console.WriteLine("6) Редагувати (по ShortId)");
                Console.WriteLine("7) Завершити (по ShortId)");
                Console.WriteLine("8) Видалити (по ShortId)");
                Console.WriteLine("9) Пошук");
                Console.WriteLine("10) Сортування (deadline/priority/created)");
                Console.WriteLine("11) Архівувати старі (завершені/видалені > N днів)");
                Console.WriteLine("12) Показати архів");
                Console.WriteLine();

                Console.WriteLine("=== Stats ===");
                Console.WriteLine("S) Статистика");
                Console.WriteLine();

                Console.WriteLine("=== CSV ===");
                Console.WriteLine("C1) Експорт CSV");
                Console.WriteLine("C2) Імпорт CSV");
                Console.WriteLine();

                Console.WriteLine("0) Вихід");

                Console.Write("\nОбери пункт: ");
                var choice = (Console.ReadLine() ?? "").Trim().ToUpperInvariant();

                switch (choice)
                {
                    case "U1":
                        Ui.Title("Створити користувача");
                        CreateUser();
                        SaveNow();
                        Ui.Pause();
                        break;

                    case "U2":
                        Ui.Title("Обрати користувача");
                        SelectUser();
                        Ui.Pause();
                        break;

                    case "1":
                        Ui.Title("Додати задачу");
                        AddTask();
                        SaveNow();
                        Ui.Pause();
                        break;

                    case "2":
                        Ui.Title("Усі задачі");
                        ShowTasks(TaskQuery.ForUser(CurrentUserId).ExcludeArchived().ExcludeDeleted().AllStatuses(), askSort: true);
                        Ui.Pause();
                        break;

                    case "3":
                        Ui.Title("Активні задачі");
                        ShowTasks(TaskQuery.ForUser(CurrentUserId).ExcludeArchived().ExcludeDeleted().OnlyActive(), askSort: true);
                        Ui.Pause();
                        break;

                    case "4":
                        Ui.Title("Завершені задачі");
                        ShowTasks(TaskQuery.ForUser(CurrentUserId).ExcludeArchived().ExcludeDeleted().OnlyCompleted(), askSort: true);
                        Ui.Pause();
                        break;

                    case "5":
                        Ui.Title("Прострочені задачі");
                        ShowTasks(TaskQuery.ForUser(CurrentUserId).ExcludeArchived().ExcludeDeleted().OnlyOverdue(), askSort: true);
                        Ui.Pause();
                        break;

                    case "6":
                        Ui.Title("Редагувати задачу");
                        EditTask();
                        SaveNow();
                        Ui.Pause();
                        break;

                    case "7":
                        Ui.Title("Завершити задачу");
                        CompleteTask();
                        SaveNow();
                        Ui.Pause();
                        break;

                    case "8":
                        Ui.Title("Видалити задачу");
                        DeleteTask();
                        SaveNow();
                        Ui.Pause();
                        break;

                    case "9":
                        Ui.Title("Пошук");
                        SearchTasks();
                        Ui.Pause();
                        break;

                    case "10":
                        Ui.Title("Сортування");
                        ChangeDefaultSort();
                        Ui.Pause();
                        break;

                    case "11":
                        Ui.Title("Архівувати старі");
                        ArchiveOld();
                        SaveNow();
                        Ui.Pause();
                        break;

                    case "12":
                        Ui.Title("Архів");
                        ShowTasks(TaskQuery.ForUser(CurrentUserId).OnlyArchived(), askSort: true);
                        Ui.Pause();
                        break;

                    case "S":
                        Ui.Title("Статистика");
                        ShowStats();
                        Ui.Pause();
                        break;

                    case "C1":
                        Ui.Title("Експорт CSV");
                        ExportCsv();
                        Ui.Pause();
                        break;

                    case "C2":
                        Ui.Title("Імпорт CSV");
                        ImportCsv();
                        SaveNow();
                        Ui.Pause();
                        break;

                    case "0":
                        SaveNow();
                        return;

                    default:
                        Ui.Error("Невірний вибір.");
                        Ui.Pause();
                        break;
                }
            }
        }

        private void EnsureDefaultUser()
        {
            if (_db.Users.Count == 0)
            {
                var user = new User { Name = "Default" };
                _db.Users.Add(user);
                _currentUserId = user.Id;
                SaveNow();
                return;
            }

            _currentUserId ??= _db.Users[0].Id;
        }

        private string CurrentUserDisplay()
        {
            var u = _db.Users.FirstOrDefault(x => x.Id == CurrentUserId);
            return u == null ? "(none)" : $"{u.Name} ({u.Id.ToString("N")[..8]})";
        }

        private Guid CurrentUserId => _currentUserId ?? _db.Users[0].Id;

        private void SaveNow()
        {
            _storage.Save(_db);
            Ui.Success("Збережено (і створено резервну копію, якщо файл існував).");
        }

        private void CreateUser()
        {
            Console.Write("Ім'я користувача: ");
            var name = (Console.ReadLine() ?? "").Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                Ui.Error("Ім'я не може бути порожнім.");
                return;
            }

            var u = new User { Name = name };
            _db.Users.Add(u);
            _currentUserId = u.Id;
            Ui.Success($"Створено користувача: {u.Name} (ShortId: {u.Id.ToString("N")[..8]}) і обрано активним.");
        }

        private void SelectUser()
        {
            if (_db.Users.Count == 0)
            {
                Ui.Warn("Користувачів нема.");
                return;
            }

            Console.WriteLine("Список користувачів:");
            foreach (var u in _db.Users)
                Console.WriteLine($"- {u.Id.ToString("N")[..8]} | {u.Name}");

            Console.Write("\nВведи ShortId користувача: ");
            var sid = (Console.ReadLine() ?? "").Trim().ToLowerInvariant();

            var found = _db.Users.FirstOrDefault(u => u.Id.ToString("N").StartsWith(sid, StringComparison.OrdinalIgnoreCase));
            if (found == null)
            {
                Ui.Error("Користувача не знайдено.");
                return;
            }

            _currentUserId = found.Id;
            Ui.Success($"Обрано: {found.Name}");
        }

        private void AddTask()
        {
            var title = ReadNonEmpty("Назва: ");
            if (title == null) return;

            Console.Write("Опис: ");
            var desc = (Console.ReadLine() ?? "").Trim();

            var deadline = ReadFutureOrNowDeadline();
            if (deadline == null) return;

            var priority = ReadPriority();
            var tags = ReadTags();

            var recurrence = ReadRecurrence();

            var task = new TaskItem
            {
                UserId = CurrentUserId,
                Title = title,
                Description = desc,
                Deadline = deadline.Value,
                Priority = priority,
                Tags = tags,
                Recurrence = recurrence
            };

            _manager.Add(task);
            Ui.Success($"Задачу додано. ShortId: {task.ShortId}");
        }

        private void EditTask()
        {
            var sid = ReadShortId("ShortId задачі: ");
            if (sid == null) return;

            var task = _manager.FindByShortId(sid, CurrentUserId);
            if (task == null)
            {
                Ui.Warn("Задачу не знайдено.");
                return;
            }

            Ui.Info("Enter = не змінювати. Для тегів: порожньо = не змінювати, '-' = очистити.");
            Console.Write($"Назва [{task.Title}]: ");
            var newTitle = Console.ReadLine();

            Console.Write($"Опис [{Ui.Cut(task.Description, 30)}]: ");
            var newDesc = Console.ReadLine();

            DateTime? newDeadline = null;
            Console.Write($"Дедлайн [{task.Deadline:yyyy-MM-dd HH:mm}]: ");
            var dl = Console.ReadLine();
            if (!string.IsNullOrWhiteSpace(dl))
            {
                if (!DateTime.TryParse(dl, out var dt))
                {
                    Ui.Error("Невірний формат дати.");
                    return;
                }
                if (dt < DateTime.Now)
                {
                    Ui.Error("Дедлайн не може бути у минулому.");
                    return;
                }
                newDeadline = dt;
            }

            TaskPriority? newPr = null;
            Console.Write($"Пріоритет (1/2/3) [{(int)task.Priority}]: ");
            var pr = Console.ReadLine();
            if (!string.IsNullOrWhiteSpace(pr))
            {
                newPr = pr switch
                {
                    "1" => TaskPriority.Low,
                    "2" => TaskPriority.Medium,
                    "3" => TaskPriority.High,
                    _ => null
                };
                if (newPr == null)
                {
                    Ui.Error("Невірний пріоритет.");
                    return;
                }
            }

            List<string>? newTags = null;
            Console.Write($"Теги (через кому) [{string.Join(",", task.Tags)}]: ");
            var tagsLine = Console.ReadLine();
            if (!string.IsNullOrWhiteSpace(tagsLine))
            {
                if (tagsLine.Trim() == "-") newTags = new List<string>();
                else newTags = ParseTags(tagsLine);
            }

            RecurrenceType? newRecurrence = null;
            Console.Write($"Повтор (0 none / 1 daily / 2 weekly) [{(int)task.Recurrence}]: ");
            var rec = Console.ReadLine();
            if (!string.IsNullOrWhiteSpace(rec))
            {
                newRecurrence = rec switch
                {
                    "0" => RecurrenceType.None,
                    "1" => RecurrenceType.Daily,
                    "2" => RecurrenceType.Weekly,
                    _ => null
                };
                if (newRecurrence == null)
                {
                    Ui.Error("Невірний вибір повтору.");
                    return;
                }
            }

            var ok = _manager.Update(task.Id,
                title: string.IsNullOrWhiteSpace(newTitle) ? null : newTitle.Trim(),
                description: newDesc == null ? null : newDesc.Trim(), // дозволяє зробити порожнім
                deadline: newDeadline,
                priority: newPr,
                tags: newTags,
                recurrence: newRecurrence
            );

            Ui.Success(ok ? "Оновлено." : "Не вдалося оновити.");
        }

        private void CompleteTask()
        {
            var sid = ReadShortId("ShortId задачі: ");
            if (sid == null) return;

            var ok = _manager.CompleteByShortId(sid, CurrentUserId);
            if (!ok)
            {
                Ui.Warn("Задачу не знайдено або вона вже завершена/видалена.");
                return;
            }

            Ui.Success("Завершено (для повторюваних задач створено наступну).");
        }

        private void DeleteTask()
        {
            var sid = ReadShortId("ShortId задачі: ");
            if (sid == null) return;

            Console.Write("Точно видалити? (y/n): ");
            var confirm = (Console.ReadLine() ?? "").Trim().ToLowerInvariant();
            if (confirm != "y")
            {
                Ui.Warn("Скасовано.");
                return;
            }

            var ok = _manager.DeleteByShortId(sid, CurrentUserId);
            Ui.Success(ok ? "Видалено (soft delete)." : "Не знайдено.");
        }

        private void SearchTasks()
        {
            Console.Write("Запит: ");
            var q = (Console.ReadLine() ?? "").Trim();
            if (q.Length == 0)
            {
                Ui.Warn("Порожній запит.");
                return;
            }

            var result = _manager.Search(CurrentUserId, q)
                .Where(t => !t.IsDeleted && !t.IsArchived);

            ShowTasks(result, askSort: true);
        }

        private void ChangeDefaultSort()
        {
            Ui.Info("1) Deadline  2) Priority  3) CreatedAt");
            Console.Write("Обери: ");
            var x = (Console.ReadLine() ?? "").Trim();
            _db.Settings.DefaultSort = x switch
            {
                "1" => SortMode.Deadline,
                "2" => SortMode.Priority,
                "3" => SortMode.CreatedAt,
                _ => _db.Settings.DefaultSort
            };
            Ui.Success($"Default sort: {_db.Settings.DefaultSort}");
        }

        private void ArchiveOld()
        {
            Console.Write("Архівувати завершені/видалені, що старші за N днів. N = ");
            var input = (Console.ReadLine() ?? "").Trim();
            if (!int.TryParse(input, out var n) || n < 0)
            {
                Ui.Error("N має бути цілим числом >= 0.");
                return;
            }

            var count = _manager.ArchiveOld(CurrentUserId, TimeSpan.FromDays(n));
            Ui.Success($"Архівовано: {count}");
        }

        private void ExportCsv()
        {
            Console.Write("Шлях файлу (наприклад Data/tasks.csv): ");
            var path = (Console.ReadLine() ?? "").Trim();
            if (string.IsNullOrWhiteSpace(path))
            {
                Ui.Error("Шлях порожній.");
                return;
            }

            if (!Path.IsPathRooted(path))
                path = Path.Combine(AppContext.BaseDirectory, path);

            var tasks = _manager.Query(TaskQuery.ForUser(CurrentUserId).ExcludeArchived().ExcludeDeleted().AllStatuses());
            CsvIO.Export(path, tasks);
            Ui.Success($"Експортовано: {path}");
        }

        private void ImportCsv()
        {
            Console.Write("Шлях CSV (наприклад Data/tasks.csv): ");
            var path = (Console.ReadLine() ?? "").Trim();
            if (string.IsNullOrWhiteSpace(path))
            {
                Ui.Error("Шлях порожній.");
                return;
            }

            if (!Path.IsPathRooted(path))
                path = Path.Combine(AppContext.BaseDirectory, path);

            if (!File.Exists(path))
            {
                Ui.Error("Файл не існує.");
                return;
            }

            var imported = CsvIO.Import(path, CurrentUserId);
            var added = 0;
            foreach (var t in imported)
            {
                // валідація: title + deadline
                if (string.IsNullOrWhiteSpace(t.Title)) continue;
                if (t.Deadline < DateTime.Now) continue;

                _manager.Add(t);
                added++;
            }

            Ui.Success($"Імпортовано задач: {added}");
        }

        private void ShowStats()
        {
            var stats = _manager.GetStats(CurrentUserId, DateTime.Now.AddDays(-7), DateTime.Now);
            Ui.Info($"За останні 7 днів:");
            Console.WriteLine($"- Завершено: {stats.CompletedLast7Days}");
            Console.WriteLine($"- Створено: {stats.CreatedLast7Days}");
            Console.WriteLine($"- Прострочені зараз: {stats.OverdueNow}");
            Console.WriteLine($"- Активні зараз: {stats.ActiveNow}");
            Console.WriteLine($"- Топ пріоритети (активні): High={stats.ActiveHigh}, Medium={stats.ActiveMedium}, Low={stats.ActiveLow}");
        }

        private void ShowTasks(IEnumerable<TaskItem> tasks, bool askSort)
        {
            var mode = _db.Settings.DefaultSort;

            if (askSort)
            {
                Ui.Info($"Default sort = {mode}.  (Enter = default, 1 deadline, 2 priority, 3 created)");
                Console.Write("Sort: ");
                var x = (Console.ReadLine() ?? "").Trim();
                mode = x switch
                {
                    "" => mode,
                    "1" => SortMode.Deadline,
                    "2" => SortMode.Priority,
                    "3" => SortMode.CreatedAt,
                    _ => mode
                };
            }

            var ordered = TaskSorter.Sort(tasks, mode);
            PrintTasks(ordered);
        }

        private void ShowTasks(TaskQuery q, bool askSort)
        {
            var tasks = _manager.Query(q);
            ShowTasks(tasks, askSort);
        }

        private static void PrintTasks(IEnumerable<TaskItem> tasks)
        {
            var list = tasks.ToList();
            if (list.Count == 0)
            {
                Ui.Warn("Немає задач.");
                return;
            }

            const int wId = 8;
            const int wTitle = 20;
            const int wDeadline = 16;
            const int wPr = 8;
            const int wStatus = 10;
            const int wTags = 16;
            const int wRec = 6;

            Console.ForegroundColor = ConsoleColor.DarkCyan;
            Console.WriteLine(
                $"{Pad("Id", wId)} " +
                $"{Pad("Title", wTitle)} " +
                $"{Pad("Deadline", wDeadline)} " +
                $"{Pad("Pr", wPr)} " +
                $"{Pad("Status", wStatus)} " +
                $"{Pad("Tags", wTags)} " +
                $"{Pad("Rec", wRec)} " +
                $"Desc");
            Console.ResetColor();

            Console.WriteLine(new string('-', 110));

            foreach (var t in list)
            {
                Console.Write($"{Pad(t.ShortId, wId)} ");
                Console.Write($"{Pad(Ui.Cut(t.Title, wTitle), wTitle)} ");
                Console.Write($"{Pad(t.Deadline.ToString("yyyy-MM-dd HH:mm"), wDeadline)} ");

                Ui.WritePriority(t.Priority, wPr);
                Console.Write(" ");

                Ui.WriteStatus(t, wStatus);
                Console.Write(" ");

                var tags = string.Join(",", t.Tags);
                Console.Write($"{Pad(Ui.Cut(tags, wTags), wTags)} ");

                Console.Write($"{Pad(t.Recurrence.ToString().ToLowerInvariant(), wRec)} ");
                Console.WriteLine(Ui.Cut(t.Description, 40));
            }

            static string Pad(string s, int width) => (s ?? "").PadRight(width);
        }

        private static string? ReadNonEmpty(string prompt)
        {
            Console.Write(prompt);
            var s = (Console.ReadLine() ?? "").Trim();
            if (string.IsNullOrWhiteSpace(s))
            {
                Ui.Error("Поле не може бути порожнім.");
                return null;
            }
            return s;
        }

        private static DateTime? ReadFutureOrNowDeadline()
        {
            while (true)
            {
                Console.Write("Дедлайн (формат: 2025-12-31 18:30): ");
                var input = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(input))
                {
                    Ui.Error("Дедлайн обов'язковий.");
                    return null;
                }

                if (!DateTime.TryParse(input, out var dt))
                {
                    Ui.Error("Невірний формат. Спробуй ще раз.");
                    continue;
                }

                if (dt < DateTime.Now)
                {
                    Ui.Error("Дедлайн не може бути у минулому.");
                    continue;
                }

                return dt;
            }
        }

        private static TaskPriority ReadPriority()
        {
            while (true)
            {
                Console.WriteLine("Пріоритет: 1) Low  2) Medium  3) High");
                Console.Write("Обери 1-3: ");
                var input = (Console.ReadLine() ?? "").Trim();
                if (input == "1") return TaskPriority.Low;
                if (input == "2") return TaskPriority.Medium;
                if (input == "3") return TaskPriority.High;
                Ui.Error("Невірний вибір.");
            }
        }

        private static List<string> ReadTags()
        {
            Console.Write("Теги/категорії (через кому, приклад: School, Gym, Home) або Enter: ");
            var line = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(line)) return new List<string>();
            return ParseTags(line);
        }

        private static List<string> ParseTags(string line)
        {
            return line.Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(x => x.Trim())
                .Where(x => x.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static RecurrenceType ReadRecurrence()
        {
            while (true)
            {
                Console.WriteLine("Повторюваність: 0) None  1) Daily  2) Weekly");
                Console.Write("Обери 0-2: ");
                var input = (Console.ReadLine() ?? "").Trim();
                if (input == "0") return RecurrenceType.None;
                if (input == "1") return RecurrenceType.Daily;
                if (input == "2") return RecurrenceType.Weekly;
                Ui.Error("Невірний вибір.");
            }
        }

        private static string? ReadShortId(string prompt)
        {
            Console.Write(prompt);
            var s = (Console.ReadLine() ?? "").Trim().ToLowerInvariant();
            if (s.Length != 8 || s.Any(ch => !"0123456789abcdef".Contains(ch)))
            {
                Ui.Error("ShortId має бути 8 символів hex (0-9, a-f).");
                return null;
            }
            return s;
        }
    }

    internal static class Ui
    {
        public static void Title(string text)
        {
            Console.Clear();
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine(text);
            Console.ResetColor();
            Console.WriteLine(new string('=', text.Length));
            Console.WriteLine();
        }

        public static void Info(string text)
        {
            Console.ForegroundColor = ConsoleColor.Gray;
            Console.WriteLine(text);
            Console.ResetColor();
        }

        public static void Success(string text)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine(text);
            Console.ResetColor();
        }

        public static void Warn(string text)
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine(text);
            Console.ResetColor();
        }

        public static void Error(string text)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine(text);
            Console.ResetColor();
        }

        public static void Pause()
        {
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.WriteLine("\nНатисни Enter щоб продовжити...");
            Console.ResetColor();
            Console.ReadLine();
        }

        public static string Cut(string s, int max)
        {
            if (string.IsNullOrEmpty(s)) return "";
            if (s.Length <= max) return s;
            return s[..(max - 1)] + "…";
        }

        public static void WritePriority(TaskPriority p, int width)
        {
            var text = p.ToString();
            Console.ForegroundColor = p switch
            {
                TaskPriority.Low => ConsoleColor.Green,
                TaskPriority.Medium => ConsoleColor.Yellow,
                TaskPriority.High => ConsoleColor.Red,
                _ => ConsoleColor.Gray
            };
            Console.Write(text.PadRight(width));
            Console.ResetColor();
        }

        public static void WriteStatus(TaskItem t, int width)
        {
            string text;
            ConsoleColor color;

            if (t.IsArchived)
            {
                text = "Archived";
                color = ConsoleColor.DarkGray;
            }
            else if (t.IsDeleted)
            {
                text = "Deleted";
                color = ConsoleColor.DarkRed;
            }
            else if (t.Status == TodoStatus.Completed)
            {
                text = "Done";
                color = ConsoleColor.Green;
            }
            else if (t.IsOverdue)
            {
                text = "Overdue";
                color = ConsoleColor.Red;
            }
            else
            {
                text = "Active";
                color = ConsoleColor.Cyan;
            }

            Console.ForegroundColor = color;
            Console.Write(text.PadRight(width));
            Console.ResetColor();
        }
    }
}
