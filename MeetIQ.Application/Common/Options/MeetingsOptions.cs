namespace MeetIQ.Application.Common.Options
{
    public class MeetingsOptions
    {
        public const string SectionName = "Meetings";
        public const int DefaultEarlyStartWindowMinutes = 15;

        public int EarlyStartWindowMinutes { get; set; } = DefaultEarlyStartWindowMinutes;

        public TimeSpan EarlyStartWindow => TimeSpan.FromMinutes(Math.Max(0, EarlyStartWindowMinutes));

        public DateTime GetWindowStartUtc(DateTime scheduledAtUtc)
        {
            return DateTime.SpecifyKind(scheduledAtUtc, DateTimeKind.Utc) - EarlyStartWindow;
        }
    }
}
