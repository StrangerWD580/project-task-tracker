using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;
using TaskTracker.Core.Domain;
using TaskTracker.Core.Dto;
using TaskTracker.Core.Models;
using TaskTracker.Services;
using TaskTracker.Web.Views;

namespace TaskTracker.Web.Controllers
{
    public class HttpActionResult
    {
        public int StatusCode { get; set; } = 200;
        public string ContentType { get; set; } = "text/html; charset=utf-8";
        public string Body { get; set; } = string.Empty;
        public string RedirectLocation { get; set; }
        public string SetCookieHeader { get; set; }
        public string DownloadFileName { get; set; }

        public static HttpActionResult Html(string html, int code = 200) =>
            new HttpActionResult { StatusCode = code, ContentType = "text/html; charset=utf-8", Body = html };

        public static HttpActionResult Json(object data, int code = 200) =>
            new HttpActionResult
            {
                StatusCode = code,
                ContentType = "application/json; charset=utf-8",
                Body = new JavaScriptSerializer().Serialize(data)
            };

        public static HttpActionResult Redirect(string location, string setCookie = null) =>
            new HttpActionResult { StatusCode = 302, RedirectLocation = location, SetCookieHeader = setCookie };

        public static HttpActionResult Csv(string csvContent, string fileName) =>
            new HttpActionResult
            {
                StatusCode = 200,
                ContentType = "text/csv; charset=utf-8",
                Body = "\uFEFF" + csvContent,
                DownloadFileName = fileName
            };
    }

    public class AccountController
    {
        private readonly AuthService _auth;
        private readonly EmployeeService _employees;
        private readonly DepartmentService _departments;

        public AccountController(AuthService auth, EmployeeService employees, DepartmentService departments)
        {
            _auth = auth;
            _employees = employees;
            _departments = departments;
        }

        public HttpActionResult LoginGet(string err = null, string info = null)
        {
            return HttpActionResult.Html(ViewRenderer.RenderLogin(err, info, _departments.GetAll()));
        }

        public HttpActionResult LoginPost(Dictionary<string, string> form)
        {
            try
            {
                string u = GetField(form, "username");
                string p = GetField(form, "password");
                var (_, token) = _auth.Login(u, p);
                return HttpActionResult.Redirect("/", $"tt_session={token}; Path=/; HttpOnly");
            }
            catch (DomainException ex)
            {
                return HttpActionResult.Html(ViewRenderer.RenderLogin(ex.Message, null, _departments.GetAll()), 401);
            }
        }

        public HttpActionResult RegisterPost(Dictionary<string, string> form)
        {
            try
            {
                int deptId = int.Parse(GetField(form, "departmentId"));
                _employees.RegisterSelf(
                    deptId,
                    GetField(form, "lastName"),
                    GetField(form, "firstName"),
                    GetField(form, "extension"),
                    GetField(form, "username"),
                    GetField(form, "password"));
                return HttpActionResult.Html(ViewRenderer.RenderLogin(null, "Регистрация выполнена успешно. Войдите под своей учетной записью.", _departments.GetAll()));
            }
            catch (Exception ex)
            {
                return HttpActionResult.Html(ViewRenderer.RenderLogin(ex.Message, null, _departments.GetAll()), 400);
            }
        }

        public HttpActionResult Logout(string token)
        {
            _auth.Logout(token);
            return HttpActionResult.Redirect("/login", "tt_session=; Path=/; Max-Age=0");
        }

        internal static string GetField(Dictionary<string, string> form, string key) =>
            form != null && form.TryGetValue(key, out var v) ? v : string.Empty;
    }

    public class DashboardController
    {
        private readonly ReportService _reports;
        public DashboardController(ReportService reports) { _reports = reports; }

        public HttpActionResult Index(Employee user)
        {
            return HttpActionResult.Html(ViewRenderer.RenderDashboard(user, _reports.GetDashboardSummary()));
        }
    }

