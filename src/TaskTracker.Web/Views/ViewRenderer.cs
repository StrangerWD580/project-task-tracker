using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using TaskTracker.Core.Domain;
using TaskTracker.Core.Dto;
using TaskTracker.Core.Models;

namespace TaskTracker.Web.Views
{
    public static class ViewRenderer
    {
        public static string E(string s) => WebUtility.HtmlEncode(s ?? string.Empty);

        private static string StatusBadge(TaskStatusCode status)
        {
            string cls;
            switch (status)
            {
                case TaskStatusCode.New: cls = "badge-new"; break;
                case TaskStatusCode.InProgress: cls = "badge-progress"; break;
                case TaskStatusCode.InReview: cls = "badge-review"; break;
                case TaskStatusCode.Completed: cls = "badge-done"; break;
                default: cls = "badge-rejected"; break;
            }
            return $"<span class=\"badge {cls}\">{E(EnumDisplayHelper.ToStatusDisplay(status))}</span>";
        }

        private static string PriorityBadge(TaskPriority prio)
        {
            string cls = prio == TaskPriority.High ? "prio-high" : (prio == TaskPriority.Low ? "prio-low" : "prio-med");
            return $"<span class=\"prio {cls}\">{E(EnumDisplayHelper.ToPriorityDisplay(prio))}</span>";
        }

