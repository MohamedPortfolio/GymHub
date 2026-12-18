using GymHub.Data;
using GymHub.Repositories;
using GymHub.Utilities.DbSeeding;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.EntityFrameworkCore;
namespace GymHub
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            builder.Services.AddControllersWithViews();
            //Data
            var connectionString =
            builder.Configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string"
            + "'DefaultConnection' not found.");

            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(connectionString));
            //__________________________________________________________________
            // Life time
            // AddTransient, AddScoped, AddSingleton
            //Utilities
            builder.Services.AddScoped<IDbInitializer, DbInitializer>();
            //CRUD
            builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
            //EmailSender
            builder.Services.AddTransient<IEmailSender, EmailSender>();
            //CSRF Security
            //Cookies حماية فورمات البوست من هجوم الطلبات على 
            builder.Services.AddControllersWithViews(options =>
            {
                options.Filters.Add(new Microsoft.AspNetCore.Mvc.AutoValidateAntiforgeryTokenAttribute());
            });
            //المنتهية بعد 1 ساعةOTP  وظيفته حذف اكواد 
            builder.Services.AddHostedService<OtpCleanupService>();
            //Identity
            builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
            {
                //Password
                options.Password.RequiredLength = 6; // تحديد الحد الأدنى لطول كلمة المرور بـ 6 أحرف
                options.Password.RequireDigit = true; // اشتراط وجود رقم واحد على الأقل
                options.Password.RequireLowercase = true; // اشتراط وجود حرف صغير واحد على الأقل
                options.Password.RequireUppercase = true; // اشتراط وجود حرف كبير واحد على الأقل
                options.Password.RequireNonAlphanumeric = true; // اشتراط وجود رمز خاص واحد على الأقل
                //Email
                options.User.RequireUniqueEmail = true; // منع تسجيل أكثر من مستخدم بنفس البريد الإلكتروني
                options.SignIn.RequireConfirmedEmail = true; // اشتراط تأكيد البريد الإلكتروني قبل السماح بتسجيل الدخول
                //Lock 
                options.Lockout.MaxFailedAccessAttempts = 6; // تحديد عدد محاولات تسجيل الدخول الفاشلة قبل قفل الحساب
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(1); // تحديد مدة قفل الحساب بدقيقة واحدة
                options.Lockout.AllowedForNewUsers = true; // تفعيل نظام قفل الحساب للمستخدمين الجدد
            })
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();
            // 3. تحديد مسارات صفحة الدخول وصفحة منع الوصول
            builder.Services.ConfigureApplicationCookie(options =>
            {
                options.LoginPath = "/Identity/Account/Login";
                options.LogoutPath = "/Identity/Account/Logout";
                options.AccessDeniedPath = "/Identity/Account/AccessDenied";
            });
            //_____________________________________________________________________________________________

            var app = builder.Build();
            //________________________________________DbInitializer________________________________________
            using (var scope = app.Services.CreateScope())
            {
                var dbInitializer = scope.ServiceProvider.GetRequiredService<IDbInitializer>();
                await dbInitializer.InitializeAsync();
            }
            //_____________________________________________________________________________________________
            // Configure the HTTP request pipeline.
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseRouting();
            app.UseAuthentication();
            app.UseAuthorization();

            app.MapStaticAssets();
            app.MapControllerRoute(
    name: "default",
    pattern: "{area=Identity}/{controller=Account}/{action=Login}/{id?}")
    .WithStaticAssets();

            app.Run();
        }
    }
}
