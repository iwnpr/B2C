using System.Threading.Tasks;
using System.Xml;

namespace Domain.Services
{
    public interface IWebUiService
    {
        Task InsertReportResponseAsync(string service, string ticketId, string request, string response, string extended, long userId);
        Task<string> GetReportsInfo(long userId);
        Task<string> GetReportData(long userId, long reportId);
        Task InsertXmlReportResponseAsync(string message);
        Task InsertExtendedAsync(string message);
        Task<XmlDocument> GetReportsInfoForUser(long userId, string serviceName, string mode);
        Task<XmlDocument> GetCostRequestStatus(long userId);
    }
}