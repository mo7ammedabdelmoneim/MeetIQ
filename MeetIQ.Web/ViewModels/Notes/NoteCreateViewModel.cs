using System.ComponentModel.DataAnnotations;

namespace MeetIQ.Web.ViewModels.Notes
{
    public class NoteCreateViewModel
    {
        [Required(ErrorMessage = "Title is required")]
        [MaxLength(250)]
        public string Title { get; set; } = string.Empty;

        public string Content { get; set; } = string.Empty;

        [Display(Name = "Meeting")]
        public Guid? MeetingId { get; set; }

        [Display(Name = "Calendar Event")]
        public Guid? CalendarEventId { get; set; }

        [Display(Name = "Tags")]
        [Required(ErrorMessage = "Please add at least one tag.")]
        public string TagsInput { get; set; } = string.Empty;

        public IEnumerable<SelectOption> Meetings { get; set; } = [];
        public IEnumerable<SelectOption> CalendarEvents { get; set; } = [];
        public IEnumerable<string> AllTags { get; set; } = [];
    }
}