    public class ProjectsController
    {
        private readonly ProjectService _projects;
        private readonly EmployeeService _employees;

        public ProjectsController(ProjectService projects, EmployeeService employees)
        {
            _projects = projects;
            _employees = employees;
        }

        public HttpActionResult Index(Employee user, string ok = null, string err = null)
        {
            var managers = _employees.GetAll().Where(e => e.IsActive && e.Role != UserRole.Developer).ToList();
            return HttpActionResult.Html(ViewRenderer.RenderProjects(user, _projects.GetAll(), managers, ok, err));
        }

        public HttpActionResult Create(Employee user, Dictionary<string, string> form)
        {
            try
            {
                string name = AccountController.GetField(form, "name");
                string desc = AccountController.GetField(form, "description");
                DateTime start = DateTime.ParseExact(AccountController.GetField(form, "startDate"), "yyyy-MM-dd", CultureInfo.InvariantCulture);
                DateTime end = DateTime.ParseExact(AccountController.GetField(form, "endDate"), "yyyy-MM-dd", CultureInfo.InvariantCulture);
                int managerId = int.Parse(AccountController.GetField(form, "managerId"));
                _projects.CreateProject(user, name, desc, start, end, managerId);
                return HttpActionResult.Redirect("/projects?ok=" + Uri.EscapeDataString("Проект успешно создан."));
            }
            catch (Exception ex)
            {
                return HttpActionResult.Redirect("/projects?err=" + Uri.EscapeDataString(ex.Message));
            }
        }
    }

    public class TasksController
    {
        private readonly TaskService _tasks;
        private readonly ProjectService _projects;
        private readonly EmployeeService _employees;

        public TasksController(TaskService tasks, ProjectService projects, EmployeeService employees)
        {
            _tasks = tasks;
            _projects = projects;
            _employees = employees;
        }

        public HttpActionResult Index(Employee user, Dictionary<string, string> query)
        {
            var filter = ParseFilter(query);
            string ok = AccountController.GetField(query, "ok");
            string err = AccountController.GetField(query, "err");
            return HttpActionResult.Html(ViewRenderer.RenderTasks(user, _tasks.GetTasks(filter), _projects.GetAll(), _employees.GetAll(), filter, ok, err));
        }

        public HttpActionResult Detail(Employee user, int taskId, Dictionary<string, string> query)
        {
            var task = _tasks.GetTaskDetails(taskId);
            if (task == null) return HttpActionResult.Redirect("/tasks?err=" + Uri.EscapeDataString("Задача не найдена."));
            string ok = AccountController.GetField(query, "ok");
            string err = AccountController.GetField(query, "err");
            return HttpActionResult.Html(ViewRenderer.RenderTaskDetail(user, task, _employees.GetAll(), ok, err));
        }

        public HttpActionResult Create(Employee user, Dictionary<string, string> form)
        {
            try
            {
                int projectId = int.Parse(AccountController.GetField(form, "projectId"));
                string title = AccountController.GetField(form, "title");
                string desc = AccountController.GetField(form, "description");
                TaskPriority prio = (TaskPriority)int.Parse(AccountController.GetField(form, "priority"));
                DateTime due = DateTime.ParseExact(AccountController.GetField(form, "dueDate"), "yyyy-MM-dd", CultureInfo.InvariantCulture);
                string asgRaw = AccountController.GetField(form, "assigneeId");
                int? asg = int.TryParse(asgRaw, out int aId) ? (int?)aId : null;

                int taskId = _tasks.CreateTask(user, projectId, title, desc, prio, due, asg);
                return HttpActionResult.Redirect($"/tasks/{taskId}?ok=" + Uri.EscapeDataString("Задача успешно создана."));
            }
            catch (Exception ex)
            {
                return HttpActionResult.Redirect("/tasks?err=" + Uri.EscapeDataString(ex.Message));
            }
        }

