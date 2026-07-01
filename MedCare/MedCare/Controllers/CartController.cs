using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MedCare.Data;
using MedCare.Models;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace MedCare.Controllers
{
    [Authorize]
    public class CartController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CartController(ApplicationDbContext context)
        {
            _context = context;
        }

        // 1. عرض محتويات السلة
        // 1. عرض محتويات السلة لقراءة البيانات مباشرة من الجدول
        public async Task<IActionResult> Index()
        {
            // جلب المنتجات مباشرة من جدول الـ CartItems مع تفاصيل العلاج المرتبط بها
            var items = await _context.CartItems
                .Include(ci => ci.Medicine)
                .ToListAsync(); // 👈 القراءة المباشرة تضمن ظهور العناصر حتى لو كان الربط مع السلة معلقاً

            if (items == null)
            {
                items = new List<CartItem>();
            }

            return View(items);
        }

        // 2. إضافة دواء إلى السلة
        [HttpPost]
        public async Task<IActionResult> AddToCart(int medicineId, int quantity = 1)
        {
            var medicine = await _context.Medicines.FindAsync(medicineId);
            if (medicine == null) return RedirectToAction("Index", "Medicine");

            // جلب السلة الأولى أو إنشاؤها إن لم توجد
            var cart = await _context.ShoppingCarts.FirstOrDefaultAsync();
            if (cart == null)
            {
                cart = new ShoppingCart { CreatedAt = DateTime.Now };
                _context.ShoppingCarts.Add(cart);
                await _context.SaveChangesAsync();
            }

            // التحقق إذا كان الدواء مضافاً مسبقاً
            var cartItem = await _context.CartItems
                .FirstOrDefaultAsync(ci => ci.CartId == cart.CartId && ci.MedicineId == medicineId);

            if (cartItem != null)
            {
                cartItem.Quantity += quantity;
            }
            else
            {
                cartItem = new CartItem
                {
                    CartId = cart.CartId,
                    MedicineId = medicineId,
                    Quantity = quantity
                };
                _context.CartItems.Add(cartItem);
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = "تم إضافة الدواء إلى سلة التسوق بنجاح!";
            return RedirectToAction("Index");
        }

        // 3. إتمام الطلب الشراء
        [HttpPost]
        public async Task<IActionResult> Checkout()
        {
            var cart = await _context.ShoppingCarts.Include(c => c.CartItems).ThenInclude(ci => ci.Medicine).FirstOrDefaultAsync();
            if (cart == null || !cart.CartItems.Any()) return RedirectToAction("Index");

            decimal total = cart.CartItems.Sum(item => (item.Medicine?.Price ?? 0) * item.Quantity);

            var order = new Order
            {
                OrderDate = DateTime.Now,
                Status = "Completed",
                TotalPrice = total
            };

            _context.Orders.Add(order);
            _context.CartItems.RemoveRange(cart.CartItems);
            await _context.SaveChangesAsync();

            return View("OrderSuccess", order);
        }
        // أكشن لزيادة أو نقصان الكمية من داخل السلة
        [HttpPost]
        public async Task<IActionResult> UpdateQuantity(int medicineId, string operation)
        {
            var cartItem = await _context.CartItems.FirstOrDefaultAsync(ci => ci.MedicineId == medicineId);

            if (cartItem != null)
            {
                if (operation == "increase")
                {
                    cartItem.Quantity += 1;
                }
                else if (operation == "decrease")
                {
                    cartItem.Quantity -= 1;
                    // إذا وصلت الكمية إلى صفر، يتم حذف العنصر تلقائياً من السلة
                    if (cartItem.Quantity <= 0)
                    {
                        _context.CartItems.Remove(cartItem);
                    }
                }
                await _context.SaveChangesAsync();
            }

            return RedirectToAction("Index");
        }

        // أكشن لحذف العنصر مباشرة عند الضغط على علامة ❌
        [HttpPost]
        public async Task<IActionResult> RemoveFromCart(int medicineId)
        {
            var cartItem = await _context.CartItems.FirstOrDefaultAsync(ci => ci.MedicineId == medicineId);
            if (cartItem != null)
            {
                _context.CartItems.Remove(cartItem);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction("Index");
        }
    }
}