using System.Security.Claims;
using FluentValidation;
using MediatR;
using MeetIQ.Application.Common.Exceptions;
using MeetIQ.Application.Features.Series.Commands.CreateSeriesCommand;
using MeetIQ.Application.Features.Series.Commands.DeleteSeriesCommand;
using MeetIQ.Application.Features.Series.Commands.InviteToSeriesCommand;
using MeetIQ.Application.Features.Series.Commands.LeaveSeriesCommand;
using MeetIQ.Application.Features.Series.Commands.RemoveSeriesMemberCommand;
using MeetIQ.Application.Features.Series.Commands.RespondToSeriesInvitationCommand;
using MeetIQ.Application.Features.Series.Queries.GetMyPendingSeriesInvitationsQuery;
using MeetIQ.Application.Features.Series.Queries.GetMySeriesQuery;
using MeetIQ.Application.Features.Series.Queries.GetSeriesDetailsQuery;
using MeetIQ.Web.ViewModels.Series;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MeetIQ.Web.Controllers
{
    [Authorize]
    public class SeriesController : Controller
    {
        private readonly IMediator mediator;

        public SeriesController(IMediator mediator)
        {
            this.mediator = mediator;
        }

        private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)?.Value!;

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            ViewData["Title"] = "Series";

            var mySeries = await mediator.Send(new GetMySeriesQuery { UserId = CurrentUserId });
            var pendingInvitations = await mediator.Send(new GetMyPendingSeriesInvitationsQuery { UserId = CurrentUserId });

            return View(new SeriesIndexViewModel
            {
                MySeries = mySeries,
                PendingInvitations = pendingInvitations
            });
        }

        [HttpGet]
        public IActionResult Create()
        {
            ViewData["Title"] = "New Series";
            return View(new CreateSeriesViewModel());
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateSeriesViewModel model)
        {
            if (!ModelState.IsValid)
            {
                ViewData["Title"] = "New Series";
                return View(model);
            }

            var id = await mediator.Send(new CreateSeriesCommand
            {
                Name = model.Name,
                RequesterId = CurrentUserId
            });

            TempData["Success"] = "Series created successfully.";
            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpGet]
        public async Task<IActionResult> Details(Guid id)
        {
            try
            {
                var details = await mediator.Send(new GetSeriesDetailsQuery
                {
                    SeriesId = id,
                    RequesterId = CurrentUserId
                });

                ViewData["Title"] = details.Name;
                ViewBag.CurrentUid = CurrentUserId;
                return View(details);
            }
            catch (NotFoundException)
            {
                throw;
            }
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Invite(Guid seriesId, string email)
        {
            try
            {
                await mediator.Send(new InviteToSeriesCommand
                {
                    SeriesId = seriesId,
                    Email = email ?? string.Empty,
                    RequesterId = CurrentUserId
                });

                TempData["Success"] = "Invitation sent successfully.";
            }
            catch (ValidationException ex)
            {
                TempData["Error"] = ex.Errors.FirstOrDefault()?.ErrorMessage ?? "Invalid invitation details.";
            }
            catch (Exception ex) when (ex is BadRequestException or NotFoundException or UnauthorizedException)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Details), new { id = seriesId });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> RespondToInvitation(Guid invitationId, bool accept)
        {
            try
            {
                await mediator.Send(new RespondToSeriesInvitationCommand
                {
                    InvitationId = invitationId,
                    Accept = accept,
                    RequesterId = CurrentUserId
                });

                TempData["Success"] = accept
                    ? "Invitation accepted! You are now a member of the series."
                    : "Invitation declined.";
            }
            catch (Exception ex) when (ex is BadRequestException or NotFoundException or UnauthorizedException)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveMember(Guid seriesId, string userId)
        {
            try
            {
                await mediator.Send(new RemoveSeriesMemberCommand
                {
                    SeriesId = seriesId,
                    UserId = userId,
                    RequesterId = CurrentUserId
                });

                TempData["Success"] = "Member removed from series.";
            }
            catch (Exception ex) when (ex is BadRequestException or NotFoundException or UnauthorizedException)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Details), new { id = seriesId });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Leave(Guid seriesId)
        {
            try
            {
                await mediator.Send(new LeaveSeriesCommand
                {
                    SeriesId = seriesId,
                    RequesterId = CurrentUserId
                });

                TempData["Success"] = "You have left the series.";
                return RedirectToAction(nameof(Index));
            }
            catch (NotFoundException ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex) when (ex is BadRequestException or UnauthorizedException)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Details), new { id = seriesId });
            }
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(Guid seriesId)
        {
            try
            {
                await mediator.Send(new DeleteSeriesCommand
                {
                    SeriesId = seriesId,
                    RequesterId = CurrentUserId
                });

                TempData["Success"] = "Series deleted successfully.";
                return RedirectToAction(nameof(Index));
            }
            catch (NotFoundException ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex) when (ex is BadRequestException or UnauthorizedException)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Details), new { id = seriesId });
            }
        }
    }
}
