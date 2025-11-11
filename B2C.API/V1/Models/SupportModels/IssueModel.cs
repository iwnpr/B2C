using System;
using System.ComponentModel.DataAnnotations;
using Domain.Models;

namespace B2C.API.V1.Models.SupportModels
{
    public class IssueModel : IssueSimpleModel
    {
        /// <summary>
        /// Текст вопроса
        /// </summary>
        [Required]
        public string Question { get; set; }

        /// <summary>
        /// Текст ответа
        /// </summary>
        public string Answer { get; set; }

        
        //[Required]
        //public DateTimeOffset Created { get; set; }

        /// <summary>
        /// Дата последнего изменения
        /// </summary>
        //[Required]
        //public DateTimeOffset Modify { get; set; }

        public static explicit operator IssueModel(DbIssueModel obj)
        {
            return new IssueModel
            {
                Id = obj.Id,
                Question = obj.Question,
                Subject = obj.Subject,
                Answer = obj.Answer,
                Created = obj.Created,
                Modify = obj.Modify,
                Status = obj.Status
            };
        }
    }
}
