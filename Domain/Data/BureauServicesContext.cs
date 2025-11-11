using Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace Domain.Data
{
    public class BureauServicesContext : DbContext
    {
        public virtual DbSet<TdServices> TdServices { get; set; }
        public virtual DbSet<TdPrices> TdPrices { get; set; }
        public virtual DbSet<TdServicesAsyncLog> TdServicesAsyncLog { get; set; }
        public virtual DbQuery<TeAsyncLogAndCode> TeAsyncLogAndCode { get; set; } //!!! Это ("DbQuery") ключевой момент для пользования view в EF (https://www.learnentityframeworkcore.com/query-types)

        public BureauServicesContext(DbContextOptions<BureauServicesContext> options) : base(options)
        {}

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<TdServices>(entity =>
            {
                entity.HasKey(e => e.KeyId);

                entity.ToTable("td_services");

                entity.Property(e => e.KeyId).HasColumnName("keyId");

                entity.Property(e => e.ServiceName)
                    .HasColumnName("serviceName")
                    .HasMaxLength(50)
                    .IsUnicode(false);

                entity.Property(e => e.Settings)
                    .HasColumnName("settings")
                    .HasColumnType("xml");
            });

            modelBuilder.Entity<TdPrices>(entity =>
            {
                entity.HasKey(e => e.KeyId);

                entity.ToTable("td_prices");

                entity.Property(e => e.KeyId).HasColumnName("keyId");

                entity.Property(e => e.Created)
                    .HasColumnName("created")
                    .HasColumnType("datetime");

                entity.Property(e => e.Currency)
                    .IsRequired()
                    .HasColumnName("currency")
                    .HasMaxLength(3)
                    .IsUnicode(false);

                entity.Property(e => e.Price)
                    .HasColumnName("price")
                    .HasColumnType("money");

                entity.Property(e => e.Service)
                    .IsRequired()
                    .HasColumnName("service")
                    .HasMaxLength(50)
                    .IsUnicode(false);
            });

            modelBuilder.Entity<TdServicesAsyncLog>(entity =>
            {
                entity.HasKey(e => e.Guid);

                entity.ToTable("td_services_async_log");

                entity.Property(e => e.Guid)
                    .HasColumnName("guid")
                    .ValueGeneratedNever();

                entity.Property(e => e.InputData)
                    .HasColumnName("inputData")
                    .HasColumnType("xml");

                entity.Property(e => e.Inserted)
                    .HasColumnName("inserted")
                    .HasColumnType("datetime");

                entity.Property(e => e.ResultType)
                    .IsRequired()
                    .HasColumnName("resultType")
                    .HasMaxLength(100)
                    .IsUnicode(false);

                entity.Property(e => e.ResultValue)
                    .HasColumnName("resultValue")
                    .HasMaxLength(100)
                    .IsUnicode(false);

                entity.Property(e => e.ServiceId).HasColumnName("serviceId");

                entity.Property(e => e.ServiceName)
                    .HasColumnName("serviceName")
                    .HasMaxLength(100)
                    .IsUnicode(false);

                entity.Property(e => e.TicketId).HasColumnName("ticketId");

                entity.Property(e => e.TimeOut).HasColumnName("timeOut");

                entity.Property(e => e.UserId).HasColumnName("userId");

                entity.Property(e => e.ErrMessage)
                    .HasColumnName("errMessage")
                    .HasMaxLength(1000)
                    .IsUnicode(false);
            });
            //Если просто словами - объявление читается как запрос к view.
            modelBuilder.Query<TeAsyncLogAndCode>().ToView("te_async_log_with_payment_code");
        }
    }
}
