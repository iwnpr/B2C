using System.ComponentModel.DataAnnotations;
using B2C.API.V2.Models.ServiceModels.Subscriptions;

namespace B2C.API.V2.Models.ServiceModels.Order
{
    public class AlertsOrderModel
    {
        /// <summary>
        /// Вариант заказа услуги (обязательный параметр):
        /// "extend-alert-subscription" - новая подписка или продление подписки
        /// "change-alert-set" - изменение состава оповещений
        /// "change-alert-channels" - изменение способов доставки оповещений  (в текущей версии может быть только e-mail и SMS)
        /// "delete-alert-subscription" - удаление подписки на уведомления
        /// </summary>
        [Required]
        public string OrderMode { get; set; }
        /// <summary>
        /// Типы событий, по которым пользователь хочет получать оповещения
        /// (Используется только в сервисе оповещений. На клиенте, при заказе услуги, необходимо предостваить 
        /// пользователю выбор типов оповещений из списка) обязательно для новой подписки и "change-alert-set"
        /// "alertHumanFio": true,
        /// "alertHumanDocument": true,
        /// "alertCntrOfor": true,
        /// "alertCntrClose": true,
        /// "alertCntrStm": true,
        /// "alertCntrLimit": true,
        /// "alertCntrThresholdUtilAbsH": true,
        /// "alertCntrThresholdUtilAbsL": true,
        /// "humanTresholdUtilAbsH": 80,
        /// "humanTresholdUtilAbsL": 25,
        /// "alertCntrOverdueInc": true,
        /// "alertCntrOverdueDec": true,
        /// "alertHumanRequest": true,
        /// "alertHumanTrafficLightChange": true  
        /// </summary>
        public AlertsModel Alerts { get; set; }
        /// <summary>
        /// Смещение местного времени (3)
        /// </summary>
        public string LocalTimeOffset { get; set; }
        /// <summary>
        /// Выбранный пользователем вариант подписки (обязательный для extend-alert-subscription
        /// - выбор пользователя из меню)
        /// Варианты:
        /// subscription-type-0101 - 1 год
        /// subscription-type-0102 - 6 месяцев
        /// subscription-type-0103 - 3 месяца
        /// subscription-type-0104 - 1 месяц
        /// subscription-type-0105 - бесплатно
        /// Для первых четырех пунктов - возвращается - неоплачено. Клиентское приложение инициирует оплату.
        /// Для последнего проводится оплата и возвращается ОК?
        /// </summary>
        public string SubscriptionName { get; set; }
        /// <summary>
        /// Выбранные пользователем способы оповещения (для "change-alert-channels" и новой подписки)
        /// </summary>
        public NotificationMethodsModel NotificationMethods { get; set; }
    }
}