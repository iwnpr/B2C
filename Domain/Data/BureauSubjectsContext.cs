using Microsoft.EntityFrameworkCore;

namespace Domain.Data
{
    public class BureauSubjectsContext : DbContext
    {
        public BureauSubjectsContext(DbContextOptions<BureauSubjectsContext> options) : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
        }
    }
}