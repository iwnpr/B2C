using System.ComponentModel.DataAnnotations;

namespace B2C.API.V1.Models.AccountModels
{
    public class ForgotPasswordModel
    {
        /// <summary>
        /// Имя пользователя
        /// </summary>
        [Required]
        public string Username { get; set; }
    }
}
