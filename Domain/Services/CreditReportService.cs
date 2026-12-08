using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;

namespace Domain.Services
{
    public class CreditReportService:ICreditReportService
    {
        public async Task<XmlDocument> GetCreditReportAsync(string firstName, string middleName, string lastName, DateTime birthDate, string docSeria, string docNumber,
            DateTime docDate, string serviceUrl, long userId, int externalClientId)
        {
            var now = DateTime.Now;
            // Соберем XML для запроса кредитного отчета
            var request = XDocument.Parse("<REQUEST version=\"03.00\" />");
            if (request.Root != null)
            {
                if (externalClientId == 2)
                {
                    request.Root.Add(new XElement("HEADER",
                        new XElement("UserID", "0", new XAttribute("UserType", "10"),
                            new XAttribute("ExternalID", userId)),
                        new XElement("UserDescription", "B2C-API-WEB")));
                }
                else
                {
                    request.Root.Add(new XElement("HEADER",
                        new XElement("UserID", "0", new XAttribute("UserType", "10"),
                            new XAttribute("ExternalID", userId)),
                        new XElement("UserDescription", "B2C-API")));
                }

                request.Root.Add(new XElement("BODY",
                    new XElement("RequestAttributes",
                        new XAttribute("id", "-1"),
                        new XElement("ResponseCapabilities",
                            new XAttribute("CreditReportDetalization", "-1"),
                            new XAttribute("SelfRequestInResponse", "true")),
                        new XElement("RequestPurpose", 
                            new XAttribute("type", "3")),
                        new XElement("Consent", 
                            new XAttribute("type", "1"), 
                            new XAttribute("RequestorResponsibility", "true"), 
                            new XAttribute("IssueDate", now.ToString("dd.MM.yyyy")), 
                            new XAttribute("ExpiryDate", now.AddMonths(2).ToString("dd.MM.yyyy")))),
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
            responseAll.DocumentElement.InnerXml += responseXml.DocumentElement.OuterXml;

            return responseAll;
        }


        public async Task<XmlDocument> GetCreditReportAsyncNew(XElement humanData, string serviceUrl, long userId, int externalClientId)
        {
            var now = DateTime.Now;
            // Соберем XML для запроса кредитного отчета
            var request = XDocument.Parse("<REQUEST version=\"03.00\" />");
            if (request.Root != null)
            {
                if (externalClientId == 2)
                {
                    request.Root.Add(new XElement("HEADER",
                        new XElement("UserID", "0", new XAttribute("UserType", "10"),
                            new XAttribute("ExternalID", userId)),
                        new XElement("UserDescription", "B2C-API-WEB")));
                }
                else
                {
                    request.Root.Add(new XElement("HEADER",
                        new XElement("UserID", "0", new XAttribute("UserType", "10"),
                            new XAttribute("ExternalID", userId)),
                        new XElement("UserDescription", "B2C-API")));
                }

                /*
                var npElement = new XElement("NaturalPersonSubject",
                    new XAttribute("BirthDate", birthDate.ToString("dd.MM.yyyy")));
                npElement.SetValue(humanData);
                */
                request.Root.Add(new XElement("BODY",
                    new XElement("RequestAttributes",
                        new XAttribute("id", "-1"),
                        new XElement("ResponseCapabilities",
                            new XAttribute("CreditReportDetalization", "-1"),
                            new XAttribute("SelfRequestInResponse", "true")),
                        new XElement("RequestPurpose",
                            new XAttribute("type", "3")),
                        new XElement("Consent",
                            new XAttribute("type", "1"),
                            new XAttribute("RequestorResponsibility", "true"),
                            new XAttribute("IssueDate", now.ToString("dd.MM.yyyy")),
                            new XAttribute("ExpiryDate", now.AddMonths(2).ToString("dd.MM.yyyy")))),
                    humanData
                    /*new XElement("NaturalPersonSubject",
                        new XAttribute("BirthDate", birthDate.ToString("dd.MM.yyyy"))
                        /*,
                        new XElement("Title",
                            new XAttribute("LastName", lastName),
                            new XAttribute("FirstName", firstName),
                            new XAttribute("MiddleName", middleName)),
                        new XElement("IdentificationDocument",
                            new XAttribute("DocTypeID", "1"),
                            new XAttribute("DocSer", docSeria),
                            new XAttribute("DocNum", docNumber),
                            new XAttribute("DocDate", docDate.ToString("dd.MM.yyyy")))
                         //, humanDataList + humanDocumentsList
                        )*/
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
            responseAll.DocumentElement.InnerXml += responseXml.DocumentElement.OuterXml;

            return responseAll;
        }

        /// <summary>
        /// Универсальный запрос в сервис. На входе - строка, содержащая XML запроса
        /// </summary>
        /// <param name="inputXml"></param>
        /// <param name="serviceUrl"></param>
        /// <param name="userId"></param>
        /// <returns></returns>
        public async Task<XmlDocument> GetCreditReportForComplexReportAsync(string inputXml, string serviceUrl, long userId)
        {
            var responseXml = new XmlDocument();
            using (var client = new HttpClient())
            {
                var response = await client.PostAsync(serviceUrl, new StringContent(inputXml, Encoding.UTF8, "application/xml"));
                var responseString = await response.Content.ReadAsStringAsync();
                responseXml.LoadXml(responseString);
            }
            return responseXml;
        }



        //**********************************//
        public async Task<XmlDocument> GetCreditReportPDFAsync(XElement humanData, string serviceUrl, long userId, int externalClientId)
        {
            var now = DateTime.Now;
            // Соберем XML для запроса кредитного отчета
            var request = XDocument.Parse("<REQUEST version=\"03.00\" />");
            if (request.Root != null)
            {
                if (externalClientId == 2)
                {
                    request.Root.Add(new XElement("HEADER",
                        new XElement("UserID", "0", new XAttribute("UserType", "10"),
                            new XAttribute("ExternalID", userId)),
                        new XElement("UserDescription", "B2C-API-WEB")));
                }
                else
                {
                    request.Root.Add(new XElement("HEADER",
                        new XElement("UserID", "0", new XAttribute("UserType", "10"),
                            new XAttribute("ExternalID", userId)),
                        new XElement("UserDescription", "B2C-API")));
                }

                /*
                var npElement = new XElement("NaturalPersonSubject",
                    new XAttribute("BirthDate", birthDate.ToString("dd.MM.yyyy")));
                npElement.SetValue(humanData);
                */
                request.Root.Add(new XElement("BODY",
                    new XElement("RequestAttributes",
                        new XAttribute("id", "-1"),
                        new XElement("ResponseCapabilities",
                            new XAttribute("CreditReportDetalization", "-1"),
                            new XAttribute("getReportWithAmp", "true"),
                            new XAttribute("SelfRequestInResponse", "true")),
                        new XElement("RequestPurpose",
                            new XAttribute("type", "3")),
                        new XElement("Consent",
                            new XAttribute("type", "1"),
                            new XAttribute("RequestorResponsibility", "true"),
                            new XAttribute("IssueDate", now.ToString("dd.MM.yyyy")),
                            new XAttribute("ExpiryDate", now.AddMonths(2).ToString("dd.MM.yyyy")))),
                    humanData
                /*new XElement("NaturalPersonSubject",
                    new XAttribute("BirthDate", birthDate.ToString("dd.MM.yyyy"))
                    /*,
                    new XElement("Title",
                        new XAttribute("LastName", lastName),
                        new XAttribute("FirstName", firstName),
                        new XAttribute("MiddleName", middleName)),
                    new XElement("IdentificationDocument",
                        new XAttribute("DocTypeID", "1"),
                        new XAttribute("DocSer", docSeria),
                        new XAttribute("DocNum", docNumber),
                        new XAttribute("DocDate", docDate.ToString("dd.MM.yyyy")))
                     //, humanDataList + humanDocumentsList
                    )*/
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
            responseAll.DocumentElement.InnerXml += responseXml.DocumentElement.OuterXml;

            return responseAll;
        }


        //**********************************//



    }
}
