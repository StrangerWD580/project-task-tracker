using System;
using System.Collections.Generic;
using TaskTracker.Core.Dto;
using TaskTracker.Core.Models;

namespace TaskTracker.Core.Interfaces
{
    public interface IDepartmentRepository
    {
        List<Department> GetAll();
        Department GetById(int departmentId);
        Department GetByName(string name);
        int Create(string name);
        void Update(int departmentId, string name);
        void Delete(int departmentId);
    }

    public interface IEmployeeRepository
    {
        List<Employee> GetAll();
        Employee GetById(int employeeId);
        Employee GetByUsername(string username);
        Employee GetByExtension(string extensionNumber);
        int Create(Employee employee);
        void Update(Employee employee);
        void UpdateRole(int employeeId, UserRole role);
        void SetActive(int employeeId, bool isActive);
    }

    public interface IProjectRepository
    {
        List<Project> GetAll();
        Project GetById(int projectId);
        Project GetByName(string name);
        int Create(Project project);
        void Update(Project project);
        void UpdateProgress(int projectId, int progress);
        void Delete(int projectId);
    }

    public interface ITaskRepository
    {
        List<ProjectTask> GetAll(TaskFilter filter = null);
        ProjectTask GetById(int taskId);
        int Create(ProjectTask task, int initialStatusEmployeeId, string initialComment);
        void Update(ProjectTask task);
        void Delete(int taskId);

        List<TaskAssignment> GetAssignments(int taskId);
        bool IsAssigned(int taskId, int employeeId);
        void AddAssignment(int taskId, int employeeId);
        void RemoveAssignment(int taskId, int employeeId);

        List<TaskStatusEntry> GetStatusHistory(int taskId);
        List<TaskStatusEntry> GetRecentStatusEntries(int limit);
        void AddStatusEntry(int taskId, int employeeId, TaskStatusCode status, string comment);
        int CalculateProjectProgress(int projectId);
    }
}
