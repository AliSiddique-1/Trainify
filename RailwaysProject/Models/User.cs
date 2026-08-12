using System.ComponentModel.DataAnnotations;

namespace RailwaysProject.Models
{
    public class User
    {
        [Key]
        public int UserId { get; set; }

        [Required]
        public string Name { get; set; }=string.Empty;

        [Required]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string Password { get; set; } = string.Empty;

        [Required]
        public string Role { get; set; } = "Passenger";

        public bool IsActive { get; set; }=true;

        public int FailedLogin {  get; set; }
        public DateTime ? LockEnd {  get; set; }
    }
}
