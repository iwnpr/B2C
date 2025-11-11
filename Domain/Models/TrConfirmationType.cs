using System.Collections.Generic;

namespace Domain.Models
{
    public class TrConfirmationType
    {
        public TrConfirmationType()
        {
            TeConfirmationList = new HashSet<TeConfirmationList>();
        }

        public byte KeyId { get; set; }
        public string Value { get; set; }

        public ICollection<TeConfirmationList> TeConfirmationList { get; set; }
    }
}
