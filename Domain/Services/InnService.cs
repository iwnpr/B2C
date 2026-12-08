using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;
using Domain.Models;
using Microsoft.Extensions.Configuration;

namespace Domain.Services
{
    public class InnService:IInnService
    {
        private IConfiguration Configuration { get; }

        #region Constructors
        public InnService(IConfiguration configuration)
        {
            Configuration = configuration;
        }
        #endregion
        public async Task<XmlDocument> UpdateDataAsync(long userId, Settings userSettings)
        {

            var outXml = new XmlDocument();
            // Соберем XML для запроса идентификации
            var request = XDocument.Parse("<REQUEST />");
            if (request.Root != null)
            {
                request.Root.Add(new XElement("HEADER",
                    new XElement("UserID", "0"),
                    new XElement("UserDescription", "B2C-API"))); //TODO добавить ""B2C-API-WEB""

                request.Root.Add(new XElement("BODY",
                    new XElement("RequestAttributes",
                        new XElement("ResponseCapabilities",
                            new XAttribute("CreditReportDetalization", "-1"),
                            new XAttribute("SelfRequestInResponse", "true")),
                        new XElement("RequestPurpose", new XAttribute("type", "3"))),
                    new XElement("NaturalPersonSubject",
                        new XAttribute("BirthDate", userSettings.HumanBirthDate.ToString("dd.MM.yyyy")),
                        new XElement("Title",
                            new XAttribute("LastName", userSettings.HumanLastName),
                            new XAttribute("FirstName", userSettings.HumanFirstName),
                            new XAttribute("MiddleName", userSettings.HumanMiddleName)),
                        new XElement("IdentificationDocument",
                            new XAttribute("DocTypeID", "1"),
                            new XAttribute("DocSer", userSettings.DocumentSeries),
                            new XAttribute("DocNum", userSettings.DocumentNumber),
                            new XAttribute("DocDate", userSettings.DocumentDate.ToString("dd.MM.yyyy")))
                        )));
            }

            // Выполним запрос
            var responseXml = new XmlDocument();
            using (var client = new HttpClient())
            {
                var response = await client.PostAsync($"{Configuration.GetValue<string>("ExternalService:innService")}?user-id={userId}",
                    new StringContent(request.ToString(), Encoding.UTF8, "application/xml"));

                responseXml.LoadXml(await response.Content.ReadAsStringAsync());
            }

            return responseXml;
        }
    }
}