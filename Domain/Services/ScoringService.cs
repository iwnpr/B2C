using System;
using System.Data;
using Microsoft.Data.SqlClient;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;

namespace Domain.Services
{
    /// <summary>
    /// Класс с процедурами сервиса скоринг
    ///  Вход:
    /// </summary>
    /*
     <REQUEST>
        <HEADER>
          <UserID>0</UserID>
          <UserDescription>WWW-интерфейс</UserDescription>
        </HEADER>
        <BODY>
          <RequestAttributes id="-1">
            <ResponseCapabilities SelfRequestInResponse="true" CreditReportDetalization="3" buildScoring="3" />
          </RequestAttributes>
          <NaturalPersonSubject BirthDate="11.04.1977">
            <Title LastName="Л" FirstName="В" MiddleName="Е" />
            <IdentificationDocument DocTypeID="1" DocDate="3" DocSer="7" DocNum="7" />
          </NaturalPersonSubject>
        </BODY>
    </REQUEST>
    */

    public class ScoringService : IScoringService
    {

        public async Task<XmlDocument> GetScoringDataAsync(string firstName, string middleName, string lastName, DateTime birthDate, string docSeria, string docNumber,
            DateTime docDate, string serviceUrl, int clientId)
        {
            // Соберем XML для запроса скоринга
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
                        new XAttribute("id", "-1"),
                        new XElement("ResponseCapabilities",
                            new XAttribute("CreditReportDetalization", "3"),
                            new XAttribute("SelfRequestInResponse", "true"),
                            new XAttribute("buildScoring", "3"))),
                    new XElement("NaturalPersonSubject",
                        new XAttribute("BirthDate", birthDate.ToString("dd.MM.yyyy")),
                        new XElement("Title",
                            new XAttribute("LastName", lastName),
                            new XAttribute("FirstName", firstName),
                            new XAttribute("MiddleName", middleName)),
                        new XElement("IdentificationDocument",
                            new XAttribute("DocTypeID", "1"),
                            new XAttribute("DocSer", docSeria),
                            new XAttribute("DocNum", docNumber),
                            new XAttribute("DocDate", docDate.ToString("dd.MM.yyyy")))
                        )));
            }
            // Выполним запрос
            var responseXml = new XmlDocument();
            using (var client = new HttpClient())
            {
                var response = await client.PostAsync(serviceUrl,
                    new StringContent(request.ToString(), Encoding.UTF8, "application/xml"));
                responseXml.LoadXml(await response.Content.ReadAsStringAsync());
            }
            var responseAll = new XmlDocument();
            responseAll.LoadXml("<responseAll />");
            responseAll.DocumentElement.InnerXml += request;
            responseAll.DocumentElement.InnerXml += responseXml.InnerXml;

            return responseAll;
        }

        public async Task<XmlDocument> GetScoringDataAsyncNew(XElement humanData, string serviceUrl, int clientId)
        {
            // Соберем XML для запроса скоринга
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
                        new XAttribute("id", "-1"),
                        new XElement("ResponseCapabilities",
                            new XAttribute("CreditReportDetalization", "3"),
                            new XAttribute("SelfRequestInResponse", "true"),
                            new XAttribute("buildScoring", "3"))), humanData
                    /*
                    new XElement("NaturalPersonSubject",
                        new XAttribute("BirthDate", birthDate.ToString("dd.MM.yyyy")),
                        new XElement("Title",
                            new XAttribute("LastName", lastName),
                            new XAttribute("FirstName", firstName),
                            new XAttribute("MiddleName", middleName)),
                        new XElement("IdentificationDocument",
                            new XAttribute("DocTypeID", "1"),
                            new XAttribute("DocSer", docSeria),
                            new XAttribute("DocNum", docNumber),
                            new XAttribute("DocDate", docDate.ToString("dd.MM.yyyy"))))
                    */
                            ));
            }
            // Выполним запрос
            var responseXml = new XmlDocument();
            using (var client = new HttpClient())
            {
                var response = await client.PostAsync(serviceUrl,
                    new StringContent(request.ToString(), Encoding.UTF8, "application/xml"));
                responseXml.LoadXml(await response.Content.ReadAsStringAsync());
            }
            var responseAll = new XmlDocument();
            responseAll.LoadXml("<responseAll />");
            responseAll.DocumentElement.InnerXml += request;
            responseAll.DocumentElement.InnerXml += responseXml.InnerXml;
            
            return responseAll;
        }
    }
}
