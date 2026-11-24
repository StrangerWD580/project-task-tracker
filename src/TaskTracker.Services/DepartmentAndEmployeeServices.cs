using System.Collections.Generic;
using TaskTracker.Core.Domain;
using TaskTracker.Core.Infrastructure;
using TaskTracker.Core.Interfaces;
using TaskTracker.Core.Models;

namespace TaskTracker.Services
{
    public class DepartmentService
    {
        private readonly IDepartmentRepository _departments;
        private readonly IAppLogger _logger;

        public DepartmentService(IDepartmentRepository departments, IAppLogger logger)
        {
            _departments = departments;
            _logger = logger;
        }

        public List<Department> GetAll() => _departments.GetAll();

        public int Create(Employee actor, string name)
        {
            AuthService.RequireRole(actor, UserRole.Admin);
            if (string.IsNullOrWhiteSpace(name))
                throw new DomainException("Название отдела не может быть пустым.");
            if (_departments.GetByName(name.Trim()) != null)
                throw new DomainException("Отдел с таким названием уже существует.");

            int id = _departments.Create(name.Trim());
            _logger.Info(nameof(DepartmentService), $"Администратор {actor.Username} создал отдел '{name.Trim()}' (id={id}).");
            return id;
        }

        public void Delete(Employee actor, int departmentId)
        {
            AuthService.RequireRole(actor, UserRole.Admin);
            var existing = _departments.GetById(departmentId);
            if (existing == null) throw new DomainException("Отдел не найден.");
            _departments.Delete(departmentId);
            _logger.Info(nameof(DepartmentService), $"Администратор {actor.Username} удалил отдел id={departmentId}.");
        }
    }

    public class EmployeeService
    {
        private readonly IEmployeeRepository _employees;
        private readonly IDepartmentRepository _departments;
        private readonly IAppLogger _logger;

        public EmployeeService(IEmployeeRepository employees, IDepartmentRepository departments, IAppLogger logger)
        {
            _employees = employees;
            _departments = departments;
            _logger = logger;
        }

        public List<Employee> GetAll() => _employees.GetAll();
        public Employee GetById(int id) => _employees.GetById(id);

        public int RegisterSelf(int departmentId, string lastName, string firstName, string extension, string username, string password)
        {
            return CreateInternal(departmentId, lastName, firstName, extension, username, password, UserRole.Developer, "self-registration");
        }

        public int CreateByAdmin(Employee actor, int departmentId, string lastName, string firstName, string extension, string username, string password, UserRole role)
        {
            AuthService.RequireRole(actor, UserRole.Admin);
            return CreateInternal(departmentId, lastName, firstName, extension, username, password, role, actor.Username);
        }

        private int CreateInternal(int departmentId, string lastName, string firstName, string extension, string username, string password, UserRole role, string initiator)
        {
            if (_departments.GetById(departmentId) == null)
                throw new DomainException("Указанный отдел не найден.");
            if (string.IsNullOrWhiteSpace(lastName) || string.IsNullOrWhiteSpace(firstName))
                throw new DomainException("Фамилия и имя сотрудника обязательны.");
            if (string.IsNullOrWhiteSpace(extension))
                throw new DomainException("Внутренний номер сотрудника обязателен.");
            if (string.IsNullOrWhiteSpace(username) || username.Trim().Length < 3)
                throw new DomainException("Логин должен содержать не менее 3 символов.");
            if (string.IsNullOrWhiteSpace(password) || password.Length < 6)
                throw new DomainException("Пароль должен содержать не менее 6 символов.");
            if (_employees.GetByUsername(username) != null)
                throw new DomainException("Пользователь с таким логином уже зарегистрирован.");
            if (_employees.GetByExtension(extension) != null)
                throw new DomainException("Сотрудник с таким внутренним номером уже существует.");

            var emp = new Employee
            {
                DepartmentId = departmentId,
                LastName = lastName.Trim(),
                FirstName = firstName.Trim(),
                ExtensionNumber = extension.Trim(),
                Username = username.Trim().ToLowerInvariant(),
                PasswordHash = PasswordHasher.HashPassword(password),
                Role = role,
                IsActive = true
            };
            int id = _employees.Create(emp);
            _logger.Info(nameof(EmployeeService), $"Создан сотрудник '{emp.Username}' (id={id}, роль={role}, инициатор={initiator}).");
            return id;
        }

        public void ChangeRole(Employee actor, int employeeId, UserRole newRole)
        {
            AuthService.RequireRole(actor, UserRole.Admin);
            var target = _employees.GetById(employeeId);
            if (target == null) throw new DomainException("Сотрудник не найден.");
            if (target.EmployeeId == actor.EmployeeId && newRole != UserRole.Admin)
                throw new DomainException("Нельзя снять права администратора с собственной учетной записи.");

            _employees.UpdateRole(employeeId, newRole);
            _logger.Info(nameof(EmployeeService), $"Роль сотрудника '{target.Username}' изменена на {newRole} (админ={actor.Username}).");
        }

        public void ToggleActive(Employee actor, int employeeId)
        {
            AuthService.RequireRole(actor, UserRole.Admin);
            var target = _employees.GetById(employeeId);
            if (target == null) throw new DomainException("Сотрудник не найден.");
            if (target.EmployeeId == actor.EmployeeId)
                throw new DomainException("Нельзя заблокировать собственную учетную запись.");

            _employees.SetActive(employeeId, !target.IsActive);
            _logger.Info(nameof(EmployeeService), $"Активность '{target.Username}' изменена на {!target.IsActive}.");
        }
    }
}
