using System;

namespace B2C.API.V1.Models.ManageModels
{
    public class PaymentsModel
    {
        /// <summary>
        /// Название оплаченной услуги
        /// </summary>
        public string PaimentDescription { get; set; }
        /// <summary>
        /// Дата платежа
        /// </summary>
        public DateTime  PayDateTime { get; set; }
        /// <summary>
        /// Сумма платежа
        /// </summary>
        public int PaySum { get; set; }
    }
}