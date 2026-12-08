using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TaskTracker.Core.Domain;
using TaskTracker.Core.Dto;
using TaskTracker.Core.Infrastructure;
using TaskTracker.Core.Models;
using TaskTracker.Data;
using TaskTracker.Data.Repositories;
using TaskTracker.Services;

namespace TaskTracker.Tests
{
    [TestFixture]
    public class StatusValidatorTests
    {
        [Test]
        public void NewToInProgress_IsAllowedForDeveloper()
        {
            Assert.IsTrue(TaskStatusValidator.CanTransition(TaskStatusCode.New, TaskStatusCode.InProgress));
            TaskStatusValidator.EnsureTransitionAllowed(TaskStatusCode.New, TaskStatusCode.InProgress, UserRole.Developer);
        }

        [Test]
        public void NewDirectlyToCompleted_IsRejected()
        {
            Assert.IsFalse(TaskStatusValidator.CanTransition(TaskStatusCode.New, TaskStatusCode.Completed));
            var ex = Assert.Throws<DomainException>(() =>
                TaskStatusValidator.EnsureTransitionAllowed(TaskStatusCode.New, TaskStatusCode.Completed, UserRole.ProjectManager));
            Assert.AreEqual("INVALID_TRANSITION", ex.ErrorCode);
        }

        [Test]
        public void InProgressToInReview_IsAllowedForDeveloper()
        {
            TaskStatusValidator.EnsureTransitionAllowed(TaskStatusCode.InProgress, TaskStatusCode.InReview, UserRole.Developer);
        }

        [Test]
        public void InReviewToCompleted_ForbiddenForDeveloper_AllowedForManager()
        {
            Assert.Throws<AuthorizationException>(() =>
                TaskStatusValidator.EnsureTransitionAllowed(TaskStatusCode.InReview, TaskStatusCode.Completed, UserRole.Developer));
            TaskStatusValidator.EnsureTransitionAllowed(TaskStatusCode.InReview, TaskStatusCode.Completed, UserRole.ProjectManager);
        }

        [Test]
        public void InReviewBackToInProgress_IsAllowedForRework()
        {
            Assert.IsTrue(TaskStatusValidator.CanTransition(TaskStatusCode.InReview, TaskStatusCode.InProgress));
        }

        [Test]
        public void TerminalStatuses_DisallowAnyFurtherTransitions()
        {
            Assert.AreEqual(0, TaskStatusValidator.GetAllowedNextStatuses(TaskStatusCode.Completed).Count);
            Assert.AreEqual(0, TaskStatusValidator.GetAllowedNextStatuses(TaskStatusCode.Rejected).Count);
            Assert.Throws<DomainException>(() =>
                TaskStatusValidator.EnsureTransitionAllowed(TaskStatusCode.Completed, TaskStatusCode.InProgress, UserRole.Admin));
        }

        [Test]
        public void SameStatusTransition_ThrowsSameStatusError()
        {
            var ex = Assert.Throws<DomainException>(() =>
                TaskStatusValidator.EnsureTransitionAllowed(TaskStatusCode.InProgress, TaskStatusCode.InProgress, UserRole.Admin));
            Assert.AreEqual("SAME_STATUS", ex.ErrorCode);
        }
    }

    [TestFixture]
    public class InfrastructureAndSecurityTests
    {
        [Test]
        public void PasswordHasher_GeneratesUniqueSaltsAndVerifiesCorrectly()
        {
            string h1 = PasswordHasher.HashPassword("Secret123");
            string h2 = PasswordHasher.HashPassword("Secret123");
            Assert.IsFalse(h1 == h2, "Два хеша одного пароля должны иметь разные соли.");
            Assert.IsTrue(PasswordHasher.VerifyPassword("Secret123", h1));
            Assert.IsTrue(PasswordHasher.VerifyPassword("Secret123", h2));
            Assert.IsFalse(PasswordHasher.VerifyPassword("WrongPass", h1));
        }

        [Test]
        public void ServiceContainer_ResolvesSingletonAndTransientLifetimes()
        {
            var c = new ServiceContainer();
            c.RegisterSingleton<object>(_ => new object());
            var s1 = c.Resolve<object>();
            var s2 = c.Resolve<object>();
            Assert.IsTrue(ReferenceEquals(s1, s2));

            c.RegisterTransient<Random>(_ => new Random());
            var r1 = c.Resolve<Random>();
            var r2 = c.Resolve<Random>();
            Assert.IsFalse(ReferenceEquals(r1, r2));
        }

