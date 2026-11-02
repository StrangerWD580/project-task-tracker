using System;
using System.Collections.Generic;

namespace TaskTracker.Core.Models
{
    /// <summary>Структурное подразделение организации (таблица department).</summary>
    public class Department
    {
        public int DepartmentId { get; set; }
        public string Name { get; set; }
        public int EmployeeCount { get; set; }
    }

    /// <summary>Участник проектной деятельности (таблица employee).</summary>
    public class Employee
    {
        public int EmployeeId { get; set; }
        public int DepartmentId { get; set; }
        public string DepartmentName { get; set; }
        public string LastName { get; set; }
        public string FirstName { get; set; }
        public string ExtensionNumber { get; set; }
        public string Username { get; set; }
        public string PasswordHash { get; set; }
        public UserRole Role { get; set; }
        public bool IsActive { get; set; }

        public string FullName => $"{LastName} {FirstName}".Trim();
    }

    /// <summary>Проект организации (таблица project).</summary>
    public class Project
    {
        public int ProjectId { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public int ManagerId { get; set; }
        public string ManagerName { get; set; }
        public int Progress { get; set; }
        public int TotalTasks { get; set; }
        public int CompletedTasks { get; set; }
        public int OverdueTasks { get; set; }
    }

    /// <summary>Задача в рамках проекта (таблица task).</summary>
    public class ProjectTask
    {
        public int TaskId { get; set; }
        public int ProjectId { get; set; }
        public string ProjectName { get; set; }
        public int AuthorId { get; set; }
        public string AuthorName { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public TaskPriority Priority { get; set; }
        public DateTime DueDate { get; set; }
        public DateTime CreatedAt { get; set; }
        public TaskStatusCode CurrentStatus { get; set; }
        public List<TaskAssignment> Assignments { get; set; } = new List<TaskAssignment>();
        public List<TaskStatusEntry> StatusHistory { get; set; } = new List<TaskStatusEntry>();

        public bool IsTerminal =>
            CurrentStatus == TaskStatusCode.Completed || CurrentStatus == TaskStatusCode.Rejected;

        public bool IsOverdue =>
            !IsTerminal && DueDate.Date < DateTime.Today;
    }

    /// <summary>Назначение исполнителя на задачу (таблица assignment).</summary>
    public class TaskAssignment
    {
        public int TaskId { get; set; }
        public int EmployeeId { get; set; }
        public string EmployeeName { get; set; }
        public string EmployeeUsername { get; set; }
        public string DepartmentName { get; set; }
        public DateTime AssignedAt { get; set; }
    }

    /// <summary>Запись журнала изменения статуса задачи (таблица task_status).</summary>
    public class TaskStatusEntry
    {
        public long StatusId { get; set; }
        public int TaskId { get; set; }
        public string TaskTitle { get; set; }
        public string ProjectName { get; set; }
        public int EmployeeId { get; set; }
        public string EmployeeName { get; set; }
        public TaskStatusCode Status { get; set; }
        public DateTime ChangedAt { get; set; }
        public string Comment { get; set; }
    }
}
