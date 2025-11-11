using System.ComponentModel.DataAnnotations;

namespace B2C.API.V1.Models.ManageModels
{
    public class ChangePasswordModel
    {
        /// <summary>
        /// Старый пароль
        /// </summary>
        [Required]
        [DataType(DataType.Password)]
        public string OldPassword { get; set; }

        /// <summary>
        /// Новый пароль
        /// </summary>
        [Required]
        [DataType(DataType.Password)]
        public string NewPassword { get; set; }
    }
}
