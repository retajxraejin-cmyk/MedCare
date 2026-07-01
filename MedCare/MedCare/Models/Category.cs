using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace MedCare.Models
{
    public class Category
    {
        [Key]
        public int CategoryId { get; set; }
        [Required, StringLength(100)]
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public ICollection<Medicine>? Medicines { get; set; }
    }
}