        public HttpActionResult ChangeStatus(Employee user, int taskId, Dictionary<string, string> form)
        {
            try
            {
                TaskStatusCode next = EnumDisplayHelper.ParseStatus(AccountController.GetField(form, "status"));
                string comment = AccountController.GetField(form, "comment");
                int progress = _tasks.ChangeStatus(user, taskId, next, comment);
                return HttpActionResult.Redirect($"/tasks/{taskId}?ok=" + Uri.EscapeDataString($"Статус обновлен. Прогресс проекта: {progress}%."));
            }
            catch (Exception ex)
            {
                return HttpActionResult.Redirect($"/tasks/{taskId}?err=" + Uri.EscapeDataString(ex.Message));
            }
        }

        public HttpActionResult Assign(Employee user, int taskId, Dictionary<string, string> form)
        {
            try
            {
                int empId = int.Parse(AccountController.GetField(form, "employeeId"));
                _tasks.AssignEmployee(user, taskId, empId);
                return HttpActionResult.Redirect($"/tasks/{taskId}?ok=" + Uri.EscapeDataString("Исполнитель назначен."));
            }
            catch (Exception ex)
            {
                return HttpActionResult.Redirect($"/tasks/{taskId}?err=" + Uri.EscapeDataString(ex.Message));
            }
        }

        public HttpActionResult Unassign(Employee user, int taskId, Dictionary<string, string> form)
        {
            try
            {
                int empId = int.Parse(AccountController.GetField(form, "employeeId"));
                _tasks.UnassignEmployee(user, taskId, empId);
                return HttpActionResult.Redirect($"/tasks/{taskId}?ok=" + Uri.EscapeDataString("Исполнитель снят с задачи."));
            }
            catch (Exception ex)
            {
                return HttpActionResult.Redirect($"/tasks/{taskId}?err=" + Uri.EscapeDataString(ex.Message));
            }
        }

        public static TaskFilter ParseFilter(Dictionary<string, string> query)
        {
            var f = new TaskFilter();
            if (query == null) return f;
            if (query.TryGetValue("projectId", out var p) && int.TryParse(p, out int pid)) f.ProjectId = pid;
            if (query.TryGetValue("status", out var s) && !string.IsNullOrWhiteSpace(s)) f.Status = EnumDisplayHelper.ParseStatus(s);
            if (query.TryGetValue("priority", out var pr) && int.TryParse(pr, out int prio)) f.Priority = (TaskPriority)prio;
            if (query.TryGetValue("q", out var q) && !string.IsNullOrWhiteSpace(q)) f.SearchQuery = q;
            if (query.TryGetValue("overdue", out var ov) && ov == "1") f.OnlyOverdue = true;
            return f;
        }
    }

    public class EmployeesController
    {
        private readonly DepartmentService _departments;
        private readonly EmployeeService _employees;

        public EmployeesController(DepartmentService departments, EmployeeService employees)
        {
            _departments = departments;
            _employees = employees;
        }

        public HttpActionResult Index(Employee user, Dictionary<string, string> query)
        {
            AuthService.RequireRole(user, UserRole.Admin);
            return HttpActionResult.Html(ViewRenderer.RenderEmployees(
                user, _departments.GetAll(), _employees.GetAll(),
                AccountController.GetField(query, "ok"), AccountController.GetField(query, "err")));
        }

        public HttpActionResult CreateDepartment(Employee user, Dictionary<string, string> form)
        {
            try
            {
                _departments.Create(user, AccountController.GetField(form, "name"));
                return HttpActionResult.Redirect("/employees?ok=" + Uri.EscapeDataString("Отдел добавлен."));
            }
            catch (Exception ex)
            {
                return HttpActionResult.Redirect("/employees?err=" + Uri.EscapeDataString(ex.Message));
            }
        }

