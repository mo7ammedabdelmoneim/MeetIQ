using System.ComponentModel.DataAnnotations;
using MeetIQ.Application.Features.Series.DTOs;

namespace MeetIQ.Web.ViewModels.Meetings
{
    public class CreateMeetingViewModel
    {
        [Required(ErrorMessage = "Title is required")]
        [MinLength(3), MaxLength(200)]
        [Display(Name = "Meeting Title")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Scheduled date is required")]
        [Display(Name = "Scheduled At")]
        public DateTime ScheduledAt { get; set; } = DateTime.Now.AddHours(1);

        [Display(Name = "Series")]
        public Guid? SeriesId { get; set; }

        [Display(Name = "Start Now")]
        public bool StartNow { get; set; } = false;

        public List<SeriesListItemDto> AvailableSeries { get; set; } = new();
    }
}
