using System;
using System.ComponentModel.DataAnnotations;

namespace MedCare.Models
{
    public class ContactMessage
    {
        [Key]
        public int MessageId { get; set; }
        public int? UserId { get; set; }
        [Required]
        public string Subject { get; set; } = string.Empty;
        [Required]
        public string Message { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public bool IsRead { get; set; } = false;
    }
}
