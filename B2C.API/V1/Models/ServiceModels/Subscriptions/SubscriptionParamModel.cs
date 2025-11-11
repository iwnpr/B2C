using System.ComponentModel.DataAnnotations;

namespace B2C.API.V1.Models.ServiceModels.Subscriptions
{
    public class SubscriptionParamModel
    {
        /// <summary>
        /// Варианты подписки
        /// </summary>
        [Required]
        public PayParamModel[] CostOptions { get; set; }
        /// <summary>
        /// Способы оповещения
        /// </summary>
        public NotificationMethodsModel NotificationMethods { get; set; }
        /// <summary>
        /// Типы событий, по которым пользователь хочет получать оповещения
        /// (Используется только в сервисе оповещений. На клиенте, при заказе услуги, необходимо предостваить 
        /// пользователю выбор типов оповещений из списка) 
        /// </summary>
        public AlertsModel Alerts { get; set; }
        //public int LocalTimeOffset { get; set; }
        //public string PackageId { get; set; }  //ToDo этот, кажется не нужен.....

    }
}