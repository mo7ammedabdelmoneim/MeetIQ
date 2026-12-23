using System.Security.Claims;
using Hangfire;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using MeetIQ.Application.Common.Exceptions;
using MeetIQ.Application.Features.Meetings.Commands.CancelMeetingCommand;
using MeetIQ.Application.Features.Meetings.Commands.CreateMeetingCommand;
using MeetIQ.Application.Features.Meetings.Commands.EndMeetingCommand;
using MeetIQ.Application.Features.Meetings.Commands.JoinMeetingCommand;
using MeetIQ.Application.Features.Meetings.Commands.LeaveMeetingCommand;
using MeetIQ.Application.Features.Meetings.Commands.StartMeetingCommand;
using MeetIQ.Application.Features.Meetings.Queries.GetMeetingByIdQuery;
using MeetIQ.Application.Features.Meetings.Queries.GetMeetingsQuery;
using MeetIQ.Application.Interfaces.Repositories;
using MeetIQ.Application.Interfaces.Services;
using MeetIQ.Domain.Enums;
using MeetIQ.Web.Infrastructure.Jobs;
using MeetIQ.Infrastructure.Services;
using MeetIQ.Web.ViewModels.Meetings;
using MeetIQ.Application.Features.Meetings.Commands.InviteUserCommand;
using MeetIQ.Application.Features.Meetings.Commands.RespondToInvitationCommand;
using MeetIQ.Application.Features.Meetings.Commands.RevokeInvitationCommand;
using MeetIQ.Application.Features.Meetings.Queries.SearchUsersToInviteQuery;
using MeetIQ.Application.Features.Meetings.Queries.GetUserPendingInvitationsQuery;
using MeetIQ.Application.Features.Meetings.Commands.ConfirmAnalysisCommand;
using MeetIQ.Application.Features.Meetings.Commands.PreviewAnalysisCommand;
using MeetIQ.Application.Features.Meetings.DTOs;
using MeetIQ.Application.Features.Series.Queries.GetMySeriesQuery;

namespace MeetIQ.Web.Controllers
{
    [Authorize]
    public class MeetingsController : Controller
    {
        private readonly IMediator mediator;
        private readonly IRecordingService recordingService;
        private readonly IBackgroundJobClient backgroundJobClient;
        private readonly ITranscriptRepository transcriptRepository;
        private readonly IMeetingRepository meetingRepository;
        private readonly WhisperOptions whisperOptions;

        public MeetingsController(
            IMediator mediator,
            IRecordingService recordingService,
            IBackgroundJobClient backgroundJobClient,
            ITranscriptRepository transcriptRepository,
            IMeetingRepository meetingRepository,
            IOptions<WhisperOptions> whisperOptions)
        {
            this.mediator = mediator;
            this.recordingService = recordingService;
            this.backgroundJobClient = backgroundJobClient;
            this.transcriptRepository = transcriptRepository;
            this.meetingRepository = meetingRepository;
            this.whisperOptions = whisperOptions.Value;
        }

        private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)?.Value!;
        private string CurrentUserName => User.FindFirst("FullName")?.Value ?? "User";
        private string CurrentUserEmail => User.FindFirst(ClaimTypes.Email)?.Value ?? "";

        
        [HttpGet]
        public async Task<IActionResult> Index(
            MeetingStatus? status,
            string? search,
            DateTime? from,
            DateTime? to,
            int page = 1)
        {
            ViewData["Title"] = "Meetings";

            var result = await mediator.Send(new GetMeetingsQuery
            {
                UserId = CurrentUserId,
                Status = status,
                Search = search,
                From = from,
                To = to,
                Page = page
            });

            ViewBag.CurrentStatus = status;
            ViewBag.CurrentSearch = search;
            ViewBag.CurrentFrom = from?.ToString("yyyy-MM-dd");
            ViewBag.CurrentTo = to?.ToString("yyyy-MM-dd");

            return View(result);
        }


