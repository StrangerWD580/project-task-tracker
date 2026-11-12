using System.Collections.Generic;
using TaskTracker.Core.Interfaces;
using TaskTracker.Core.Models;

namespace TaskTracker.Data.Repositories
{
    public class ProjectRepository : IProjectRepository
    {
        private readonly SqliteDbContext _db;

        public ProjectRepository(SqliteDbContext db)
        {
            _db = db;
        }

        private const string BaseSelect = @"
            SELECT p.project_id, p.name, p.description, p.start_date, p.end_date,
                   p.manager_id, (e.last_name || ' ' || e.first_name) AS manager_name,
                   p.progress,
                   (SELECT COUNT(*) FROM task t WHERE t.project_id = p.project_id) AS total_tasks,
                   (SELECT COUNT(*) FROM task t
                    WHERE t.project_id = p.project_id
                      AND COALESCE((SELECT ts.status FROM task_status ts WHERE ts.task_id = t.task_id ORDER BY ts.status_id DESC LIMIT 1), 'Новая') = 'Выполнена') AS completed_tasks,
                   (SELECT COUNT(*) FROM task t
                    WHERE t.project_id = p.project_id
                      AND t.due_date < date('now')
                      AND COALESCE((SELECT ts.status FROM task_status ts WHERE ts.task_id = t.task_id ORDER BY ts.status_id DESC LIMIT 1), 'Новая') NOT IN ('Выполнена', 'Отклонена')) AS overdue_tasks
            FROM project p
            JOIN employee e ON e.employee_id = p.manager_id";

        private static Project Map(Dictionary<string, object> r)
        {
            return new Project
            {
                ProjectId = SqliteDbContext.ToInt(r["project_id"]),
                Name = SqliteDbContext.ToStr(r["name"]),
                Description = SqliteDbContext.ToStr(r["description"]),
                StartDate = SqliteDbContext.ToDate(r["start_date"]),
                EndDate = SqliteDbContext.ToDate(r["end_date"]),
                ManagerId = SqliteDbContext.ToInt(r["manager_id"]),
                ManagerName = SqliteDbContext.ToStr(r["manager_name"]),
                Progress = SqliteDbContext.ToInt(r["progress"]),
                TotalTasks = SqliteDbContext.ToInt(r["total_tasks"]),
                CompletedTasks = SqliteDbContext.ToInt(r["completed_tasks"]),
                OverdueTasks = SqliteDbContext.ToInt(r["overdue_tasks"])
            };
        }

        public List<Project> GetAll()
        {
            var rows = _db.Query(BaseSelect + " ORDER BY p.project_id;");
            var list = new List<Project>(rows.Count);
            foreach (var r in rows) list.Add(Map(r));
            return list;
        }

        public Project GetById(int projectId)
        {
            var rows = _db.Query(BaseSelect + " WHERE p.project_id = ?;", projectId);
            return rows.Count == 0 ? null : Map(rows[0]);
        }

        public Project GetByName(string name)
        {
            var rows = _db.Query(BaseSelect + " WHERE lower(p.name) = lower(?);", name.Trim());
            return rows.Count == 0 ? null : Map(rows[0]);
        }

        public int Create(Project p)
        {
            return (int)_db.ExecuteNonQuery(@"
                INSERT INTO project (name, description, start_date, end_date, manager_id, progress)
                VALUES (?, ?, ?, ?, ?, 0);",
                p.Name.Trim(),
                p.Description ?? string.Empty,
                p.StartDate.ToString("yyyy-MM-dd"),
                p.EndDate.ToString("yyyy-MM-dd"),
                p.ManagerId);
        }

        public void Update(Project p)
        {
            _db.ExecuteNonQuery(@"
                UPDATE project
                SET name = ?, description = ?, start_date = ?, end_date = ?, manager_id = ?
                WHERE project_id = ?;",
                p.Name.Trim(),
                p.Description ?? string.Empty,
                p.StartDate.ToString("yyyy-MM-dd"),
                p.EndDate.ToString("yyyy-MM-dd"),
                p.ManagerId,
                p.ProjectId);
        }

        public void UpdateProgress(int projectId, int progress)
        {
            _db.ExecuteNonQuery("UPDATE project SET progress = ? WHERE project_id = ?;", progress, projectId);
        }

        public void Delete(int projectId)
        {
            _db.ExecuteNonQuery("DELETE FROM project WHERE project_id = ?;", projectId);
        }
    }
}
