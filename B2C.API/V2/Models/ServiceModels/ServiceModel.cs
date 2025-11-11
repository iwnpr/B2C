using System;
using B2C.API.V2.Models.ServiceModels.Subscriptions;


namespace B2C.API.V2.Models.ServiceModels
{
    public class ServiceModel : ServiceSimpleModel
    {
        /// <summary>
        /// Параметры услуги, типа "Подписка". Присутствую только если флаг IsSubscription == "true"
        /// </summary>
        public SubscriptionParamModel SubscriptionParam { get; set; }

        //public PayParamModel[] CostOptions { get; set; }
        //public Dictionary<string, string> CostOptions { get; set; }

        //public DateTime? Paid { get; set; }

        //public bool IsSubscription { get; set; }
    }
}
