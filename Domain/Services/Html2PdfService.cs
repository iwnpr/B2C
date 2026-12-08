using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Xml;

namespace Domain.Services
{
    public class Html2PdfService:IHtml2PdfService
    {
        /// <summary>
        /// КО из HTML в PDF. Результат - массив байт.
        /// </summary>
        /// <param name="serviceUrl"></param>
        /// <param name="input"></param>
        /// <returns>Массив байт</returns>
        public async Task<byte[]> GetPdf(string serviceUrl, string input)
        {
            byte[] serviceResponse;
            using (var client = new HttpClient())
            {
                var response = await client.PostAsync(serviceUrl,
                    new StringContent(input, Encoding.UTF8, "text/xml"));
                serviceResponse = await response.Content.ReadAsByteArrayAsync();
            }

            return serviceResponse;
        }


        /// <summary>
        /// КО из HTML в PDF. Результат - строка.
        /// </summary>
        /// <param name="serviceUrl"></param>
        /// <param name="input"></param>
        /// <returns>Строка - файл</returns>
        public async Task<string> GetPdfAsString(string serviceUrl, string input)
        {
            string serviceResponse;
            using (var client = new HttpClient())
            {
                var response = await client.PostAsync(serviceUrl,
                    new StringContent(input, Encoding.UTF8, "text/xml"));
                serviceResponse = await response.Content.ReadAsStringAsync();
            }
            return serviceResponse;
        }
    }
}