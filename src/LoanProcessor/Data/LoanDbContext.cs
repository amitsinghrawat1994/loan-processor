using LoanProcessor.Entities;
using Microsoft.EntityFrameworkCore;

namespace LoanProcessor.Data
{
    public class LoanDbContext : DbContext
    {
        public LoanDbContext(DbContextOptions<LoanDbContext> options) : base(options) { }
        public DbSet<LoanApplication> LoanApplications { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<LoanApplication>().HasKey(l => l.Id);
            modelBuilder.Entity<LoanApplication>().HasIndex(l => l.SSN).IsUnique();
        }
    }
}
