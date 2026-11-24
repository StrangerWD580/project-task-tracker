using System;
using System.Collections.Generic;
using TaskTracker.Core.Domain;
using TaskTracker.Core.Dto;
using TaskTracker.Core.Infrastructure;
using TaskTracker.Core.Interfaces;
using TaskTracker.Core.Models;

namespace TaskTracker.Services
{
    public class ProjectService
    {
        private readonly IProjectRepository _projects;
        private readonly IEmployeeRepository _employees;
        private readonly ITaskRepository _tasks;
        private readonly IAppLogger _logger;

        public ProjectService(IProjectRepository projects, IEmployeeRepository employees, ITaskRepository tasks, IAppLogger logger)
        {
            _projects = projects;
            _employees = employees;
            _tasks = tasks;
            _logger = logger;
        }

        public List<Project> GetAll() => _projects.GetAll();
        public Project GetById(int projectId) => _projects.GetById(projectId);

        public int CreateProject(Employee actor, string name, string description, DateTime startDate, DateTime endDate, int managerId)
        {
            AuthService.RequireRole(actor, UserRole.Admin, UserRole.ProjectManager);

            if (string.IsNullOrWhiteSpace(name))
                throw new DomainException("Название проекта не может быть пустым.");
            if (endDate.Date < startDate.Date)
                throw new DomainException("Дата окончания проекта не может быть раньше даты начала.");
            if (_employees.GetById(managerId) == null)
                throw new DomainException("Указанный руководитель проекта не найден.");
            if (_projects.GetByName(name.Trim()) != null)
                throw new DomainException("Проект с таким названием уже существует.");

            var project = new Project
            {
                Name = name.Trim(),
                Description = (description ?? string.Empty).Trim(),
                StartDate = startDate.Date,
                EndDate = endDate.Date,
                ManagerId = managerId
            };
            int id = _projects.Create(project);
            _logger.Info(nameof(ProjectService), $"Создан проект '{project.Name}' (id={id}, автор={actor.Username}).");
            return id;
        }

        public int RecalculateProgress(int projectId)
        {
            int progress = _tasks.CalculateProjectProgress(projectId);
            _projects.UpdateProgress(projectId, progress);
            return progress;
        }

        public void DeleteProject(Employee actor, int projectId)
        {
            AuthService.RequireRole(actor, UserRole.Admin);
            var existing = _projects.GetById(projectId);
            if (existing == null) throw new DomainException("Проект не найден.");
            _projects.Delete(projectId);
            _logger.Info(nameof(ProjectService), $"Удален проект id={projectId} (админ={actor.Username}).");
        }
    }

    public class TaskService
    {
        private readonly ITaskRepository _tasks;
        private readonly IProjectRepository _projects;
        private readonly IEmployeeRepository _employees;
        private readonly ProjectService _projectService;
        private readonly IAppLogger _logger;

        public TaskService(
            ITaskRepository tasks,
            IProjectRepository projects,
            IEmployeeRepository employees,
            ProjectService projectService,
            IAppLogger logger)
        {
            _tasks = tasks;
            _projects = projects;
            _employees = employees;
            _projectService = projectService;
            _logger = logger;
        }

        public List<ProjectTask> GetTasks(TaskFilter filter = null) => _tasks.GetAll(filter);
        public ProjectTask GetTaskDetails(int taskId) => _tasks.GetById(taskId);
        public List<TaskStatusEntry> GetRecentHistory(int limit = 15) => _tasks.GetRecentStatusEntries(limit);

