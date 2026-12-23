using MeetIQ.Application.Common.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Logging;

namespace MeetIQ.Web.Filters
{
    public class GlobalExceptionFilter : ExceptionFilterAttribute
    {
        private readonly ITempDataDictionaryFactory _tempDataFactory;
        private readonly ILogger<GlobalExceptionFilter> _logger;

        public GlobalExceptionFilter(
            ITempDataDictionaryFactory tempDataFactory,
            ILogger<GlobalExceptionFilter> logger)
        {
            _tempDataFactory = tempDataFactory;
            _logger = logger;
        }

        public override void OnException(ExceptionContext context)
        {
            var exception = context.Exception;
            var message = "Something went wrong. Please try again.";
            var errorCode = "500";
            var statusCode = StatusCodes.Status500InternalServerError;
            var isExpected = false;

            switch (exception)
            {
                case BadRequestException:
                    isExpected = true;
                    errorCode = "400";
                    statusCode = StatusCodes.Status400BadRequest;
                    message = exception.Message;
                    break;

                case FluentValidation.ValidationException validationEx:
                    isExpected = true;
                    errorCode = "400";
                    statusCode = StatusCodes.Status400BadRequest;
                    var errors = validationEx.Errors?
                        .Select(e => e.ErrorMessage)
                        .Where(m => !string.IsNullOrWhiteSpace(m))
                        .Distinct()
                        .ToList();
                    message = errors is { Count: > 0 }
                        ? string.Join(". ", errors)
                        : "Please check your input and try again.";
                    break;

                case NotFoundException:
                    isExpected = true;
                    errorCode = "404";
                    statusCode = StatusCodes.Status404NotFound;
                    message = exception.Message;
                    break;

                case UnauthorizedException:
                    isExpected = true;
                    errorCode = "401";
                    statusCode = StatusCodes.Status403Forbidden;
                    message = exception.Message;
                    break;
            }

            var request = context.HttpContext.Request;

            if (!isExpected)
            {
                _logger.LogError(exception,
                    "Unhandled exception while processing {Method} {Path}",
                    request.Method,
                    request.Path);
            }

            if (IsAjaxRequest(request))
            {
                context.Result = new JsonResult(new { message })
                {
                    StatusCode = statusCode
                };
                context.ExceptionHandled = true;
                return;
            }

            var tempData = _tempDataFactory.GetTempData(context.HttpContext);

            if (isExpected)
            {
                var controllerName = context.RouteData.Values["controller"]?.ToString();
                var listUrl = GetListUrl(controllerName);

                if (HttpMethods.IsPost(request.Method))
                {
                    tempData["Error"] = message;
                    if (exception is NotFoundException or UnauthorizedException)
                    {
                        context.Result = new RedirectResult(listUrl);
                    }
                    else
                    {
                        tempData["RestoreForm"] = true;
                        context.Result = new RedirectResult(GetSafeLocalReferer(context.HttpContext) ?? listUrl);
                    }
                    context.ExceptionHandled = true;
                    return;
                }

                if (HttpMethods.IsGet(request.Method))
                {
                    var currentPath = request.Path.Value ?? string.Empty;
                    var targetUrl = string.Equals(currentPath.TrimEnd('/'), listUrl.TrimEnd('/'), StringComparison.OrdinalIgnoreCase)
                        ? "/"
                        : listUrl;

                    tempData["Error"] = message;
                    context.Result = new RedirectResult(targetUrl);
                    context.ExceptionHandled = true;
                    return;
                }
            }

            tempData["ErrorMessage"] = message;
            tempData["ErrorCode"] = errorCode;

            context.Result = new RedirectToActionResult("Error", "Home", null);
            context.ExceptionHandled = true;
        }

        private static string GetListUrl(string? controllerName) => controllerName switch
        {
            "Tasks" => "/Tasks",
            "Meetings" => "/Meetings",
            "Series" => "/Series",
            "Notes" => "/Notes",
            "Calendar" => "/Calendar",
            "Transcripts" => "/Transcripts",
            "Summaries" => "/Summaries",
            "Notifications" => "/Notifications",
            "Profile" => "/Profile",
            "Feedback" => "/Feedback/My",
            "AdminFeedback" => "/Admin/Feedback",
            "AdminUsers" => "/Admin/Users",
            "AdminDashboard" => "/Admin/Dashboard",
            "Home" => "/Home/Dashboard",
            _ => "/"
        };

        private static bool IsAjaxRequest(HttpRequest request)
        {
            if (string.Equals(
                    request.Headers["X-Requested-With"],
                    "XMLHttpRequest",
                    StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            var accept = request.Headers["Accept"].ToString();
            if (accept.Contains("application/json", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            var contentType = request.ContentType ?? string.Empty;
            return contentType.Contains("application/json", StringComparison.OrdinalIgnoreCase);
        }

        private static string? GetSafeLocalReferer(HttpContext httpContext)
        {
            var referer = httpContext.Request.Headers.Referer.ToString();
            if (string.IsNullOrWhiteSpace(referer))
                return null;

            if (Uri.TryCreate(referer, UriKind.Absolute, out var refererUri))
            {
                if (!string.Equals(refererUri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(refererUri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
                {
                    return null;
                }

                if (!string.Equals(refererUri.Authority, httpContext.Request.Host.Value, StringComparison.OrdinalIgnoreCase))
                    return null;

                var localPath = refererUri.PathAndQuery;
                return IsLocalPath(localPath) ? localPath : null;
            }

            return IsLocalPath(referer) ? referer : null;
        }

        private static bool IsLocalPath(string path)
        {
            if (string.IsNullOrEmpty(path))
                return false;

            if (path[0] == '/')
                return path.Length == 1 || (path[1] != '/' && path[1] != '\\');

            return path.Length > 1 && path[0] == '~' && path[1] == '/';
        }
    }
}