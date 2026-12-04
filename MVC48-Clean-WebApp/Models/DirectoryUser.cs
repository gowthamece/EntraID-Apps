using System;

namespace MVC48.Clean.WebApp.Models
{
    public class DirectoryUser
    {
        public string Id { get; set; }
        public string DisplayName { get; set; }
        public string UserPrincipalName { get; set; }
        public string Mail { get; set; }
        public string JobTitle { get; set; }
        public string Department { get; set; }
        public bool? AccountEnabled { get; set; }
    }

    public class DirectoryUsersResult
    {
        public DirectoryUser[] Users { get; set; } = new DirectoryUser[0];
        public string ErrorMessage { get; set; }
        public string TokenTenantId { get; set; }
        public int ReturnedUserCount { get; set; }
    }
}
