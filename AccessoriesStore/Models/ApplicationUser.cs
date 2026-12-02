using Microsoft.AspNetCore.Identity;

namespace AccessoriesStore.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string FullName { get; set; }
    }
}

