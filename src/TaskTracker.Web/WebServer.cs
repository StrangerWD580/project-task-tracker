using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using TaskTracker.Core.Domain;
using TaskTracker.Core.Infrastructure;
using TaskTracker.Core.Models;
using TaskTracker.Services;
using TaskTracker.Web.Controllers;
using TaskTracker.Web.Views;

namespace TaskTracker.Web
{
    public class WebServer
    {
        private readonly HttpListener _listener;
        private readonly ServiceContainer _container;
        private readonly IAppLogger _logger;
        private readonly CancellationTokenSource _cts = new CancellationTokenSource();

        public string BaseUrl { get; }

        public WebServer(string baseUrl, ServiceContainer container, IAppLogger logger)
        {
            BaseUrl = baseUrl.EndsWith("/") ? baseUrl : baseUrl + "/";
            _container = container;
            _logger = logger;
            _listener = new HttpListener();
            _listener.Prefixes.Add(BaseUrl);
        }

        public void Start()
        {
            _listener.Start();
            _logger.Info(nameof(WebServer), $"HTTP-сервер запущен по адресу {BaseUrl}");
            Task.Run(() => ListenLoopAsync(_cts.Token));
        }

        public void Stop()
        {
            _cts.Cancel();
            try { _listener.Stop(); } catch { }
            try { _listener.Close(); } catch { }
            _logger.Info(nameof(WebServer), "HTTP-сервер остановлен.");
        }

        private async Task ListenLoopAsync(CancellationToken ct)
        {
            while (!ct.IsCancellationRequested && _listener.IsListening)
            {
                try
                {
                    var ctx = await _listener.GetContextAsync();
                    var _ = Task.Run(() => HandleRequest(ctx));
                }
                catch (HttpListenerException) { break; }
                catch (ObjectDisposedException) { break; }
                catch (Exception ex)
                {
                    _logger.Error(nameof(WebServer), "Ошибка цикла приема соединений", ex);
                }
            }
        }

        private void HandleRequest(HttpListenerContext ctx)
        {
            var req = ctx.Request;
            var resp = ctx.Response;
            try
            {
                string path = (req.Url.AbsolutePath ?? "/").TrimEnd('/');
                if (string.IsNullOrEmpty(path)) path = "/";
                string method = req.HttpMethod.ToUpperInvariant();
                var query = ParseQueryString(req.Url.Query);
                var form = method == "POST" ? ParseFormBody(req) : new Dictionary<string, string>();
                string token = req.Cookies["tt_session"]?.Value;

                var auth = _container.Resolve<AuthService>();
                Employee currentUser = auth.GetUserByToken(token);

                HttpActionResult action = Route(method, path, query, form, token, currentUser);
                WriteResponse(resp, action);
            }
            catch (AuthorizationException aex)
            {
                WriteResponse(resp, HttpActionResult.Html(
                    ViewRenderer.RenderLayout("Доступ запрещен", "", null,
                        $"<div class=\"card\"><h2>403 - Доступ запрещен</h2><p>{ViewRenderer.E(aex.Message)}</p><a href=\"/\" class=\"btn btn-primary\">На главную</a></div>"), 403));
            }
            catch (Exception ex)
            {
                _logger.Error(nameof(WebServer), $"Необработанная ошибка на {req.RawUrl}", ex);
                WriteResponse(resp, HttpActionResult.Html(
                    $"<html><body style=\"font-family:Segoe UI,Arial;padding:30px;\"><h2>Внутренняя ошибка сервера</h2><p>{ViewRenderer.E(ex.Message)}</p><a href=\"/\">На главную</a></body></html>", 500));
            }
        }

