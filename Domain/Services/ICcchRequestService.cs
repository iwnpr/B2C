using System.Threading.Tasks;
using System.Xml;
using Domain.Models;

namespace Domain.Services
{
    public interface ICcchRequestService
    {
        Task<XmlDocument> SendCcchRequestAsync(string serviceUrl, Settings settings, string requestType, string code, string login, string password);
        Task<XmlDocument> SendBrfsCcchRequestAsync(string serviceUrl, Settings settings);
    }
}