using InventorySystemBackend.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System.Security.Claims;

namespace InventorySystemBackend.Data
{
    public class DatabaseContext : DbContext
    {
        private readonly IConfiguration config;

        public DatabaseContext(IConfiguration configuration)
        {
            config = configuration;
        }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder
                .UseNpgsql(config.GetConnectionString("ConnString"))
                .UseSnakeCaseNamingConvention();
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);


            modelBuilder.Entity<Inventory>()
                .HasKey(i => new { i.ProductId, i.BranchId });

            modelBuilder.Entity<AccountProfiles>()
                .HasOne(e => e.EmployeeAuths)
                .WithOne(ea => ea.Employee)
                .HasForeignKey<EmployeeAuths>(ea => ea.EmployeeId);

            modelBuilder.Entity<InventoryBatchItems>()
                .Property<uint>("xmin")
                .IsRowVersion();

            modelBuilder.Entity<EmployeeAuths>()
                .Property(e => e.TokenVersion)
                .HasDefaultValue(1);
        }

        public DbSet<AccountProfiles> EmployeeProfiles { get; set; }
        public DbSet<EmployeeAuths> EmployeeAuths { get; set; }        
        public DbSet<Branches> Branches { get; set; }
        public DbSet<Products> Products { get; set; }
        public DbSet<Inventory> Inventories { get; set; }
        public DbSet<SalesOrder> SalesOrders { get; set; }
        public DbSet<SalesOrderDetail> SalesOrderDetails { get; set; }
        public DbSet<Requests> Requests { get; set; }
        public DbSet<AuditLogs> AuditLogs { get; set; }
        public DbSet<ArchivedAccounts> ArchivedAccounts { get; set; }
        public DbSet<ArchivedProducts> ArchivedProducts { get; set; }
        public DbSet<Payment> Payments { get; set; }
        public DbSet<Discounts> Discounts { get; set; }
        public DbSet<RequestItems> RequestItems { get; set; }
        public DbSet<InventoryBatch> InventoryBatch{ get; set; }
        public DbSet<InventoryBatchItems> InventoryBatchItems { get; set; }
        public DbSet<RequestApprovals> RequestApprovals { get; set; }
        public DbSet<Delivery> Deliveries { get; set; }
        public DbSet<DeliveryItems> DeliveryItems { get; set; }
        public DbSet<DeliveryBatchItems> DeliveryBatchItems { get; set; }
        public DbSet<OTP> OTP { get; set; }
        public DbSet<Notifications> Notifications { get; set; }
        public DbSet<ForecastInsight> ForecastInsights { get; set; }
        public DbSet<ProductReplacement> ProductReplacements { get; set; }
    }
}
