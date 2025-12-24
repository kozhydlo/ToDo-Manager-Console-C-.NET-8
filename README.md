# ToDo Manager (Console) — C# / .NET 8

A feature-rich console-based ToDo application built with **C# and .NET 8**.  
It supports **multiple users**, **task filtering**, **search**, **sorting**, **tags**, **recurring tasks**, **archiving**, **stats**, **JSON persistence with automatic backups**, and **CSV import/export**.

> Designed as a learning project with clean separation between **Models** (data), **Services** (logic), and **Console UI** (Program).

---

## Table of Contents
- [Features](#features)
- [Screens](#screens)
- [Tech Stack](#tech-stack)
- [Project Structure](#project-structure)
- [Getting Started](#getting-started)
  - [Requirements](#requirements)
  - [Run](#run)
- [How Data Is Stored](#how-data-is-stored)
  - [JSON database](#json-database)
  - [Automatic backups](#automatic-backups)
- [Usage Guide](#usage-guide)
  - [Users](#users)
  - [Tasks](#tasks)
  - [Archive](#archive)
  - [Statistics](#statistics)
- [CSV Import/Export](#csv-importexport)
  - [CSV format](#csv-format)
  - [Examples](#examples)
- [Design Notes](#design-notes)
- [Roadmap](#roadmap)
- [Contributing](#contributing)
- [License](#license)

---

## Features

### Core Task Management
- Create tasks with:
  - **Title**
  - **Description**
  - **Deadline**
  - **Priority** (Low / Medium / High)
- Task statuses:
  - **Active**
  - **Completed**
  - **Overdue** (computed automatically)
- Edit tasks (partial update supported: press Enter to keep existing values)
- Soft delete tasks (tasks are not removed from the database file)

### Productivity Tools
- Filter tasks:
  - All
  - Active
  - Completed
  - Overdue
- Search by **title** or **description**
- Sorting:
  - By **deadline**
  - By **priority**
  - By **created date**
- Tags/Categories (e.g. `School`, `Gym`, `Home`)
- Recurring tasks:
  - **Daily**
  - **Weekly**
  - When a recurring task is completed, the next occurrence is created automatically.

### Multi-user Support
- Create multiple user profiles
- Switch active user in the UI
- Each user's tasks are isolated

### Archiving
- Archive old tasks that are:
  - Completed **older than N days**, or
  - Deleted **older than N days**
- View archived tasks separately

### Statistics
- Last 7 days:
  - Tasks created
  - Tasks completed
- Current snapshot:
  - Active now
  - Overdue now
  - Active split by priority

### Persistence & Reliability
- Stores everything in a single JSON file:
  - `Data/db.json`
- Creates automatic timestamped backups before each overwrite

### CSV Import/Export
- Export tasks to CSV
- Import tasks from CSV (with validation)

---

## Screens

Console UI includes:
- Clean menu navigation
- Colored statuses and priority indicators
- Table-like task list with aligned columns and truncated long text

---

## Tech Stack
- **C# 12**
- **.NET 8**
- `System.Text.Json` for JSON persistence
- No external packages required

---

## Project Structure
```
.
├─ Program.cs
├─ Models/
│  ├─ AppDb.cs
│  ├─ User.cs
│  ├─ TaskItem.cs
│  └─ QueryAndSort.cs
└─ Services/
   ├─ TaskStorage.cs
   ├─ TaskManager.cs
   ├─ TaskSorter.cs
   └─ CsvIO.cs
```

### Folder responsibilities
- **Models/**: Data structures (what the app stores)
- **Services/**: Business logic (how the app behaves)
- **Program.cs**: Console UI + input parsing + calling services

---

## Getting Started

### Requirements
- Install **.NET 8 SDK**
- Any IDE (JetBrains Rider recommended on macOS) or terminal

### Run
From the project folder:
```bash
dotnet restore
dotnet run
```

---

## How Data Is Stored

### JSON database
All data is saved into:
```
Data/db.json
```
It contains:
- Users
- Tasks
- App settings (e.g., default sorting)

### Automatic backups
Before each save, if `db.json` already exists, the app creates:
```
Data/db.backup_YYYYMMDD_HHMMSS.json
```
This helps recover data if something goes wrong.

**To reset everything**, delete the `Data/` folder.

---

## Usage Guide

### Users
- **U1**: Create a new user
- **U2**: Select an existing user (by ShortId)

Each user has a unique `Guid` internally, but the UI shows a `ShortId` (first 8 hex characters).

### Tasks
Common actions:
- **1** Add task
- **2** Show all tasks
- **3** Show active tasks
- **4** Show completed tasks
- **5** Show overdue tasks
- **6** Edit task by ShortId
- **7** Complete task by ShortId (creates next for recurring tasks)
- **8** Delete task by ShortId (soft delete)
- **9** Search tasks
- **10** Choose sorting

#### Validation rules
- Title must not be empty
- Deadline must not be in the past (for new tasks and edits)
- Import also validates title and deadline

### Archive
- **11** Archive old tasks by age (N days)
- **12** View archived tasks

Archiving targets tasks that are:
- Completed and older than N days
- Deleted and older than N days

Archived tasks remain in JSON but are excluded from normal views by default.

### Statistics
**S** shows:
- Created last 7 days
- Completed last 7 days
- Overdue now
- Active now
- Active by priority (High/Medium/Low)

---

## CSV Import/Export

### CSV format
Header:
```
Title,Description,Deadline,Priority,Tags,Recurrence
```

Value rules:
- **Deadline**: `yyyy-MM-dd HH:mm` (example: `2025-12-31 18:30`)
- **Priority**: `1`=Low, `2`=Medium, `3`=High
- **Recurrence**: `0`=None, `1`=Daily, `2`=Weekly
- **Tags**: stored in a single cell separated by semicolons `;`
  - Example: `School;Gym;Home`

### Examples
Example row:
```
Study C#,Read about enums and classes,2025-12-31 18:30,2,School;Programming,0
```

**Export**:
- Menu **C1** → choose path like `Data/tasks.csv`

**Import**:
- Menu **C2** → choose path like `Data/tasks.csv`
- Imported tasks are assigned to the currently selected user
- Invalid rows (empty title, past deadline, invalid date) are skipped

---

## Design Notes

### Why soft delete?
Soft delete prevents accidental permanent loss. Deleted tasks can still be archived later.

### Why ShortId?
Typing full GUIDs in the console is inconvenient. ShortId is the first 8 characters of a GUID (still usually unique enough for learning projects).

### Separation of concerns
- **UI** handles user input and output
- **Services** handle logic
- **Models** describe data

This makes it easy to later migrate the same logic to:
- Web API (ASP.NET Core)
- Desktop UI (Avalonia)
- Web UI (Blazor / React)

---

## Roadmap

Ideas for future upgrades:
- ASP.NET Core Minimal API backend (GET/POST/PUT endpoints)
- Authentication (passwords, user sessions)
- Unit tests for `TaskManager`
- Better TUI (keyboard navigation, improved tables)
- Replace JSON with a database (SQLite) once basics are mastered

---

## Contributing

Pull requests are welcome.

If you want to contribute:
1. Fork the repo
2. Create a feature branch
3. Commit changes with clear messages
4. Open a pull request

---

## License

MIT License

Copyright (c) 2025

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
