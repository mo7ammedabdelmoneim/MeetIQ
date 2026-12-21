namespace MeetIQ.Application.Common.Constants
{
    public static class LiveTopics
    {
        public const string SeriesIndex = "series-index";
        public const string Meetings = "meetings";
        public const string Tasks = "tasks";
        public const string Invitations = "invitations";

        public static string Series(Guid seriesId) => $"series:{seriesId}";
        public static string Meeting(Guid meetingId) => $"meeting:{meetingId}";
        public static string Task(Guid taskId) => $"task:{taskId}";
    }
}
