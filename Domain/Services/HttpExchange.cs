using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Xml;

namespace Domain.Services
{
    public class HttpExchange:IHttpExchangeService
    {
        /// <summary>
        /// Универсальный запрос в HTTP сервис. На входе - строка, содержащая XML запроса. Ничего не возвращает.
        /// </summary>
        /// <param name="inputXml"></param>
        /// <param name="serviceUrl"></param>
        public async Task HttpExchangeAsyncVoid(string inputXml, string serviceUrl)
        {
            var responseXml = new XmlDocument();
            using (var client = new HttpClient())
            {
                var response = await client.PostAsync(serviceUrl, new StringContent(inputXml, Encoding.UTF8, "application/xml"));
                await response.Content.ReadAsStringAsync();
            }
        }
    }
}