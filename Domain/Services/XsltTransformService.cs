using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Xml;

namespace Domain.Services
{
    public class XsltTransformService:IXsltTransformService
    {
        public async Task<string> TransformXml(string serviceUrl, XmlDocument requestXml, string xsltFileName)
        {
            var request = new XmlDocument();
            request.LoadXml($"<data xslt-file-name=\"{xsltFileName}\" >{requestXml.InnerXml}</data>");
            // Выполним запрос
            using (var client = new HttpClient())
            {
                var response = await client.PostAsync(serviceUrl, new StringContent(request.InnerXml, Encoding.UTF8, "application/xml"));
                return await response.Content.ReadAsStringAsync();
            }
        }

        public async Task<string> TransformXmlOld(string serviceUrl, XmlDocument requestXml, string xsltFileName)
        {
            var requestUrl = serviceUrl + "?service=np-services&xslt=" + xsltFileName;

            // Выполним запрос
            using (var client = new HttpClient())
            {
                client.Timeout = new TimeSpan(0, 0, 300); 
                var response = await client.PostAsync(requestUrl, new StringContent(requestXml.InnerXml, Encoding.UTF8, "application/xml"));
                return await response.Content.ReadAsStringAsync();
            }
        }
    }
}