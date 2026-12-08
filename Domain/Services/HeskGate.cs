using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Mail;
using System.Text;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;
using Microsoft.Extensions.Configuration;
using Domain.Models;
using Microsoft.Extensions.Logging;

namespace Domain.Services
{
    public class HeskGate : IHeskGate
    {
        private readonly Uri _endpoint;
        private readonly ILogger<HeskGate> _logger;
        #region Constructors
        public HeskGate(IConfiguration configuration, ILogger<HeskGate> logger)
        {
            _endpoint = new Uri(configuration["hesk:endPoint"]);
            _logger = logger;
        }
        #endregion

        /// <summary>
        /// Получить Id заявки с чатом
        /// </summary>
        /// <param name="userId">Данные пользователя</param>
        /// <returns>Id заявки в Hesk</returns>
        public async Task<string> GetChatIssueIdAsync(long userId)
        {
            var requestUri = new Uri(_endpoint, $"/issues.xml?&status_id=*&cf_3={userId}");
            
            var responseXml = new XmlDocument();

            using (var client = new HttpClient())
            {
                var response = await client.GetAsync(requestUri);
                responseXml.LoadXml(await response.Content.ReadAsStringAsync());
            }

            return responseXml.DocumentElement?.SelectSingleNode("/issues[1]/issue[1]/id[1]")?.InnerText;
        }

        /// <summary>
        /// Создать заявку
        /// </summary>
        /// <param name="userId">Данные пользователя</param>
        /// <param name="email">Email пользователя</param>
        /// <param name="fullName">ФИО</param>
        /// <param name="subject">Тема заявки</param>
        /// <param name="text">Текст заявки</param>
        /// <returns>Id заявки в Hesk</returns>
        public async Task<string> CreateIssueAsync(long userId, MailAddress email, string fullName, string subject, string text)
        {
            // Соберем тело запроса
            var requestXml = XDocument.Parse("<issue />");
            if (requestXml.Root != null)
            {   requestXml.Root.Add(new XElement("subject", subject));
                requestXml.Root.Add(new XElement("description", text));
                requestXml.Root.Add(new XElement("priority_id", '2'));

                requestXml.Root.Add(new XElement("custom_fields",
                    new XAttribute("type", "array")));

      
                requestXml.Root.Element("custom_fields")
                       ?.Add(new XElement("custom_field",
                               new XAttribute("id", 1), // Инициатор
                               new XElement("value", 8)),
                           new XElement("custom_field",
                               new XAttribute("id", 3), // ID физлица в ЛК ФЛ
                               new XElement("value", userId)),
                           new XElement("custom_field",
                               new XAttribute("id", 6), // ФИО физлица в ЛК ФЛ
                               new XElement("value", fullName)));
                if (email != null) {
                    requestXml.Root.Element("custom_fields")?.Add(new XElement("custom_field",new XAttribute("id", 4), new XElement("value", email.Address)));  // email
                }



            }

            var responseXml = new XmlDocument();

            // Выполним вызов API
            var requestUri = new Uri(_endpoint, "/issues.xml");
            using (var client = new HttpClient())
            {   var httpContent = new StringContent(requestXml.ToString(), Encoding.UTF8, "application/xml");
                var response = await client.PostAsync(requestUri, httpContent);
                responseXml.LoadXml(await response.Content.ReadAsStringAsync());
            }

            return responseXml.DocumentElement?.SelectSingleNode("/issue[1]/id[1]")?.InnerText;
        }

     

        public async Task<IQueryable<DbIssueModel>> GetIssuesAsync(long userId)
        {

            var messages = new List<DbIssueModel>();

            var requestUri = new Uri(_endpoint, $"/issues.xml?status_id=*&cf_3={userId}");

            var responseXml = new XmlDocument();

            using (var client = new HttpClient())
            {
                 HttpResponseMessage response;
                try
                {
                    response = await client.GetAsync(requestUri);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Ошибка при получении списка обращений из Hesk для пользователя {UserId}.", userId);
                    return messages.AsQueryable();
                }
                responseXml.LoadXml(await response.Content.ReadAsStringAsync());
            }



            foreach (XmlNode item in responseXml.DocumentElement.SelectNodes("/issues[1]/issue"))
            {
                messages.Add(new DbIssueModel
                {
                    Id = long.Parse(item?.SelectSingleNode("id")?.InnerText),
                    Subject = item?.SelectSingleNode("subject")?.InnerText,
                    Question = item?.SelectSingleNode("description")?.InnerText,
                    Answer = item?.SelectSingleNode("*/custom_field[@id=\"8\"]/value")?.InnerText,
                    Status = item?.SelectSingleNode("status")?.Attributes["name"]?.Value,
                    Created = DateTime.Parse(item?.SelectSingleNode("created_on")?.InnerText),
                    Modify = DateTime.Parse(item?.SelectSingleNode("updated_on")?.InnerText)
                });
            }

            return messages.AsQueryable();
        }
    }
}
