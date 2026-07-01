using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MedCare.Models
{
    public class ShoppingCart
    {
        [Key]
        public int CartId { get; set; }
        public int UserId { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public ICollection<CartItem>? CartItems { get; set; }
    }

    public class CartItem
    {
        [Key]
        public int CartItemId { get; set; }
        public int CartId { get; set; }
        public int MedicineId { get; set; }
        public int Quantity { get; set; }
        [ForeignKey("MedicineId")]
        public virtual Medicine? Medicine { get; set; }
    }
}