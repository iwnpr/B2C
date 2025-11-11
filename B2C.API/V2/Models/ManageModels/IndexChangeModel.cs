using Domain.Models;
using System.ComponentModel.DataAnnotations;

namespace B2C.API.V2.Models.ManageModels
{
    public class IndexChangeModel
    {
        /// <summary>
        /// Новое имя
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Новый адрес электронной почты
        /// </summary>
        [EmailAddress]
        [RegularExpression(@".+\@.+\..+")]
        public string Email { get; set; }

        /// <summary>
        /// Новый номер телефона
        /// </summary>
        [Phone]
        public string Phone { get; set; }

        /// <summary>
        /// Предпочтительный способ доставки уведомлений
        /// </summary>
        public DeliveryMethodType? DeliveryMethod { get; set; }

        /// <summary>
        /// Часовой пояс
        /// </summary>
        [Range(0, 23)]
        public int? Timezone { get; set; }

        /// <summary>
        /// Получать маркетинговые рассылки
        /// </summary>
        public bool? Newsletters { get; set; }
    }
}
