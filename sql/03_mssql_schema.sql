-- Схема базы данных ИС "Управление задачами проекта" для Microsoft SQL Server

CREATE TABLE dbo.department (
    department_id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    name          NVARCHAR(100) NOT NULL UNIQUE
);

CREATE TABLE dbo.employee (
    employee_id      INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    department_id    INT NOT NULL REFERENCES dbo.department(department_id),
    last_name        NVARCHAR(50) NOT NULL,
    first_name       NVARCHAR(50) NOT NULL,
    extension_number NVARCHAR(10) NOT NULL UNIQUE,
    username         NVARCHAR(50) NOT NULL UNIQUE,
    password_hash    NVARCHAR(128) NOT NULL,
    role             NVARCHAR(20) NOT NULL DEFAULT N'Developer'
                     CHECK (role IN (N'Admin', N'ProjectManager', N'Developer')),
    is_active        BIT NOT NULL DEFAULT 1
);

CREATE TABLE dbo.project (
    project_id  INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    name        NVARCHAR(120) NOT NULL UNIQUE,
    description NVARCHAR(MAX) NULL,
    start_date  DATE NOT NULL,
    end_date    DATE NOT NULL,
    manager_id  INT NOT NULL REFERENCES dbo.employee(employee_id),
    progress    TINYINT NOT NULL DEFAULT 0 CHECK (progress BETWEEN 0 AND 100),
    CONSTRAINT chk_project_dates CHECK (end_date >= start_date)
);

CREATE TABLE dbo.task (
    task_id     INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    project_id  INT NOT NULL REFERENCES dbo.project(project_id) ON DELETE CASCADE,
    author_id   INT NOT NULL REFERENCES dbo.employee(employee_id),
    title       NVARCHAR(200) NOT NULL,
    description NVARCHAR(MAX) NULL,
    priority    TINYINT NOT NULL DEFAULT 2 CHECK (priority BETWEEN 1 AND 3),
    due_date    DATE NOT NULL,
    created_at  DATETIME2 NOT NULL DEFAULT SYSDATETIME()
);

CREATE TABLE dbo.assignment (
    task_id     INT NOT NULL REFERENCES dbo.task(task_id) ON DELETE CASCADE,
    employee_id INT NOT NULL REFERENCES dbo.employee(employee_id) ON DELETE CASCADE,
    assigned_at DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    CONSTRAINT pk_assignment PRIMARY KEY (task_id, employee_id)
);

CREATE TABLE dbo.task_status (
    status_id   BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    task_id     INT NOT NULL REFERENCES dbo.task(task_id) ON DELETE CASCADE,
    employee_id INT NOT NULL REFERENCES dbo.employee(employee_id),
    changed_at  DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    status      NVARCHAR(20) NOT NULL DEFAULT N'Новая'
                CHECK (status IN (N'Новая', N'В работе', N'На проверке', N'Выполнена', N'Отклонена')),
    comment     NVARCHAR(MAX) NULL
);