        [HttpGet]
        public async Task<IActionResult> Create(bool startNow = false, Guid? seriesId = null)
        {
            ViewData["Title"] = startNow ? "Start Meeting Now" : "New Meeting";
            var series = await mediator.Send(new GetMySeriesQuery { UserId = CurrentUserId });
            return View(new CreateMeetingViewModel
            {
                StartNow = startNow,
                SeriesId = seriesId,
                AvailableSeries = series
            });
        }


        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateMeetingViewModel model)
        {
            if (model.StartNow)
                ModelState.Remove(nameof(model.ScheduledAt));

            if (!ModelState.IsValid)
            {
                ViewData["Title"] = model.StartNow ? "Start Meeting Now" : "New Meeting";
                model.AvailableSeries = await mediator.Send(new GetMySeriesQuery { UserId = CurrentUserId });
                return View(model);
            }

            var id = await mediator.Send(new CreateMeetingCommand
            {
                Title = model.Title,
                ScheduledAt = model.StartNow ? DateTime.UtcNow : model.ScheduledAt.ToUniversalTime(),
                HostId = CurrentUserId,
                SeriesId = model.SeriesId,
                StartImmediately = model.StartNow
            });

            if (model.StartNow)
                return RedirectToAction(nameof(Room), new { id });

            TempData["Success"] = "Meeting created successfully.";
            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> StartNow(string? title = null, Guid? seriesId = null)
        {
            var resolvedTitle = string.IsNullOrWhiteSpace(title)
                ? $"Instant Meeting — {DateTime.Now:MMM d, h:mm tt}"
                : title.Trim();

            var id = await mediator.Send(new CreateMeetingCommand
            {
                Title = resolvedTitle,
                ScheduledAt = DateTime.UtcNow,
                HostId = CurrentUserId,
                SeriesId = seriesId,
                StartImmediately = true
            });

            return RedirectToAction(nameof(Room), new { id });
        }


        [HttpGet]
        public async Task<IActionResult> Details(Guid id)
        {
            ViewData["Title"] = "Meeting Details";

            var meeting = await mediator.Send(new GetMeetingByIdQuery
            {
                MeetingId = id,
                UserId = CurrentUserId
            });
            if (meeting == null)
            {
                if (await meetingRepository.CanUserViewMeetingAsync(id, CurrentUserId, includePendingInvitation: true))
                {
                    TempData["Info"] = "Respond to the invitation to see the meeting details.";
                    return RedirectToAction(nameof(MyInvitations));
                }
                throw new NotFoundException("Meeting not found");
            }

            ViewBag.IsHost = meeting.HostId == CurrentUserId;
            ViewBag.CurrentUid = CurrentUserId;

            return View(meeting);
        }


        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Start(Guid meetingId, bool forceStartEarly = false)
        {
            try
            {
                await mediator.Send(new StartMeetingCommand
                {
                    MeetingId = meetingId,
                    UserId = CurrentUserId,
                    ForceStartEarly = forceStartEarly
                });

                return RedirectToAction(nameof(Room), new { id = meetingId });
            }
            catch (NotFoundException ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex) when (ex is BadRequestException or UnauthorizedException)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Details), new { id = meetingId });
            }
        }


        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(Guid meetingId)
        {
            await mediator.Send(new CancelMeetingCommand
            {
                MeetingId = meetingId,
                UserId = CurrentUserId
            });

            TempData["Success"] = "Meeting cancelled.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(500 * 1024 * 1024)]          // 500 MB max
        [RequestFormLimits(MultipartBodyLengthLimit = 500 * 1024 * 1024)]
        public async Task<IActionResult> UploadRecording( IFormFile audio, Guid meetingId, CancellationToken ct)
        {
            if (audio == null || audio.Length == 0)
                return BadRequest("No audio file received.");

            var meeting = await mediator.Send(new GetMeetingByIdQuery { MeetingId = meetingId }, ct);
            if (meeting == null)
                return NotFound();

            // Only host can upload
            if (meeting.HostId != CurrentUserId)
                return Forbid();

            await recordingService.SaveAsync(meetingId, audio, ct);

            return Ok(new { message = "Recording saved." });
        }


        [HttpGet]
        public async Task<IActionResult> SearchUsers(string term, Guid meetingId)
        {
            if (string.IsNullOrWhiteSpace(term) || term.Length < 2)
                return Json(new List<object>());

            var results = await mediator.Send(new SearchUsersToInviteQuery
            {
                Term = term,
                MeetingId = meetingId,
                HostId = CurrentUserId,
                Limit = 6
            });

            return Json(results);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Invite(Guid meetingId, string invitedUserId)
        {
            await mediator.Send(new InviteUserCommand
            {
                MeetingId = meetingId,
                InvitedUserId = invitedUserId,
                InvitedByUserId = CurrentUserId
            });

            TempData["Success"] = "User invited successfully.";
            return RedirectToAction(nameof(Details), new { id = meetingId });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> RevokeInvitation(Guid invitationId, Guid meetingId)
        {
            await mediator.Send(new RevokeInvitationCommand
            {
                InvitationId = invitationId,
                HostId = CurrentUserId
            });

            TempData["Success"] = "Invitation revoked.";
            return RedirectToAction(nameof(Details), new { id = meetingId });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Respond(Guid invitationId, InvitationStatus response, Guid meetingId)
        {
            await mediator.Send(new RespondToInvitationCommand
            {
                InvitationId = invitationId,
                UserId = CurrentUserId,
                Response = response
            });

            TempData["Success"] = response == InvitationStatus.Accepted
                ? "Invitation accepted! You can now join the meeting."
                : "Invitation declined.";

            return response == InvitationStatus.Accepted
                ? RedirectToAction(nameof(Details), new { id = meetingId })
                : RedirectToAction(nameof(MyInvitations));
        }

        [HttpGet]
        public async Task<IActionResult> MyInvitations()
        {
            ViewData["Title"] = "My Invitations";

            var invitations = await mediator.Send(
                new GetUserPendingInvitationsQuery
                {
                    UserId = CurrentUserId
                });

            return View(invitations);
        }


        [HttpGet]
        public async Task<IActionResult> Room(Guid id)
        {
            var meeting = await mediator.Send(new GetMeetingByIdQuery { MeetingId = id });
            if (meeting == null) throw new NotFoundException("Meeting not found");

            if (meeting.Status != MeetingStatus.InProgress)
            {
                TempData["Warning"] = meeting.Status switch
                {
                    MeetingStatus.Scheduled => "This meeting hasn't started yet.",
                    MeetingStatus.Ended => "This meeting has already ended.",
                    MeetingStatus.Cancelled => "This meeting has been cancelled.",
                    _ => "This meeting is not currently in progress."
                };
                return RedirectToAction(nameof(Details), new { id });
            }

            try
            {
                await mediator.Send(new JoinMeetingCommand
                {
                    MeetingId = id,
                    UserId = CurrentUserId
                });
            }
            catch (BadRequestException ex)
            {
                TempData["Warning"] = ex.Message;
                return RedirectToAction(nameof(Details), new { id });
            }

            ViewData["Title"] = meeting.Title;
            ViewBag.IsHost = meeting.HostId == CurrentUserId;
            ViewBag.UserName = CurrentUserName;
            ViewBag.UserEmail = CurrentUserEmail;

            return View(meeting);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> JoinByLink(string? link)
        {
            if (!TryParseMeetingId(link, out var meetingId))
            {
                TempData["Error"] = "Invalid meeting link";
                return RedirectToAction(nameof(Index));
            }

            var meeting = await mediator.Send(new GetMeetingByIdQuery { MeetingId = meetingId });
            if (meeting == null)
            {
                TempData["Error"] = "Meeting not found";
                return RedirectToAction(nameof(Index));
            }

            return RedirectToAction(nameof(Room), new { id = meetingId });
        }

        private static bool TryParseMeetingId(string? rawInput, out Guid meetingId)
        {
            meetingId = Guid.Empty;
            if (string.IsNullOrWhiteSpace(rawInput))
                return false;

            var trimmed = rawInput.Trim();
            if (Guid.TryParse(trimmed, out meetingId))
                return true;

            var path = Uri.TryCreate(trimmed, UriKind.Absolute, out var uri)
                ? uri.AbsolutePath
                : trimmed.Split(['?', '#'], 2)[0];

            var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
            for (var i = 0; i <= segments.Length - 3; i++)
            {
                if (segments[i].Equals("Meetings", StringComparison.OrdinalIgnoreCase)
                    && (segments[i + 1].Equals("Room", StringComparison.OrdinalIgnoreCase)
                        || segments[i + 1].Equals("Details", StringComparison.OrdinalIgnoreCase))
                    && Guid.TryParse(segments[i + 2], out meetingId))
                {
                    return true;
                }
            }

            return false;
        }



        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Leave(Guid meetingId)
        {
            await mediator.Send(new LeaveMeetingCommand
            {
                MeetingId = meetingId,
                UserId = CurrentUserId
            });

            return RedirectToAction(nameof(Details), new { id = meetingId });
        }


        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> End(Guid meetingId)
        {
            await mediator.Send(new EndMeetingCommand
            {
                MeetingId = meetingId,
                UserId = CurrentUserId
            });

            TempData["Success"] = "Meeting ended.";
            return RedirectToAction(nameof(Details), new { id = meetingId });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Transcribe(Guid meetingId)
        {
            var meeting = await mediator.Send(new GetMeetingByIdQuery { MeetingId = meetingId });
            if (meeting == null) throw new NotFoundException("Meeting not found");

            // Host only
            if (meeting.HostId != CurrentUserId)
                throw new UnauthorizedException("Only the host can start transcription.");

            var transcript = await transcriptRepository.GetAsync(t => t.MeetingId == meetingId);
            if (transcript == null || string.IsNullOrEmpty(transcript.AudioFilePath))
            {
                TempData["Error"] = "No recording found for this meeting.";
                return RedirectToAction(nameof(Details), new { id = meetingId });
            }

            if (transcript.Status == Domain.Enums.TranscriptStatus.Transcribing)
            {
                var staleAfter = TimeSpan.FromSeconds(whisperOptions.TimeoutSeconds) + TimeSpan.FromMinutes(2);
                if (transcript.UpdatedAt.HasValue && DateTime.UtcNow - transcript.UpdatedAt.Value < staleAfter)
                {
                    TempData["Error"] = "Transcription is already in progress.";
                    return RedirectToAction(nameof(Details), new { id = meetingId });
                }
            }

            transcript.Status = Domain.Enums.TranscriptStatus.Transcribing;
            transcript.UpdatedAt = DateTime.UtcNow;
            await transcriptRepository.SaveChangesAsync();

            backgroundJobClient.Enqueue<TranscribeMeetingJob>(
                job => job.RunAsync(meetingId, CurrentUserId));

            TempData["Success"] = "Transcription started. You will receive a notification when it finishes.";
            return RedirectToAction(nameof(Details), new { id = meetingId });
        }

        [HttpGet("Meetings/TranscriptStatus/{meetingId:guid}")]
        public async Task<IActionResult> TranscriptStatus(Guid meetingId)
        {
            if (!await meetingRepository.CanUserViewTranscriptAsync(meetingId, CurrentUserId))
                return NotFound();

            var meeting = await mediator.Send(new GetMeetingByIdQuery { MeetingId = meetingId });
            if (meeting == null) return NotFound();

            var transcript = await transcriptRepository.GetAsync(t => t.MeetingId == meetingId);
            var status = transcript?.Status.ToString() ?? meeting.TranscriptStatus?.ToString() ?? "None";
            var hasText = !string.IsNullOrWhiteSpace(transcript?.Text);

            return Json(new { status, hasText });
        }


        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> PreviewAnalysis(Guid meetingId)
        {
            var result = await mediator.Send(new PreviewAnalysisCommand
            {
                MeetingId = meetingId,
                RequestedByUserId = CurrentUserId
            });

            if (!result.Success)
                return Json(new { success = false, error = result.Error });

            return Json(new { success = true, preview = result.Preview });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmAnalysis([FromBody] ConfirmAnalysisRequest body)
        {
            var result = await mediator.Send(new ConfirmAnalysisCommand
            {
                MeetingId = body.MeetingId,
                RequestedByUserId = CurrentUserId,
                Summary = body.Summary,
                KeyInsights = body.KeyInsights,
                KeyDecisions = body.KeyDecisions,
                ApprovedTasks = body.ApprovedTasks,
                ApprovedNotes = body.ApprovedNotes,
            });

            return Json(new { success = result.Success, error = result.Error });
        }

        public class ConfirmAnalysisRequest
        {
            public Guid MeetingId { get; set; }
            public string Summary { get; set; } = string.Empty;
            public string KeyInsights { get; set; } = string.Empty;
            public List<string> KeyDecisions { get; set; } = [];
            public List<PreviewTaskDto> ApprovedTasks { get; set; } = [];
            public List<PreviewNoteDto> ApprovedNotes { get; set; } = [];
        }
    }
}