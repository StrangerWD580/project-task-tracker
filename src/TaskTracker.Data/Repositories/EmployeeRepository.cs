using System.Collections.Generic;
using TaskTracker.Core.Interfaces;
using TaskTracker.Core.Models;

namespace TaskTracker.Data.Repositories
{
    public class EmployeeRepository : IEmployeeRepository
    {
        private readonly SqliteDbContext _db;

        public EmployeeRepository(SqliteDbContext db)
        {
            _db = db;
        }

        private const string BaseSelect = @"
            SELECT e.employee_id, e.department_id, d.name AS department_name,
                   e.last_name, e.first_name, e.extension_number, e.username,
                   e.password_hash, e.role, e.is_active
            FROM employee e
            JOIN department d ON d.department_id = e.department_id";

        private static Employee Map(Dictionary<string, object> r)
        {
            return new Employee
            {
                EmployeeId = SqliteDbContext.ToInt(r["employee_id"]),
                DepartmentId = SqliteDbContext.ToInt(r["department_id"]),
                DepartmentName = SqliteDbContext.ToStr(r["department_name"]),
                LastName = SqliteDbContext.ToStr(r["last_name"]),
                FirstName = SqliteDbContext.ToStr(r["first_name"]),
                ExtensionNumber = SqliteDbContext.ToStr(r["extension_number"]),
                Username = SqliteDbContext.ToStr(r["username"]),
                PasswordHash = SqliteDbContext.ToStr(r["password_hash"]),
                Role = EnumDisplayHelper.ParseRole(SqliteDbContext.ToStr(r["role"])),
                IsActive = SqliteDbContext.ToInt(r["is_active"]) == 1
            };
        }

        public List<Employee> GetAll()
        {
            var rows = _db.Query(BaseSelect + " ORDER BY e.employee_id;");
            var list = new List<Employee>(rows.Count);
            foreach (var r in rows) list.Add(Map(r));
            return list;
        }

        public Employee GetById(int employeeId)
        {
            var rows = _db.Query(BaseSelect + " WHERE e.employee_id = ?;", employeeId);
            return rows.Count == 0 ? null : Map(rows[0]);
        }

        public Employee GetByUsername(string username)
        {
            var rows = _db.Query(BaseSelect + " WHERE lower(e.username) = lower(?);", username.Trim());
            return rows.Count == 0 ? null : Map(rows[0]);
        }

        public Employee GetByExtension(string extensionNumber)
        {
            var rows = _db.Query(BaseSelect + " WHERE e.extension_number = ?;", extensionNumber.Trim());
            return rows.Count == 0 ? null : Map(rows[0]);
        }

        public int Create(Employee e)
        {
            return (int)_db.ExecuteNonQuery(@"
                INSERT INTO employee
                    (department_id, last_name, first_name, extension_number, username, password_hash, role, is_active)
                VALUES (?, ?, ?, ?, ?, ?, ?, ?);",
                e.DepartmentId, e.LastName.Trim(), e.FirstName.Trim(), e.ExtensionNumber.Trim(),
                e.Username.Trim().ToLowerInvariant(), e.PasswordHash,
                EnumDisplayHelper.ToRoleCode(e.Role), e.IsActive ? 1 : 0);
        }

        public void Update(Employee e)
        {
            _db.ExecuteNonQuery(@"
                UPDATE employee
                SET department_id = ?, last_name = ?, first_name = ?,
                    extension_number = ?, role = ?, is_active = ?
                WHERE employee_id = ?;",
                e.DepartmentId, e.LastName.Trim(), e.FirstName.Trim(),
                e.ExtensionNumber.Trim(), EnumDisplayHelper.ToRoleCode(e.Role),
                e.IsActive ? 1 : 0, e.EmployeeId);
        }

        public void UpdateRole(int employeeId, UserRole role)
        {
            _db.ExecuteNonQuery("UPDATE employee SET role = ? WHERE employee_id = ?;",
                EnumDisplayHelper.ToRoleCode(role), employeeId);
        }

        public void SetActive(int employeeId, bool isActive)
        {
            _db.ExecuteNonQuery("UPDATE employee SET is_active = ? WHERE employee_id = ?;",
                isActive ? 1 : 0, employeeId);
        }
    }
}
