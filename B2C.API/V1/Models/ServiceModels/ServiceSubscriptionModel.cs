using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace B2C.API.V1.Models.ServiceModels
{
    public class ServiceSubscriptionModel
    {
        /// <summary>
        /// Id для оплаты подписки
        /// </summary>
        public int PayId { get; set; }
        
        /// <summary>
        /// Описание подписки для интерфейса
        /// </summary>
        public string Description { get; set; }
        /// <summary>
        /// Стоимость подписки
        /// </summary>
        public int SubscriptionCost { get; set; }

        /// <summary>
        /// Старая Стоимость подписки
        /// </summary>
        public int? SubscriptionOldCost { get; set; }


    }
}
