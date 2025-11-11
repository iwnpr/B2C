using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;

namespace Domain.Services
{
    public class PayService:IPayService
    {
        /*
         <payment access-id="12" user-id="7036" service-name="credit-report-for-subject" remote-host="::1">
            <request>
                <command>v</command>
                <amount>100</amount>
                <currency>643</currency>
                <description>*</description>
                <language>ru</language>
                <source>WebUI</source>
            </request>
        </payment>        */



        public async Task<XmlDocument> StartTransactionAsync(string remoteAdress,  decimal amount, double userId, string serviceName, string ecomServiceUrl, string redirectUrl, int clientId)
        {
            var clientName = clientId == 2 ? "B2C-API-WEB" : "B2C-API";
            // Соберем XML для запроса
            var request = XDocument.Parse("<payment />");
            if (request.Root != null)
            {
                request.Root.Add(new XAttribute("access-id", "12"), //в исходном тексте "12" - конфигурируемый параметр, но, вроде, все и так работает и в тесте и в бою.
                    new XAttribute("user-id", userId.ToString()), 
                    new XAttribute("service-name", serviceName),
                    new XAttribute("remote-host", remoteAdress)
                    );

                if (redirectUrl != null)
                {
                    request.Root.Add(new XElement("request",
                        new XElement("command", "v"),
                        new XElement("amount", amount.ToString()),
                        new XElement("currency", "643"),
                        new XElement("description", "*"),
                        new XElement("language", "ru"),
                        new XElement("source", clientName),
                        new XElement("redirect-url", redirectUrl)
                    ));
                }
                else
                {
                    request.Root.Add(new XElement("request",
                        new XElement("command", "v"),
                        new XElement("amount", amount.ToString()),
                        new XElement("currency", "643"),
                        new XElement("description", "*"),
                        new XElement("language", "ru"),
                        new XElement("source", clientName)
                    ));
                }
            }
            // Выполним запрос
            var responseXml = new XmlDocument();
            using (var client = new HttpClient())
            {
                //var response = await client.PostAsync("http://private-test.rs-cb.ru/rsb-ecomm-service/request.ashx",
                //new StringContent(request.ToString(), Encoding.UTF8, "application/xml"));
                var response = await client.PostAsync(ecomServiceUrl,
                    new StringContent(request.ToString(), Encoding.UTF8, "application/xml"));
                responseXml.LoadXml(await response.Content.ReadAsStringAsync());
            }
            return responseXml;
        }
    }
}