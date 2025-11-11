using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Models
{
    public class TeConfirmationList
    {
        /// <summary>
        /// Уникальный идентификатор
        /// </summary>
        [Required]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long KeyId { get; set; }

        /// <summary>
        /// Дата создания
        /// </summary>
        public DateTime Created { get; set; }

        /// <summary>
        /// Тип
        /// </summary>
        /// <remarks>
        /// 1 - username<br/>
        /// 2 - phone<br/>
        /// 3 - email<br/>
        /// 4 - identification-data<br/>
        ///<br/>
        /// Внешний ключ <see cref="Domain.Models.TrConfirmationType"/>
        /// </remarks>
        public byte Type { get; set; }

        /// <summary>
        /// Код
        /// </summary>
        public string Code { get; set; }

        /// <summary>
        /// Объект
        /// </summary>
        public string Object { get; set; }

        /// <summary>
        /// Количество совершенных попыток
        /// </summary>
        public byte Count { get; set; }

        /// <summary>
        /// Тип
        /// </summary>
        public TrConfirmationType TypeNavigation { get; set; }
    }
}
