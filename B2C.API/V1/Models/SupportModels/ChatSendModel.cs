using System.ComponentModel.DataAnnotations;

namespace B2C.API.V1.Models.SupportModels
{
    public class SendMessageModel
    {
        /// <summary>
        /// Текст сообщения
        /// </summary>
        [Required]
        public string Message { get; set; }
    }
}