using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ReShareBlazorApp.Api.Date
{
    public class User : IdentityUser<int>
    {
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public bool IsActive { get; set; } = true;
        public bool IsDeleted { get; set; } = false;
        [MaxLength(60)]
        public string? City { get; set; }
        [MaxLength(300)]
        public string? Bio { get; set; }
        // Tylko nazwa pliku w folderze Avatars (np. "5-abc123.jpg").
        [MaxLength(200)]
        public string? AvatarPath { get; set; }

        // Ostrzeżenie dla użytkownika - osobna kolumna (wcześniej błędnie współdzieliło PhoneNumber).
        [MaxLength(1000)]
        public string? WarningMessage { get; set; }
    }
}
