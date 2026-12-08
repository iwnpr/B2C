using Microsoft.EntityFrameworkCore;
using Domain.Models;

namespace Domain.Data
{
    // ReSharper disable once InconsistentNaming
    public class BureauWebUIContext : DbContext
    {
        public virtual DbSet<TeConfirmationList> TeConfirmationList { get; set; }
        public virtual DbSet<TrConfirmationType> TrConfirmationType { get; set; }

        public BureauWebUIContext(DbContextOptions<BureauWebUIContext> options) : base(options) { }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<TeConfirmationList>(entity =>
            {
                entity.HasKey(e => e.KeyId);

                entity.ToTable("te_confirmation-list");

                entity.HasIndex(e => e.Created)
                    .HasDatabaseName("IDX_te_confirmation-list_created");

                entity.HasIndex(e => e.Type);

                entity.HasIndex(e => new { e.Type, e.Code })
                    .HasDatabaseName("IDX_te_confirmation-list_type_code");

                entity.Property(e => e.KeyId).HasColumnName("key-id");

                entity.Property(e => e.Code).HasColumnName("code");

                entity.Property(e => e.Count)
                    .HasColumnName("count")
                    .HasDefaultValueSql("((0))");

                entity.Property(e => e.Created)
                    .HasColumnName("created")
                    .HasDefaultValueSql("(sysdatetime())");

                entity.Property(e => e.Object)
                    .IsRequired()
                    .HasColumnName("object")
                    .HasMaxLength(254);

                entity.Property(e => e.Type).HasColumnName("type");

                entity.HasOne(d => d.TypeNavigation)
                    .WithMany(p => p.TeConfirmationList)
                    .HasForeignKey(d => d.Type)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FK_te_confirmation-list_tr_confirmation-type");
            });

            modelBuilder.Entity<TrConfirmationType>(entity =>
            {
                entity.HasKey(e => e.KeyId);

                entity.ToTable("tr_confirmation-type");

                entity.Property(e => e.KeyId)
                    .HasColumnName("key-id")
                    .ValueGeneratedOnAdd();

                entity.Property(e => e.Value)
                    .IsRequired()
                    .HasColumnName("value");
            });
        }
    }
}
