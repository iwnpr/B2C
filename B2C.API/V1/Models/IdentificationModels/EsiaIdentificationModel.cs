using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;

namespace B2C.API.V1.Models.IdentificationModels
{
    public class EsiaIdentificationModel
    {
        /// <summary>
        /// Ссылка на клиентскую страницу, куда должен вернуться пользователь, после нажатия кнопок "Разрешаю" или "Не разрешаю" в интерфейсе ЕСИА
        /// </summary>
        [Required]
        public string CallBackUrl { get; set; }

    }
}
