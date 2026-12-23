using FluentValidation;
using MediatR;
using MeetIQ.Application.Common.Exceptions;
using MeetIQ.Application.Features.Auth.Commands.ExternalLoginCommand;
using MeetIQ.Application.Features.Auth.Commands.LoginCommand;
using MeetIQ.Application.Features.Auth.Commands.RegisterCommand;
using MeetIQ.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace MeetIQ.Web.Controllers
{
    public class AuthController : Controller
    {
        private readonly IMediator _mediator;
        private readonly Microsoft.AspNetCore.Identity.SignInManager<ApplicationUser> signInManager;

        public AuthController(IMediator mediator, SignInManager<ApplicationUser> signInManager)
        {
            _mediator = mediator;
            this.signInManager = signInManager;
        }


        //  Register 
        [HttpGet]
        public IActionResult Register(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterDto dto, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            if (!ModelState.IsValid)
                return View(dto);

            try
            {
                var command = new RegisterCommand(dto);
                var result = await _mediator.Send(command);

                return RedirectAfterAuth(returnUrl);
            }
            catch (ValidationException ex)
            {
                AddValidationErrorsToModelState(ex);
                return View(dto);
            }
            catch (Exception ex) when (ex is BadRequestException or NotFoundException or UnauthorizedException)
            {
                ModelState.AddModelError("", ex.Message);
                return View(dto);
            }
            catch (Exception)
            {
                ModelState.AddModelError("", "Something went wrong. Please try again.");
                return View(dto);
            }
        }




        //  Login 
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginDto dto, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            if (!ModelState.IsValid)
                return View(dto);

            try
            {
                var command = new LoginCommand(dto);
                var result = await _mediator.Send(command);

                return RedirectAfterAuth(returnUrl);
            }
            catch (ValidationException ex)
            {
                AddValidationErrorsToModelState(ex);
                return View(dto);
            }
            catch (Exception ex) when (ex is BadRequestException or NotFoundException or UnauthorizedException)
            {
                ModelState.AddModelError("", ex.Message);
                return View(dto);
            }
            catch (Exception)
            {
                ModelState.AddModelError("", "Something went wrong. Please try again.");
                return View(dto);
            }
        }

        private void AddValidationErrorsToModelState(ValidationException ex)
        {
            var errors = ex.Errors?
                .Select(e => e.ErrorMessage)
                .Where(m => !string.IsNullOrWhiteSpace(m))
                .Distinct()
                .ToList();

            if (errors is { Count: > 0 })
            {
                foreach (var error in errors)
                    ModelState.AddModelError("", error);
            }
            else
            {
                ModelState.AddModelError("", "Please check your input and try again.");
            }
        }

        private IActionResult RedirectAfterAuth(string? returnUrl)
        {
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return LocalRedirect(returnUrl);

            return RedirectToAction("Index", "Home");
        }



        // Logout
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await signInManager.SignOutAsync();
            return RedirectToAction("Login");
        }


        //ExternalLogin
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ExternalLogin(string provider, string? returnUrl = null)
        {
            var redirectUrl = Url.Action("ExternalLoginCallback", "Auth", new { returnUrl });
            var properties = signInManager.ConfigureExternalAuthenticationProperties(provider, redirectUrl);

            return Challenge(properties, provider);
        }

        [HttpGet]
        public async Task<IActionResult> ExternalLoginCallback(string? returnUrl = null, string? remoteError = null)
        {
            if (remoteError != null)
            {
                TempData["LoginError"] = $"Error from provider: {remoteError}";
                return RedirectToAction("Login");
            }

            var info = await signInManager.GetExternalLoginInfoAsync();

            if (info == null)
            {
                TempData["LoginError"] = "Error loading external login info.";
                return RedirectToAction("Login");
            }

            try
            {
                var command = new ExternalLoginCommand(info, returnUrl);
                await _mediator.Send(command);

                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    return LocalRedirect(returnUrl);

                return RedirectToAction("Index", "Home");
            }
            catch (ValidationException ex)
            {
                var errors = ex.Errors?
                    .Select(e => e.ErrorMessage)
                    .Where(m => !string.IsNullOrWhiteSpace(m))
                    .Distinct()
                    .ToList();
                TempData["LoginError"] = errors is { Count: > 0 }
                    ? string.Join(". ", errors)
                    : "Please check your input and try again.";
                return RedirectToAction("Login");
            }
            catch (Exception ex) when (ex is BadRequestException or NotFoundException or UnauthorizedException)
            {
                TempData["LoginError"] = ex.Message;
                return RedirectToAction("Login");
            }
            catch (Exception)
            {
                TempData["LoginError"] = "Something went wrong. Please try again.";
                return RedirectToAction("Login");
            }
        }
    }
}
