using System;
using System.Linq;
using System.Threading.Tasks;
using System.Xml;
using Domain.Models;


namespace Domain.Abstract
{
    public interface IServicesRepository
    {
        IQueryable<TdServices> TdServices { get; }
        IQueryable<TdPrices> TdPrices { get; }
        IQueryable<TdServicesAsyncLog> TdServicesAsyncLog { get; }
        IQueryable<TeAsyncLogAndCode> TeAsyncLogAndCode { get; }
        Task<IQueryable<DbActionModel>> GetActionsAsync(long? userId = null, string ip = null);

        /// <summary>
        /// Возвращает "extended" информацию для определения стоимости услуги сводного отчета
        /// </summary>
        /// <param name="serviceName">Имя сервиса</param>
        /// <param name="userId">Id пользователя в системе</param>
        /// <returns>Возвращвет XML строку с содержимым extended</returns>
        Task<string> GetPaymentInfoAsync(string serviceName, long userId);
        Task<XmlDocument> GetServiceCostAsync(string serviceName, long userId);
        Task<string> GetTicketIdAsync(string serviceName, long userId);
        Task<XmlDocument> GetAccessDataAsync(string accessId);
        Task<XmlDocument> GetPaymentIdAsync(string accessId, long userId, string serviceName, string remoteIpAddress);
        Task<XmlDocument> DispatchPaymentAsync(string inputParam);
        Task<int> InsertNewAsyncRequest(Guid newGuid, string resultType, short serviceId, long userId, string serviceName, string serviceDataXml, int timeOut, long? ticketId);

        int InsertNewRequest(Guid newGuid, string resultType, short serviceId, long userId,
            string serviceName, string serviceDataXml, int timeOut, long? ticketId);
        //Task SaveCreditCalcData(Guid id, decimal result);
        //Task<DateTime?> GetLastFreeCrDate(long userId);
        Task<XmlDocument> GetServiceDescriptionAsync(string serviceName);
        /// <summary>
        /// Получает из БД список платежей пользователя
        /// </summary>
        /// <param name="userId">ID пользователя</param>
        /// <returns>XML с данными</returns>
        Task<XmlDocument> GetUserPaymentsInfo(long userId);
        //Task<int> GetFreeCreditReportsCount(long userId);
        /// <summary>
        /// возвращает оставшееся количество бесплатных отчетов в текущем году для данного hid
        /// </summary>
        /// <param name="hid"></param>
        /// <returns></returns>
        Task<int> GetFreeCreditReportsReminder(long hid);
        /// <summary>
        /// Возвращает тикет для отчета с заданным reportId
        /// </summary>
        /// <param name="reportId"></param>
        /// <returns></returns>
        Task<XmlDocument> GetPaymentTicket(long reportId);
        /// <summary>
        /// Список возможных подписок для услуги в формате XML
        /// </summary>
        /// <param name="serviceName"></param>
        /// <returns></returns>
        Task<XmlDocument> GetSubscriptions(string serviceName);
    }
}
