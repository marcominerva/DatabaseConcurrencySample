using DatabaseConcurrencySample.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace DatabaseConcurrencySample.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public virtual DbSet<Account> Accounts { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Account>(entity =>
        {
            entity.ToTable("Accounts");
            entity.HasKey(e => e.Id).HasName("PK_Accounts");
            entity.HasIndex(e => e.Number, "UQ_Accounts_Number").IsUnique();

            entity.Property(e => e.Id).HasDefaultValueSql("(newsequentialid())", "DF_Accounts_Id");
            entity.Property(e => e.Number).HasMaxLength(27).IsRequired();
            entity.Property(e => e.Version).IsRowVersion();
        });
    }
}

