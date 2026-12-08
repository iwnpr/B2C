using Microsoft.EntityFrameworkCore;
using Domain.Models;

namespace Domain.Data
{
    public class BureauUsersContext : DbContext
    {
        public virtual DbSet<TdLegalPersons> TdLegalPersons { get; set; }
        public virtual DbSet<TdNaturalPersons> TdNaturalPersons { get; set; }
        public virtual DbSet<TrAccessLevel> TrAccessLevel { get; set; }

        public BureauUsersContext(DbContextOptions<BureauUsersContext> options) : base(options) { }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<TdLegalPersons>(entity =>
            {
                entity.HasKey(e => e.KeyId);

                entity.ToTable("td_legalPersons");

                entity.Property(e => e.KeyId)
                    .HasColumnName("keyId")
                    .ValueGeneratedNever();

                entity.Property(e => e.Active)
                    .HasColumnName("active")
                    .HasDefaultValueSql("((1))");

                entity.Property(e => e.Caption)
                    .HasColumnName("caption")
                    .HasMaxLength(500)
                    .IsUnicode(false);

                entity.Property(e => e.Created)
                    .HasColumnName("created")
                    .HasColumnType("datetime")
                    .HasDefaultValueSql("(getdate())");

                entity.Property(e => e.Itn)
                    .HasColumnName("ITN")
                    .HasMaxLength(12)
                    .IsUnicode(false);

                entity.Property(e => e.Settings)
                    .HasColumnName("settings")
                    .HasColumnType("xml");

                entity.Property(e => e.TaxServiceData)
                    .HasColumnName("taxServiceData")
                    .HasColumnType("xml");
            });

            modelBuilder.Entity<TdNaturalPersons>(entity =>
            {
                entity.HasKey(e => e.KeyId);

                entity.ToTable("td_naturalPersons");

                entity.HasIndex(e => e.EmailAddress)
                    .HasDatabaseName("IX_email");

                entity.HasIndex(e => e.HId)
                    .HasDatabaseName("IX_hId");

                entity.HasIndex(e => e.LegalPersonId)
                    .HasDatabaseName("IX_legalPersonId");

                entity.HasIndex(e => e.Login)
                    .HasDatabaseName("IX_loginUnique")
                    .IsUnique();

                entity.HasIndex(e => e.MobilePhoneNumber)
                    .HasDatabaseName("IX_mobilePhoneNumber");

                entity.HasIndex(e => e.Settings)
                    .HasDatabaseName("IX_role");

                entity.HasIndex(e => new { e.Login, e.Password })
                    .HasDatabaseName("IX_login")
                    .IsUnique();

                entity.HasIndex(e => new { e.Created, e.Surname, e.Name, e.Patronymic, e.EmailAddress, e.MobilePhoneNumber })
                    .HasDatabaseName("IX_filter");

                entity.Property(e => e.KeyId).HasColumnName("keyId");

                entity.Property(e => e.AccessLevel).HasColumnName("accessLevel");

                entity.Property(e => e.Caption)
                    .HasColumnName("caption")
                    .HasMaxLength(100)
                    .IsUnicode(false);

                entity.Property(e => e.Created)
                    .HasColumnName("created")
                    .HasColumnType("datetime")
                    .HasDefaultValueSql("(getdate())");

                entity.Property(e => e.EmailAddress)
                    .HasColumnName("emailAddress")
                    .HasMaxLength(100)
                    .IsUnicode(false);

                entity.Property(e => e.HId).HasColumnName("hId");

                entity.Property(e => e.IpMasks)
                    .HasColumnName("ipMasks")
                    .HasColumnType("xml");

                entity.Property(e => e.LegalPersonId).HasColumnName("legalPersonId");

                entity.Property(e => e.Login)
                    .IsRequired()
                    .HasColumnName("login")
                    .HasMaxLength(50)
                    .IsUnicode(false);

                entity.Property(e => e.MobilePhoneNumber)
                    .HasColumnName("mobilePhoneNumber")
                    .HasMaxLength(20)
                    .IsUnicode(false);

                entity.Property(e => e.Name)
                    .HasColumnName("name")
                    .HasMaxLength(100)
                    .IsUnicode(false);

                entity.Property(e => e.Password)
                    .IsRequired()
                    .HasColumnName("password")
                    .HasMaxLength(50)
                    .IsUnicode(false);

                entity.Property(e => e.Patronymic)
                    .HasColumnName("patronymic")
                    .HasMaxLength(100)
                    .IsUnicode(false);

                entity.Property(e => e.Settings)
                    .HasColumnName("settings")
                    .HasColumnType("xml");

                entity.Property(e => e.Surname)
                    .HasColumnName("surname")
                    .HasMaxLength(100)
                    .IsUnicode(false);

                entity.HasOne(d => d.AccessLevelNavigation)
                    .WithMany(p => p.TdNaturalPersons)
                    .HasForeignKey(d => d.AccessLevel)
                    .HasConstraintName("FK_td_naturalPersons_tr_accessLevel");

                entity.HasOne(d => d.LegalPerson)
                    .WithMany(p => p.TdNaturalPersons)
                    .HasForeignKey(d => d.LegalPersonId)
                    .HasConstraintName("FK_td_naturalPersons_td_legalPersons");
            });

            modelBuilder.Entity<TrAccessLevel>(entity =>
            {
                entity.HasKey(e => e.Level);

                entity.ToTable("tr_accessLevel");

                entity.HasIndex(e => e.Name)
                    .HasDatabaseName("UNQ_tr_accessLevel_name")
                    .IsUnique();

                entity.Property(e => e.Level)
                    .HasColumnName("level")
                    .ValueGeneratedNever();

                entity.Property(e => e.AccessType)
                    .HasColumnName("access-type")
                    .HasMaxLength(50)
                    .IsUnicode(false);

                entity.Property(e => e.Administration)
                    .HasColumnName("administration")
                    .HasColumnType("xml");

                entity.Property(e => e.Description)
                    .HasColumnName("description")
                    .IsUnicode(false);

                entity.Property(e => e.Name)
                    .IsRequired()
                    .HasColumnName("name")
                    .HasMaxLength(50)
                    .IsUnicode(false);
            });
        }
    }
}