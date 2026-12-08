using System;
using System.Data;
using Microsoft.Data.SqlClient;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;
using System.Net.Http;
using System.Text;
using Microsoft.Extensions.Configuration;


namespace Domain.Services
{
    /// <summary>
    /// Класс с процедурами идентификации пользователя
    /// </summary>
    public class UserIdentification : IUserIdentification
    {
        private string ConnectionString { get; }
        #region Constructors
        public UserIdentification(string connectionString)
        {
            ConnectionString = connectionString;
        }
        #endregion


        //TODO переписать!!!!  передача параметров в одном объекте - settings 
        public async Task<XmlDocument> SearchSubjectForIdentificationAsync(string firstName, string middleName, string lastName, DateTime birthDate,
            string docSeria, string docNumber, DateTime docDate, string phone, string serviceUrl, int clientId, long? userId = null)
        {
            // Соберем XML для запроса идентификации
            var request = XDocument.Parse("<REQUEST />");
            if (request.Root != null)
            {
                if (clientId == 2)
                    request.Root.Add(new XElement("HEADER",
                        new XElement("UserID", "0"),
                        new XElement("UserDescription", "B2C-API-WEB")));
                else
                    request.Root.Add(new XElement("HEADER",
                        new XElement("UserID", "0"),
                        new XElement("UserDescription", "B2C-API")));

                request.Root.Add(new XElement("BODY",
                        new XElement("RequestAttributes",
                            new XAttribute("id", ""))),
                    new XElement("ResponseCapabilities",
                        new XAttribute("CreditReportDetalization", "-1"),
                        new XAttribute("getIdentification", "2")),
                    new XElement("NaturalPersonSubject",
                        new XAttribute("BirthDate", birthDate.ToString("dd.MM.yyyy"))));

                request.Root.Element("NaturalPersonSubject")
                    ?.Add(new XElement("Title",
                        new XAttribute("LastName", lastName),
                        new XAttribute("FirstName", firstName),
                        new XAttribute("MiddleName", middleName)),
                    new XElement("IdentificationDocument",
                        new XAttribute("DocTypeID", "1"),
                        new XAttribute("DocSer", docSeria),
                        new XAttribute("DocNum", docNumber),
                        new XAttribute("DocDate", docDate.ToString("dd.MM.yyyy"))),
                    new XElement("Phone",
                        new XAttribute("ID", "1"),
                        new XAttribute("Text", "Мобильный телефон"),
                        new XAttribute("Number", phone)));
            }

            // Выполним запрос
            var responseXml = new XmlDocument();
            using (var client = new HttpClient())
            {
                var response = await client.PostAsync(serviceUrl,
                    new StringContent(request.ToString(), Encoding.UTF8, "application/xml"));
                responseXml.LoadXml(await response.Content.ReadAsStringAsync());
            }
            return responseXml;
        }

        public async Task<string> GetEsiaRequestUrl(string esiaCallBackLink, string serviceUrl)
        {
            var request = $"<request final-redirect-link=\"{esiaCallBackLink}\"/>";
            // Выполним запрос
            using (var client = new HttpClient())
            {
                var response = await client.PostAsync(serviceUrl, new StringContent(request, Encoding.UTF8, "application/xml"));
                return await response.Content.ReadAsStringAsync();
            }
        }
    }
}