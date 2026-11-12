using System;
using System.Collections.Generic;
using System.Text;
using TaskTracker.Core.Dto;
using TaskTracker.Core.Interfaces;
using TaskTracker.Core.Models;

namespace TaskTracker.Data.Repositories
{
    public class TaskRepository : ITaskRepository
    {
        private readonly SqliteDbContext _db;

        public TaskRepository(SqliteDbContext db)
        {
            _db = db;
        }

        private const string BaseSelect = @"
            SELECT t.task_id, t.project_id, p.name AS project_name,
                   t.author_id, (a.last_name || ' ' || a.first_name) AS author_name,
                   t.title, t.description, t.priority, t.due_date, t.created_at,
                   COALESCE(
                       (SELECT ts.status FROM task_status ts
                        WHERE ts.task_id = t.task_id
                        ORDER BY ts.status_id DESC LIMIT 1),
                       'Новая'
                   ) AS current_status
            FROM task t
            JOIN project p ON p.project_id = t.project_id
            JOIN employee a ON a.employee_id = t.author_id";

        private ProjectTask MapTask(Dictionary<string, object> r, bool loadDetails)
        {
            int taskId = SqliteDbContext.ToInt(r["task_id"]);
            var item = new ProjectTask
            {
                TaskId = taskId,
                ProjectId = SqliteDbContext.ToInt(r["project_id"]),
                ProjectName = SqliteDbContext.ToStr(r["project_name"]),
                AuthorId = SqliteDbContext.ToInt(r["author_id"]),
                AuthorName = SqliteDbContext.ToStr(r["author_name"]),
                Title = SqliteDbContext.ToStr(r["title"]),
                Description = SqliteDbContext.ToStr(r["description"]),
                Priority = (TaskPriority)SqliteDbContext.ToInt(r["priority"]),
                DueDate = SqliteDbContext.ToDate(r["due_date"]),
                CreatedAt = SqliteDbContext.ToDate(r["created_at"]),
                CurrentStatus = EnumDisplayHelper.ParseStatus(SqliteDbContext.ToStr(r["current_status"]))
            };
            item.Assignments = GetAssignments(taskId);
            if (loadDetails)
            {
                item.StatusHistory = GetStatusHistory(taskId);
            }
            return item;
        }

        public List<ProjectTask> GetAll(TaskFilter filter = null)
        {
            var sb = new StringBuilder(BaseSelect);
            var where = new List<string>();
            var args = new List<object>();

            if (filter != null)
            {
                if (filter.ProjectId.HasValue && filter.ProjectId.Value > 0)
                {
                    where.Add("t.project_id = ?");
                    args.Add(filter.ProjectId.Value);
                }
                if (filter.Priority.HasValue)
                {
                    where.Add("t.priority = ?");
                    args.Add((int)filter.Priority.Value);
                }
                if (filter.AssigneeId.HasValue && filter.AssigneeId.Value > 0)
                {
                    where.Add("EXISTS (SELECT 1 FROM assignment asg WHERE asg.task_id = t.task_id AND asg.employee_id = ?)");
                    args.Add(filter.AssigneeId.Value);
                }
                if (!string.IsNullOrWhiteSpace(filter.SearchQuery))
                {
                    where.Add("(lower(t.title) LIKE lower(?) OR lower(t.description) LIKE lower(?))");
                    string pat = "%" + filter.SearchQuery.Trim() + "%";
                    args.Add(pat);
                    args.Add(pat);
                }
            }

            if (where.Count > 0)
            {
                sb.Append(" WHERE ").Append(string.Join(" AND ", where));
            }
            sb.Append(" ORDER BY t.priority DESC, t.due_date ASC, t.task_id DESC;");

            var rows = _db.Query(sb.ToString(), args.ToArray());
            var result = new List<ProjectTask>(rows.Count);
            foreach (var r in rows)
            {
                var task = MapTask(r, false);
                if (filter != null)
                {
                    if (filter.Status.HasValue && task.CurrentStatus != filter.Status.Value) continue;
                    if (filter.OnlyOverdue && !task.IsOverdue) continue;
                }
                result.Add(task);
            }
            return result;
        }

        public ProjectTask GetById(int taskId)
        {
            var rows = _db.Query(BaseSelect + " WHERE t.task_id = ?;", taskId);
            return rows.Count == 0 ? null : MapTask(rows[0], true);
        }

