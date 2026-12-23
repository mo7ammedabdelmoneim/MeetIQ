using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MeetIQ.Application.Common.Exceptions;
using MeetIQ.Application.Features.Summaries.Queries.GetSummariesQuery;
using MeetIQ.Application.Features.Summaries.Queries.GetSummaryByIdQuery;
using MeetIQ.Application.Interfaces.Repositories;

namespace MeetIQ.Web.Controllers
{
    [Authorize]
    public class SummariesController : Controller
    {
        private readonly IMediator mediator;
        private readonly IMeetingRepository meetingRepository;
        public SummariesController(IMediator mediator, IMeetingRepository meetingRepository)
        {
            this.mediator = mediator;
            this.meetingRepository = meetingRepository;
        }
        private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)?.Value!;

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            ViewData["Title"] = "Summaries";
            var items = await mediator.Send(new GetSummariesQuery { UserId = CurrentUserId });
            return View(items);
        }

        [HttpGet]
        public async Task<IActionResult> Details(Guid id)
        {
            ViewData["Title"] = "AI Summary";
            var summary = await mediator.Send(new GetSummaryByIdQuery { SummaryId = id });
            if (summary == null) throw new NotFoundException("Summary not found");
            if (!await meetingRepository.CanUserViewMeetingAsync(summary.MeetingId, CurrentUserId))
                throw new NotFoundException("Summary not found");
            return View(summary);
        }
    }
}