using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace B2C.API.V1.Models.ServiceModels
{
    public class PaymentSystemModel
    {
        /// <summary>
        /// Ссылка для перехода на страницу оплаты
        /// </summary>
        public Uri PaymentUri { get; set; }
    }
}
