using System;
using System.ComponentModel.DataAnnotations;
using Domain.Models;

namespace B2C.API.V1.Models.SupportModels
{
    public class ChatModel
    {
        /// <summary>
        /// Id сообщения
        /// </summary>
        [Required]
        public string Id { get; set; }

        /// <summary>
        /// Время создания сообщения
        /// </summary>
        [Required]
        public DateTimeOffset Created { get; set; }

        /// <summary>
        /// Сообщение пользователя
        /// </summary>
        public bool IsClientSend { get; set; }

        /// <summary>
        /// Текст сообщения
        /// </summary>
        [Required]
        public string Message { get; set; }

        public static explicit operator ChatModel(DbMessageModel obj)
        {
            return new ChatModel
            {
                Id = obj.Id,
                Created =  obj.Created,
                IsClientSend = obj.IsClientSend,
                Message = obj.Message
            };
        }
    }
}