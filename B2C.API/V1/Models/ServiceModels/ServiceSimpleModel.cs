using System;

namespace B2C.API.V1.Models.ServiceModels
{
    public class ServiceSimpleModel
    {
        /// <summary>
        /// Идентификатор услуги
        /// </summary>
        public short Id { get; set; }

        /// <summary>
        /// Наименование
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Стоимость услуги
        /// </summary>
        public int? Cost { get; set; }

        /// <summary>
        /// Старая стоимость услуги
        /// </summary>
        public int? OldCost { get; set; }

        /// <summary>
        /// Для сводного отчета - если Cost == null - диапазпн стоимости услуги (от ... до), если Cost != null - Html с пользовательским соглашением.
        /// </summary>
        public string CostInfo { get; set; }

        /// <summary>
        /// Коллекция, с информацией о доступных для данной услуги подписках
        /// </summary>
        public ServiceSubscriptionModel[] Subscriptions { get; set; }

        /// <summary>
        /// Краткое описание услуги (название пункта меню)
        /// </summary>
        public string Description { get; set; }

        // Варианты стоимости (фиксированная, диапазон, список)
        // public PayParamModel[] CostOptions { get; set; }

        /// <summary>
        /// Дата оплаты услуги или срок действия подписки на оповещения (для isSubscription = true)
        /// </summary>
        //public DateTime? Paid { get; set; }
        public DateTimeOffset? Paid { get; set; }

        /// <summary>
        /// Доступность услуги
        /// </summary>
        public bool Available { get; set; }

        /// <summary>
        /// Флаг, который устанавливается в true только у сервиса оповещений.
        /// В будущем должен исчезнуть совсем. Оповещения будут вынесены в отдельный контроллер.
        /// </summary>
        public bool IsSubscription { get; set; }

        /// <summary>
        /// Необходимо заказать услугу. Оплата завершена успешно.
        /// </summary>
        public bool OrderRequired { get; set; }

        /// <summary>
        /// Признак наличия незавершенного процесса заказа услуги. Если != 0 - заказ услуги на клиенте должен быть заблокирован.
        /// Повторный запрос результатов можно произвести через указанное время.
        /// </summary>
        public short RefreshTime { get; set; }

        /// <summary>
        /// Информация о наличии подписки на сервис null - нет подписки - "дтата" - дата окончания подписки  
        /// </summary>
        public DateTime? ServiceSubscription { get; set; }
        
        /// <summary>
        /// Остаток бесплатных кредитных отчетов
        /// </summary>
        public short? FreeReportRemainder { get; set; }
    }
}
