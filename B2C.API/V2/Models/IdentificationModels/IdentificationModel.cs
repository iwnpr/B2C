using System;
using System.ComponentModel.DataAnnotations;
using System.Xml;

namespace B2C.API.V2.Models.IdentificationModels
{
    public class IdentificationModel
    {
        /// <summary>
        /// Имя
        /// </summary>
        [Required]
        [StringLength(100)]
        public string FirstName { get; set; }
        /// <summary>
        /// Отчество
        /// </summary>
        [StringLength(100)]
        public string MiddleName { get; set; }
        /// <summary>
        /// Фамилия
        /// </summary>
        [Required]
        [StringLength(100)]
        public string LastName { get; set; }
        /// <summary>
        /// Дата рождения
        /// </summary>
        [Required]
        public DateTime BirthDate { get; set; }
        /// <summary>
        /// Серия документа
        /// </summary>
        [Required]
        [StringLength(4)]
        public string DocSeria { get; set; }
        /// <summary>
        /// Номер документа
        /// </summary>
        [Required]
        [StringLength(6)]
        public string DocNumber { get; set; }
        /// <summary>
        /// Дата выдачи документа
        /// </summary>
        [Required]
        public DateTime DocDate { get; set; }
        /// <summary>
        /// Номер телефона
        /// </summary>
        [Required]
        [Phone]
        [StringLength(10)]
        public string Phone { get; set; }
    }
}
