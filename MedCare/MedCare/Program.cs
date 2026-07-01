using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MedCare
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // 1. ربط قاعدة البيانات
            builder.Services.AddDbContext<MedCare.Data.ApplicationDbContext>(options =>
                options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

            // 2. إعدادات الـ Identity لحماية الحسابات
            builder.Services.AddIdentity<IdentityUser, IdentityRole>(options => {
                options.Password.RequireDigit = false;
                options.Password.RequiredLength = 4;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireLowercase = false;
            })
            .AddEntityFrameworkStores<MedCare.Data.ApplicationDbContext>()
            .AddDefaultTokenProviders();

            // 3. إعداد مسار إعادة التوجيه في حال عدم تسجيل الدخول
            builder.Services.ConfigureApplicationCookie(options => {
                options.LoginPath = "/Account/Login";
            });

            // Add services to the container.
            builder.Services.AddControllersWithViews();

            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseStaticFiles();

            app.UseRouting();

            // 4. تفعيل التحقق من الهوية والصلاحيات فوق الـ Route مباشرة
            app.UseAuthentication(); // تفعيل التحقق من الهوية
            app.UseAuthorization();  // تفعيل الصلاحيات

            // 5. تعديل التوجيه ليفتح على الصفحة الترحيبية (Home/Index) أولاً
            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}");

            // 6. كود ذكي لإضافة تصنيفات تلقائية + إنشاء حساب الـ Admin والأدوار
            using (var scope = app.Services.CreateScope())
            {
                var services = scope.ServiceProvider;
                var context = services.GetRequiredService<MedCare.Data.ApplicationDbContext>();
                var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
                var userManager = services.GetRequiredService<UserManager<IdentityUser>>();

                // التأكد من عمل قاعدة البيانات
                context.Database.EnsureCreated();

                // أ) إذا كان جدول التصنيفات فارغاً، أضف تصنيفات افتراضية
                if (!context.Categories.Any())
                {
                    context.Categories.AddRange(
                        new MedCare.Models.Category { Name = "Antibiotics", Description = "المضادات الحيوية" },
                        new MedCare.Models.Category { Name = "Vitamins", Description = "الفيتامينات والمكملات الغذائية" },
                        new MedCare.Models.Category { Name = "Painkillers", Description = "مسكنات الألم" }
                    );
                    context.SaveChanges();
                }

                // ب) إنشاء الأدوار وحساب الأدمن تلقائياً (Task.Run لضمان التوافق مع دالة Main)
                Task.Run(async () =>
                {
                    // إنشاء الأدوار إذا لم تكن موجودة
                    if (!await roleManager.RoleExistsAsync("Admin")) await roleManager.CreateAsync(new IdentityRole("Admin"));
                    if (!await roleManager.RoleExistsAsync("User")) await roleManager.CreateAsync(new IdentityRole("User"));

                    // إنشاء حساب أدمن افتراضي
                    var adminEmail = "admin@medcare.com";
                    var adminUser = await userManager.FindByEmailAsync(adminEmail);
                    if (adminUser == null)
                    {
                        var newAdmin = new IdentityUser { UserName = adminEmail, Email = adminEmail, EmailConfirmed = true };
                        var result = await userManager.CreateAsync(newAdmin, "Admin123");
                        if (result.Succeeded)
                        {
                            await userManager.AddToRoleAsync(newAdmin, "Admin");
                        }
                    }
                }).GetAwaiter().GetResult();
            }

            app.Run();
        }
    }
}
