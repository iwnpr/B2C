using System.ComponentModel.DataAnnotations;

namespace B2C.API.V2.Models.ManageModels
{
    public class SetPasswordModel
    {
        /// <summary>
        /// Новый пароль
        /// </summary>
        [Required]
        [DataType(DataType.Password)]
        public string NewPassword { get; set; }
    }
}
