using System;
using System.ComponentModel.DataAnnotations;

namespace B2C.API.V2.Models.AlertsModels
{
    public class AlertsParamModel
    {
        /// <summary>
        /// Варианты подписки
        /// </summary>
        [Required]
        public AlertsPayParamModel[] CostOptions { get; set; }
        /// <summary>
        /// Способы оповещения
        /// </summary>
        public AlertsNotificationMethodsModel NotificationMethods { get; set; }
        /// <summary>
        /// Типы событий, по которым пользователь хочет получать оповещения
        /// (Используется только в сервисе оповещений. На клиенте, при заказе услуги, необходимо предостваить 
        /// пользователю выбор типов оповещений из списка) 
        /// </summary>
        public AlertsTypesModel Alerts { get; set; }


        /// <summary>
        /// Если сервис оплачен - возвращаем дату, до которой он оплачен, если не оплачен - null
        /// </summary>
        public DateTimeOffset? Paid { get; set; }

        /// <summary>
        /// Необходимо заказать услугу. Оплата завершена успешно.
        /// </summary>
        public bool OrderRequired { get; set; }


    }
}