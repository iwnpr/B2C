using System.ComponentModel.DataAnnotations;

namespace B2C.API.V1.Models.AccountModels
{
    public class LoginModel
    {
        /// <summary>
        /// Имя пользователя
        /// </summary>
        [Required]
        public string Username { get; set; }

        /// <summary>
        /// Пароль
        /// </summary>
        [Required]
        [DataType(DataType.Password)]
        public string Password { get; set; }

        /// <summary>
        /// Тип доступа
        /// </summary>
        [Required]
        public string UsingType { get; set; }

        public int ClientId { get; set; }
    }
}
