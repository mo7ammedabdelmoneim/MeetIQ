using System.ComponentModel.DataAnnotations;

namespace MeetIQ.Web.ViewModels.Series
{
    public class CreateSeriesViewModel
    {
        [Required(ErrorMessage = "Series name is required")]
        [MaxLength(100, ErrorMessage = "Series name cannot exceed 100 characters")]
        [Display(Name = "Series Name")]
        public string Name { get; set; } = string.Empty;
    }
}