        [Test]
        public void FileLogger_WritesFormattedLogEntries()
        {
            string path = Path.Combine(Path.GetTempPath(), $"tt_log_{Guid.NewGuid():N}.log");
            try
            {
                var logger = new FileLogger(path, LogLevel.INFO);
                logger.Debug("Test", "Hidden debug");
                logger.Info("Test", "Visible info message");
                logger.Error("Test", "Sample error", new InvalidOperationException("Boom"));

                string content = File.ReadAllText(path);
                Assert.IsFalse(content.Contains("Hidden debug"));
                Assert.IsTrue(content.Contains("INFO"));
                Assert.IsTrue(content.Contains("Visible info message"));
                Assert.IsTrue(content.Contains("ERROR"));
                Assert.IsTrue(content.Contains("Boom"));
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }
    }

    [TestFixture]
    public class TaskWorkflowIntegrationTests
    {
        private string _dbPath;
        private string _logPath;
        private SqliteDbContext _db;
        private FileLogger _logger;
        private AuthService _auth;
        private DepartmentService _deptService;
        private EmployeeService _empService;
        private ProjectService _projectService;
        private TaskService _taskService;
        private ReportService _reportService;
        private Employee _admin;
        private Employee _manager;
        private Employee _dev;

        [SetUp]
        public void SetUp()
        {
            string id = Guid.NewGuid().ToString("N");
            _dbPath = Path.Combine(Path.GetTempPath(), $"tt_test_{id}.db");
            _logPath = Path.Combine(Path.GetTempPath(), $"tt_test_{id}.log");
            _logger = new FileLogger(_logPath, LogLevel.INFO);
            _db = new SqliteDbContext(_dbPath);
            DatabaseInitializer.Initialize(_db, null, seedDemoData: true);

            var deptRepo = new DepartmentRepository(_db);
            var empRepo = new EmployeeRepository(_db);
            var projRepo = new ProjectRepository(_db);
            var taskRepo = new TaskRepository(_db);

            _auth = new AuthService(empRepo, _logger);
            _deptService = new DepartmentService(deptRepo, _logger);
            _empService = new EmployeeService(empRepo, deptRepo, _logger);
            _projectService = new ProjectService(projRepo, empRepo, taskRepo, _logger);
            _taskService = new TaskService(taskRepo, projRepo, empRepo, _projectService, _logger);
            _reportService = new ReportService(projRepo, taskRepo, empRepo, _logger);

            _admin = empRepo.GetByUsername("admin");
            _manager = empRepo.GetByUsername("volkova");
            _dev = empRepo.GetByUsername("morozov");
        }

        [TearDown]
        public void TearDown()
        {
            _db?.Dispose();
            try { if (File.Exists(_dbPath)) File.Delete(_dbPath); } catch { }
            try { if (File.Exists(_logPath)) File.Delete(_logPath); } catch { }
        }

        [Test]
        public void Login_WithValidCredentials_ReturnsSessionToken()
        {
            var (user, token) = _auth.Login("admin", "admin123");
            Assert.AreEqual("admin", user.Username);
            Assert.AreEqual(UserRole.Admin, user.Role);
            Assert.IsNotNull(_auth.GetUserByToken(token));
            _auth.Logout(token);
            Assert.IsNull(_auth.GetUserByToken(token));
        }

        [Test]
        public void Login_WithWrongPassword_ThrowsInvalidCredentials()
        {
            var ex = Assert.Throws<DomainException>(() => _auth.Login("admin", "wrong"));
            Assert.AreEqual("INVALID_CREDENTIALS", ex.ErrorCode);
        }

        [Test]
        public void CreateDepartment_RequiresAdminRole()
        {
            Assert.Throws<AuthorizationException>(() => _deptService.Create(_dev, "Отдел безопасности"));
            int id = _deptService.Create(_admin, "Отдел безопасности");
            Assert.Greater(id, 0);
            Assert.Throws<DomainException>(() => _deptService.Create(_admin, "Отдел безопасности"));
        }

        [Test]
        public void RegisterEmployee_EnforcesUniqueUsernameAndExtension()
        {
            int id = _empService.RegisterSelf(1, "Петров", "Алексей", "9001", "petrov", "pass1234");
            Assert.Greater(id, 0);
            Assert.Throws<DomainException>(() => _empService.RegisterSelf(1, "Иванов", "Иван", "9002", "petrov", "pass1234"));
            Assert.Throws<DomainException>(() => _empService.RegisterSelf(1, "Иванов", "Иван", "9001", "ivanov2", "pass1234"));
        }

