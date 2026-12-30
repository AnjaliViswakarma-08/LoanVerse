using Microsoft.EntityFrameworkCore;
using LoanVerse.Models;

namespace LoanVerse.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        { }

        public DbSet<Customer> Customers { get; set; }
        public DbSet<Customer> Users { get; set; }
        public DbSet<Customer> Otps { get; set; }
        public DbSet<Customer> EmployeeDetails { get; set; }
        public DbSet<Customer> LoanProducts { get; set; }
        public DbSet<Customer> LoanApplications { get; set; }
        public DbSet<Customer> CibilDetails { get; set; }
        public DbSet<Customer> Feedbacks { get; set; }
        public DbSet<Customer> Repayments { get; set; }
        public DbSet<Customer> Notifications { get; set; }
        public DbSet<Customer> ContactUs { get; set; }
        
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.ApplyConfigurationsFromAssembly(
                typeof(AppDbContext).Assembly
            );
        }
    }
}