        private HttpActionResult Route(
            string method, string path,
            Dictionary<string, string> query,
            Dictionary<string, string> form,
            string token,
            Employee user)
        {
            var account = _container.Resolve<AccountController>();

            // Открытые маршруты (без авторизации)
            if (path == "/login")
                return method == "POST" ? account.LoginPost(form) : account.LoginGet(AccountController.GetField(query, "err"));
            if (path == "/register" && method == "POST")
                return account.RegisterPost(form);
            if (path == "/logout")
                return account.Logout(token);
            if (path == "/health")
                return HttpActionResult.Json(new { status = "ok", engine = "TaskTracker .NET 4.8" });

            // Защищенные маршруты
            if (user == null)
            {
                if (path.StartsWith("/api/"))
                    return HttpActionResult.Json(new { error = "Требуется авторизация" }, 401);
                return HttpActionResult.Redirect("/login");
            }

            if (path == "/" && method == "GET")
                return _container.Resolve<DashboardController>().Index(user);

            if (path == "/projects" && method == "GET")
                return _container.Resolve<ProjectsController>().Index(user, AccountController.GetField(query, "ok"), AccountController.GetField(query, "err"));
            if (path == "/projects/create" && method == "POST")
                return _container.Resolve<ProjectsController>().Create(user, form);

            if (path == "/tasks" && method == "GET")
                return _container.Resolve<TasksController>().Index(user, query);
            if (path == "/tasks/create" && method == "POST")
                return _container.Resolve<TasksController>().Create(user, form);

            if (path.StartsWith("/tasks/"))
            {
                var parts = path.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 2 && int.TryParse(parts[1], out int taskId))
                {
                    var tc = _container.Resolve<TasksController>();
                    if (parts.Length == 2 && method == "GET") return tc.Detail(user, taskId, query);
                    if (parts.Length == 3 && parts[2] == "status" && method == "POST") return tc.ChangeStatus(user, taskId, form);
                    if (parts.Length == 3 && parts[2] == "assign" && method == "POST") return tc.Assign(user, taskId, form);
                    if (parts.Length == 3 && parts[2] == "unassign" && method == "POST") return tc.Unassign(user, taskId, form);
                }
            }

            if (path == "/employees" && method == "GET")
                return _container.Resolve<EmployeesController>().Index(user, query);
            if (path == "/departments/create" && method == "POST")
                return _container.Resolve<EmployeesController>().CreateDepartment(user, form);
            if (path == "/employees/create" && method == "POST")
                return _container.Resolve<EmployeesController>().CreateEmployee(user, form);
            if (path == "/employees/role" && method == "POST")
                return _container.Resolve<EmployeesController>().ChangeRole(user, form);

            if (path == "/reports" && method == "GET")
                return _container.Resolve<ReportsController>().Index(user);
            if (path == "/reports/export" && method == "GET")
                return _container.Resolve<ReportsController>().ExportCsv();

            if (path == "/api/tasks" && method == "GET")
                return _container.Resolve<ApiController>().GetTasks(query);
            if (path == "/api/summary" && method == "GET")
                return _container.Resolve<ApiController>().GetSummary();

            return HttpActionResult.Html(
                ViewRenderer.RenderLayout("Страница не найдена", "", user,
                    "<div class=\"card\"><h2>404 - Страница не найдена</h2><a href=\"/\" class=\"btn btn-primary\">Вернуться на главную</a></div>"), 404);
        }

        private static void WriteResponse(HttpListenerResponse resp, HttpActionResult action)
        {
            resp.StatusCode = action.StatusCode;
            if (!string.IsNullOrEmpty(action.SetCookieHeader))
                resp.Headers.Add("Set-Cookie", action.SetCookieHeader);
            if (!string.IsNullOrEmpty(action.RedirectLocation))
            {
                resp.RedirectLocation = action.RedirectLocation;
                resp.ContentLength64 = 0;
                resp.Close();
                return;
            }
            if (!string.IsNullOrEmpty(action.DownloadFileName))
                resp.Headers.Add("Content-Disposition", $"attachment; filename=\"{action.DownloadFileName}\"");

            resp.ContentType = action.ContentType;
            byte[] buf = Encoding.UTF8.GetBytes(action.Body ?? string.Empty);
            resp.ContentLength64 = buf.Length;
            resp.OutputStream.Write(buf, 0, buf.Length);
            resp.Close();
        }

        private static Dictionary<string, string> ParseQueryString(string rawQuery)
        {
            var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrEmpty(rawQuery)) return dict;
            string q = rawQuery.StartsWith("?") ? rawQuery.Substring(1) : rawQuery;
            ParseUrlEncoded(q, dict);
            return dict;
        }

        private static Dictionary<string, string> ParseFormBody(HttpListenerRequest req)
        {
            var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            using (var reader = new StreamReader(req.InputStream, Encoding.UTF8))
            {
                string body = reader.ReadToEnd();
                ParseUrlEncoded(body, dict);
            }
            return dict;
        }

        private static void ParseUrlEncoded(string data, Dictionary<string, string> dict)
        {
            if (string.IsNullOrEmpty(data)) return;
            foreach (var pair in data.Split('&'))
            {
                if (string.IsNullOrEmpty(pair)) continue;
                int eq = pair.IndexOf('=');
                if (eq < 0) dict[Uri.UnescapeDataString(pair.Replace('+', ' '))] = string.Empty;
                else
                {
                    string k = Uri.UnescapeDataString(pair.Substring(0, eq).Replace('+', ' '));
                    string v = Uri.UnescapeDataString(pair.Substring(eq + 1).Replace('+', ' '));
                    dict[k] = v;
                }
            }
        }
    }
}
