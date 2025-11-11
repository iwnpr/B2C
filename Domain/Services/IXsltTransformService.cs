using System.Threading.Tasks;
using System.Xml;

namespace Domain.Services
{
    public interface IXsltTransformService
    {
        Task<string> TransformXml(string serviceUrl, XmlDocument requestXml, string xsltFileName);
        Task<string> TransformXmlOld(string serviceUrl, XmlDocument requestXml, string xsltFileName);
    }
}