using System;

namespace B2C.API.V2.Models.ServiceModels.Reports
{
    public class CcchBreifModel:CcchShortBreifModel
    {
        /// <summary>
        /// Подробное описание результата запроса
        /// </summary>
        public string Description { get; set; }
        /// <summary>
        /// Дата формирования ответа
        /// </summary>
        public DateTimeOffset? ResponseDate { get; set; }
    }
}