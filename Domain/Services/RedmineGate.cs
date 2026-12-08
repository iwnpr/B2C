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
    // Документация по API Redmine http://www.redmine.org/projects/redmine/wiki/Rest_api

    public class RedmineGate : IRedmineGate
    {
        private static Uri _endpoint;
        private static string _apiKey;
        private readonly string _projectId;
        private readonly string _trackerId;
        private readonly string _chatSubject;
        private readonly string _apiUserId;
        private readonly ILogger<RedmineGate> _logger;

        #region Constructors
        public RedmineGate(IConfiguration configuration, ILogger<RedmineGate> logger)
        {
            _endpoint = new Uri(configuration["Redmine:endPoint"]);
            _apiKey = configuration["Redmine:apiKey"];
            _projectId = configuration["Redmine:projectId"];
            _trackerId = configuration["Redmine:trackerId"];
            _chatSubject = configuration["Redmine:chatSubject"];
            _apiUserId = configuration["Redmine:apiUserId"];
            _logger = logger;
        }
        #endregion

        /// <summary>
        /// Получить Id заявки с чатом
        /// </summary>
        /// <param name="userId">Данные пользователя</param>
        /// <returns>Id заявки в Redmine</returns>
        public async Task<string> GetChatIssueIdAsync(long userId)
        {
            var requestUri = new Uri(_endpoint, $"/issues.xml?project_id={_projectId}&tracker_id={_trackerId}&status_id=*&cf_3={userId}&subject={_chatSubject}");

            var responseXml = new XmlDocument();

            using (var client = new HttpClient())
            {
                client.DefaultRequestHeaders.Add("X-Redmine-API-Key", _apiKey);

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
        /// <returns>Id заявки в Redmine</returns>
        public async Task<string> CreateIssueAsync(long userId, MailAddress email, string fullName, string subject, string text)
        {
            // Соберем тело запроса
            var requestXml = XDocument.Parse("<issue />");
            if (requestXml.Root != null)
            {
                requestXml.Root.Add(new XElement("project_id", _projectId));
                requestXml.Root.Add(new XElement("tracker_id", _trackerId));
                requestXml.Root.Add(new XElement("subject", subject));
                requestXml.Root.Add(new XElement("description", text));
                requestXml.Root.Add(new XElement("priority_id", '2'));

                requestXml.Root.Add(new XElement("custom_fields",
                    new XAttribute("type", "array")));

                if (email != null)
                {
                    requestXml.Root.Element("custom_fields")
                        ?.Add(new XElement("custom_field",
                                new XAttribute("id", 1), // Инициатор
                                new XElement("value", 8)),
                            new XElement("custom_field",
                                new XAttribute("id", 3), // ID физлица в ЛК ФЛ
                                new XElement("value", userId)),
                            new XElement("custom_field",
                                new XAttribute("id", 4), // email
                                new XElement("value", email.Address)),
                            new XElement("custom_field",
                                new XAttribute("id", 6), // ФИО физлица в ЛК ФЛ
                                new XElement("value", fullName)));
                }
                else
                {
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
                }
            }

            var responseXml = new XmlDocument();

            // Выполним вызов API
            var requestUri = new Uri(_endpoint, "/issues.xml");
            using (var client = new HttpClient())
            {
                client.DefaultRequestHeaders.Add("X-Redmine-API-Key", _apiKey);

                var httpContent = new StringContent(requestXml.ToString(), Encoding.UTF8, "application/xml");
                var response = await client.PostAsync(requestUri, httpContent);
                responseXml.LoadXml(await response.Content.ReadAsStringAsync());
            }

            return responseXml.DocumentElement?.SelectSingleNode("/issue[1]/id[1]")?.InnerText;
        }

        /// <summary>
        /// Добавить комментарий в заявку (и вернуть в работу)
        /// </summary>
        /// <param name="issueId">Id заявки</param>
        /// <param name="message">Текст сообщения</param>
        /// <returns></returns>
        public async Task AddNoteAsync(string issueId, string message)
        {
            var requestXml = new XmlDocument();
            requestXml.LoadXml($"<issue><status_id>2</status_id><notes>{message}</notes></issue>");

            var requestUri = new Uri(_endpoint, $"/issues/{issueId}.xml");
            using (var client = new HttpClient())
            {
                client.DefaultRequestHeaders.Add("X-Redmine-API-Key", _apiKey);

                var httpContent = new StringContent(requestXml.InnerXml, Encoding.UTF8, "application/xml");
                await client.PutAsync(requestUri, httpContent);
            }
        }

        /// <summary>
        /// Возвращает всю переписку чата
        /// </summary>
        /// <param name="issueId"></param>
        /// <returns></returns>
        public async Task<IQueryable<DbMessageModel>> GetNotesAsync(string issueId)
        {
            var requestUri = new Uri(_endpoint, $"/issues/{issueId}.xml?include=journals");

            var responseXml = new XmlDocument();

            using (var client = new HttpClient())
            {
                client.DefaultRequestHeaders.Add("X-Redmine-API-Key", _apiKey);

                var response = await client.GetAsync(requestUri);
                responseXml.LoadXml(await response.Content.ReadAsStringAsync());
            }

            var messages = new List<DbMessageModel>();

            foreach (XmlNode item in responseXml.DocumentElement.SelectNodes("/issue[1]/journals[1]/journal"))
            {
                messages.Add(new DbMessageModel
                {
                    Id = item.Attributes["id"].Value,
                    Created = DateTime.Parse(item.SelectSingleNode("created_on").InnerText),
                    Message = item.SelectSingleNode("notes").InnerText,
                    IsClientSend = item.SelectSingleNode("user").Attributes["id"].Value == _apiUserId
                });
            }

            return messages.AsQueryable();
        }

        public async Task<IQueryable<DbIssueModel>> GetIssuesAsync(long userId)
        {
            var messages = new List<DbIssueModel>();

            var requestUri = new Uri(_endpoint, $"/issues.xml?project_id={_projectId}&status_id=*&cf_3={userId}");

            var responseXml = new XmlDocument();

            using (var client = new HttpClient())
            {
                client.DefaultRequestHeaders.Add("X-Redmine-API-Key", _apiKey);

                HttpResponseMessage response;
                try
                {
                    response = await client.GetAsync(requestUri);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Ошибка при получении списка обращений из Redmine для пользователя {UserId}.", userId);
                    return messages.AsQueryable();
                }
                responseXml.LoadXml(await response.Content.ReadAsStringAsync());
            }

            

            foreach (XmlNode item in responseXml.DocumentElement.SelectNodes("/issues[1]/issue"))
            {
                messages.Add(new DbIssueModel
                {
                    Id = long.Parse(item.SelectSingleNode("id").InnerText),
                    Subject = item.SelectSingleNode("subject").InnerText,
                    Question = item.SelectSingleNode("description").InnerText,
                    Answer = item.SelectSingleNode("*/custom_field[@id=\"8\"]/value").InnerText,
                    Status = item.SelectSingleNode("status").Attributes["name"].Value,
                    Created = DateTime.Parse(item.SelectSingleNode("created_on").InnerText),
                    Modify = DateTime.Parse(item.SelectSingleNode("updated_on").InnerText)
                });
            }

            return messages.AsQueryable();
        }
    }
}