        [Test]
        public void CreateProject_RejectsInvalidDateRange()
        {
            Assert.Throws<DomainException>(() =>
                _projectService.CreateProject(_manager, "Тест", "Описание",
                    new DateTime(2026, 12, 10), new DateTime(2026, 11, 1), _manager.EmployeeId));
        }

        [Test]
        public void CreateProject_RejectsDeveloperRole()
        {
            Assert.Throws<AuthorizationException>(() =>
                _projectService.CreateProject(_dev, "Новый проект", "",
                    new DateTime(2026, 12, 1), new DateTime(2027, 1, 1), _manager.EmployeeId));
        }

        [Test]
        public void FullTaskLifecycle_UpdatesProjectProgressAutomatically()
        {
            int projId = _projectService.CreateProject(_manager, "Мобильное приложение", "Тестовый проект",
                new DateTime(2026, 11, 1), new DateTime(2027, 2, 1), _manager.EmployeeId);

            int t1 = _taskService.CreateTask(_manager, projId, "Экран входа", "Реализовать форму", TaskPriority.High,
                new DateTime(2026, 12, 20), _dev.EmployeeId);
            int t2 = _taskService.CreateTask(_manager, projId, "Синхронизация БД", "Офлайн кэш", TaskPriority.Medium,
                new DateTime(2026, 12, 25), _dev.EmployeeId);

            Assert.AreEqual(0, _projectService.GetById(projId).Progress);

            _taskService.ChangeStatus(_dev, t1, TaskStatusCode.InProgress, "Взял в работу");
            _taskService.ChangeStatus(_dev, t1, TaskStatusCode.InReview, "Готово к проверке");
            int progress = _taskService.ChangeStatus(_manager, t1, TaskStatusCode.Completed, "Принято");

            Assert.AreEqual(50, progress);
            Assert.AreEqual(50, _projectService.GetById(projId).Progress);

            var details = _taskService.GetTaskDetails(t1);
            Assert.AreEqual(TaskStatusCode.Completed, details.CurrentStatus);
            Assert.AreEqual(4, details.StatusHistory.Count);
        }

        [Test]
        public void AssignEmployee_PreventedOnCompletedTaskAndDuplicates()
        {
            // Задача #1 из сида имеет статус "Выполнена"
            var ex = Assert.Throws<DomainException>(() => _taskService.AssignEmployee(_manager, 1, 4));
            Assert.AreEqual("TASK_CLOSED", ex.ErrorCode);

            // Задача #2 уже назначена на сотрудника id=3
            var dup = Assert.Throws<DomainException>(() => _taskService.AssignEmployee(_manager, 2, 3));
            Assert.AreEqual("DUPLICATE_ASSIGNMENT", dup.ErrorCode);
        }

        [Test]
        public void DatabaseTrigger_BlocksDirectInvalidSqlInsert()
        {
            // Прямая попытка обойти сервис и вставить недопустимый переход в task_status (задача #7 в статусе Новая -> Выполнена)
            Assert.Throws<DomainException>(() =>
                _db.ExecuteNonQuery("INSERT INTO task_status (task_id, employee_id, status, comment) VALUES (7, 2, 'Выполнена', 'Обход');"));

            // Прямая попытка назначить исполнителя на завершенную задачу #1
            Assert.Throws<DomainException>(() =>
                _db.ExecuteNonQuery("INSERT INTO assignment (task_id, employee_id) VALUES (1, 5);"));
        }

        [Test]
        public void Developer_CannotChangeStatusOfUnassignedTask()
        {
            // Задача #5 назначена на id=4 (Кузнецова), но не на id=3 (Морозов)
            Assert.Throws<AuthorizationException>(() =>
                _taskService.ChangeStatus(_dev, 5, TaskStatusCode.InReview, "Чужая задача"));
        }

        [Test]
        public void FilterTasks_ByProjectStatusPriorityAndSearchQuery()
        {
            var byProj = _taskService.GetTasks(new TaskFilter { ProjectId = 1 });
            Assert.AreEqual(3, byProj.Count);

            var overdue = _taskService.GetTasks(new TaskFilter { OnlyOverdue = true });
            Assert.Greater(overdue.Count, 0);
            Assert.IsTrue(overdue.All(t => t.IsOverdue));

            var searched = _taskService.GetTasks(new TaskFilter { SearchQuery = "REST API" });
            Assert.AreEqual(1, searched.Count);
            Assert.AreEqual(2, searched[0].TaskId);
        }

