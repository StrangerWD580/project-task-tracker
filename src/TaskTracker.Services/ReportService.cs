using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TaskTracker.Core.Dto;
using TaskTracker.Core.Infrastructure;
using TaskTracker.Core.Interfaces;
using TaskTracker.Core.Models;

namespace TaskTracker.Services
{
    /// <summary>
    /// Сервис аналитики, контроля сроков и параллельного формирования отчетов (TPL Parallel.ForEach).
    /// </summary>
    public class ReportService
    {
        private readonly IProjectRepository _projects;
        private readonly ITaskRepository _tasks;
        private readonly IEmployeeRepository _employees;
        private readonly IAppLogger _logger;

        public ReportService(
            IProjectRepository projects,
            ITaskRepository tasks,
            IEmployeeRepository employees,
            IAppLogger logger)
        {
            _projects = projects;
            _tasks = tasks;
            _employees = employees;
            _logger = logger;
        }

        public DashboardSummary GetDashboardSummary()
        {
            var projects = _projects.GetAll();
            var allTasks = _tasks.GetAll();
            var employees = _employees.GetAll();

            var summary = new DashboardSummary
            {
                TotalProjects = projects.Count,
                TotalTasks = allTasks.Count,
                NewTasks = allTasks.Count(t => t.CurrentStatus == TaskStatusCode.New),
                InProgressTasks = allTasks.Count(t => t.CurrentStatus == TaskStatusCode.InProgress),
                InReviewTasks = allTasks.Count(t => t.CurrentStatus == TaskStatusCode.InReview),
                CompletedTasks = allTasks.Count(t => t.CurrentStatus == TaskStatusCode.Completed),
                RejectedTasks = allTasks.Count(t => t.CurrentStatus == TaskStatusCode.Rejected),
                OverdueTasks = allTasks.Count(t => t.IsOverdue),
                ActiveEmployees = employees.Count(e => e.IsActive),
                AverageProgress = projects.Count == 0
                    ? 0.0
                    : Math.Round(projects.Average(p => (double)p.Progress), 1, MidpointRounding.AwayFromZero),
                Projects = projects,
                UrgentTasks = allTasks
                    .Where(t => !t.IsTerminal)
                    .OrderByDescending(t => t.IsOverdue)
                    .ThenByDescending(t => (int)t.Priority)
                    .ThenBy(t => t.DueDate)
                    .Take(6)
                    .ToList(),
                RecentActivity = _tasks.GetRecentStatusEntries(8)
            };
            return summary;
        }

        public List<EmployeeWorkloadItem> GetEmployeeWorkload()
        {
            var employees = _employees.GetAll();
            var allTasks = _tasks.GetAll();

            var result = new List<EmployeeWorkloadItem>(employees.Count);
            foreach (var e in employees)
            {
                var myTasks = allTasks.Where(t => t.Assignments.Any(a => a.EmployeeId == e.EmployeeId)).ToList();
                result.Add(new EmployeeWorkloadItem
                {
                    EmployeeId = e.EmployeeId,
                    FullName = e.FullName,
                    DepartmentName = e.DepartmentName,
                    RoleDisplay = EnumDisplayHelper.ToRoleDisplay(e.Role),
                    AssignedTotal = myTasks.Count,
                    ActiveTasks = myTasks.Count(t => !t.IsTerminal),
                    CompletedTasks = myTasks.Count(t => t.CurrentStatus == TaskStatusCode.Completed),
                    OverdueTasks = myTasks.Count(t => t.IsOverdue)
                });
            }
            return result.OrderByDescending(w => w.ActiveTasks).ThenBy(w => w.FullName).ToList();
        }

