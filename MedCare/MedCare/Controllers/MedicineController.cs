using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization; // 👈 إضافة هذه المكتبة لتفعيل الحماية والصلاحيات
using MedCare.Data;
using MedCare.Models;

namespace MedCare.Controllers
{
    public class MedicineController : Controller
    {
        private readonly ApplicationDbContext _context;

        public MedicineController(ApplicationDbContext context)
        {
            _context = context;
        }

        // 1. عرض الكل والبحث عن دواء (متاحة للجميع: زائر، زبون، أدمن)
        public async Task<IActionResult> Index(string searchString)
        {
            ViewData["CurrentFilter"] = searchString;
            var medicines = _context.Medicines.Include(m => m.Category).AsQueryable();

            if (!string.IsNullOrEmpty(searchString))
            {
                medicines = medicines.Where(m => m.Name.Contains(searchString) || (m.Description != null && m.Description.Contains(searchString)));
            }

            return View(await medicines.ToListAsync());
        }

        // 2. تفاصيل دواء معين (متاحة للجميع: زائر، زبون، أدمن)
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var medicine = await _context.Medicines.Include(m => m.Category).FirstOrDefaultAsync(m => m.MedicineId == id);
            if (medicine == null) return NotFound();

            return View(medicine);
        }

        // 3. صفحة الإضافة - Get (فقط للـ Admin)
        [Authorize(Roles = "Admin")] // 👈 حماية
        public IActionResult Create()
        {
            ViewData["CategoryId"] = new SelectList(_context.Categories, "CategoryId", "Name");
            return View();
        }

        // حفظ الدواء المضاف - Post (فقط للـ Admin)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")] // 👈 حماية
        public async Task<IActionResult> Create([Bind("MedicineId,Name,Description,Price,Quantity,ImageUrl,Availability,CategoryId")] Medicine medicine)
        {
            if (ModelState.IsValid)
            {
                _context.Add(medicine);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewData["CategoryId"] = new SelectList(_context.Categories, "CategoryId", "Name", medicine.CategoryId);
            return View(medicine);
        }

        // 4. صفحة التعديل - Get (فقط للـ Admin)
        [Authorize(Roles = "Admin")] // 👈 حماية
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var medicine = await _context.Medicines.FindAsync(id);
            if (medicine == null) return NotFound();

            ViewData["CategoryId"] = new SelectList(_context.Categories, "CategoryId", "Name", medicine.CategoryId);
            return View(medicine);
        }

        // حفظ التعديلات - Post (فقط للـ Admin)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")] // 👈 حماية
        public async Task<IActionResult> Edit(int id, [Bind("MedicineId,Name,Description,Price,Quantity,ImageUrl,Availability,CategoryId")] Medicine medicine)
        {
            if (id != medicine.MedicineId) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(medicine);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!MedicineExists(medicine.MedicineId)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Index));
            }
            ViewData["CategoryId"] = new SelectList(_context.Categories, "CategoryId", "Name", medicine.CategoryId);
            return View(medicine);
        }

        // 5. صفحة الحذف - Get (فقط للـ Admin)
        [Authorize(Roles = "Admin")] // 👈 حماية
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var medicine = await _context.Medicines.Include(m => m.Category).FirstOrDefaultAsync(m => m.MedicineId == id);
            if (medicine == null) return NotFound();

            return View(medicine);
        }

        // تأكيد الحذف النهائي - Post (فقط للـ Admin)
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")] // 👈 حماية
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var medicine = await _context.Medicines.FindAsync(id);
            if (medicine != null)
            {
                _context.Medicines.Remove(medicine);
            }
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool MedicineExists(int id)
        {
            return _context.Medicines.Any(e => e.MedicineId == id);
        }
    }
}