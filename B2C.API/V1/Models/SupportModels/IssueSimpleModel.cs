using System;
using System.ComponentModel.DataAnnotations;
using Domain.Models;

namespace B2C.API.V1.Models.SupportModels
{
    public class IssueSimpleModel
    {
        /// <summary>
        /// Id заявки
        /// </summary>
        [Required]
        public long Id { get; set; }

        /// <summary>
        /// Тема заявки
        /// </summary>
        [Required]
        public string Subject { get; set; }
        
        /// <summary>
        /// Статус заявки
        /// </summary>
        [Required]
        public string Status { get; set; }
        /// <summary>
        /// Дата создания заявки
        /// </summary>
        [Required]
        public DateTimeOffset Created { get; set; }
        /// <summary>
        /// Дата изменения заявки
        /// </summary>
        [Required]
        public DateTimeOffset Modify { get; set; }

        public static explicit operator IssueSimpleModel(DbIssueModel obj)
        {
            return new IssueSimpleModel
            {
                Id = obj.Id,
                Subject = obj.Subject,
                Status = obj.Status,
                Created = obj.Created, 
                Modify = obj.Modify
            };
        }
    }
}
