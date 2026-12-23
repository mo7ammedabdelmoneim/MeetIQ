using System.ComponentModel.DataAnnotations;
using MeetIQ.Domain.Enums;

namespace MeetIQ.Web.ViewModels.Feedback
{
    public class UpdateFeedbackStatusViewModel
    {
        [Display(Name = "Feedback")]
        public Guid FeedbackId { get; set; }

        [Display(Name = "Status")]
        public FeedbackStatus NewStatus { get; set; }
    }
}