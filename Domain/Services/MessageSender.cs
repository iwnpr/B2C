using System.Data;
using Microsoft.Data.SqlClient;
using System.Net.Mail;
using System.Threading.Tasks;

namespace Domain.Services
{
    public class MessageSender : IMessageSender
    {
        private const string MessageFooter = "<p>Это письмо было создано автоматически. Пожалуйста, не отвечайте на него.<br />Если Вам требуется помощь или совет, вы хотите поделиться с нами полезной информацией или знаете, как можно улучшить наш сайт — пишите нам на <a href=\"mailto:rscb@rs-cb.ru\">rscb@rs-cb.ru</a>. Ваше мнение очень важно для нас!<br />Все персональные данные обрабатываются согласно Закону РФ &quot;О защите персональных данных&quot;.</p>";

        private string ConnectionString { get; }

        #region Constructors
        public MessageSender(string connectionString)
        {
            ConnectionString = connectionString;
        }
        #endregion

        private const string Template = @"<request notification-type=""{0}"" request-type=""SendMessageImmediately""><message><data>{1}</data><destination-addresses>{2}</destination-addresses></message></request>";

        public async Task SendEmailAsync(MailAddress email, string subject, string message, string userId = null)
        {
            message += MessageFooter;
            message = $"<mail-message address=\"{email.Address}\" subject=\"{subject}\" lang=\"ru\" sender=\"Кредитное бюро Русский Стандарт\" recipient=\"{email.DisplayName}\">{message}</mail-message>";

            var request = string.Format(Template, 3, message, $"<address natural-person-id=\"{userId ?? "-1"}\">{email.Address}</address>");

            using (var connection = new SqlConnection(ConnectionString))
            {
                connection.Open();

                using (var command = new SqlCommand("[dbo].[pex_dispatchMessage]", connection) { CommandType = CommandType.StoredProcedure })
                {
                    command.Parameters.Add("param", SqlDbType.Xml).Value = request;

                    await command.ExecuteNonQueryAsync();
                }
            }
        }

        /// <inheritdoc />
        public async Task SendSmsAsync(string number, string message, string userId = null)
        {
            number = number.Substring(number.Length - 10);

            var request = string.Format(Template, 1, message, $"<address natural-person-id=\"{userId ?? "-1"}\" mobile-phone-number=\"{number}\">7{number}</address>");

            using (var connection = new SqlConnection(ConnectionString))
            {
                connection.Open();

                using (var command = new SqlCommand("[dbo].[pex_dispatchMessage]", connection) { CommandType = CommandType.StoredProcedure })
                {
                    command.Parameters.Add("param", SqlDbType.Xml).Value = request;

                    await command.ExecuteNonQueryAsync();
                }
            }
        }
    }
}
