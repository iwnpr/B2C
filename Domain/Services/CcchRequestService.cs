using System;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;
using Domain.Models;

/*
 <INQ version="1">
<THEADER>
<CreateDate>11.09.2018</CreateDate>
</THEADER>
<TBODY>
<ChangeCode>
<KeyData>
  <KEYNP>
    <FirstName>Игорь</FirstName>
    <LastName>Сенькин</LastName>
    <MiddleName>Валерьевич</MiddleName>
    <DocNumber>1234844850</DocNumber>
    <DocDelivDate>05.01.2017</DocDelivDate>
  </KEYNP>
</KeyData>
<NewCode>QWEERRTY</NewCode>
</ChangeCode>
</TBODY>
</INQ>
 */
namespace Domain.Services
{
    public class CcchRequestService:ICcchRequestService
    {
        public async Task<XmlDocument> SendCcchRequestAsync(string serviceUrl, Settings settings, string requestType, string code, string login, string password)
        {
            var now = DateTime.Now;
            // Соберем XML для запроса в ЦККИ
            var request = XDocument.Parse("<INQ version=\"1\" />");
            if (request.Root != null)
            {
                request.Root.Add(new XElement("THEADER",
                    new XElement("CreateDate", now.ToString("dd.MM.yyyy"))));

                var command = new XElement(requestType);
                request.Root.Add(new XElement("TBODY", command));

                var keyData = new XElement("KeyData",
                    new XElement("KEYNP",
                        new XElement("FirstName", settings.HumanFirstName),
                        new XElement("LastName", settings.HumanLastName),
                        new XElement("MiddleName", settings.HumanMiddleName),
                        new XElement("DocNumber", settings.DocumentSeries + settings.DocumentNumber),
                        new XElement("DocDelivDate", settings.DocumentDate.ToString("dd.MM.yyyy"))));
                command.Add(keyData);

                if(code != null) command.Add(new XElement("NewCode", code));
            }
            // Выполним запрос
            var responseXml = new XmlDocument();
            using (var client = new HttpClient())
            {
                var content = new StringContent(request.ToString(), Encoding.UTF8, "text/xml");
                content.Headers.Add("Login", login);
                MD5 md5 = new MD5CryptoServiceProvider();
                var hashBytes = Encoding.UTF8.GetBytes(password);
                var hash = md5.ComputeHash(hashBytes);
                var passwordHash = Convert.ToBase64String(hash);
                content.Headers.Add("Password-Hash", passwordHash);
                var response = await client.PostAsync(serviceUrl, content);
                responseXml.LoadXml(await response.Content.ReadAsStringAsync());
                /*
                <?xml version="1.0" encoding="utf-8"?><ccch-status version="01.00"><part id="145408" status="0" /></ccch-status>    
                */
            }

            var responseAll = new XmlDocument();
            responseAll.LoadXml("<responseAll />");
            responseAll.DocumentElement.InnerXml += request;
            responseAll.DocumentElement.InnerXml += responseXml.DocumentElement.OuterXml;

            return responseAll;
        }

        public async Task<XmlDocument> SendBrfsCcchRequestAsync(string serviceUrl, Settings settings)
        {
            var now = DateTime.Now;
            // Соберем XML для запроса в ЦККИ
            var request = XDocument.Parse("<INQ version=\"1\" />");
            if (request.Root != null)
            {
                request.Root.Add(new XElement("THEADER",
                    new XElement("CreateDate", now.ToString("dd.MM.yyyy"))));

                var command = new XElement("InquiryBKI");
                request.Root.Add(new XElement("TBODY", command));

                var keyData = new XElement("KeyData",
                    new XElement("KEYNP",
                        new XElement("FirstName", settings.HumanFirstName),
                        new XElement("LastName", settings.HumanLastName),
                        new XElement("MiddleName", settings.HumanMiddleName),
                        new XElement("DocNumber", settings.DocumentSeries + settings.DocumentNumber),
                        new XElement("DocDelivDate", settings.DocumentDate.ToString("dd.MM.yyyy"))));
                command.Add(keyData);
            }
            var requestString = "<ccch-data legal-person-id=\"0\">" + request.ToString() + "</ccch-data>";
            // Выполним запрос
            var responseXml = new XmlDocument();
            using (var client = new HttpClient())
            {
                var content = new StringContent(requestString, Encoding.UTF8, "text/xml");
                //content.Headers.Add("Login", login);
                //MD5 md5 = new MD5CryptoServiceProvider();
                //var hashBytes = Encoding.UTF8.GetBytes(password);
                //var hash = md5.ComputeHash(hashBytes);
                //var passwordHash = Convert.ToBase64String(hash);
                //content.Headers.Add("Password-Hash", passwordHash);
                var response = await client.PostAsync(serviceUrl, content);
                responseXml.LoadXml(await response.Content.ReadAsStringAsync());
                /*
                <?xml version="1.0" encoding="utf-8"?><ccch-status version="01.00"><part id="145408" status="0" /></ccch-status>    
                */
            }

            var responseAll = new XmlDocument();
            responseAll.LoadXml("<responseAll />");
            responseAll.DocumentElement.InnerXml += request;
            responseAll.DocumentElement.InnerXml += responseXml.DocumentElement.OuterXml;
            return responseAll;
        }
    }
}