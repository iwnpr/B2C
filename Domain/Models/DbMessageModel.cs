using System;

namespace Domain.Models
{
    public class DbMessageModel
    {
        /// <summary>
        /// Id сообщения
        /// </summary>
        public string Id { get; set; }

        /// <summary>
        /// Время создания сообщения
        /// </summary>
        public DateTime Created { get; set; }

        /// <summary>
        /// Сообщение отправлено пользователем
        /// </summary>
        public bool IsClientSend { get; set; }

        /// <summary>
        /// Текст сообщения
        /// </summary>
        public string Message { get; set; }
    }
}
