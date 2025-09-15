using Microsoft.EntityFrameworkCore;
using HybridTenancy.Persistence.Entities;

namespace HybridTenancy.Persistence.DbContexts
{
    public class ApplicationDbContext : DbContext
    {
        private readonly string _schema;

        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options, string schema = "blue")
            : base(options)
        {
            _schema = schema;
        }

        public DbSet<User> Users { get; set; } = null!;
        public DbSet<Employee> Employees { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Always set schema dynamically
            modelBuilder.HasDefaultSchema(_schema);

            modelBuilder.Entity<User>().ToTable("Users");
            modelBuilder.Entity<Employee>().ToTable("Employees");
        }
    }
}
