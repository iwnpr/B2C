using System.ComponentModel.DataAnnotations;

namespace B2C.API.V1.Models.SupportModels
{
    public class IssueSendModel
    {
        /// <summary>
        /// Тема заявки
        /// </summary>
        [Required]
        public string Subject { get; set; }

        /// <summary>
        /// Текст вопроса
        /// </summary>
        [Required]
        public string Question { get; set; }
    }
}