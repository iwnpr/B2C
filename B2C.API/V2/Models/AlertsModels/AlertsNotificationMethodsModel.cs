using System.ComponentModel.DataAnnotations;

namespace B2C.API.V2.Models.AlertsModels
{
    /// <summary>
    /// Каналы оповещения клиента
    /// </summary>
    public class AlertsNotificationMethodsModel
    {   /// <summary>
        /// SMS - true - доступно, false - недоступно
        /// </summary>
        [Required]
        public bool Sms { get; set; }
        /// <summary>
        /// E-mail - true - доступно, false - недоступно
        /// </summary>
        [Required]
        public bool Email { get; set; }
        /// <summary>
        /// Push - true - доступно, false - недоступно 
        /// </summary>
        [Required]
        public bool Push { get; set; }
    }
}