using System;
using System.Collections.Generic;
using TaskTracker.Core.Models;

namespace TaskTracker.Core.Domain
{
    public class DomainException : Exception
    {
        public string ErrorCode { get; }

        public DomainException(string message, string errorCode = "VALIDATION_ERROR")
            : base(message)
        {
            ErrorCode = errorCode;
        }
    }

    public class AuthorizationException : DomainException
    {
        public AuthorizationException(string message)
            : base(message, "FORBIDDEN")
        {
        }
    }

    /// <summary>
    /// Конечный автомат проверки допустимых переходов статусов задачи.
    /// Соответствует диаграмме состояний и триггеру trg_task_status_order.
    /// </summary>
    public static class TaskStatusValidator
    {
        private static readonly Dictionary<TaskStatusCode, TaskStatusCode[]> AllowedTransitions =
            new Dictionary<TaskStatusCode, TaskStatusCode[]>
            {
                { TaskStatusCode.New,        new[] { TaskStatusCode.InProgress, TaskStatusCode.Rejected } },
                { TaskStatusCode.InProgress, new[] { TaskStatusCode.InReview, TaskStatusCode.Rejected } },
                { TaskStatusCode.InReview,   new[] { TaskStatusCode.Completed, TaskStatusCode.InProgress } },
                { TaskStatusCode.Completed,  new TaskStatusCode[0] },
                { TaskStatusCode.Rejected,   new TaskStatusCode[0] }
            };

        public static IReadOnlyList<TaskStatusCode> GetAllowedNextStatuses(TaskStatusCode current)
        {
            return AllowedTransitions.TryGetValue(current, out var next) ? next : new TaskStatusCode[0];
        }

        public static bool CanTransition(TaskStatusCode from, TaskStatusCode to)
        {
            if (from == to) return false;
            var allowed = GetAllowedNextStatuses(from);
            for (int i = 0; i < allowed.Count; i++)
            {
                if (allowed[i] == to) return true;
            }
            return false;
        }

        public static void EnsureTransitionAllowed(TaskStatusCode from, TaskStatusCode to, UserRole actorRole)
        {
            if (from == to)
            {
                throw new DomainException("Задача уже находится в указанном статусе.", "SAME_STATUS");
            }
            if (from == TaskStatusCode.Completed || from == TaskStatusCode.Rejected)
            {
                throw new DomainException("Задача уже завершена, изменение статуса запрещено.", "TASK_CLOSED");
            }
            if (!CanTransition(from, to))
            {
                throw new DomainException(
                    $"Недопустимый переход статуса: «{EnumDisplayHelper.ToStatusDisplay(from)}» -> «{EnumDisplayHelper.ToStatusDisplay(to)}».",
                    "INVALID_TRANSITION");
            }

            // Закрывать задачу (Выполнена) или отклонять ее могут руководитель проекта или администратор
            if ((to == TaskStatusCode.Completed || to == TaskStatusCode.Rejected) && actorRole == UserRole.Developer)
            {
                throw new AuthorizationException(
                    "Перевод задачи в статус «Выполнена» или «Отклонена» доступен только руководителю проекта или администратору.");
            }
        }
    }
}