        /// <summary>
        /// Вычисляет сводные показатели по проектам последовательно и параллельно (Parallel.ForEach)
        /// с замером времени выполнения для демонстрации многопоточной обработки аналитики.
        /// </summary>
        public ParallelBenchmarkResult RunParallelAnalyticsBenchmark(int iterations = 15000)
        {
            var projects = _projects.GetAll();
            var allTasks = _tasks.GetAll();
            var tasksByProject = projects.ToDictionary(
                p => p.ProjectId,
                p => allTasks.Where(t => t.ProjectId == p.ProjectId).ToList());

            // 1. Последовательный расчет
            var swSeq = Stopwatch.StartNew();
            var seqReports = new List<ProjectReportItem>(projects.Count);
            foreach (var p in projects)
            {
                seqReports.Add(ComputeProjectMetrics(p, tasksByProject[p.ProjectId], iterations));
            }
            swSeq.Stop();

            // 2. Параллельный расчет с использованием TPL Parallel.ForEach
            var swPar = Stopwatch.StartNew();
            var parBag = new ConcurrentBag<ProjectReportItem>();
            Parallel.ForEach(projects, p =>
            {
                parBag.Add(ComputeProjectMetrics(p, tasksByProject[p.ProjectId], iterations));
            });
            swPar.Stop();

            double seqMs = Math.Round(swSeq.Elapsed.TotalMilliseconds, 2, MidpointRounding.AwayFromZero);
            double parMs = Math.Round(Math.Max(swPar.Elapsed.TotalMilliseconds, 0.01), 2, MidpointRounding.AwayFromZero);
            double speedup = Math.Round(seqMs / parMs, 2, MidpointRounding.AwayFromZero);

            _logger.Info(nameof(ReportService),
                $"Аналитика по {projects.Count} проектам ({iterations} итер.): посл.={seqMs} мс, паралл.={parMs} мс, ускорение={speedup}x.");

            return new ParallelBenchmarkResult
            {
                ProjectsEvaluated = projects.Count,
                Iterations = iterations,
                SequentialMs = seqMs,
                ParallelMs = parMs,
                Speedup = speedup,
                ProcessorCount = Environment.ProcessorCount,
                Reports = parBag.OrderBy(r => r.ProjectId).ToList()
            };
        }

        private static ProjectReportItem ComputeProjectMetrics(Project project, List<ProjectTask> projectTasks, int iterations)
        {
            int total = projectTasks.Count;
            int completed = 0, inProgress = 0, inReview = 0, overdue = 0, highPrio = 0;

            // Моделирование вычислительной нагрузки агрегации оценок сроков и рисков
            double riskAccumulator = 0.0;
            for (int iter = 0; iter < iterations; iter++)
            {
                double weight = 0.0;
                for (int i = 0; i < projectTasks.Count; i++)
                {
                    var t = projectTasks[i];
                    int daysLeft = (t.DueDate.Date - DateTime.Today).Days;
                    weight += ((int)t.Priority * 1.5) / (Math.Abs(daysLeft) + 1.0);
                }
                riskAccumulator += weight * 0.0001;
            }
            if (riskAccumulator < 0) total = 0; // защита от оптимизации JIT

            foreach (var t in projectTasks)
            {
                if (t.CurrentStatus == TaskStatusCode.Completed) completed++;
                if (t.CurrentStatus == TaskStatusCode.InProgress) inProgress++;
                if (t.CurrentStatus == TaskStatusCode.InReview) inReview++;
                if (t.IsOverdue) overdue++;
                if (t.Priority == TaskPriority.High) highPrio++;
            }

            int progress = total == 0 ? 0 : (int)Math.Round((decimal)completed * 100m / (decimal)total, 0, MidpointRounding.AwayFromZero);
            double highShare = total == 0 ? 0.0 : Math.Round((double)highPrio * 100.0 / total, 1, MidpointRounding.AwayFromZero);

            return new ProjectReportItem
            {
                ProjectId = project.ProjectId,
                ProjectName = project.Name,
                ManagerName = project.ManagerName,
                StartDate = project.StartDate,
                EndDate = project.EndDate,
                TotalTasks = total,
                CompletedTasks = completed,
                InProgressTasks = inProgress,
                InReviewTasks = inReview,
                OverdueTasks = overdue,
                ProgressPercent = progress,
                HighPriorityShare = highShare
            };
        }

        public string ExportTasksCsv(TaskFilter filter = null)
        {
            var tasks = _tasks.GetAll(filter);
            var sb = new StringBuilder();
            sb.AppendLine("ID;Проект;Задача;Приоритет;Статус;Срок;Просрочена;Исполнители");
            foreach (var t in tasks)
            {
                string assignees = string.Join(", ", t.Assignments.Select(a => a.EmployeeName));
                sb.AppendLine(string.Join(";",
                    t.TaskId,
                    EscapeCsv(t.ProjectName),
                    EscapeCsv(t.Title),
                    EnumDisplayHelper.ToPriorityDisplay(t.Priority),
                    EnumDisplayHelper.ToStatusDisplay(t.CurrentStatus),
                    t.DueDate.ToString("dd.MM.yyyy"),
                    t.IsOverdue ? "Да" : "Нет",
                    EscapeCsv(assignees)));
            }
            return sb.ToString();
        }

        private static string EscapeCsv(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            if (s.Contains(";") || s.Contains("\"") || s.Contains("\n"))
                return "\"" + s.Replace("\"", "\"\"") + "\"";
            return s;
        }
    }
}
