using System.ComponentModel.DataAnnotations;

namespace MeetIQ.Web.ViewModels.Admin.Users
{
    public class ChangeUserRoleViewModel
    {
        [Display(Name = "User")]
        public string UserId { get; set; } = string.Empty;

        [Display(Name = "Role")]
        [Required(ErrorMessage = "Role is required.")]
        public string NewRole { get; set; } = string.Empty;
    }
}