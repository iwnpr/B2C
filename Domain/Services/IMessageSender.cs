using System.Net.Mail;
using System.Threading.Tasks;

namespace Domain.Services
{
    /// <summary>
    /// Интерфейс отправки сообщений
    /// </summary>
    public interface IMessageSender
    {
        /// <summary>
        /// Отправка email-сообщения
        /// </summary>
        /// <param name="email">Электронный адрес получателя</param>
        /// <param name="subject">Тема сообщения</param>
        /// <param name="message">Текст сообщения</param>
        /// <param name="userId">Id пользователя</param>
        /// <returns></returns>
        Task SendEmailAsync(MailAddress email, string subject, string message, string userId = null);

        /// <summary>
        /// Отправка SMS-сообщения
        /// </summary>
        /// <param name="number">Номер телефона</param>
        /// <param name="message">Текст сообщения</param>
        /// <param name="userId">Id пользователя</param>
        /// <returns></returns>
        Task SendSmsAsync(string number, string message, string userId = null);
    }
}