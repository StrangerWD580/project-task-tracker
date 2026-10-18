-- Схема базы данных ИС "Управление задачами проекта" для СУБД MySQL 8.0
-- Переносимая DDL-схема таблиц (6 таблиц, 3НФ, первичные, внешние ключи и ограничения CHECK/UNIQUE)

DROP DATABASE IF EXISTS project_tasks;
CREATE DATABASE project_tasks
    CHARACTER SET utf8mb4
    COLLATE utf8mb4_0900_ai_ci;
USE project_tasks;

CREATE TABLE department (
    department_id INT UNSIGNED NOT NULL AUTO_INCREMENT,
    name          VARCHAR(100) NOT NULL,
    CONSTRAINT pk_department PRIMARY KEY (department_id),
    CONSTRAINT uq_department_name UNIQUE (name)
) ENGINE = InnoDB;

CREATE TABLE employee (
    employee_id      INT UNSIGNED NOT NULL AUTO_INCREMENT,
    department_id    INT UNSIGNED NOT NULL,
    last_name        VARCHAR(50)  NOT NULL,
    first_name       VARCHAR(50)  NOT NULL,
    extension_number VARCHAR(10)  NOT NULL,
    username         VARCHAR(50)  NOT NULL,
    password_hash    VARCHAR(128) NOT NULL,
    role             ENUM('Admin', 'ProjectManager', 'Developer') NOT NULL DEFAULT 'Developer',
    is_active        TINYINT(1)   NOT NULL DEFAULT 1,
    CONSTRAINT pk_employee PRIMARY KEY (employee_id),
    CONSTRAINT uq_employee_extension UNIQUE (extension_number),
    CONSTRAINT uq_employee_username UNIQUE (username),
    CONSTRAINT fk_employee_department
        FOREIGN KEY (department_id) REFERENCES department (department_id)
        ON UPDATE CASCADE ON DELETE RESTRICT
) ENGINE = InnoDB;

CREATE TABLE project (
    project_id  INT UNSIGNED NOT NULL AUTO_INCREMENT,
    name        VARCHAR(120) NOT NULL,
    description TEXT NULL,
    start_date  DATE NOT NULL,
    end_date    DATE NOT NULL,
    manager_id  INT UNSIGNED NOT NULL,
    progress    TINYINT UNSIGNED NOT NULL DEFAULT 0,
    CONSTRAINT pk_project PRIMARY KEY (project_id),
    CONSTRAINT uq_project_name UNIQUE (name),
    CONSTRAINT fk_project_manager
        FOREIGN KEY (manager_id) REFERENCES employee (employee_id)
        ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT chk_project_dates CHECK (end_date >= start_date),
    CONSTRAINT chk_project_progress CHECK (progress BETWEEN 0 AND 100)
) ENGINE = InnoDB;

CREATE TABLE task (
    task_id     INT UNSIGNED NOT NULL AUTO_INCREMENT,
    project_id  INT UNSIGNED NOT NULL,
    author_id   INT UNSIGNED NOT NULL,
    title       VARCHAR(200) NOT NULL,
    description TEXT NULL,
    priority    TINYINT UNSIGNED NOT NULL DEFAULT 2,
    due_date    DATE NOT NULL,
    created_at  DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT pk_task PRIMARY KEY (task_id),
    CONSTRAINT fk_task_project
        FOREIGN KEY (project_id) REFERENCES project (project_id)
        ON UPDATE CASCADE ON DELETE CASCADE,
    CONSTRAINT fk_task_author
        FOREIGN KEY (author_id) REFERENCES employee (employee_id)
        ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT chk_task_priority CHECK (priority BETWEEN 1 AND 3)
) ENGINE = InnoDB;

CREATE TABLE assignment (
    task_id     INT UNSIGNED NOT NULL,
    employee_id INT UNSIGNED NOT NULL,
    assigned_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT pk_assignment PRIMARY KEY (task_id, employee_id),
    CONSTRAINT fk_assignment_task
        FOREIGN KEY (task_id) REFERENCES task (task_id)
        ON UPDATE CASCADE ON DELETE CASCADE,
    CONSTRAINT fk_assignment_employee
        FOREIGN KEY (employee_id) REFERENCES employee (employee_id)
        ON UPDATE CASCADE ON DELETE CASCADE
) ENGINE = InnoDB;

CREATE TABLE task_status (
    status_id   BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
    task_id     INT UNSIGNED NOT NULL,
    employee_id INT UNSIGNED NOT NULL,
    changed_at  DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    status      ENUM('Новая','В работе','На проверке','Выполнена','Отклонена')
                NOT NULL DEFAULT 'Новая',
    comment     TEXT NULL,
    CONSTRAINT pk_task_status PRIMARY KEY (status_id),
    CONSTRAINT fk_task_status_task
        FOREIGN KEY (task_id) REFERENCES task (task_id)
        ON UPDATE CASCADE ON DELETE CASCADE,
    CONSTRAINT fk_task_status_employee
        FOREIGN KEY (employee_id) REFERENCES employee (employee_id)
        ON UPDATE CASCADE ON DELETE RESTRICT
) ENGINE = InnoDB;
