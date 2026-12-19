using MeetIQ.Application.Features.Series.DTOs;

namespace MeetIQ.Web.ViewModels.Series
{
    public class SeriesIndexViewModel
    {
        public List<SeriesListItemDto> MySeries { get; set; } = new();
        public List<SeriesInvitationDto> PendingInvitations { get; set; } = new();
    }
}
