using System;
using System.IO;
using System.Threading;
using TaskTracker.Core.Infrastructure;
using TaskTracker.Core.Interfaces;
using TaskTracker.Data;
using TaskTracker.Data.Repositories;
using TaskTracker.Services;
using TaskTracker.Web.Controllers;

namespace TaskTracker.Web
{
    public static class Program
    {
        public static void Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            int port = 5080;
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "--port" && int.TryParse(args[i + 1], out int p)) port = p;
            }

            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string rootDir = Directory.Exists(Path.Combine(baseDir, "sql"))
                ? baseDir
                : Path.GetFullPath(Path.Combine(baseDir, ".."));

            string dataDir = Path.Combine(rootDir, "data");
            Directory.CreateDirectory(dataDir);
            string dbPath = Path.Combine(dataDir, "tasktracker.db");
            string logPath = Path.Combine(dataDir, "app.log");
            string schemaPath = Path.Combine(rootDir, "sql", "01_sqlite_schema.sql");

            // Композиция зависимостей через DI-контейнер (DIP / IoC)
            var container = new ServiceContainer();
            var logger = new FileLogger(logPath, LogLevel.INFO);
            var db = new SqliteDbContext(dbPath);
            DatabaseInitializer.Initialize(db, schemaPath, seedDemoData: true);

            container.RegisterSingleton<IAppLogger>(logger);
            container.RegisterSingleton(db);

            container.RegisterSingleton<IDepartmentRepository>(c => new DepartmentRepository(c.Resolve<SqliteDbContext>()));
            container.RegisterSingleton<IEmployeeRepository>(c => new EmployeeRepository(c.Resolve<SqliteDbContext>()));
            container.RegisterSingleton<IProjectRepository>(c => new ProjectRepository(c.Resolve<SqliteDbContext>()));
            container.RegisterSingleton<ITaskRepository>(c => new TaskRepository(c.Resolve<SqliteDbContext>()));

            container.RegisterSingleton(c => new AuthService(c.Resolve<IEmployeeRepository>(), c.Resolve<IAppLogger>()));
            container.RegisterSingleton(c => new DepartmentService(c.Resolve<IDepartmentRepository>(), c.Resolve<IAppLogger>()));
            container.RegisterSingleton(c => new EmployeeService(c.Resolve<IEmployeeRepository>(), c.Resolve<IDepartmentRepository>(), c.Resolve<IAppLogger>()));
            container.RegisterSingleton(c => new ProjectService(c.Resolve<IProjectRepository>(), c.Resolve<IEmployeeRepository>(), c.Resolve<ITaskRepository>(), c.Resolve<IAppLogger>()));
            container.RegisterSingleton(c => new TaskService(c.Resolve<ITaskRepository>(), c.Resolve<IProjectRepository>(), c.Resolve<IEmployeeRepository>(), c.Resolve<ProjectService>(), c.Resolve<IAppLogger>()));
            container.RegisterSingleton(c => new ReportService(c.Resolve<IProjectRepository>(), c.Resolve<ITaskRepository>(), c.Resolve<IEmployeeRepository>(), c.Resolve<IAppLogger>()));

            container.RegisterTransient(c => new AccountController(c.Resolve<AuthService>(), c.Resolve<EmployeeService>(), c.Resolve<DepartmentService>()));
            container.RegisterTransient(c => new DashboardController(c.Resolve<ReportService>()));
            container.RegisterTransient(c => new ProjectsController(c.Resolve<ProjectService>(), c.Resolve<EmployeeService>()));
            container.RegisterTransient(c => new TasksController(c.Resolve<TaskService>(), c.Resolve<ProjectService>(), c.Resolve<EmployeeService>()));
            container.RegisterTransient(c => new EmployeesController(c.Resolve<DepartmentService>(), c.Resolve<EmployeeService>()));
            container.RegisterTransient(c => new ReportsController(c.Resolve<ReportService>()));
            container.RegisterTransient(c => new ApiController(c.Resolve<TaskService>(), c.Resolve<ReportService>()));

            string url = $"http://localhost:{port}/";
            var server = new WebServer(url, container, logger);
            server.Start();

            Console.WriteLine("============================================================");
            Console.WriteLine("  ИС «Управление задачами проекта» (TaskTracker .NET 4.8)");
            Console.WriteLine("============================================================");
            Console.WriteLine($"  Адрес веб-приложения: {url}");
            Console.WriteLine($"  СУБД SQLite:          v{SqliteDbContext.GetEngineVersion()} ({dbPath})");
            Console.WriteLine($"  Журнал событий:       {logPath}");
            Console.WriteLine("  Демо-вход (Админ):    admin / admin123");
            Console.WriteLine("  Демо-вход (Рук.):     volkova / manager123");
            Console.WriteLine("  Демо-вход (Исполн.):  morozov / dev123");
            Console.WriteLine("  Для остановки нажмите Ctrl+C.");
            Console.WriteLine("============================================================");

            var exitEvent = new ManualResetEventSlim(false);
            Console.CancelKeyPress += (s, e) => { e.Cancel = true; exitEvent.Set(); };
            exitEvent.Wait();

            server.Stop();
            db.Dispose();
        }
    }
}
