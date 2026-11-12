using System;
using System.IO;
using TaskTracker.Core.Infrastructure;

namespace TaskTracker.Data
{
    /// <summary>
    /// Инициализация схемы базы данных и наполнение демонстрационным набором данных.
    /// </summary>
    public static class DatabaseInitializer
    {
        public static void Initialize(SqliteDbContext db, string schemaSqlPath = null, bool seedDemoData = true)
        {
            string schemaSql = (!string.IsNullOrEmpty(schemaSqlPath) && File.Exists(schemaSqlPath))
                ? File.ReadAllText(schemaSqlPath)
                : EmbeddedSchemaSql;

            db.ExecuteScript(schemaSql);

            if (!seedDemoData) return;

            long deptCount = SqliteDbContext.ToLong(db.ExecuteScalar("SELECT COUNT(*) FROM department;"));
            if (deptCount > 0) return;

            db.InTransaction(() =>
            {
                // 4 отдела организации
                db.ExecuteNonQuery("INSERT INTO department (name) VALUES (?);", "Отдел разработки");
                db.ExecuteNonQuery("INSERT INTO department (name) VALUES (?);", "Отдел аналитики и проектирования");
                db.ExecuteNonQuery("INSERT INTO department (name) VALUES (?);", "Отдел тестирования");
                db.ExecuteNonQuery("INSERT INTO department (name) VALUES (?);", "Отдел сопровождения");

                // 6 сотрудников (3 роли: Admin, ProjectManager, Developer)
                // Пароли демонстрационных учетных записей: admin123 / manager123 / dev123
                string adminHash = PasswordHasher.HashPassword("admin123");
                string mgrHash = PasswordHasher.HashPassword("manager123");
                string devHash = PasswordHasher.HashPassword("dev123");

                db.ExecuteNonQuery(
                    "INSERT INTO employee (department_id, last_name, first_name, extension_number, username, password_hash, role, is_active) VALUES (?, ?, ?, ?, ?, ?, ?, 1);",
                    1, "Соколов", "Андрей", "1001", "admin", adminHash, "Admin");
                db.ExecuteNonQuery(
                    "INSERT INTO employee (department_id, last_name, first_name, extension_number, username, password_hash, role, is_active) VALUES (?, ?, ?, ?, ?, ?, ?, 1);",
                    2, "Волкова", "Елена", "1002", "volkova", mgrHash, "ProjectManager");
                db.ExecuteNonQuery(
                    "INSERT INTO employee (department_id, last_name, first_name, extension_number, username, password_hash, role, is_active) VALUES (?, ?, ?, ?, ?, ?, ?, 1);",
                    1, "Морозов", "Дмитрий", "1003", "morozov", devHash, "Developer");
                db.ExecuteNonQuery(
                    "INSERT INTO employee (department_id, last_name, first_name, extension_number, username, password_hash, role, is_active) VALUES (?, ?, ?, ?, ?, ?, ?, 1);",
                    1, "Кузнецова", "Ольга", "1004", "kuznetsova", devHash, "Developer");
                db.ExecuteNonQuery(
                    "INSERT INTO employee (department_id, last_name, first_name, extension_number, username, password_hash, role, is_active) VALUES (?, ?, ?, ?, ?, ?, ?, 1);",
                    3, "Николаев", "Сергей", "2001", "nikolaev", devHash, "Developer");
                db.ExecuteNonQuery(
                    "INSERT INTO employee (department_id, last_name, first_name, extension_number, username, password_hash, role, is_active) VALUES (?, ?, ?, ?, ?, ?, ?, 1);",
                    4, "Федорова", "Мария", "3001", "fedorova", mgrHash, "ProjectManager");

                // 3 проекта
                db.ExecuteNonQuery(
                    "INSERT INTO project (name, description, start_date, end_date, manager_id, progress) VALUES (?, ?, ?, ?, ?, ?);",
                    "Модуль аналитической отчетности",
                    "Разработка подсистемы сводных отчетов, контроля сроков и выгрузки показателей в CSV.",
                    "2026-09-01", "2027-01-31", 2, 33);

                db.ExecuteNonQuery(
                    "INSERT INTO project (name, description, start_date, end_date, manager_id, progress) VALUES (?, ?, ?, ?, ?, ?);",
                    "Внедрение корпоративного портала",
                    "Перевод внутренних заявок и задач отделов в единую веб-систему с ролевым доступом.",
                    "2026-10-01", "2027-03-15", 2, 50);

                db.ExecuteNonQuery(
                    "INSERT INTO project (name, description, start_date, end_date, manager_id, progress) VALUES (?, ?, ?, ?, ?, ?);",
                    "Автоматизация резервного копирования",
                    "Регламентное резервирование баз данных и мониторинг целостности архивов.",
                    "2026-11-10", "2027-02-20", 6, 0);

                // 7 задач (разные статусы, приоритеты и 1 просроченная для демонстрации контроля сроков)
                db.ExecuteNonQuery(
                    "INSERT INTO task (project_id, author_id, title, description, priority, due_date, created_at) VALUES (?, ?, ?, ?, ?, ?, ?);",
                    1, 2, "Спроектировать схему базы данных",
                    "Подготовить таблицы в 3НФ, внешние ключи, триггеры и представления.", 3, "2026-11-15", "2026-09-02 09:30:00");

                db.ExecuteNonQuery(
                    "INSERT INTO task (project_id, author_id, title, description, priority, due_date, created_at) VALUES (?, ?, ?, ?, ?, ?, ?);",
                    1, 2, "Реализовать REST API отчетов",
                    "Добавить JSON-конечные точки для фильтров и сводной аналитики по проектам.", 2, "2026-12-25", "2026-11-16 10:15:00");

                db.ExecuteNonQuery(
                    "INSERT INTO task (project_id, author_id, title, description, priority, due_date, created_at) VALUES (?, ?, ?, ?, ?, ?, ?);",
                    1, 2, "Подготовить модульные тесты NUnit",
                    "Покрыть автотестами переходы статусов, права ролей и пересчет прогресса.", 2, "2026-12-01", "2026-11-18 11:00:00");

                db.ExecuteNonQuery(
                    "INSERT INTO task (project_id, author_id, title, description, priority, due_date, created_at) VALUES (?, ?, ?, ?, ?, ?, ?);",
                    2, 2, "Настроить аутентификацию и роли",
                    "Внедрить хеширование паролей SHA-256, cookie-сессии и проверку прав RBAC.", 3, "2026-11-20", "2026-10-05 09:00:00");

                db.ExecuteNonQuery(
                    "INSERT INTO task (project_id, author_id, title, description, priority, due_date, created_at) VALUES (?, ?, ?, ?, ?, ?, ?);",
                    2, 2, "Сверстать панель задач с AJAX-фильтром",
                    "Реализовать динамическую фильтрацию без полной перезагрузки страницы.", 2, "2026-12-28", "2026-11-22 14:20:00");

                db.ExecuteNonQuery(
                    "INSERT INTO task (project_id, author_id, title, description, priority, due_date, created_at) VALUES (?, ?, ?, ?, ?, ?, ?);",
                    3, 6, "Настроить расписание резервного копирования",
                    "Задать ночное копирование SQLite и проверку контрольных сумм.", 3, "2026-12-20", "2026-11-12 10:00:00");

                db.ExecuteNonQuery(
                    "INSERT INTO task (project_id, author_id, title, description, priority, due_date, created_at) VALUES (?, ?, ?, ?, ?, ?, ?);",
                    3, 6, "Оформить инструкцию администратора",
                    "Описать процедуру развертывания, восстановления БД и ротации журналов.", 1, "2027-01-25", "2026-11-15 16:00:00");

                // Назначения исполнителей
                db.ExecuteNonQuery("INSERT INTO assignment (task_id, employee_id, assigned_at) VALUES (1, 3, '2026-09-02 10:00:00');");
                db.ExecuteNonQuery("INSERT INTO assignment (task_id, employee_id, assigned_at) VALUES (2, 3, '2026-11-16 10:30:00');");
                db.ExecuteNonQuery("INSERT INTO assignment (task_id, employee_id, assigned_at) VALUES (2, 4, '2026-11-16 10:35:00');");
                db.ExecuteNonQuery("INSERT INTO assignment (task_id, employee_id, assigned_at) VALUES (3, 5, '2026-11-18 11:30:00');");
                db.ExecuteNonQuery("INSERT INTO assignment (task_id, employee_id, assigned_at) VALUES (4, 4, '2026-10-05 09:20:00');");
                db.ExecuteNonQuery("INSERT INTO assignment (task_id, employee_id, assigned_at) VALUES (5, 4, '2026-11-22 14:40:00');");
                db.ExecuteNonQuery("INSERT INTO assignment (task_id, employee_id, assigned_at) VALUES (6, 3, '2026-11-12 10:30:00');");
                db.ExecuteNonQuery("INSERT INTO assignment (task_id, employee_id, assigned_at) VALUES (7, 5, '2026-11-15 16:30:00');");

                // История статусов (строго соблюдает допустимые переходы триггера!)
                // Задача 1: Новая -> В работе -> На проверке -> Выполнена
                db.ExecuteNonQuery("INSERT INTO task_status (task_id, employee_id, changed_at, status, comment) VALUES (1, 2, '2026-09-02 09:30:00', 'Новая', 'Задача создана руководителем проекта');");
                db.ExecuteNonQuery("INSERT INTO task_status (task_id, employee_id, changed_at, status, comment) VALUES (1, 3, '2026-09-03 10:00:00', 'В работе', 'Начато проектирование таблиц 3НФ');");
                db.ExecuteNonQuery("INSERT INTO task_status (task_id, employee_id, changed_at, status, comment) VALUES (1, 3, '2026-09-12 16:40:00', 'На проверке', 'Схема и скрипты готовы к проверке');");
                db.ExecuteNonQuery("INSERT INTO task_status (task_id, employee_id, changed_at, status, comment) VALUES (1, 2, '2026-09-14 11:20:00', 'Выполнена', 'Принято без замечаний');");

                // Задача 2: Новая -> В работе -> На проверке
                db.ExecuteNonQuery("INSERT INTO task_status (task_id, employee_id, changed_at, status, comment) VALUES (2, 2, '2026-11-16 10:15:00', 'Новая', 'Поставлена в спринт');");
                db.ExecuteNonQuery("INSERT INTO task_status (task_id, employee_id, changed_at, status, comment) VALUES (2, 3, '2026-11-17 09:45:00', 'В работе', 'Реализация ApiController');");
                db.ExecuteNonQuery("INSERT INTO task_status (task_id, employee_id, changed_at, status, comment) VALUES (2, 3, '2026-12-06 17:15:00', 'На проверке', 'Конечные точки JSON протестированы');");

                // Задача 3 (просрочена: due_date 2026-12-01): Новая -> В работе
                db.ExecuteNonQuery("INSERT INTO task_status (task_id, employee_id, changed_at, status, comment) VALUES (3, 2, '2026-11-18 11:00:00', 'Новая', 'Назначено отделу тестирования');");
                db.ExecuteNonQuery("INSERT INTO task_status (task_id, employee_id, changed_at, status, comment) VALUES (3, 5, '2026-11-20 12:10:00', 'В работе', 'Разработка набора модульных тестов');");

                // Задача 4: Новая -> В работе -> На проверке -> Выполнена
                db.ExecuteNonQuery("INSERT INTO task_status (task_id, employee_id, changed_at, status, comment) VALUES (4, 2, '2026-10-05 09:00:00', 'Новая', 'Базовый модуль безопасности');");
                db.ExecuteNonQuery("INSERT INTO task_status (task_id, employee_id, changed_at, status, comment) VALUES (4, 4, '2026-10-06 10:00:00', 'В работе', 'Реализация AuthService и PasswordHasher');");
                db.ExecuteNonQuery("INSERT INTO task_status (task_id, employee_id, changed_at, status, comment) VALUES (4, 4, '2026-11-10 15:00:00', 'На проверке', 'Проверка разграничения прав доступа');");
                db.ExecuteNonQuery("INSERT INTO task_status (task_id, employee_id, changed_at, status, comment) VALUES (4, 2, '2026-11-12 10:30:00', 'Выполнена', 'Утверждено, тесты пройдены');");

                // Задача 5: Новая -> В работе
                db.ExecuteNonQuery("INSERT INTO task_status (task_id, employee_id, changed_at, status, comment) VALUES (5, 2, '2026-11-22 14:20:00', 'Новая', 'Фронтенд доски задач');");
                db.ExecuteNonQuery("INSERT INTO task_status (task_id, employee_id, changed_at, status, comment) VALUES (5, 4, '2026-11-25 11:00:00', 'В работе', 'Подключение fetch API для фильтров');");

                // Задача 6: Новая -> В работе
                db.ExecuteNonQuery("INSERT INTO task_status (task_id, employee_id, changed_at, status, comment) VALUES (6, 6, '2026-11-12 10:00:00', 'Новая', 'Создана в рамках проекта резервирования');");
                db.ExecuteNonQuery("INSERT INTO task_status (task_id, employee_id, changed_at, status, comment) VALUES (6, 3, '2026-11-28 09:30:00', 'В работе', 'Подготовка сценария копирования');");

                // Задача 7: Новая
                db.ExecuteNonQuery("INSERT INTO task_status (task_id, employee_id, changed_at, status, comment) VALUES (7, 6, '2026-11-15 16:00:00', 'Новая', 'Ожидает завершения настройки резервирования');");

                return true;
            });
        }

