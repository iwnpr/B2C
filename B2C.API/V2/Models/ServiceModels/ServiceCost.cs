using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace B2C.API.V2.Models.ServiceModels
{
    public struct ServiceCost
    {
        /// <summary>
        /// Текущая цена
        /// </summary>
        public int? Cost { get; set; }
        /// <summary>
        /// Старая цена
        /// </summary>
        public int? OldCost { get; set; }
    }
}
