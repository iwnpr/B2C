using System;
using System.Collections.Generic;

namespace Domain.Models
{
    public class TdLegalPersons
    {
        public TdLegalPersons()
        {
            TdNaturalPersons = new HashSet<TdNaturalPersons>();
        }

        public long KeyId { get; set; }
        public DateTime? Created { get; set; }
        public string Itn { get; set; }
        public string Caption { get; set; }
        public string TaxServiceData { get; set; }
        public string Settings { get; set; }
        public bool? Active { get; set; }

        public ICollection<TdNaturalPersons> TdNaturalPersons { get; set; }
    }
}
