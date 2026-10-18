-- Схема базы данных ИС "Управление задачами проекта" (SQLite 3)
-- Совместима по сущностям и ограничениям целостности с 3НФ-моделью предметной области

PRAGMA foreign_keys = ON;

CREATE TABLE IF NOT EXISTS department (
    department_id INTEGER PRIMARY KEY AUTOINCREMENT,
    name          TEXT NOT NULL UNIQUE CHECK (length(trim(name)) > 0)
);

CREATE TABLE IF NOT EXISTS employee (
    employee_id      INTEGER PRIMARY KEY AUTOINCREMENT,
    department_id    INTEGER NOT NULL,
    last_name        TEXT NOT NULL CHECK (length(trim(last_name)) > 0),
    first_name       TEXT NOT NULL CHECK (length(trim(first_name)) > 0),
    extension_number TEXT NOT NULL UNIQUE CHECK (length(trim(extension_number)) > 0),
    username         TEXT NOT NULL UNIQUE CHECK (length(trim(username)) >= 3),
    password_hash    TEXT NOT NULL,
    role             TEXT NOT NULL DEFAULT 'Developer'
                     CHECK (role IN ('Admin', 'ProjectManager', 'Developer')),
    is_active        INTEGER NOT NULL DEFAULT 1 CHECK (is_active IN (0, 1)),
    FOREIGN KEY (department_id) REFERENCES department(department_id)
        ON UPDATE CASCADE ON DELETE RESTRICT
);

CREATE TABLE IF NOT EXISTS project (
    project_id  INTEGER PRIMARY KEY AUTOINCREMENT,
    name        TEXT NOT NULL UNIQUE CHECK (length(trim(name)) > 0),
    description TEXT NOT NULL DEFAULT '',
    start_date  TEXT NOT NULL,
    end_date    TEXT NOT NULL,
    manager_id  INTEGER NOT NULL,
    progress    INTEGER NOT NULL DEFAULT 0 CHECK (progress BETWEEN 0 AND 100),
    CHECK (end_date >= start_date),
    FOREIGN KEY (manager_id) REFERENCES employee(employee_id)
        ON UPDATE CASCADE ON DELETE RESTRICT
);

CREATE TABLE IF NOT EXISTS task (
    task_id     INTEGER PRIMARY KEY AUTOINCREMENT,
    project_id  INTEGER NOT NULL,
    author_id   INTEGER NOT NULL,
    title       TEXT NOT NULL CHECK (length(trim(title)) > 0),
    description TEXT NOT NULL DEFAULT '',
    priority    INTEGER NOT NULL DEFAULT 2 CHECK (priority BETWEEN 1 AND 3),
    due_date    TEXT NOT NULL,
    created_at  TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (project_id) REFERENCES project(project_id)
        ON UPDATE CASCADE ON DELETE CASCADE,
    FOREIGN KEY (author_id) REFERENCES employee(employee_id)
        ON UPDATE CASCADE ON DELETE RESTRICT
);

