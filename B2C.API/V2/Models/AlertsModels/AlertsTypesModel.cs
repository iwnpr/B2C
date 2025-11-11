using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;

namespace B2C.API.V2.Models.AlertsModels
{
    public class AlertsTypesModel
    {
        /// <summary>
        /// Изменения в ФИО
        /// </summary>
        [Required]
        public bool AlertHumanFio { get; set; }

        /// <summary>
        /// Изменения в паспортных данных
        /// </summary>
        [Required]
        public bool AlertHumanDocument { get; set; }

        /// <summary>
        /// Оформлен новый кредит
        /// </summary>
        [Required]
        public bool AlertCntrOfor { get; set; }

        /// <summary>
        /// Погашен кредит
        /// </summary>
        [Required]
        public bool AlertCntrClose { get; set; }

        /// <summary>
        /// Следующий платеж
        /// </summary>
        [Required]
        public bool AlertCntrStm { get; set; }

        /// <summary>
        /// Изменение кредитного лимита
        /// </summary>
        [Required]
        public bool AlertCntrLimit { get; set; }

        /// <summary>
        /// Утилизация кредитного лимита превысила пороговое значение
        /// </summary>
        [Required]
        public bool AlertCntrThresholdUtilAbsH { get; set; }

        /// <summary>
        /// Утилизация кредитного лимита ниже пороговое значение
        /// </summary>
        [Required]
        public bool AlertCntrThresholdUtilAbsL { get; set; }

        /// <summary>
        /// Верхнее пороговое значение
        /// </summary>
        [Required]
        public int HumanTresholdUtilAbsH { get; set; }

        /// <summary>
        /// Нижнее пороговое значение
        /// </summary>
        [Required]
        public int HumanTresholdUtilAbsL { get; set; }

        /// <summary>
        /// Пропуск очередного платежа
        /// </summary>
        [Required]
        public bool AlertCntrOverdueInc { get; set; }

        /// <summary>
        /// Оплата ранее пропущенного платежа/платежей
        /// </summary>
        [Required]
        public bool AlertCntrOverdueDec { get; set; }

        /// <summary>
        /// Запрос кредитной истории
        /// </summary>
        [Required]
        public bool AlertHumanRequest { get; set; }

        /// <summary>
        /// Изменился кредитный рейтинг
        /// </summary>
        [Required]
        public bool AlertHumanTrafficLightChange { get; set; }
    }
}