        public HttpActionResult CreateEmployee(Employee user, Dictionary<string, string> form)
        {
            try
            {
                _employees.CreateByAdmin(
                    user,
                    int.Parse(AccountController.GetField(form, "departmentId")),
                    AccountController.GetField(form, "lastName"),
                    AccountController.GetField(form, "firstName"),
                    AccountController.GetField(form, "extension"),
                    AccountController.GetField(form, "username"),
                    AccountController.GetField(form, "password"),
                    EnumDisplayHelper.ParseRole(AccountController.GetField(form, "role")));
                return HttpActionResult.Redirect("/employees?ok=" + Uri.EscapeDataString("Сотрудник создан."));
            }
            catch (Exception ex)
            {
                return HttpActionResult.Redirect("/employees?err=" + Uri.EscapeDataString(ex.Message));
            }
        }

        public HttpActionResult ChangeRole(Employee user, Dictionary<string, string> form)
        {
            try
            {
                int empId = int.Parse(AccountController.GetField(form, "employeeId"));
                var role = EnumDisplayHelper.ParseRole(AccountController.GetField(form, "role"));
                _employees.ChangeRole(user, empId, role);
                return HttpActionResult.Redirect("/employees?ok=" + Uri.EscapeDataString("Роль обновлена."));
            }
            catch (Exception ex)
            {
                return HttpActionResult.Redirect("/employees?err=" + Uri.EscapeDataString(ex.Message));
            }
        }
    }

    public class ReportsController
    {
        private readonly ReportService _reports;
        public ReportsController(ReportService reports) { _reports = reports; }

        public HttpActionResult Index(Employee user)
        {
            var bench = _reports.RunParallelAnalyticsBenchmark(12000);
            var workload = _reports.GetEmployeeWorkload();
            return HttpActionResult.Html(ViewRenderer.RenderReports(user, bench, workload));
        }

        public HttpActionResult ExportCsv()
        {
            return HttpActionResult.Csv(_reports.ExportTasksCsv(), "tasks_report.csv");
        }
    }

    public class ApiController
    {
        private readonly TaskService _tasks;
        private readonly ReportService _reports;

        public ApiController(TaskService tasks, ReportService reports)
        {
            _tasks = tasks;
            _reports = reports;
        }

        public HttpActionResult GetTasks(Dictionary<string, string> query)
        {
            var filter = TasksController.ParseFilter(query);
            var list = _tasks.GetTasks(filter).Select(t => new
            {
                id = t.TaskId,
                project = ViewRenderer.E(t.ProjectName),
                title = ViewRenderer.E(t.Title),
                priority = EnumDisplayHelper.ToPriorityDisplay(t.Priority),
                priorityClass = t.Priority == TaskPriority.High ? "prio-high" : (t.Priority == TaskPriority.Low ? "prio-low" : "prio-med"),
                status = EnumDisplayHelper.ToStatusDisplay(t.CurrentStatus),
                statusClass = t.CurrentStatus == TaskStatusCode.New ? "badge-new"
                    : (t.CurrentStatus == TaskStatusCode.InProgress ? "badge-progress"
                    : (t.CurrentStatus == TaskStatusCode.InReview ? "badge-review"
                    : (t.CurrentStatus == TaskStatusCode.Completed ? "badge-done" : "badge-rejected"))),
                assignees = ViewRenderer.E(string.Join(", ", t.Assignments.Select(a => a.EmployeeName))),
                dueDate = t.DueDate.ToString("dd.MM.yyyy"),
                isOverdue = t.IsOverdue
            }).ToList();
            return HttpActionResult.Json(list);
        }

        public HttpActionResult GetSummary()
        {
            var s = _reports.GetDashboardSummary();
            return HttpActionResult.Json(new
            {
                s.TotalProjects,
                s.TotalTasks,
                s.NewTasks,
                s.InProgressTasks,
                s.InReviewTasks,
                s.CompletedTasks,
                s.RejectedTasks,
                s.OverdueTasks,
                s.AverageProgress
            });
        }
    }
}
