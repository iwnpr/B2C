using System.ComponentModel.DataAnnotations;

namespace B2C.API.V1.Models.AccountModels
{
    public class RegisterModel
    {
        /// <summary>
        /// Имя пользователя (email или номер телефона)
        /// </summary>
        [Required]
        public string Username { get; set; }

        /// <summary>
        /// Пароль
        /// </summary>
        [Required]
        [DataType(DataType.Password)]
        [MinLength(8)]
        public string Password { get; set; }
    }
}
