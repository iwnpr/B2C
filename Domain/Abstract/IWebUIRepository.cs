using System;
using System.Linq;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;
using Domain.Models;

namespace Domain.Abstract
{
    public interface IWebUiRepository
    {
        IQueryable<TeConfirmationList> Confirmations { get; }
        Task<int> SaveConfirmationAsync(TeConfirmationList confirmation);
        Task<TeConfirmationList> DeleteConfirmationAsync(long id);
        IQueryable<TrConfirmationType> ConfirmationTypes { get; }
        Task InsertReportResponseAsync(string service, string ticketId, string request, string response, string extended, long userId);
        Task<string> GetReportsInfo(long userId);
        Task<string> GetReportData(long userId, long reportId);
        Task<string> GetAgentReportData(long userId, long reportId, short typeId);
        //Task<string> GetReportData(long userId, Guid reportId);
        Task <XmlDocument> GetSubscriptionInfoAsync(long userId);
        Task<XmlDocument> SetSubscriptionParametersAsync(string inputXml);
        Task<XmlDocument> DeleteAlertSubscriptionAsync(long userId);
        Task InsertResponseAsync(string response, long reportId);
        Task<XmlDocument> GetEsiaUserData(Guid guid);
        Task DeleteEsiaUserData(Guid guid);
        Task ClearTrafficLightData(long userId);
        Task<XmlDocument> GetUsersForHid(XmlDocument input);
        Task<XDocument> InsertSupportTicket(string ticketSubject, long userId, string userEmail, string question);
    }
}