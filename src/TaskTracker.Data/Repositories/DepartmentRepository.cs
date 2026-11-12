using System.Collections.Generic;
using TaskTracker.Core.Interfaces;
using TaskTracker.Core.Models;

namespace TaskTracker.Data.Repositories
{
    public class DepartmentRepository : IDepartmentRepository
    {
        private readonly SqliteDbContext _db;

        public DepartmentRepository(SqliteDbContext db)
        {
            _db = db;
        }

        public List<Department> GetAll()
        {
            var rows = _db.Query(@"
                SELECT d.department_id, d.name,
                       (SELECT COUNT(*) FROM employee e WHERE e.department_id = d.department_id) AS emp_cnt
                FROM department d
                ORDER BY d.department_id;");
            var list = new List<Department>(rows.Count);
            foreach (var r in rows)
            {
                list.Add(new Department
                {
                    DepartmentId = SqliteDbContext.ToInt(r["department_id"]),
                    Name = SqliteDbContext.ToStr(r["name"]),
                    EmployeeCount = SqliteDbContext.ToInt(r["emp_cnt"])
                });
            }
            return list;
        }

        public Department GetById(int departmentId)
        {
            var rows = _db.Query(
                "SELECT department_id, name FROM department WHERE department_id = ?;",
                departmentId);
            if (rows.Count == 0) return null;
            return new Department
            {
                DepartmentId = SqliteDbContext.ToInt(rows[0]["department_id"]),
                Name = SqliteDbContext.ToStr(rows[0]["name"])
            };
        }

        public Department GetByName(string name)
        {
            var rows = _db.Query(
                "SELECT department_id, name FROM department WHERE lower(name) = lower(?);",
                name);
            if (rows.Count == 0) return null;
            return new Department
            {
                DepartmentId = SqliteDbContext.ToInt(rows[0]["department_id"]),
                Name = SqliteDbContext.ToStr(rows[0]["name"])
            };
        }

        public int Create(string name)
        {
            return (int)_db.ExecuteNonQuery("INSERT INTO department (name) VALUES (?);", name.Trim());
        }

        public void Update(int departmentId, string name)
        {
            _db.ExecuteNonQuery("UPDATE department SET name = ? WHERE department_id = ?;", name.Trim(), departmentId);
        }

        public void Delete(int departmentId)
        {
            _db.ExecuteNonQuery("DELETE FROM department WHERE department_id = ?;", departmentId);
        }
    }
}
