using System;

namespace Domain.Models
{
    public class DbActionModel : IEquatable<DbActionModel>
    {
        public long Id { get; set; }
        public string Type { get; set; }
        public short? ServiceId { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string Text { get; set; }
        public string ImageSmall { get; set; }
        public string Image { get; set; }

        public bool Equals(DbActionModel other)
        {
            return Id == other?.Id;
        }
    }
}
