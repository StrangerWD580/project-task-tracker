using System;

namespace TaskTracker.Core.Models
{
    /// <summary>Роль пользователя в информационной системе.</summary>
    public enum UserRole
    {
        Admin = 1,
        ProjectManager = 2,
        Developer = 3
    }

    /// <summary>Приоритет задачи проекта (1 - Низкий, 2 - Средний, 3 - Высокий).</summary>
    public enum TaskPriority
    {
        Low = 1,
        Medium = 2,
        High = 3
    }

    /// <summary>Состояние жизненного цикла задачи.</summary>
    public enum TaskStatusCode
    {
        New = 1,
        InProgress = 2,
        InReview = 3,
        Completed = 4,
        Rejected = 5
    }

    public static class EnumDisplayHelper
    {
        public static string ToRoleDisplay(UserRole role)
        {
            switch (role)
            {
                case UserRole.Admin: return "Администратор";
                case UserRole.ProjectManager: return "Руководитель проекта";
                default: return "Сотрудник-исполнитель";
            }
        }

        public static string ToRoleCode(UserRole role)
        {
            switch (role)
            {
                case UserRole.Admin: return "Admin";
                case UserRole.ProjectManager: return "ProjectManager";
                default: return "Developer";
            }
        }

        public static UserRole ParseRole(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return UserRole.Developer;
            switch (value.Trim())
            {
                case "Admin":
                case "Администратор": return UserRole.Admin;
                case "ProjectManager":
                case "Руководитель проекта": return UserRole.ProjectManager;
                default: return UserRole.Developer;
            }
        }

        public static string ToPriorityDisplay(TaskPriority priority)
        {
            switch (priority)
            {
                case TaskPriority.Low: return "Низкий";
                case TaskPriority.High: return "Высокий";
                default: return "Средний";
            }
        }

        public static string ToStatusDisplay(TaskStatusCode status)
        {
            switch (status)
            {
                case TaskStatusCode.New: return "Новая";
                case TaskStatusCode.InProgress: return "В работе";
                case TaskStatusCode.InReview: return "На проверке";
                case TaskStatusCode.Completed: return "Выполнена";
                case TaskStatusCode.Rejected: return "Отклонена";
                default: return "Новая";
            }
        }

        public static TaskStatusCode ParseStatus(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return TaskStatusCode.New;
            switch (value.Trim())
            {
                case "В работе":
                case "InProgress": return TaskStatusCode.InProgress;
                case "На проверке":
                case "InReview": return TaskStatusCode.InReview;
                case "Выполнена":
                case "Completed": return TaskStatusCode.Completed;
                case "Отклонена":
                case "Rejected": return TaskStatusCode.Rejected;
                default: return TaskStatusCode.New;
            }
        }
    }
}