        [Test]
        public void DashboardSummary_ComputesAccurateCounts()
        {
            var s = _reportService.GetDashboardSummary();
            Assert.AreEqual(3, s.TotalProjects);
            Assert.AreEqual(7, s.TotalTasks);
            Assert.AreEqual(2, s.CompletedTasks);
            Assert.AreEqual(1, s.InReviewTasks);
            Assert.AreEqual(6, s.ActiveEmployees);
        }

        [Test]
        public void ParallelAnalyticsBenchmark_ProducesConsistentReports()
        {
            var bench = _reportService.RunParallelAnalyticsBenchmark(5000);
            Assert.AreEqual(3, bench.ProjectsEvaluated);
            Assert.AreEqual(3, bench.Reports.Count);
            Assert.AreEqual(33, bench.Reports.First(r => r.ProjectId == 1).ProgressPercent);
            Assert.AreEqual(50, bench.Reports.First(r => r.ProjectId == 2).ProgressPercent);
            Assert.Greater(bench.SequentialMs, 0);
            Assert.Greater(bench.ParallelMs, 0);
        }

        [Test]
        public void CsvExport_ContainsHeaderAndRussianTaskRows()
        {
            string csv = _reportService.ExportTasksCsv();
            Assert.IsTrue(csv.StartsWith("ID;Проект;Задача;Приоритет;Статус;Срок;Просрочена;Исполнители"));
            Assert.IsTrue(csv.Contains("Реализовать REST API отчетов"));
        }

        [Test]
        public void EmployeeWorkload_ReflectsAssignmentsCorrectly()
        {
            var wl = _reportService.GetEmployeeWorkload();
            var morozov = wl.First(w => w.EmployeeId == 3);
            Assert.AreEqual(3, morozov.AssignedTotal);
            Assert.AreEqual(1, morozov.CompletedTasks);
            Assert.AreEqual(2, morozov.ActiveTasks);
        }
    }

    public static class TestRunnerProgram
    {
        public static int Main()
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            var swTotal = Stopwatch.StartNew();
            int passed = 0, failed = 0;

            Console.WriteLine("==========================================================================");
            Console.WriteLine("  TaskTracker.Tests - Тестирование (собственный раннер в стиле NUnit, MiniNUnit)");
            Console.WriteLine("==========================================================================");

            var asm = Assembly.GetExecutingAssembly();
            foreach (var type in asm.GetTypes())
            {
                if (type.GetCustomAttribute<TestFixtureAttribute>() == null) continue;
                Console.WriteLine($"\n[TestFixture] {type.Name}");

                var setup = type.GetMethods().FirstOrDefault(m => m.GetCustomAttribute<SetUpAttribute>() != null);
                var teardown = type.GetMethods().FirstOrDefault(m => m.GetCustomAttribute<TearDownAttribute>() != null);
                var tests = type.GetMethods().Where(m => m.GetCustomAttribute<TestAttribute>() != null).ToList();

                foreach (var test in tests)
                {
                    var instance = Activator.CreateInstance(type);
                    var sw = Stopwatch.StartNew();
                    try
                    {
                        setup?.Invoke(instance, null);
                        test.Invoke(instance, null);
                        sw.Stop();
                        passed++;
                        Console.WriteLine($"  [PASS] {test.Name} ({sw.ElapsedMilliseconds} ms)");
                    }
                    catch (TargetInvocationException tie)
                    {
                        sw.Stop();
                        failed++;
                        Console.WriteLine($"  [FAIL] {test.Name} ({sw.ElapsedMilliseconds} ms) -> {tie.InnerException?.Message}");
                    }
                    catch (Exception ex)
                    {
                        sw.Stop();
                        failed++;
                        Console.WriteLine($"  [FAIL] {test.Name} ({sw.ElapsedMilliseconds} ms) -> {ex.Message}");
                    }
                    finally
                    {
                        try { teardown?.Invoke(instance, null); } catch { }
                    }
                }
            }

            swTotal.Stop();
            Console.WriteLine("\n=====================================================================");
            Console.WriteLine($"  ИТОГО: всего {passed + failed}, пройдено {passed}, ошибок {failed}, время {swTotal.ElapsedMilliseconds} мс");
            Console.WriteLine("=====================================================================");
            return failed == 0 ? 0 : 1;
        }
    }
}
