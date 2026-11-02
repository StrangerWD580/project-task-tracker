using System;
using System.Collections.Generic;
using TaskTracker.Core.Models;

namespace TaskTracker.Core.Dto
{
    public class TaskFilter
    {
        public int? ProjectId { get; set; }
        public TaskStatusCode? Status { get; set; }
        public TaskPriority? Priority { get; set; }
        public int? AssigneeId { get; set; }
        public bool OnlyOverdue { get; set; }
        public string SearchQuery { get; set; }
    }

    public class DashboardSummary
    {
        public int TotalProjects { get; set; }
        public int TotalTasks { get; set; }
        public int NewTasks { get; set; }
        public int InProgressTasks { get; set; }
        public int InReviewTasks { get; set; }
        public int CompletedTasks { get; set; }
        public int RejectedTasks { get; set; }
        public int OverdueTasks { get; set; }
        public int ActiveEmployees { get; set; }
        public double AverageProgress { get; set; }
        public List<Project> Projects { get; set; } = new List<Project>();
        public List<ProjectTask> UrgentTasks { get; set; } = new List<ProjectTask>();
        public List<TaskStatusEntry> RecentActivity { get; set; } = new List<TaskStatusEntry>();
    }

    public class ProjectReportItem
    {
        public int ProjectId { get; set; }
        public string ProjectName { get; set; }
        public string ManagerName { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public int TotalTasks { get; set; }
        public int CompletedTasks { get; set; }
        public int InProgressTasks { get; set; }
        public int InReviewTasks { get; set; }
        public int OverdueTasks { get; set; }
        public int ProgressPercent { get; set; }
        public double HighPriorityShare { get; set; }
    }

    public class EmployeeWorkloadItem
    {
        public int EmployeeId { get; set; }
        public string FullName { get; set; }
        public string DepartmentName { get; set; }
        public string RoleDisplay { get; set; }
        public int AssignedTotal { get; set; }
        public int ActiveTasks { get; set; }
        public int CompletedTasks { get; set; }
        public int OverdueTasks { get; set; }
    }

    public class ParallelBenchmarkResult
    {
        public int ProjectsEvaluated { get; set; }
        public int Iterations { get; set; }
        public double SequentialMs { get; set; }
        public double ParallelMs { get; set; }
        public double Speedup { get; set; }
        public int ProcessorCount { get; set; }
        public List<ProjectReportItem> Reports { get; set; } = new List<ProjectReportItem>();
    }
}
