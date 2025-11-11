using System;
using System.Collections.Generic;

namespace Domain.Models
{
    public partial class TdPrices
    {
        public int KeyId { get; set; }
        public string Service { get; set; }
        public DateTime Created { get; set; }
        public string Currency { get; set; }
        public decimal Price { get; set; }
    }
}
