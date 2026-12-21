using MediatR;
using MeetIQ.Application.Features.Calendar.DTOs;
using MeetIQ.Application.Features.Meetings.DTOs;
using MeetIQ.Application.Interfaces.Repositories;
using MeetIQ.Domain.Enums;

namespace MeetIQ.Application.Features.Calendar.Queries.GetCalendarEventsQuery
{
    public class GetCalendarEventsQueryHandler
        : IRequestHandler<GetCalendarEventsQuery, IReadOnlyList<CalendarEventDto>>
    {
        public const int MeetingBlockDurationMinutes = 60;
        private const string ScheduledMeetingColor = "#8B5CF6";
        private const string InProgressMeetingColor = "#10B981";

        private readonly ICalendarEventRepository _repo;
        private readonly IMeetingRepository _meetingRepo;

        public GetCalendarEventsQueryHandler(
            ICalendarEventRepository repo,
            IMeetingRepository meetingRepo)
        {
            _repo = repo;
            _meetingRepo = meetingRepo;
        }

        public async Task<IReadOnlyList<CalendarEventDto>> Handle(
            GetCalendarEventsQuery request,
            CancellationToken cancellationToken)
        {
            var personalEvents = await _repo.GetEventsAsync(request);

            var rangeStartUtc = request.RangeFrom.Kind == DateTimeKind.Utc
                ? request.RangeFrom
                : request.RangeFrom.ToUniversalTime();
            var rangeEndUtc = request.RangeTo.Kind == DateTimeKind.Utc
                ? request.RangeTo
                : request.RangeTo.ToUniversalTime();

            var meetings = await _meetingRepo.GetCalendarMeetingsAsync(
                request.UserId,
                rangeStartUtc,
                rangeEndUtc,
                MeetingBlockDurationMinutes,
                cancellationToken);

            var meetingsById = meetings.ToDictionary(m => m.Id);

            var filteredPersonal = personalEvents
                .Where(ev => !IsMeetingMirror(ev, meetingsById));

            var meetingEvents = meetings.Select(m =>
            {
                var startUtc = DateTime.SpecifyKind(m.ScheduledAt, DateTimeKind.Utc);
                return new CalendarEventDto
                {
                    Id = m.Id,
                    Title = m.Title,
                    StartTime = startUtc,
                    EndTime = startUtc.AddMinutes(MeetingBlockDurationMinutes),
                    Color = m.Status == MeetingStatus.InProgress
                        ? InProgressMeetingColor
                        : ScheduledMeetingColor,
                    MeetingId = m.Id,
                    MeetingTitle = m.Title,
                    OwnerId = m.HostId,
                    Kind = "meeting",
                    ReadOnly = true,
                    Status = m.Status.ToString(),
                    SeriesName = m.SeriesName
                };
            });

            return filteredPersonal
                .Concat(meetingEvents)
                .OrderBy(e => e.StartTime)
                .ToList()
                .AsReadOnly();
        }

        private static bool IsMeetingMirror(
            CalendarEventDto ev,
            IReadOnlyDictionary<Guid, CalendarMeetingDto> meetingsById)
        {
            if (!ev.MeetingId.HasValue || !meetingsById.TryGetValue(ev.MeetingId.Value, out var meeting))
                return false;

            if (!string.Equals(ev.Title, meeting.Title, StringComparison.Ordinal))
                return false;

            var meetingStartUtc = DateTime.SpecifyKind(meeting.ScheduledAt, DateTimeKind.Utc);
            var meetingStartLocal = meetingStartUtc.ToLocalTime();

            return ev.StartTime == meetingStartUtc || ev.StartTime == meetingStartLocal;
        }
    }
}