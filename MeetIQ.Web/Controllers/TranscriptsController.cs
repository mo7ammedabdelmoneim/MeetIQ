using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MeetIQ.Application.Common.Exceptions;
using MeetIQ.Application.Features.Transcripts.Queries.GetTranscriptByIdQuery;
using MeetIQ.Application.Features.Transcripts.Queries.GetTranscriptsQuery;
using MeetIQ.Application.Interfaces.Repositories;

namespace MeetIQ.Web.Controllers
{
    [Authorize]
    public class TranscriptsController : Controller
    {
        private readonly IMediator mediator;
        private readonly IMeetingRepository meetingRepository;
        public TranscriptsController(IMediator mediator, IMeetingRepository meetingRepository)
        {
            this.mediator = mediator;
            this.meetingRepository = meetingRepository;
        }
        private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)?.Value!;

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            ViewData["Title"] = "Transcripts";
            var items = await mediator.Send(new GetTranscriptsQuery { UserId = CurrentUserId });
            return View(items);
        }

        [HttpGet]
        public async Task<IActionResult> Details(Guid id)
        {
            ViewData["Title"] = "Transcript";
            var transcript = await mediator.Send(new GetTranscriptByIdQuery { TranscriptId = id });
            if (transcript == null) throw new NotFoundException("Transcript not found");
            if (!await meetingRepository.CanUserViewTranscriptAsync(transcript.MeetingId, CurrentUserId))
                throw new NotFoundException("Transcript not found");
            return View(transcript);
        }
    }
}