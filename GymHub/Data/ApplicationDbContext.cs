using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
namespace GymHub.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        //Dependency Injection و Program.cs.إجباري لما نبدأ نشتغل بالـ
        //Program.cs & appsettings.json  بوابة استلام الإعدادات" من بره الكلاس من 
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }
        public DbSet<Gym> Gyms { get; set; }
        public DbSet<GymPhone> GymPhones { get; set; }
        public DbSet<GymAddress> GymAddresses { get; set; }
        public DbSet<GymSocialMedia> GymSocialMedias { get; set; }
        public DbSet<GymSubImage> GymSubImages { get; set; }
        public DbSet<Section> Sections { get; set; }
        public DbSet<Package> Packages { get; set; }
        public DbSet<Subscription> Subscriptions { get; set; }
        public DbSet<Coach> Coaches { get; set; }
        public DbSet<CoachSubscription> CoachSubscriptions { get; set; }
        public DbSet<Customer> Customers { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<Brand> Brands { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<ProductColor> ProductColors { get; set; }
        public DbSet<ProductSize> ProductSizes { get; set; }
        public DbSet<ProductSubImage> ProductSubImages { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderProduct> OrderProducts { get; set; }
        public DbSet<Cart> Carts { get; set; }
        public DbSet<CartProduct> CartProducts { get; set; }
        public DbSet<CartCoach> CartCoaches { get; set; }
        public DbSet<Review> Reviews { get; set; }
        public DbSet<ApplicationUserOtp> ApplicationUserOtps { get; set; }

        //SQL Server حل تعارض الحذف في 
        // (Cascade Delete)  بيرفض لو جدول واحد يوصله أكتر من مسار حذف تلقائي SQL Server
        //مثال: حذف جيم يحاول يحذف برودكت واوردر والاتنين بيحالوا يحذفوا اوردر برودكت في نفس الوقت
        // Restrict الحل: تقييد الحذف التلقائي من خلال 
        //Multiple Cascade Paths بسبب خطأ SQL Serverهيفشل في Update-Database من غيره أمر 
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Order
            modelBuilder.Entity<Order>()
                .HasOne(o => o.Gym).WithMany(g => g.Orders).HasForeignKey(o => o.GymId).OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Order>()
                .HasOne(o => o.Customer).WithMany(c => c.Orders).HasForeignKey(o => o.CustomerId).OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<OrderProduct>()
                .HasOne(op => op.Product).WithMany(p => p.OrderProducts).HasForeignKey(op => op.ProductId).OnDelete(DeleteBehavior.Restrict);

            // Cart & CartProduct
            modelBuilder.Entity<CartProduct>()
                .HasOne(cp => cp.Product).WithMany(p => p.CartProducts).HasForeignKey(cp => cp.ProductId).OnDelete(DeleteBehavior.Restrict);

            // Cart coaches (booked like any other cart line item).
            modelBuilder.Entity<CartCoach>()
                .HasOne(cc => cc.Cart).WithMany(c => c.CoachItems).HasForeignKey(cc => cc.CartId).OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<CartCoach>()
                .HasOne(cc => cc.Coach).WithMany(co => co.CartCoaches).HasForeignKey(cc => cc.CoachId).OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<CartCoach>()
                .HasIndex(cc => new { cc.CartId, cc.CoachId })
                .IsUnique();

            modelBuilder.Entity<Cart>()
                .HasOne(c => c.Gym).WithMany(g => g.Carts).HasForeignKey(c => c.GymId).OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Cart>()
                .HasOne(c => c.Package).WithMany().HasForeignKey(c => c.PackageId).OnDelete(DeleteBehavior.Restrict);

            // Subscriptions
            modelBuilder.Entity<Subscription>()
                .HasOne(s => s.Package).WithMany().HasForeignKey(s => s.PackageId).OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Subscription>()
                .HasOne(s => s.Customer).WithMany(c => c.Subscriptions).HasForeignKey(s => s.CustomerId).OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<CoachSubscription>()
                .HasOne(cs => cs.Coach).WithMany(co => co.CoachSubscriptions).HasForeignKey(cs => cs.CoachId).OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<CoachSubscription>()
                .HasOne(cs => cs.Customer).WithMany(c => c.CoachSubscriptions).HasForeignKey(cs => cs.CustomerId).OnDelete(DeleteBehavior.Restrict);

            // An order can contain more than one coach (each personal coach is its own cart line item).
            modelBuilder.Entity<CoachSubscription>()
                .HasOne(cs => cs.Order).WithMany(o => o.CoachSubscriptions).HasForeignKey(cs => cs.OrderId).OnDelete(DeleteBehavior.ClientSetNull);

            // Review
            modelBuilder.Entity<Review>()
                .HasOne(r => r.Gym).WithMany(g => g.Reviews).HasForeignKey(r => r.GymId).OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Review>()
                .HasOne(r => r.Customer).WithMany(c => c.Reviews).HasForeignKey(r => r.CustomerId).OnDelete(DeleteBehavior.Restrict);

            // Brands and categories belong to a single gym.
            modelBuilder.Entity<Brand>()
                .HasOne(b => b.Gym)
                .WithMany()
                .HasForeignKey(b => b.GymId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Category>()
                .HasOne(c => c.Gym)
                .WithMany()
                .HasForeignKey(c => c.GymId)
                .OnDelete(DeleteBehavior.Restrict);

            // One cart per gym per customer (each gym has its own separate cart).
            modelBuilder.Entity<Cart>()
                .HasIndex(c => new { c.CustomerId, c.GymId })
                .IsUnique()
                .HasFilter("[GymId] IS NOT NULL");
            
            //تحديد المفتاح الاجنبي للجداول علشان ميحصلش لخبطة
            modelBuilder.Entity<Gym>()
                .HasOne(g => g.GymAdmin)
                .WithOne(u => u.Gym)
                .HasForeignKey<Gym>(g => g.AdminUserId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Customer>()
                .HasOne(c => c.User)
                .WithOne(u => u.Customer)
                .HasForeignKey<Customer>(c => c.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        }

    }
}
