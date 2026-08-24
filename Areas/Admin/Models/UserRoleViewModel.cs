using System.Collections.Generic;

namespace BookStoreWeb.Areas.Admin.Models
{
    public class UserRoleViewModel
    {
        public string UserId { get; set; } = string.Empty;
        public string? UserName { get; set; }
        public List<string> RoleNames { get; set; } = new List<string>();
    }

    public class EditUserRoleModel
    {
        public string UserId { get; set; } = string.Empty;
        public string? UserName { get; set; }
        public string? SelectedRole { get; set; }
        public List<string> Roles { get; set; } = new List<string>();
    }
}