        public int Create(ProjectTask task, int initialStatusEmployeeId, string initialComment)
        {
            return _db.InTransaction(() =>
            {
                int id = (int)_db.ExecuteNonQuery(@"
                    INSERT INTO task (project_id, author_id, title, description, priority, due_date, created_at)
                    VALUES (?, ?, ?, ?, ?, ?, ?);",
                    task.ProjectId,
                    task.AuthorId,
                    task.Title.Trim(),
                    task.Description ?? string.Empty,
                    (int)task.Priority,
                    task.DueDate.ToString("yyyy-MM-dd"),
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));

                _db.ExecuteNonQuery(@"
                    INSERT INTO task_status (task_id, employee_id, changed_at, status, comment)
                    VALUES (?, ?, ?, 'Новая', ?);",
                    id, initialStatusEmployeeId, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), initialComment ?? "Задача создана");

                return id;
            });
        }

        public void Update(ProjectTask task)
        {
            _db.ExecuteNonQuery(@"
                UPDATE task
                SET title = ?, description = ?, priority = ?, due_date = ?
                WHERE task_id = ?;",
                task.Title.Trim(),
                task.Description ?? string.Empty,
                (int)task.Priority,
                task.DueDate.ToString("yyyy-MM-dd"),
                task.TaskId);
        }

        public void Delete(int taskId)
        {
            _db.ExecuteNonQuery("DELETE FROM task WHERE task_id = ?;", taskId);
        }

        public List<TaskAssignment> GetAssignments(int taskId)
        {
            var rows = _db.Query(@"
                SELECT a.task_id, a.employee_id, a.assigned_at,
                       (e.last_name || ' ' || e.first_name) AS emp_name,
                       e.username, d.name AS dept_name
                FROM assignment a
                JOIN employee e ON e.employee_id = a.employee_id
                JOIN department d ON d.department_id = e.department_id
                WHERE a.task_id = ?
                ORDER BY a.assigned_at ASC;", taskId);

            var list = new List<TaskAssignment>(rows.Count);
            foreach (var r in rows)
            {
                list.Add(new TaskAssignment
                {
                    TaskId = SqliteDbContext.ToInt(r["task_id"]),
                    EmployeeId = SqliteDbContext.ToInt(r["employee_id"]),
                    EmployeeName = SqliteDbContext.ToStr(r["emp_name"]),
                    EmployeeUsername = SqliteDbContext.ToStr(r["username"]),
                    DepartmentName = SqliteDbContext.ToStr(r["dept_name"]),
                    AssignedAt = SqliteDbContext.ToDate(r["assigned_at"])
                });
            }
            return list;
        }

        public bool IsAssigned(int taskId, int employeeId)
        {
            long cnt = SqliteDbContext.ToLong(_db.ExecuteScalar(
                "SELECT COUNT(*) FROM assignment WHERE task_id = ? AND employee_id = ?;",
                taskId, employeeId));
            return cnt > 0;
        }

        public void AddAssignment(int taskId, int employeeId)
        {
            _db.ExecuteNonQuery(
                "INSERT INTO assignment (task_id, employee_id, assigned_at) VALUES (?, ?, ?);",
                taskId, employeeId, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        }

        public void RemoveAssignment(int taskId, int employeeId)
        {
            _db.ExecuteNonQuery(
                "DELETE FROM assignment WHERE task_id = ? AND employee_id = ?;",
                taskId, employeeId);
        }

        public List<TaskStatusEntry> GetStatusHistory(int taskId)
        {
            var rows = _db.Query(@"
                SELECT ts.status_id, ts.task_id, t.title AS task_title, p.name AS project_name,
                       ts.employee_id, (e.last_name || ' ' || e.first_name) AS emp_name,
                       ts.status, ts.changed_at, ts.comment
                FROM task_status ts
                JOIN task t ON t.task_id = ts.task_id
                JOIN project p ON p.project_id = t.project_id
                JOIN employee e ON e.employee_id = ts.employee_id
                WHERE ts.task_id = ?
                ORDER BY ts.status_id DESC;", taskId);
            return MapStatusList(rows);
        }

        public List<TaskStatusEntry> GetRecentStatusEntries(int limit)
        {
            var rows = _db.Query(@"
                SELECT ts.status_id, ts.task_id, t.title AS task_title, p.name AS project_name,
                       ts.employee_id, (e.last_name || ' ' || e.first_name) AS emp_name,
                       ts.status, ts.changed_at, ts.comment
                FROM task_status ts
                JOIN task t ON t.task_id = ts.task_id
                JOIN project p ON p.project_id = t.project_id
                JOIN employee e ON e.employee_id = ts.employee_id
                ORDER BY ts.status_id DESC
                LIMIT ?;", limit);
            return MapStatusList(rows);
        }

        private static List<TaskStatusEntry> MapStatusList(List<Dictionary<string, object>> rows)
        {
            var list = new List<TaskStatusEntry>(rows.Count);
            foreach (var r in rows)
            {
                list.Add(new TaskStatusEntry
                {
                    StatusId = SqliteDbContext.ToLong(r["status_id"]),
                    TaskId = SqliteDbContext.ToInt(r["task_id"]),
                    TaskTitle = SqliteDbContext.ToStr(r["task_title"]),
                    ProjectName = SqliteDbContext.ToStr(r["project_name"]),
                    EmployeeId = SqliteDbContext.ToInt(r["employee_id"]),
                    EmployeeName = SqliteDbContext.ToStr(r["emp_name"]),
                    Status = EnumDisplayHelper.ParseStatus(SqliteDbContext.ToStr(r["status"])),
                    ChangedAt = SqliteDbContext.ToDate(r["changed_at"]),
                    Comment = SqliteDbContext.ToStr(r["comment"])
                });
            }
            return list;
        }

        public void AddStatusEntry(int taskId, int employeeId, TaskStatusCode status, string comment)
        {
            _db.ExecuteNonQuery(@"
                INSERT INTO task_status (task_id, employee_id, changed_at, status, comment)
                VALUES (?, ?, ?, ?, ?);",
                taskId, employeeId, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                EnumDisplayHelper.ToStatusDisplay(status), comment ?? string.Empty);
        }

        public int CalculateProjectProgress(int projectId)
        {
            long total = SqliteDbContext.ToLong(_db.ExecuteScalar(
                "SELECT COUNT(*) FROM task WHERE project_id = ?;", projectId));
            if (total == 0) return 0;

            long completed = SqliteDbContext.ToLong(_db.ExecuteScalar(@"
                SELECT COUNT(*) FROM task t
                WHERE t.project_id = ?
                  AND COALESCE(
                      (SELECT ts.status FROM task_status ts
                       WHERE ts.task_id = t.task_id
                       ORDER BY ts.status_id DESC LIMIT 1),
                      'Новая'
                  ) = 'Выполнена';", projectId));

            // Округление половиной вверх (MidpointRounding.AwayFromZero)
            decimal pct = (decimal)completed * 100m / (decimal)total;
            return (int)Math.Round(pct, 0, MidpointRounding.AwayFromZero);
        }
    }
}