        private const string SharedCss = @"
:root {
  --bg: #f4f6fa;
  --surface: #ffffff;
  --navy: #16243e;
  --navy-soft: #223558;
  --accent: #2563eb;
  --accent-hover: #1d4ed8;
  --border: #e2e8f0;
  --text: #0f172a;
  --muted: #64748b;
  --danger: #dc2626;
  --success: #059669;
  --warn: #d97706;
}
* { box-sizing: border-box; }
body { margin: 0; font-family: 'Segoe UI', Roboto, Arial, sans-serif; background: var(--bg); color: var(--text); font-size: 14px; line-height: 1.45; }
a { color: var(--accent); text-decoration: none; }
a:hover { text-decoration: underline; }
.layout { display: flex; min-height: 100vh; }
.sidebar { width: 245px; background: var(--navy); color: #e2e8f0; display: flex; flex-direction: column; flex-shrink: 0; }
.brand { padding: 20px 18px; border-bottom: 1px solid rgba(255,255,255,0.08); }
.brand-title { font-size: 16px; font-weight: 700; color: #fff; letter-spacing: 0.2px; }
.brand-sub { font-size: 11px; color: #94a3b8; margin-top: 3px; }
.nav { padding: 14px 10px; flex: 1; }
.nav a { display: flex; align-items: center; gap: 10px; padding: 10px 12px; border-radius: 8px; color: #cbd5e1; margin-bottom: 4px; font-weight: 500; text-decoration: none; }
.nav a:hover { background: rgba(255,255,255,0.07); color: #fff; }
.nav a.active { background: var(--accent); color: #fff; }
.user-box { padding: 14px 16px; border-top: 1px solid rgba(255,255,255,0.08); background: rgba(0,0,0,0.14); }
.user-name { font-weight: 600; color: #fff; font-size: 13px; }
.user-role { font-size: 11px; color: #94a3b8; margin-top: 2px; }
.logout-btn { display: inline-block; margin-top: 8px; font-size: 12px; color: #fca5a5; }
.main { flex: 1; padding: 24px 30px; min-width: 0; }
.topbar { display: flex; justify-content: space-between; align-items: center; margin-bottom: 22px; gap: 16px; flex-wrap: wrap; }
.page-title { margin: 0; font-size: 22px; font-weight: 700; color: var(--navy); }
.page-sub { color: var(--muted); font-size: 13px; margin-top: 2px; }
.grid-4 { display: grid; grid-template-columns: repeat(4, minmax(0, 1fr)); gap: 16px; margin-bottom: 20px; }
.grid-2 { display: grid; grid-template-columns: repeat(2, minmax(0, 1fr)); gap: 18px; margin-bottom: 20px; }
.kpi { background: var(--surface); border: 1px solid var(--border); border-radius: 10px; padding: 16px 18px; }
.kpi-label { font-size: 12px; color: var(--muted); text-transform: uppercase; letter-spacing: 0.4px; }
.kpi-value { font-size: 28px; font-weight: 700; color: var(--navy); margin-top: 6px; }
.kpi-foot { font-size: 12px; color: var(--muted); margin-top: 4px; }
.kpi.danger .kpi-value { color: var(--danger); }
.kpi.success .kpi-value { color: var(--success); }
.card { background: var(--surface); border: 1px solid var(--border); border-radius: 10px; padding: 18px 20px; margin-bottom: 18px; }
.card-head { display: flex; justify-content: space-between; align-items: center; margin-bottom: 14px; gap: 12px; }
.card-title { margin: 0; font-size: 16px; font-weight: 700; color: var(--navy); }
table { width: 100%; border-collapse: collapse; }
th, td { text-align: left; padding: 10px 10px; border-bottom: 1px solid var(--border); vertical-align: top; }
th { font-size: 12px; text-transform: uppercase; color: var(--muted); font-weight: 600; background: #f8fafc; }
tr:last-child td { border-bottom: none; }
.badge { display: inline-block; padding: 3px 9px; border-radius: 999px; font-size: 12px; font-weight: 600; white-space: nowrap; }
.badge-new { background: #dbeafe; color: #1e40af; }
.badge-progress { background: #fef3c7; color: #92400e; }
.badge-review { background: #ede9fe; color: #5b21b6; }
.badge-done { background: #d1fae5; color: #065f46; }
.badge-rejected { background: #fee2e2; color: #991b1b; }
.badge-overdue { background: #dc2626; color: #fff; font-size: 11px; margin-left: 6px; }
.prio { display: inline-block; padding: 2px 8px; border-radius: 6px; font-size: 12px; font-weight: 600; }
.prio-high { background: #fee2e2; color: #b91c1c; }
.prio-med { background: #e0f2fe; color: #0369a1; }
.prio-low { background: #f1f5f9; color: #475569; }
.progress-wrap { background: #e2e8f0; border-radius: 999px; height: 9px; overflow: hidden; min-width: 90px; }
.progress-bar { background: var(--accent); height: 100%; border-radius: 999px; }
.btn { display: inline-flex; align-items: center; gap: 6px; padding: 8px 14px; border-radius: 8px; border: 1px solid transparent; font-size: 13px; font-weight: 600; cursor: pointer; text-decoration: none; }
.btn-primary { background: var(--accent); color: #fff; }
.btn-primary:hover { background: var(--accent-hover); text-decoration: none; }
.btn-secondary { background: #fff; border-color: var(--border); color: var(--text); }
.btn-secondary:hover { background: #f8fafc; text-decoration: none; }
.btn-danger { background: #fee2e2; color: #991b1b; border-color: #fecaca; }
.btn-sm { padding: 5px 10px; font-size: 12px; }
.form-row { display: grid; grid-template-columns: repeat(2, minmax(0, 1fr)); gap: 12px; margin-bottom: 12px; }
.form-group { margin-bottom: 12px; }
.form-group label { display: block; font-size: 12px; font-weight: 600; color: var(--navy); margin-bottom: 4px; }
input[type=text], input[type=password], input[type=date], select, textarea {
  width: 100%; padding: 8px 10px; border: 1px solid #cbd5e1; border-radius: 7px; font-family: inherit; font-size: 13px; background: #fff;
}
textarea { min-height: 70px; resize: vertical; }
.alert { padding: 10px 14px; border-radius: 8px; margin-bottom: 16px; font-size: 13px; font-weight: 500; }
.alert-ok { background: #d1fae5; color: #065f46; border: 1px solid #a7f3d0; }
.alert-err { background: #fee2e2; color: #991b1b; border: 1px solid #fecaca; }
.filter-bar { display: flex; gap: 10px; flex-wrap: wrap; align-items: flex-end; margin-bottom: 14px; }
.filter-bar .fg { min-width: 150px; flex: 1; }
.filter-bar label { display: block; font-size: 11px; color: var(--muted); font-weight: 600; margin-bottom: 3px; }
.timeline { border-left: 2px solid #cbd5e1; padding-left: 16px; margin-left: 6px; }
.tl-item { position: relative; margin-bottom: 14px; }
.tl-item::before { content: ''; position: absolute; left: -22px; top: 4px; width: 10px; height: 10px; border-radius: 50%; background: var(--accent); border: 2px solid #fff; box-shadow: 0 0 0 1px #cbd5e1; }
.tl-meta { font-size: 12px; color: var(--muted); }
.tl-comment { margin-top: 3px; color: var(--text); }
.login-wrap { min-height: 100vh; display: flex; align-items: center; justify-content: center; background: linear-gradient(135deg, #16243e 0%, #1e3a5f 100%); padding: 20px; }
.login-card { width: 100%; max-width: 440px; background: #fff; border-radius: 14px; padding: 28px 30px; box-shadow: 0 20px 50px rgba(0,0,0,0.28); }
.demo-box { margin-top: 16px; padding: 12px 14px; background: #f8fafc; border: 1px solid var(--border); border-radius: 8px; font-size: 12px; color: #334155; }
.demo-box code { background: #e2e8f0; padding: 1px 5px; border-radius: 4px; font-family: Consolas, monospace; }
.bar-row { display: flex; align-items: center; gap: 10px; margin-bottom: 10px; }
.bar-lbl { width: 125px; font-size: 13px; color: var(--navy); font-weight: 500; }
.bar-track { flex: 1; height: 16px; background: #f1f5f9; border-radius: 6px; overflow: hidden; }
.bar-fill { height: 100%; border-radius: 6px; }
.bar-val { width: 42px; text-align: right; font-weight: 700; font-size: 13px; }
";

        public static string RenderLayout(string title, string activeNav, Employee user, string bodyHtml, string flashOk = null, string flashErr = null)
        {
            var sb = new StringBuilder();
            sb.Append("<!DOCTYPE html><html lang=\"ru\"><head><meta charset=\"utf-8\"><title>");
            sb.Append(E(title)).Append(" - ИС Управление задачами проекта</title><style>");
            sb.Append(SharedCss).Append("</style></head><body><div class=\"layout\">");

            // Sidebar
            sb.Append("<aside class=\"sidebar\"><div class=\"brand\"><div class=\"brand-title\">TaskTracker</div><div class=\"brand-sub\">Управление задачами проекта</div></div><nav class=\"nav\">");
            AppendNavLink(sb, "/", "Обзорная панель", activeNav == "dashboard");
            AppendNavLink(sb, "/projects", "Проекты", activeNav == "projects");
            AppendNavLink(sb, "/tasks", "Задачи и доска", activeNav == "tasks");
            AppendNavLink(sb, "/reports", "Аналитика и отчеты", activeNav == "reports");
            if (user != null && user.Role == UserRole.Admin)
            {
                AppendNavLink(sb, "/employees", "Сотрудники и отделы", activeNav == "employees");
            }
            sb.Append("</nav>");

            if (user != null)
            {
                sb.Append("<div class=\"user-box\">");
                sb.Append($"<div class=\"user-name\">{E(user.FullName)}</div>");
                sb.Append($"<div class=\"user-role\">{E(EnumDisplayHelper.ToRoleDisplay(user.Role))} | {E(user.DepartmentName)}</div>");
                sb.Append("<a class=\"logout-btn\" href=\"/logout\">Выйти из системы</a></div>");
            }
            sb.Append("</aside><main class=\"main\">");

            if (!string.IsNullOrEmpty(flashOk))
                sb.Append($"<div class=\"alert alert-ok\">{E(flashOk)}</div>");
            if (!string.IsNullOrEmpty(flashErr))
                sb.Append($"<div class=\"alert alert-err\">{E(flashErr)}</div>");

            sb.Append(bodyHtml);
            sb.Append("</main></div></body></html>");
            return sb.ToString();
        }

        private static void AppendNavLink(StringBuilder sb, string href, string label, bool active)
        {
            sb.Append($"<a href=\"{href}\" class=\"{(active ? "active" : "")}\">{E(label)}</a>");
        }

        public static string RenderLogin(string error = null, string info = null, List<Department> departments = null)
        {
            var sb = new StringBuilder();
            sb.Append("<!DOCTYPE html><html lang=\"ru\"><head><meta charset=\"utf-8\"><title>Вход - ИС Управление задачами проекта</title><style>");
            sb.Append(SharedCss).Append("</style></head><body><div class=\"login-wrap\"><div class=\"login-card\">");
            sb.Append("<h1 style=\"margin:0 0 4px 0;font-size:21px;color:#16243e;\">ИС «Управление задачами проекта»</h1>");
            sb.Append("<p style=\"margin:0 0 18px 0;color:#64748b;font-size:13px;\">Авторизация в программной системе учета задач</p>");
            if (!string.IsNullOrEmpty(info)) sb.Append($"<div class=\"alert alert-ok\">{E(info)}</div>");
            if (!string.IsNullOrEmpty(error)) sb.Append($"<div class=\"alert alert-err\">{E(error)}</div>");

            sb.Append("<form method=\"post\" action=\"/login\">");
            sb.Append("<div class=\"form-group\"><label>Логин пользователя</label><input type=\"text\" name=\"username\" value=\"admin\" required></div>");
            sb.Append("<div class=\"form-group\"><label>Пароль</label><input type=\"password\" name=\"password\" value=\"admin123\" required></div>");
            sb.Append("<button type=\"submit\" class=\"btn btn-primary\" style=\"width:100%;justify-content:center;padding:10px;\">Войти в систему</button>");
            sb.Append("</form>");

            sb.Append("<div class=\"demo-box\"><strong>Демонстрационные учетные записи:</strong><br>");
            sb.Append("Администратор: <code>admin</code> / <code>admin123</code><br>");
            sb.Append("Руководитель проекта: <code>volkova</code> / <code>manager123</code><br>");
            sb.Append("Исполнитель: <code>morozov</code> / <code>dev123</code></div>");

            if (departments != null && departments.Count > 0)
            {
                sb.Append("<details style=\"margin-top:14px;\"><summary style=\"cursor:pointer;color:#2563eb;font-weight:600;font-size:13px;\">Регистрация нового сотрудника</summary>");
                sb.Append("<form method=\"post\" action=\"/register\" style=\"margin-top:12px;\">");
                sb.Append("<div class=\"form-row\"><div class=\"form-group\"><label>Фамилия</label><input type=\"text\" name=\"lastName\" required></div>");
                sb.Append("<div class=\"form-group\"><label>Имя</label><input type=\"text\" name=\"firstName\" required></div></div>");
                sb.Append("<div class=\"form-row\"><div class=\"form-group\"><label>Отдел</label><select name=\"departmentId\">");
                foreach (var d in departments) sb.Append($"<option value=\"{d.DepartmentId}\">{E(d.Name)}</option>");
                sb.Append("</select></div><div class=\"form-group\"><label>Внутр. номер</label><input type=\"text\" name=\"extension\" placeholder=\"4001\" required></div></div>");
                sb.Append("<div class=\"form-row\"><div class=\"form-group\"><label>Логин</label><input type=\"text\" name=\"username\" required></div>");
                sb.Append("<div class=\"form-group\"><label>Пароль (от 6 симв.)</label><input type=\"password\" name=\"password\" required></div></div>");
                sb.Append("<button type=\"submit\" class=\"btn btn-secondary\" style=\"width:100%;justify-content:center;\">Зарегистрироваться</button></form></details>");
            }

            sb.Append("</div></div></body></html>");
            return sb.ToString();
        }

        public static string RenderDashboard(Employee user, DashboardSummary s)
        {
            var sb = new StringBuilder();
            sb.Append("<div class=\"topbar\"><div><h1 class=\"page-title\">Обзорная панель управления проектами</h1>");
            sb.Append("<div class=\"page-sub\">Оперативная сводка по проектам, статусам задач и контролю сроков</div></div>");
            sb.Append("<div><a href=\"/tasks\" class=\"btn btn-primary\">Открыть реестр задач</a></div></div>");

            sb.Append("<div class=\"grid-4\">");
            sb.Append($"<div class=\"kpi\"><div class=\"kpi-label\">Активные проекты</div><div class=\"kpi-value\">{s.TotalProjects}</div><div class=\"kpi-foot\">Средний прогресс: {s.AverageProgress:0.#}%</div></div>");
            sb.Append($"<div class=\"kpi\"><div class=\"kpi-label\">Всего задач</div><div class=\"kpi-value\">{s.TotalTasks}</div><div class=\"kpi-foot\">В работе: {s.InProgressTasks}, на проверке: {s.InReviewTasks}</div></div>");
            sb.Append($"<div class=\"kpi success\"><div class=\"kpi-label\">Выполнено задач</div><div class=\"kpi-value\">{s.CompletedTasks}</div><div class=\"kpi-foot\">Активных сотрудников: {s.ActiveEmployees}</div></div>");
            sb.Append($"<div class=\"kpi {(s.OverdueTasks > 0 ? "danger" : "")}\"><div class=\"kpi-label\">Просрочено</div><div class=\"kpi-value\">{s.OverdueTasks}</div><div class=\"kpi-foot\">Требуют контроля руководителя</div></div>");
            sb.Append("</div>");

            // Distribution chart + Projects progress
            sb.Append("<div class=\"grid-2\">");
            sb.Append("<div class=\"card\"><div class=\"card-head\"><h2 class=\"card-title\">Распределение задач по статусам</h2></div>");
            int maxCnt = Math.Max(1, new[] { s.NewTasks, s.InProgressTasks, s.InReviewTasks, s.CompletedTasks, s.RejectedTasks }.Max());
            AppendBar(sb, "Новая", s.NewTasks, maxCnt, "#3b82f6");
            AppendBar(sb, "В работе", s.InProgressTasks, maxCnt, "#f59e0b");
            AppendBar(sb, "На проверке", s.InReviewTasks, maxCnt, "#8b5cf6");
            AppendBar(sb, "Выполнена", s.CompletedTasks, maxCnt, "#10b981");
            AppendBar(sb, "Отклонена", s.RejectedTasks, maxCnt, "#ef4444");
            sb.Append("</div>");

            sb.Append("<div class=\"card\"><div class=\"card-head\"><h2 class=\"card-title\">Прогресс по проектам</h2><a href=\"/projects\" class=\"btn btn-secondary btn-sm\">Все проекты</a></div><table><thead><tr><th>Проект</th><th>Руководитель</th><th>Задачи</th><th>Прогресс</th></tr></thead><tbody>");
            foreach (var p in s.Projects)
            {
                sb.Append($"<tr><td><strong>{E(p.Name)}</strong></td><td>{E(p.ManagerName)}</td><td>{p.CompletedTasks}/{p.TotalTasks}</td><td><div style=\"display:flex;align-items:center;gap:8px;\"><div class=\"progress-wrap\" style=\"flex:1;\"><div class=\"progress-bar\" style=\"width:{p.Progress}%;\"></div></div><strong>{p.Progress}%</strong></div></td></tr>");
            }
            sb.Append("</tbody></table></div></div>");

            // Urgent tasks + Recent activity
            sb.Append("<div class=\"grid-2\">");
            sb.Append("<div class=\"card\"><div class=\"card-head\"><h2 class=\"card-title\">Приоритетные и срочные задачи</h2></div><table><thead><tr><th>Задача</th><th>Приоритет</th><th>Статус</th><th>Срок</th></tr></thead><tbody>");
            foreach (var t in s.UrgentTasks)
            {
                string ov = t.IsOverdue ? "<span class=\"badge badge-overdue\">Просрочена</span>" : "";
                sb.Append($"<tr><td><a href=\"/tasks/{t.TaskId}\"><strong>{E(t.Title)}</strong></a><div style=\"font-size:12px;color:#64748b;\">{E(t.ProjectName)}</div></td><td>{PriorityBadge(t.Priority)}</td><td>{StatusBadge(t.CurrentStatus)}</td><td style=\"white-space:nowrap;\">{t.DueDate:dd.MM.yyyy}{ov}</td></tr>");
            }
            sb.Append("</tbody></table></div>");

            sb.Append("<div class=\"card\"><div class=\"card-head\"><h2 class=\"card-title\">Последние события журнала статусов</h2></div><div class=\"timeline\">");
            foreach (var a in s.RecentActivity)
            {
                sb.Append($"<div class=\"tl-item\"><div class=\"tl-meta\">{a.ChangedAt:dd.MM.yyyy HH:mm} - <strong>{E(a.EmployeeName)}</strong></div>");
                sb.Append($"<div><a href=\"/tasks/{a.TaskId}\">{E(a.TaskTitle)}</a> -> {StatusBadge(a.Status)}</div>");
                if (!string.IsNullOrEmpty(a.Comment)) sb.Append($"<div class=\"tl-comment\">{E(a.Comment)}</div>");
                sb.Append("</div>");
            }
            sb.Append("</div></div></div>");

            return RenderLayout("Обзорная панель", "dashboard", user, sb.ToString());
        }

        private static void AppendBar(StringBuilder sb, string label, int value, int maxVal, string color)
        {
            int pct = (int)Math.Round(value * 100.0 / maxVal);
            sb.Append($"<div class=\"bar-row\"><div class=\"bar-lbl\">{E(label)}</div><div class=\"bar-track\"><div class=\"bar-fill\" style=\"width:{pct}%;background:{color};\"></div></div><div class=\"bar-val\">{value}</div></div>");
        }

        public static string RenderProjects(Employee user, List<Project> projects, List<Employee> managers, string flashOk = null, string flashErr = null)
        {
            var sb = new StringBuilder();
            sb.Append("<div class=\"topbar\"><div><h1 class=\"page-title\">Реестр проектов</h1><div class=\"page-sub\">Планирование сроков, ответственные руководители и автоматический расчет прогресса</div></div></div>");

            sb.Append("<div class=\"card\"><table><thead><tr><th>ID</th><th>Название проекта</th><th>Руководитель</th><th>Сроки</th><th>Задач (вып./всего)</th><th>Просрочено</th><th>Прогресс</th><th></th></tr></thead><tbody>");
            foreach (var p in projects)
            {
                sb.Append($"<tr><td>#{p.ProjectId}</td><td><strong>{E(p.Name)}</strong><div style=\"font-size:12px;color:#64748b;\">{E(p.Description)}</div></td><td>{E(p.ManagerName)}</td><td style=\"white-space:nowrap;\">{p.StartDate:dd.MM.yyyy} - {p.EndDate:dd.MM.yyyy}</td><td>{p.CompletedTasks} / {p.TotalTasks}</td><td>{(p.OverdueTasks > 0 ? $"<span class=\"badge badge-overdue\">{p.OverdueTasks}</span>" : "0")}</td><td><div style=\"display:flex;align-items:center;gap:8px;\"><div class=\"progress-wrap\" style=\"width:90px;\"><div class=\"progress-bar\" style=\"width:{p.Progress}%;\"></div></div><strong>{p.Progress}%</strong></div></td><td><a class=\"btn btn-secondary btn-sm\" href=\"/tasks?projectId={p.ProjectId}\">Задачи</a></td></tr>");
            }
            sb.Append("</tbody></table></div>");

            if (user.Role == UserRole.Admin || user.Role == UserRole.ProjectManager)
            {
                sb.Append("<div class=\"card\"><div class=\"card-head\"><h2 class=\"card-title\">Создать новый проект</h2></div>");
                sb.Append("<form method=\"post\" action=\"/projects/create\"><div class=\"form-row\">");
                sb.Append("<div class=\"form-group\"><label>Название проекта</label><input type=\"text\" name=\"name\" required placeholder=\"Например: Мобильный клиент учета задач\"></div>");
                sb.Append("<div class=\"form-group\"><label>Руководитель проекта</label><select name=\"managerId\">");
                foreach (var m in managers) sb.Append($"<option value=\"{m.EmployeeId}\">{E(m.FullName)} ({E(m.DepartmentName)})</option>");
                sb.Append("</select></div></div><div class=\"form-row\">");
                sb.Append($"<div class=\"form-group\"><label>Дата начала</label><input type=\"date\" name=\"startDate\" value=\"{DateTime.Today:yyyy-MM-dd}\" required></div>");
                sb.Append($"<div class=\"form-group\"><label>Дата окончания</label><input type=\"date\" name=\"endDate\" value=\"{DateTime.Today.AddMonths(2):yyyy-MM-dd}\" required></div></div>");
                sb.Append("<div class=\"form-group\"><label>Описание</label><textarea name=\"description\" placeholder=\"Цели и состав работ по проекту\"></textarea></div>");
                sb.Append("<button type=\"submit\" class=\"btn btn-primary\">Создать проект</button></form></div>");
            }

            return RenderLayout("Проекты", "projects", user, sb.ToString(), flashOk, flashErr);
        }

        public static string RenderTasks(Employee user, List<ProjectTask> tasks, List<Project> projects, List<Employee> employees, TaskFilter filter, string flashOk = null, string flashErr = null)
        {
            var sb = new StringBuilder();
            sb.Append("<div class=\"topbar\"><div><h1 class=\"page-title\">Реестр и доска задач</h1><div class=\"page-sub\">Динамическая фильтрация (AJAX), контроль приоритетов и сроков исполнения</div></div>");
            sb.Append("<div><a href=\"/reports/export\" class=\"btn btn-secondary\">Выгрузить CSV</a></div></div>");

            // Filter bar (supports both GET reload and live AJAX fetch /api/tasks)
            sb.Append("<div class=\"card\"><form id=\"filterForm\" method=\"get\" action=\"/tasks\" class=\"filter-bar\">");
            sb.Append("<div class=\"fg\"><label>Проект</label><select id=\"fProject\" name=\"projectId\"><option value=\"\">Все проекты</option>");
            foreach (var p in projects)
            {
                string sel = filter.ProjectId == p.ProjectId ? "selected" : "";
                sb.Append($"<option value=\"{p.ProjectId}\" {sel}>{E(p.Name)}</option>");
            }
            sb.Append("</select></div><div class=\"fg\"><label>Статус</label><select id=\"fStatus\" name=\"status\"><option value=\"\">Все статусы</option>");
            foreach (TaskStatusCode sc in Enum.GetValues(typeof(TaskStatusCode)))
            {
                string sel = filter.Status == sc ? "selected" : "";
                sb.Append($"<option value=\"{sc}\" {sel}>{E(EnumDisplayHelper.ToStatusDisplay(sc))}</option>");
            }
            sb.Append("</select></div><div class=\"fg\"><label>Приоритет</label><select id=\"fPriority\" name=\"priority\"><option value=\"\">Любой</option>");
            foreach (TaskPriority pr in Enum.GetValues(typeof(TaskPriority)))
            {
                string sel = filter.Priority == pr ? "selected" : "";
                sb.Append($"<option value=\"{(int)pr}\" {sel}>{E(EnumDisplayHelper.ToPriorityDisplay(pr))}</option>");
            }
            sb.Append("</select></div><div class=\"fg\"><label>Поиск по названию</label>");
            sb.Append($"<input id=\"fSearch\" type=\"text\" name=\"q\" value=\"{E(filter.SearchQuery)}\" placeholder=\"Ключевое слово...\"></div>");
            sb.Append("<div><button type=\"button\" onclick=\"applyAjaxFilter()\" class=\"btn btn-primary\">Применить (AJAX)</button> <a href=\"/tasks\" class=\"btn btn-secondary\">Сброс</a></div>");
            sb.Append("</form>");

            sb.Append("<div id=\"ajaxStatus\" style=\"font-size:12px;color:#64748b;margin-bottom:8px;\">Найдено задач: " + tasks.Count + "</div>");
            sb.Append("<table><thead><tr><th>ID</th><th>Задача / Проект</th><th>Приоритет</th><th>Статус</th><th>Исполнители</th><th>Срок</th><th></th></tr></thead><tbody id=\"tasksTbody\">");
            foreach (var t in tasks)
            {
                string assignees = t.Assignments.Count == 0 ? "<span style=\"color:#94a3b8;\">Не назначен</span>" : E(string.Join(", ", t.Assignments.Select(a => a.EmployeeName)));
                string ov = t.IsOverdue ? "<span class=\"badge badge-overdue\">Просрочена</span>" : "";
                sb.Append($"<tr><td>#{t.TaskId}</td><td><a href=\"/tasks/{t.TaskId}\"><strong>{E(t.Title)}</strong></a><div style=\"font-size:12px;color:#64748b;\">{E(t.ProjectName)}</div></td><td>{PriorityBadge(t.Priority)}</td><td>{StatusBadge(t.CurrentStatus)}</td><td>{assignees}</td><td style=\"white-space:nowrap;\">{t.DueDate:dd.MM.yyyy}{ov}</td><td><a class=\"btn btn-secondary btn-sm\" href=\"/tasks/{t.TaskId}\">Открыть</a></td></tr>");
            }
            sb.Append("</tbody></table></div>");

            if (user.Role == UserRole.Admin || user.Role == UserRole.ProjectManager)
            {
                sb.Append("<div class=\"card\"><div class=\"card-head\"><h2 class=\"card-title\">Поставить новую задачу</h2></div>");
                sb.Append("<form method=\"post\" action=\"/tasks/create\"><div class=\"form-row\">");
                sb.Append("<div class=\"form-group\"><label>Проект</label><select name=\"projectId\">");
                foreach (var p in projects) sb.Append($"<option value=\"{p.ProjectId}\">{E(p.Name)}</option>");
                sb.Append("</select></div><div class=\"form-group\"><label>Название задачи</label><input type=\"text\" name=\"title\" required placeholder=\"Формулировка задачи\"></div></div>");
                sb.Append("<div class=\"form-row\"><div class=\"form-group\"><label>Приоритет</label><select name=\"priority\"><option value=\"3\">Высокий</option><option value=\"2\" selected>Средний</option><option value=\"1\">Низкий</option></select></div>");
                sb.Append($"<div class=\"form-group\"><label>Срок выполнения</label><input type=\"date\" name=\"dueDate\" value=\"{DateTime.Today.AddDays(14):yyyy-MM-dd}\" required></div></div>");
                sb.Append("<div class=\"form-group\"><label>Назначить исполнителя сразу (необязательно)</label><select name=\"assigneeId\"><option value=\"\">Не назначать</option>");
                foreach (var e in employees.Where(x => x.IsActive)) sb.Append($"<option value=\"{e.EmployeeId}\">{E(e.FullName)} ({E(e.DepartmentName)})</option>");
                sb.Append("</select></div><div class=\"form-group\"><label>Описание задачи</label><textarea name=\"description\" placeholder=\"Критерии приемки и детали\"></textarea></div>");
                sb.Append("<button type=\"submit\" class=\"btn btn-primary\">Создать задачу</button></form></div>");
            }

            // AJAX filter script
            sb.Append(@"<script>
async function applyAjaxFilter() {
  const params = new URLSearchParams();
  const p = document.getElementById('fProject').value;
  const s = document.getElementById('fStatus').value;
  const pr = document.getElementById('fPriority').value;
  const q = document.getElementById('fSearch').value;
  if (p) params.set('projectId', p);
  if (s) params.set('status', s);
  if (pr) params.set('priority', pr);
  if (q) params.set('q', q);
  const resp = await fetch('/api/tasks?' + params.toString());
  const data = await resp.json();
  document.getElementById('ajaxStatus').textContent = 'Обновлено через AJAX (/api/tasks). Найдено задач: ' + data.length;
  const tbody = document.getElementById('tasksTbody');
  tbody.innerHTML = data.map(t => `<tr>
    <td>#${t.id}</td>
    <td><a href=""/tasks/${t.id}""><strong>${t.title}</strong></a><div style=""font-size:12px;color:#64748b;"">${t.project}</div></td>
    <td><span class=""prio ${t.priorityClass}"">${t.priority}</span></td>
    <td><span class=""badge ${t.statusClass}"">${t.status}</span></td>
    <td>${t.assignees || '<span style=""color:#94a3b8;"">Не назначен</span>'}</td>
    <td style=""white-space:nowrap;"">${t.dueDate}${t.isOverdue ? '<span class=""badge badge-overdue"">Просрочена</span>' : ''}</td>
    <td><a class=""btn btn-secondary btn-sm"" href=""/tasks/${t.id}"">Открыть</a></td>
  </tr>`).join('');
}
</script>");

            return RenderLayout("Задачи", "tasks", user, sb.ToString(), flashOk, flashErr);
        }

        public static string RenderTaskDetail(Employee user, ProjectTask task, List<Employee> allEmployees, string flashOk = null, string flashErr = null)
        {
            var sb = new StringBuilder();
            sb.Append($"<div class=\"topbar\"><div><h1 class=\"page-title\">Задача #{task.TaskId}: {E(task.Title)}</h1>");
            sb.Append($"<div class=\"page-sub\">Проект: {E(task.ProjectName)} | Автор: {E(task.AuthorName)} | Создана: {task.CreatedAt:dd.MM.yyyy HH:mm}</div></div>");
            sb.Append("<div><a href=\"/tasks\" class=\"btn btn-secondary\">К списку задач</a></div></div>");

            sb.Append("<div class=\"grid-2\">");
            // Left column: attributes + transition form + assignees
            sb.Append("<div><div class=\"card\"><div class=\"card-head\"><h2 class=\"card-title\">Параметры задачи</h2><div>");
            sb.Append(PriorityBadge(task.Priority) + " " + StatusBadge(task.CurrentStatus));
            if (task.IsOverdue) sb.Append("<span class=\"badge badge-overdue\">Просрочена</span>");
            sb.Append("</div></div>");
            sb.Append($"<p style=\"margin-top:0;\">{E(task.Description)}</p>");
            sb.Append($"<div style=\"font-size:13px;color:#475569;\"><strong>Срок выполнения:</strong> {task.DueDate:dd.MM.yyyy}</div></div>");

            // Status transition card
            var nextAllowed = TaskStatusValidator.GetAllowedNextStatuses(task.CurrentStatus);
            sb.Append("<div class=\"card\"><div class=\"card-head\"><h2 class=\"card-title\">Изменить статус задачи</h2></div>");
            if (nextAllowed.Count == 0)
            {
                sb.Append("<div style=\"color:#64748b;\">Задача находится в терминальном состоянии. Дальнейшие переходы заблокированы конечным автоматом и триггером БД.</div>");
            }
            else
            {
                sb.Append($"<form method=\"post\" action=\"/tasks/{task.TaskId}/status\">");
                sb.Append("<div class=\"form-group\"><label>Следующий допустимый статус</label><select name=\"status\">");
                foreach (var st in nextAllowed)
                {
                    sb.Append($"<option value=\"{st}\">{E(EnumDisplayHelper.ToStatusDisplay(st))}</option>");
                }
                sb.Append("</select></div>");
                sb.Append("<div class=\"form-group\"><label>Комментарий к изменению статуса</label><textarea name=\"comment\" placeholder=\"Укажите результат этапа или причину возврата\"></textarea></div>");
                sb.Append("<button type=\"submit\" class=\"btn btn-primary\">Сохранить новый статус</button></form>");
            }
            sb.Append("</div>");

            // Assignees card
            sb.Append("<div class=\"card\"><div class=\"card-head\"><h2 class=\"card-title\">Назначенные исполнители</h2></div>");
            if (task.Assignments.Count == 0)
            {
                sb.Append("<p style=\"color:#64748b;margin-top:0;\">Исполнители не назначены.</p>");
            }
            else
            {
                sb.Append("<table><thead><tr><th>Сотрудник</th><th>Отдел</th><th>Назначен</th><th></th></tr></thead><tbody>");
                foreach (var a in task.Assignments)
                {
                    string del = (user.Role != UserRole.Developer && !task.IsTerminal)
                        ? $"<form method=\"post\" action=\"/tasks/{task.TaskId}/unassign\" style=\"margin:0;\"><input type=\"hidden\" name=\"employeeId\" value=\"{a.EmployeeId}\"><button class=\"btn btn-danger btn-sm\">Снять</button></form>"
                        : "";
                    sb.Append($"<tr><td><strong>{E(a.EmployeeName)}</strong> ({E(a.EmployeeUsername)})</td><td>{E(a.DepartmentName)}</td><td>{a.AssignedAt:dd.MM.yyyy}</td><td>{del}</td></tr>");
                }
                sb.Append("</tbody></table>");
            }

            if (user.Role != UserRole.Developer && !task.IsTerminal)
            {
                sb.Append($"<form method=\"post\" action=\"/tasks/{task.TaskId}/assign\" style=\"margin-top:14px;display:flex;gap:8px;\">");
                sb.Append("<select name=\"employeeId\">");
                foreach (var emp in allEmployees.Where(x => x.IsActive))
                    sb.Append($"<option value=\"{emp.EmployeeId}\">{E(emp.FullName)} - {E(emp.DepartmentName)}</option>");
                sb.Append("</select><button type=\"submit\" class=\"btn btn-secondary\" style=\"white-space:nowrap;\">Назначить</button></form>");
            }
            sb.Append("</div></div>");

            // Right column: status audit timeline
            sb.Append("<div class=\"card\"><div class=\"card-head\"><h2 class=\"card-title\">История изменения статусов (аудит)</h2></div><div class=\"timeline\">");
            foreach (var h in task.StatusHistory)
            {
                sb.Append($"<div class=\"tl-item\"><div class=\"tl-meta\">{h.ChangedAt:dd.MM.yyyy HH:mm:ss} - <strong>{E(h.EmployeeName)}</strong></div>");
                sb.Append($"<div style=\"margin-top:3px;\">{StatusBadge(h.Status)}</div>");
                if (!string.IsNullOrEmpty(h.Comment)) sb.Append($"<div class=\"tl-comment\">{E(h.Comment)}</div>");
                sb.Append("</div>");
            }
            sb.Append("</div></div></div>");

            return RenderLayout("Задача #" + task.TaskId, "tasks", user, sb.ToString(), flashOk, flashErr);
        }

        public static string RenderEmployees(Employee user, List<Department> departments, List<Employee> employees, string flashOk = null, string flashErr = null)
        {
            var sb = new StringBuilder();
            sb.Append("<div class=\"topbar\"><div><h1 class=\"page-title\">Справочник сотрудников и отделов</h1><div class=\"page-sub\">Администрирование учетных записей, организационной структуры и ролей доступа</div></div></div>");

            sb.Append("<div class=\"grid-2\">");
            // Departments
            sb.Append("<div class=\"card\"><div class=\"card-head\"><h2 class=\"card-title\">Отделы организации</h2></div><table><thead><tr><th>ID</th><th>Название отдела</th><th>Сотрудников</th></tr></thead><tbody>");
            foreach (var d in departments) sb.Append($"<tr><td>#{d.DepartmentId}</td><td><strong>{E(d.Name)}</strong></td><td>{d.EmployeeCount}</td></tr>");
            sb.Append("</tbody></table><form method=\"post\" action=\"/departments/create\" style=\"margin-top:14px;display:flex;gap:8px;\">");
            sb.Append("<input type=\"text\" name=\"name\" placeholder=\"Название нового отдела\" required><button class=\"btn btn-primary\" type=\"submit\">Добавить</button></form></div>");

            // Add employee
            sb.Append("<div class=\"card\"><div class=\"card-head\"><h2 class=\"card-title\">Добавить сотрудника</h2></div><form method=\"post\" action=\"/employees/create\">");
            sb.Append("<div class=\"form-row\"><div class=\"form-group\"><label>Фамилия</label><input type=\"text\" name=\"lastName\" required></div><div class=\"form-group\"><label>Имя</label><input type=\"text\" name=\"firstName\" required></div></div>");
            sb.Append("<div class=\"form-row\"><div class=\"form-group\"><label>Отдел</label><select name=\"departmentId\">");
            foreach (var d in departments) sb.Append($"<option value=\"{d.DepartmentId}\">{E(d.Name)}</option>");
            sb.Append("</select></div><div class=\"form-group\"><label>Внутр. номер</label><input type=\"text\" name=\"extension\" required placeholder=\"1005\"></div></div>");
            sb.Append("<div class=\"form-row\"><div class=\"form-group\"><label>Логин</label><input type=\"text\" name=\"username\" required></div><div class=\"form-group\"><label>Пароль</label><input type=\"password\" name=\"password\" required></div></div>");
            sb.Append("<div class=\"form-group\"><label>Роль</label><select name=\"role\"><option value=\"Developer\">Сотрудник-исполнитель</option><option value=\"ProjectManager\">Руководитель проекта</option><option value=\"Admin\">Администратор</option></select></div>");
            sb.Append("<button class=\"btn btn-primary\" type=\"submit\">Создать учетную запись</button></form></div></div>");

            // Employees list
            sb.Append("<div class=\"card\"><div class=\"card-head\"><h2 class=\"card-title\">Учетные записи сотрудников</h2></div><table><thead><tr><th>ID</th><th>ФИО</th><th>Логин / Внутр. №</th><th>Отдел</th><th>Роль</th><th>Статус</th><th>Управление</th></tr></thead><tbody>");
            foreach (var emp in employees)
            {
                sb.Append($"<tr><td>#{emp.EmployeeId}</td><td><strong>{E(emp.FullName)}</strong></td><td><code>{E(emp.Username)}</code> / {E(emp.ExtensionNumber)}</td><td>{E(emp.DepartmentName)}</td><td>{E(EnumDisplayHelper.ToRoleDisplay(emp.Role))}</td><td>{(emp.IsActive ? "<span class=\"badge badge-done\">Активен</span>" : "<span class=\"badge badge-rejected\">Отключен</span>")}</td>");
                sb.Append($"<td><form method=\"post\" action=\"/employees/role\" style=\"display:inline-flex;gap:6px;\"><input type=\"hidden\" name=\"employeeId\" value=\"{emp.EmployeeId}\"><select name=\"role\" style=\"width:auto;padding:4px 6px;\">");
                foreach (UserRole r in Enum.GetValues(typeof(UserRole)))
                {
                    sb.Append($"<option value=\"{r}\" {(emp.Role == r ? "selected" : "")}>{E(EnumDisplayHelper.ToRoleDisplay(r))}</option>");
                }
                sb.Append("</select><button class=\"btn btn-secondary btn-sm\" type=\"submit\">Роль</button></form></td></tr>");
            }
            sb.Append("</tbody></table></div>");

            return RenderLayout("Сотрудники и отделы", "employees", user, sb.ToString(), flashOk, flashErr);
        }

        public static string RenderReports(Employee user, ParallelBenchmarkResult bench, List<EmployeeWorkloadItem> workload)
        {
            var sb = new StringBuilder();
            sb.Append("<div class=\"topbar\"><div><h1 class=\"page-title\">Аналитика, загрузка и параллельный расчет отчетов</h1>");
            sb.Append("<div class=\"page-sub\">Сводные показатели проектов, загруженность сотрудников и замер ускорения TPL Parallel.ForEach</div></div>");
            sb.Append("<div><a href=\"/reports/export\" class=\"btn btn-primary\">Экспорт задач в CSV</a></div></div>");

            // Parallel benchmark banner
            sb.Append("<div class=\"grid-4\">");
            sb.Append($"<div class=\"kpi\"><div class=\"kpi-label\">Последовательный расчет</div><div class=\"kpi-value\">{bench.SequentialMs:0.##} мс</div><div class=\"kpi-foot\">{bench.ProjectsEvaluated} проекта, {bench.Iterations} итераций</div></div>");
            sb.Append($"<div class=\"kpi success\"><div class=\"kpi-label\">Параллельный (Parallel.ForEach)</div><div class=\"kpi-value\">{bench.ParallelMs:0.##} мс</div><div class=\"kpi-foot\">Логических ядер CPU: {bench.ProcessorCount}</div></div>");
            sb.Append($"<div class=\"kpi\"><div class=\"kpi-label\">Коэффициент ускорения</div><div class=\"kpi-value\">{bench.Speedup:0.##}x</div><div class=\"kpi-foot\">Библиотека TPL (.NET 4.8)</div></div>");
            sb.Append($"<div class=\"kpi\"><div class=\"kpi-label\">Всего отчетов</div><div class=\"kpi-value\">{bench.Reports.Count}</div><div class=\"kpi-foot\">Агрегация без гонки данных</div></div>");
            sb.Append("</div>");

            // Project reports table
            sb.Append("<div class=\"card\"><div class=\"card-head\"><h2 class=\"card-title\">Сводная ведомость выполнения проектов</h2></div><table><thead><tr><th>Проект</th><th>Руководитель</th><th>Всего</th><th>В работе</th><th>На проверке</th><th>Выполнено</th><th>Просрочено</th><th>Высокий приор.</th><th>Прогресс</th></tr></thead><tbody>");
            foreach (var r in bench.Reports)
            {
                sb.Append($"<tr><td><strong>{E(r.ProjectName)}</strong></td><td>{E(r.ManagerName)}</td><td>{r.TotalTasks}</td><td>{r.InProgressTasks}</td><td>{r.InReviewTasks}</td><td>{r.CompletedTasks}</td><td>{(r.OverdueTasks > 0 ? $"<span class=\"badge badge-overdue\">{r.OverdueTasks}</span>" : "0")}</td><td>{r.HighPriorityShare:0.#}%</td><td><strong>{r.ProgressPercent}%</strong></td></tr>");
            }
            sb.Append("</tbody></table></div>");

            // Employee workload
            sb.Append("<div class=\"card\"><div class=\"card-head\"><h2 class=\"card-title\">Загруженность сотрудников</h2></div><table><thead><tr><th>Сотрудник</th><th>Отдел</th><th>Роль</th><th>Назначено всего</th><th>Активных</th><th>Выполнено</th><th>Просрочено</th></tr></thead><tbody>");
            foreach (var w in workload)
            {
                sb.Append($"<tr><td><strong>{E(w.FullName)}</strong></td><td>{E(w.DepartmentName)}</td><td>{E(w.RoleDisplay)}</td><td>{w.AssignedTotal}</td><td><strong>{w.ActiveTasks}</strong></td><td>{w.CompletedTasks}</td><td>{(w.OverdueTasks > 0 ? $"<span class=\"badge badge-overdue\">{w.OverdueTasks}</span>" : "0")}</td></tr>");
            }
            sb.Append("</tbody></table></div>");

            return RenderLayout("Аналитика и отчеты", "reports", user, sb.ToString());
        }
    }
}
