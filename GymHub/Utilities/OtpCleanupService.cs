using GymHub.Repositories;

namespace GymHub.Utilities
{
    // المنتهية بعد 1 ساعةOTPهذا الكلاس وظيفته يحذف اكواد 
    // في كتابة الكود Ai تم استخدلم الـ   
    public class OtpCleanupService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;

        public OtpCleanupService(IServiceScopeFactory scopeFactory)
        {
            _scopeFactory = scopeFactory;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                // ينتظر ساعة (تقدر تخليها 10 دقائق مثلاً أثناء التجربة)
                await Task.Delay(TimeSpan.FromHours(1), stoppingToken);

                using var scope = _scopeFactory.CreateScope();
                var otpRepo = scope.ServiceProvider.GetRequiredService<IRepository<ApplicationUserOtp>>();

                // جلب كل الـ OTPs المنتهية أو اللي اتستخدمت بالفعل
                var expiredOtps = await otpRepo.GetListAsync(o =>
                    !o.IsValid || o.ValidTo <= DateTime.UtcNow);

                if (expiredOtps.Any())
                {
                    otpRepo.RemoveRange(expiredOtps);
                    await otpRepo.CommitAsync();
                }
            }
        }
    }
}