        private const string EmbeddedSchemaSql = @"
PRAGMA foreign_keys = ON;
CREATE TABLE IF NOT EXISTS department (
    department_id INTEGER PRIMARY KEY AUTOINCREMENT,
    name TEXT NOT NULL UNIQUE CHECK (length(trim(name)) > 0)
);
CREATE TABLE IF NOT EXISTS employee (
    employee_id INTEGER PRIMARY KEY AUTOINCREMENT,
    department_id INTEGER NOT NULL,
    last_name TEXT NOT NULL CHECK (length(trim(last_name)) > 0),
    first_name TEXT NOT NULL CHECK (length(trim(first_name)) > 0),
    extension_number TEXT NOT NULL UNIQUE CHECK (length(trim(extension_number)) > 0),
    username TEXT NOT NULL UNIQUE CHECK (length(trim(username)) >= 3),
    password_hash TEXT NOT NULL,
    role TEXT NOT NULL DEFAULT 'Developer' CHECK (role IN ('Admin', 'ProjectManager', 'Developer')),
    is_active INTEGER NOT NULL DEFAULT 1 CHECK (is_active IN (0, 1)),
    FOREIGN KEY (department_id) REFERENCES department(department_id) ON UPDATE CASCADE ON DELETE RESTRICT
);
CREATE TABLE IF NOT EXISTS project (
    project_id INTEGER PRIMARY KEY AUTOINCREMENT,
    name TEXT NOT NULL UNIQUE CHECK (length(trim(name)) > 0),
    description TEXT NOT NULL DEFAULT '',
    start_date TEXT NOT NULL,
    end_date TEXT NOT NULL,
    manager_id INTEGER NOT NULL,
    progress INTEGER NOT NULL DEFAULT 0 CHECK (progress BETWEEN 0 AND 100),
    CHECK (end_date >= start_date),
    FOREIGN KEY (manager_id) REFERENCES employee(employee_id) ON UPDATE CASCADE ON DELETE RESTRICT
);
CREATE TABLE IF NOT EXISTS task (
    task_id INTEGER PRIMARY KEY AUTOINCREMENT,
    project_id INTEGER NOT NULL,
    author_id INTEGER NOT NULL,
    title TEXT NOT NULL CHECK (length(trim(title)) > 0),
    description TEXT NOT NULL DEFAULT '',
    priority INTEGER NOT NULL DEFAULT 2 CHECK (priority BETWEEN 1 AND 3),
    due_date TEXT NOT NULL,
    created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (project_id) REFERENCES project(project_id) ON UPDATE CASCADE ON DELETE CASCADE,
    FOREIGN KEY (author_id) REFERENCES employee(employee_id) ON UPDATE CASCADE ON DELETE RESTRICT
);
CREATE TABLE IF NOT EXISTS assignment (
    task_id INTEGER NOT NULL,
    employee_id INTEGER NOT NULL,
    assigned_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (task_id, employee_id),
    FOREIGN KEY (task_id) REFERENCES task(task_id) ON UPDATE CASCADE ON DELETE CASCADE,
    FOREIGN KEY (employee_id) REFERENCES employee(employee_id) ON UPDATE CASCADE ON DELETE CASCADE
);
CREATE TABLE IF NOT EXISTS task_status (
    status_id INTEGER PRIMARY KEY AUTOINCREMENT,
    task_id INTEGER NOT NULL,
    employee_id INTEGER NOT NULL,
    changed_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
    status TEXT NOT NULL DEFAULT 'Новая' CHECK (status IN ('Новая', 'В работе', 'На проверке', 'Выполнена', 'Отклонена')),
    comment TEXT NOT NULL DEFAULT '',
    FOREIGN KEY (task_id) REFERENCES task(task_id) ON UPDATE CASCADE ON DELETE CASCADE,
    FOREIGN KEY (employee_id) REFERENCES employee(employee_id) ON UPDATE CASCADE ON DELETE RESTRICT
);
CREATE TRIGGER IF NOT EXISTS trg_assignment_check
BEFORE INSERT ON assignment
FOR EACH ROW
WHEN EXISTS (
    SELECT 1 FROM task_status ts
    WHERE ts.task_id = NEW.task_id
      AND ts.status IN ('Выполнена', 'Отклонена')
      AND ts.status_id = (SELECT MAX(status_id) FROM task_status WHERE task_id = NEW.task_id)
)
BEGIN
    SELECT RAISE(ABORT, 'Нельзя назначить исполнителя на завершенную задачу');
END;
CREATE TRIGGER IF NOT EXISTS trg_task_status_order
BEFORE INSERT ON task_status
FOR EACH ROW
WHEN EXISTS (SELECT 1 FROM task_status WHERE task_id = NEW.task_id)
BEGIN
    SELECT CASE
        WHEN (SELECT status FROM task_status WHERE task_id = NEW.task_id ORDER BY status_id DESC LIMIT 1) IN ('Выполнена', 'Отклонена')
        THEN RAISE(ABORT, 'Задача уже завершена, изменение статуса запрещено')
        WHEN (SELECT status FROM task_status WHERE task_id = NEW.task_id ORDER BY status_id DESC LIMIT 1) = 'Новая' AND NEW.status NOT IN ('В работе', 'Отклонена')
        THEN RAISE(ABORT, 'Недопустимый переход из статуса Новая')
        WHEN (SELECT status FROM task_status WHERE task_id = NEW.task_id ORDER BY status_id DESC LIMIT 1) = 'В работе' AND NEW.status NOT IN ('На проверке', 'Отклонена')
        THEN RAISE(ABORT, 'Недопустимый переход из статуса В работе')
        WHEN (SELECT status FROM task_status WHERE task_id = NEW.task_id ORDER BY status_id DESC LIMIT 1) = 'На проверке' AND NEW.status NOT IN ('Выполнена', 'В работе')
        THEN RAISE(ABORT, 'Недопустимый переход из статуса На проверке')
    END;
END;";
    }
}