CREATE TABLE IF NOT EXISTS assignment (
    task_id     INTEGER NOT NULL,
    employee_id INTEGER NOT NULL,
    assigned_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (task_id, employee_id),
    FOREIGN KEY (task_id) REFERENCES task(task_id)
        ON UPDATE CASCADE ON DELETE CASCADE,
    FOREIGN KEY (employee_id) REFERENCES employee(employee_id)
        ON UPDATE CASCADE ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS task_status (
    status_id   INTEGER PRIMARY KEY AUTOINCREMENT,
    task_id     INTEGER NOT NULL,
    employee_id INTEGER NOT NULL,
    changed_at  TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
    status      TEXT NOT NULL DEFAULT 'Новая'
                CHECK (status IN ('Новая', 'В работе', 'На проверке', 'Выполнена', 'Отклонена')),
    comment     TEXT NOT NULL DEFAULT '',
    FOREIGN KEY (task_id) REFERENCES task(task_id)
        ON UPDATE CASCADE ON DELETE CASCADE,
    FOREIGN KEY (employee_id) REFERENCES employee(employee_id)
        ON UPDATE CASCADE ON DELETE RESTRICT
);

CREATE INDEX IF NOT EXISTS idx_employee_department ON employee(department_id);
CREATE INDEX IF NOT EXISTS idx_task_project ON task(project_id);
CREATE INDEX IF NOT EXISTS idx_task_status_task ON task_status(task_id, status_id DESC);

-- Триггер 1: запрет назначения исполнителя на завершенную или отклоненную задачу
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

-- Триггер 2: контроль допустимой последовательности переходов статусов задачи
CREATE TRIGGER IF NOT EXISTS trg_task_status_order
BEFORE INSERT ON task_status
FOR EACH ROW
WHEN EXISTS (SELECT 1 FROM task_status WHERE task_id = NEW.task_id)
BEGIN
    SELECT CASE
        WHEN (
            SELECT status FROM task_status
            WHERE task_id = NEW.task_id
            ORDER BY status_id DESC LIMIT 1
        ) IN ('Выполнена', 'Отклонена')
        THEN RAISE(ABORT, 'Задача уже завершена, изменение статуса запрещено')

        WHEN (
            SELECT status FROM task_status
            WHERE task_id = NEW.task_id
            ORDER BY status_id DESC LIMIT 1
        ) = 'Новая' AND NEW.status NOT IN ('В работе', 'Отклонена')
        THEN RAISE(ABORT, 'Недопустимый переход из статуса Новая')

        WHEN (
            SELECT status FROM task_status
            WHERE task_id = NEW.task_id
            ORDER BY status_id DESC LIMIT 1
        ) = 'В работе' AND NEW.status NOT IN ('На проверке', 'Отклонена')
        THEN RAISE(ABORT, 'Недопустимый переход из статуса В работе')

        WHEN (
            SELECT status FROM task_status
            WHERE task_id = NEW.task_id
            ORDER BY status_id DESC LIMIT 1
        ) = 'На проверке' AND NEW.status NOT IN ('Выполнена', 'В работе')
        THEN RAISE(ABORT, 'Недопустимый переход из статуса На проверке')
    END;
END;

-- Представление 1: полная история изменения статусов задач
CREATE VIEW IF NOT EXISTS v_task_history AS
SELECT
    ts.status_id,
    t.task_id,
    t.title AS task_title,
    p.project_id,
    p.name AS project_name,
    auth.last_name || ' ' || auth.first_name AS author_name,
    emp.last_name || ' ' || emp.first_name AS employee_name,
    emp.username AS employee_username,
    CASE t.priority
        WHEN 1 THEN 'Низкий'
        WHEN 2 THEN 'Средний'
        WHEN 3 THEN 'Высокий'
        ELSE 'Средний'
    END AS priority_label,
    ts.status,
    ts.changed_at,
    ts.comment
FROM task_status ts
JOIN task t ON t.task_id = ts.task_id
JOIN project p ON p.project_id = t.project_id
JOIN employee emp ON emp.employee_id = ts.employee_id
JOIN employee auth ON auth.employee_id = t.author_id;

-- Представление 2: актуальное состояние задач с признаком просрочки
CREATE VIEW IF NOT EXISTS v_task_execution_details AS
SELECT
    t.task_id,
    t.project_id,
    p.name AS project_name,
    t.title AS task_title,
    t.priority,
    CASE t.priority
        WHEN 1 THEN 'Низкий'
        WHEN 2 THEN 'Средний'
        WHEN 3 THEN 'Высокий'
        ELSE 'Средний'
    END AS priority_label,
    t.due_date,
    COALESCE(
        (SELECT ts.status FROM task_status ts
         WHERE ts.task_id = t.task_id
         ORDER BY ts.status_id DESC LIMIT 1),
        'Новая'
    ) AS current_status,
    CASE
        WHEN t.due_date < date('now')
             AND COALESCE(
                 (SELECT ts.status FROM task_status ts
                  WHERE ts.task_id = t.task_id
                  ORDER BY ts.status_id DESC LIMIT 1),
                 'Новая'
             ) NOT IN ('Выполнена', 'Отклонена')
        THEN 1 ELSE 0
    END AS is_overdue
FROM task t
JOIN project p ON p.project_id = t.project_id;
