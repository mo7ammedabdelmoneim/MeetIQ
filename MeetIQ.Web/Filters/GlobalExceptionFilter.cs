using MeetIQ.Application.Common.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace MeetIQ.Web.Filters
{
    public class GlobalExceptionFilter : ExceptionFilterAttribute
    {
        private readonly ITempDataDictionaryFactory _tempDataFactory;

        public GlobalExceptionFilter(ITempDataDictionaryFactory tempDataFactory)
        {
            _tempDataFactory = tempDataFactory;
        }

        public override void OnException(ExceptionContext context)
        {
            var exception = context.Exception;
            var message = "Something went wrong. Please try again.";
            var errorCode = "500";
            var statusCode = StatusCodes.Status500InternalServerError;

            switch (exception)
            {
                case BadRequestException:
                    errorCode = "400";
                    statusCode = StatusCodes.Status400BadRequest;
                    message = exception.Message;
                    break;

                case FluentValidation.ValidationException validationEx:
                    errorCode = "400";
                    statusCode = StatusCodes.Status400BadRequest;
                    var errors = validationEx.Errors?
                        .Select(e => e.ErrorMessage)
                        .Where(m => !string.IsNullOrWhiteSpace(m))
                        .Distinct()
                        .ToList();
                    message = errors is { Count: > 0 }
                        ? string.Join(". ", errors)
                        : "Validation failed.";
                    break;

                case NotFoundException:
                    errorCode = "404";
                    statusCode = StatusCodes.Status404NotFound;
                    message = exception.Message;
                    break;

                case UnauthorizedException:
                    errorCode = "401";
                    statusCode = StatusCodes.Status403Forbidden;
                    message = exception.Message;
                    break;
            }

            if (string.Equals(
                    context.HttpContext.Request.Headers["X-Requested-With"],
                    "XMLHttpRequest",
                    StringComparison.OrdinalIgnoreCase))
            {
                context.Result = new StatusCodeResult(statusCode);
                context.ExceptionHandled = true;
                return;
            }

            var tempData = _tempDataFactory.GetTempData(context.HttpContext);
            tempData["ErrorMessage"] = message;
            tempData["ErrorCode"] = errorCode;

            context.Result = new RedirectToActionResult("Error", "Home", null);
            context.ExceptionHandled = true;
        }
    }
}