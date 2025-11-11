using System.ComponentModel.DataAnnotations;

namespace B2C.API.V2.Models.ServiceModels
{
    public class PayModel
    {
        /// <summary>
        /// Вариант оплаты (0 - Пластиковая карта, 1 - Робокасса)
        /// </summary>
        [Required]
        public PayMethodType Payment { get; set; }
        /// <summary>
        /// Наименование оплачиваемой подписки для услуги с isSubscription == "true"
        /// Например "subscription-type-0102"
        /// </summary>
        public string SubscriptionName { get; set; }
        /// <summary>
        /// Урл, куда будет перенапрвлен пользователь, после успешной оплаты.
        /// Задается клиентским приложением. В случае успешного платежа к Url будет добавлен параметр "?result=success",
        /// в случае неуспешного платежа - "?result=failure"  
        /// </summary>
        public string RedirectUrl { get; set; }
    }
}
