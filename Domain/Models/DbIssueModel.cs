using System;
using System.ComponentModel.DataAnnotations;

namespace Domain.Models
{
    public class DbIssueModel
    {
        /// <summary>
        /// Id заявки
        /// </summary>
        [Required]
        public long Id { get; set; }

        /// <summary>
        /// Тема
        /// </summary>
        [Required]
        public string Subject { get; set; }

        /// <summary>
        /// Текст вопроса
        /// </summary>
        [Required]
        public string Question { get; set; }

        /// <summary>
        /// Текст ответа
        /// </summary>
        public string Answer { get; set; }

        /// <summary>
        /// Статус заявки
        /// </summary>
        [Required]
        public string Status { get; set; }

        /// <summary>
        /// Дата создания
        /// </summary>
        [Required]
        public DateTime Created { get; set; }

        /// <summary>
        /// Дата последнего изменения
        /// </summary>
        [Required]
        public DateTime Modify { get; set; }
    }
}
