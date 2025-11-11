using System.ComponentModel.DataAnnotations;

namespace B2C.API.V1.Models.ServiceModels.Order
{
    public class CcchCommandModel
    {
        /// <summary>
        /// Тип запроса ("AnnulCode", "ChangeCode", "InquiryBKI", "ProvisionalCode")
        /// </summary>
        [Required]
        public string RequestType { get; set; }
        /// <summary>
        /// Собственно код для второго и третьего типов запросов
        /// </summary>
        public string Code { get; set; }

    }
}