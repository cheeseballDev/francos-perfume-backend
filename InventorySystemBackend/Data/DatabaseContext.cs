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
            optionsBuilder.UseNpgsql(config.GetConnectionString("ConnString"));
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Inventory>()
                .HasKey(i => new { i.product_id, i.branch_id });

            modelBuilder.Entity<RequestApprovals>(entity =>
            {
                entity.ToTable("request_approval");
                entity.HasKey(e => e.approval_id);
            });

            modelBuilder.Entity<Requests>(entity =>
            {
                entity.ToTable("request");
            });

            modelBuilder.Entity<RequestItems>(entity =>
            {
                entity.ToTable("request_items");
            });

            modelBuilder.Entity<InventoryBatch>().ToTable("inventory_batch");

            modelBuilder.Entity<InventoryBatchItems>().ToTable("inventory_batch_items");

            modelBuilder.Entity<EmployeeProfiles>()
                .HasOne(e => e.EmployeeAuths)
                .WithOne(ea => ea.Employee)
                .HasForeignKey<EmployeeAuths>(ea => ea.employee_id);
        }

        public DbSet<EmployeeProfiles> EmployeeProfiles { get; set; }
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
    }
}
