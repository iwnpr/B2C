using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Models
{
    public class TdNaturalPersons
    {
        [Required]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long KeyId { get; set; } = -1;

        [Required]
        public DateTime Created { get; set; }

        public long? HId { get; set; }

        [Required]
        public string Login { get; set; }

        [Required]
        public string Password { get; set; }

        public long? LegalPersonId { get; set; }

        public string Surname { get; set; }

        public string Name { get; set; }

        public string Patronymic { get; set; }

        public string Caption { get; set; }

        public string EmailAddress { get; set; }

        public string MobilePhoneNumber { get; set; }

        public string Settings { get; set; }

        public string IpMasks { get; set; }

        public int? AccessLevel { get; set; }


        public TrAccessLevel AccessLevelNavigation { get; set; }

        public TdLegalPersons LegalPerson { get; set; }
    }
}
