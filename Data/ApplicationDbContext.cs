using IskoRent.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace IskoRent.Data
{
    public class ApplicationDbContext
        : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        // IskoRent business tables
        public DbSet<Stall> Stalls { get; set; }

        public DbSet<EquipmentCategory> EquipmentCategories { get; set; }

        public DbSet<Equipment> Equipment { get; set; }

        public DbSet<RentalTransaction> RentalTransactions { get; set; }

        public DbSet<RentalDetail> RentalDetails { get; set; }

        public DbSet<RentalStatusHistory> RentalStatusHistory { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // ApplicationUser -> Stall
            builder.Entity<ApplicationUser>()
                .HasOne(u => u.Stall)
                .WithMany(s => s.Personnel)
                .HasForeignKey(u => u.StallId)
                .OnDelete(DeleteBehavior.Restrict);

            // Stall -> Equipment
            builder.Entity<Equipment>()
                .HasOne(e => e.Stall)
                .WithMany(s => s.Equipment)
                .HasForeignKey(e => e.StallId)
                .OnDelete(DeleteBehavior.Restrict);

            // EquipmentCategory -> Equipment
            builder.Entity<Equipment>()
                .HasOne(e => e.Category)
                .WithMany(c => c.Equipment)
                .HasForeignKey(e => e.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            // Stall -> RentalTransactions
            builder.Entity<RentalTransaction>()
                .HasOne(r => r.Stall)
                .WithMany(s => s.RentalTransactions)
                .HasForeignKey(r => r.StallId)
                .OnDelete(DeleteBehavior.Restrict);

            // Borrower -> RentalTransactions
            builder.Entity<RentalTransaction>()
                .HasOne(r => r.Borrower)
                .WithMany()
                .HasForeignKey(r => r.BorrowerId)
                .OnDelete(DeleteBehavior.Restrict);

            // Processor -> RentalTransactions
            builder.Entity<RentalTransaction>()
                .HasOne(r => r.ProcessedByUser)
                .WithMany()
                .HasForeignKey(r => r.ProcessedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Releaser -> RentalTransactions
            builder.Entity<RentalTransaction>()
                .HasOne(r => r.ReleasedByUser)
                .WithMany()
                .HasForeignKey(r => r.ReleasedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Receiver -> RentalTransactions
            builder.Entity<RentalTransaction>()
                .HasOne(r => r.ReceivedByUser)
                .WithMany()
                .HasForeignKey(r => r.ReceivedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            // RentalTransaction -> RentalDetails
            builder.Entity<RentalDetail>()
                .HasOne(d => d.RentalTransaction)
                .WithMany(r => r.RentalDetails)
                .HasForeignKey(d => d.RentalId)
                .OnDelete(DeleteBehavior.Restrict);

            // Equipment -> RentalDetails
            builder.Entity<RentalDetail>()
                .HasOne(d => d.Equipment)
                .WithMany(e => e.RentalDetails)
                .HasForeignKey(d => d.EquipmentId)
                .OnDelete(DeleteBehavior.Restrict);

            // RentalTransaction -> RentalStatusHistory
            builder.Entity<RentalStatusHistory>()
                .HasOne(h => h.RentalTransaction)
                .WithMany(r => r.StatusHistory)
                .HasForeignKey(h => h.RentalId)
                .OnDelete(DeleteBehavior.Restrict);

            // User -> RentalStatusHistory
            builder.Entity<RentalStatusHistory>()
                .HasOne(h => h.ChangedByUser)
                .WithMany()
                .HasForeignKey(h => h.ChangedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}