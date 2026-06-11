using Microsoft.AspNetCore.Identity;

namespace login.Model
{
    public class ApplicationUser: IdentityUser
    {
        public string FullName { get; set; }
    }
}
