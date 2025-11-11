using System.Threading.Tasks;

namespace Domain.Services
{
    public interface IHttpExchangeService
    {
        Task HttpExchangeAsyncVoid(string inputXml, string serviceUrl);
    }
}