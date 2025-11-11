using System.ComponentModel.DataAnnotations;

namespace B2C.API.V2.Models.SupportModels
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