using System.ComponentModel.DataAnnotations;

namespace B2C.API.V2.Models.ManageModels
{
    public class DeleteModel
    {
        /// <summary>
        /// Пароль
        /// </summary>
        [Required]
        [DataType(DataType.Password)]
        public string Password { get; set; }
    }
}