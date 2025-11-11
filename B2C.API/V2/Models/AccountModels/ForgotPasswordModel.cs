using System.ComponentModel.DataAnnotations;

namespace B2C.API.V2.Models.AccountModels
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