        public int CreateTask(Employee actor, int projectId, string title, string description, TaskPriority priority, DateTime dueDate, int? assigneeId = null)
        {
            AuthService.RequireRole(actor, UserRole.Admin, UserRole.ProjectManager);

            var project = _projects.GetById(projectId);
            if (project == null) throw new DomainException("Указанный проект не найден.");
            if (string.IsNullOrWhiteSpace(title))
                throw new DomainException("Название задачи не может быть пустым.");
            if (dueDate.Date < project.StartDate.Date)
                throw new DomainException("Срок выполнения задачи не может быть раньше даты начала проекта.");

            var task = new ProjectTask
            {
                ProjectId = projectId,
                AuthorId = actor.EmployeeId,
                Title = title.Trim(),
                Description = (description ?? string.Empty).Trim(),
                Priority = priority,
                DueDate = dueDate.Date
            };

            int taskId = _tasks.Create(task, actor.EmployeeId, "Задача создана и поставлена в план");
            if (assigneeId.HasValue && assigneeId.Value > 0)
            {
                AssignEmployee(actor, taskId, assigneeId.Value);
            }

            _projectService.RecalculateProgress(projectId);
            _logger.Info(nameof(TaskService), $"Создана задача '{task.Title}' (id={taskId}, проект={projectId}, автор={actor.Username}).");
            return taskId;
        }

        public void AssignEmployee(Employee actor, int taskId, int employeeId)
        {
            AuthService.RequireRole(actor, UserRole.Admin, UserRole.ProjectManager);

            var task = _tasks.GetById(taskId);
            if (task == null) throw new DomainException("Задача не найдена.");
            if (task.IsTerminal)
                throw new DomainException("Нельзя назначить исполнителя на завершенную или отклоненную задачу.", "TASK_CLOSED");

            var emp = _employees.GetById(employeeId);
            if (emp == null || !emp.IsActive)
                throw new DomainException("Указанный сотрудник не найден или неактивен.");
            if (_tasks.IsAssigned(taskId, employeeId))
                throw new DomainException("Сотрудник уже назначен на эту задачу.", "DUPLICATE_ASSIGNMENT");

            _tasks.AddAssignment(taskId, employeeId);
            _logger.Info(nameof(TaskService), $"На задачу id={taskId} назначен сотрудник '{emp.Username}' (инициатор={actor.Username}).");
        }

        public void UnassignEmployee(Employee actor, int taskId, int employeeId)
        {
            AuthService.RequireRole(actor, UserRole.Admin, UserRole.ProjectManager);
            var task = _tasks.GetById(taskId);
            if (task == null) throw new DomainException("Задача не найдена.");
            if (task.IsTerminal)
                throw new DomainException("Нельзя снимать исполнителей с завершенной задачи.");

            _tasks.RemoveAssignment(taskId, employeeId);
            _logger.Info(nameof(TaskService), $"С задачи id={taskId} снят исполнитель id={employeeId}.");
        }

        public int ChangeStatus(Employee actor, int taskId, TaskStatusCode newStatus, string comment)
        {
            if (actor == null) throw new AuthorizationException("Требуется авторизация.");

            var task = _tasks.GetById(taskId);
            if (task == null) throw new DomainException("Задача не найдена.");

            // Исполнитель может менять статус только у назначенных на него задач
            if (actor.Role == UserRole.Developer && !_tasks.IsAssigned(taskId, actor.EmployeeId))
            {
                throw new AuthorizationException("Сотрудник может изменять статус только назначенных ему задач.");
            }

            TaskStatusValidator.EnsureTransitionAllowed(task.CurrentStatus, newStatus, actor.Role);

            string cleanComment = string.IsNullOrWhiteSpace(comment)
                ? $"Переход в статус «{EnumDisplayHelper.ToStatusDisplay(newStatus)}»"
                : comment.Trim();

            _tasks.AddStatusEntry(taskId, actor.EmployeeId, newStatus, cleanComment);
            int newProgress = _projectService.RecalculateProgress(task.ProjectId);

            _logger.Info(nameof(TaskService),
                $"Статус задачи id={taskId} изменен: {task.CurrentStatus} -> {newStatus} ({actor.Username}). Прогресс проекта id={task.ProjectId}: {newProgress}%.");
            return newProgress;
        }
    }
}
