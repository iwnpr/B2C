using System.Collections.Generic;

namespace Domain.Models
{
    public class TrAccessLevel
    {
        public TrAccessLevel()
        {
            TdNaturalPersons = new HashSet<TdNaturalPersons>();
        }

        public int Level { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string Administration { get; set; }
        public string AccessType { get; set; }

        public ICollection<TdNaturalPersons> TdNaturalPersons { get; set; }
    }
}
