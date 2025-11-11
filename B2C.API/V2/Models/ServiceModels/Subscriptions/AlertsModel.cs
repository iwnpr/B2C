using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace B2C.API.V2.Models.ServiceModels.Subscriptions
{
    public class AlertsModel
    {
        /// <summary>
        /// Изменения в ФИО
        /// </summary>
        public bool AlertHumanFio { get; set; }
        
        /// <summary>
        /// Изменения в паспортных данных
        /// </summary>
        public bool AlertHumanDocument { get; set; }

        /// <summary>
        /// Оформлен новый кредит
        /// </summary>
        public bool AlertCntrOfor { get; set; }

        /// <summary>
        /// Погашен кредит
        /// </summary>
        public bool AlertCntrClose { get; set; }

        /// <summary>
        /// Следующий платеж
        /// </summary>
        public bool AlertCntrStm { get; set; }

        /// <summary>
        /// Изменение кредитного лимита
        /// </summary>
        public bool AlertCntrLimit { get; set; }

        /// <summary>
        /// Утилизация кредитного лимита превысила пороговое значение
        /// </summary>
        public bool AlertCntrThresholdUtilAbsH { get; set; }

        /// <summary>
        /// Утилизация кредитного лимита ниже пороговое значение
        /// </summary>
        public bool AlertCntrThresholdUtilAbsL { get; set; }

        /// <summary>
        /// Верхнее пороговое значение
        /// </summary>
        public int HumanTresholdUtilAbsH { get; set; }

        /// <summary>
        /// Нижнее пороговое значение
        /// </summary>
        public int HumanTresholdUtilAbsL { get; set; }

        /// <summary>
        /// Пропуск очередного платежа
        /// </summary>
        public bool AlertCntrOverdueInc { get; set; }

        /// <summary>
        /// Оплата ранее пропущенного платежа/платежей
        /// </summary>
        public bool AlertCntrOverdueDec { get; set; }

        /// <summary>
        /// Запрос кредитной истории
        /// </summary>
        public bool AlertHumanRequest { get; set; }

        /// <summary>
        /// Изменился кредитный рейтинг
        /// </summary>
        public bool AlertHumanTrafficLightChange { get; set; }
    }
}
