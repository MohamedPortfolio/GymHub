using GymHub.Repositories;

namespace GymHub.Utilities
{
    // الحصول على كود جديد كل فترة (10 دقائق) بدلاً من الانتظار ساعة كاملة
    // يحذف أكواد الـ OTP المنتهية أو المستخدمة حتى لا تتضخم قاعدة البيانات
    public class OtpCleanupService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;

        public OtpCleanupService(IServiceScopeFactory scopeFactory)
        {
            _scopeFactory = scopeFactory;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(TimeSpan.FromMinutes(10));
            try
            {
                while (await timer.WaitForNextTickAsync(stoppingToken))
                {
                    try
                    {
                        using var scope = _scopeFactory.CreateScope();
                        var logger = scope.ServiceProvider.GetRequiredService<ILogger<OtpCleanupService>>();
                        var otpRepo = scope.ServiceProvider.GetRequiredService<IRepository<ApplicationUserOtp>>();

                        // حذف كل الأكواد المنتهية أو التي تم إبطالها
                        var expiredOtps = await otpRepo.GetListAsync(o =>
                            !o.IsValid || o.ValidTo <= DateTime.UtcNow);

                        if (expiredOtps.Any())
                        {
                            otpRepo.RemoveRange(expiredOtps);
                            await otpRepo.CommitAsync();
                            logger.LogInformation("Removed {Count} expired or used OTP records.", expiredOtps.Count());
                        }
                    }
                    catch (Exception ex)
                    {
                        using var scope = _scopeFactory.CreateScope();
                        var logger = scope.ServiceProvider.GetRequiredService<ILogger<OtpCleanupService>>();
                        logger.LogError(ex, "Failed to clean up expired OTP records.");
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // إيقاف الخدمة بشكل طبيعي عند إغلاق التطبيق
            }
        }
    }
}
