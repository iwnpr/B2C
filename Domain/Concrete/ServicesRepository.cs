using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Xml;
using Microsoft.EntityFrameworkCore;
using Domain.Abstract;
using Domain.Data;
using Domain.Models;
using Microsoft.Extensions.Logging;

namespace Domain.Concrete
{
    /// <summary>
    /// Класс работы с акциями
    /// </summary>
    public class ServicesRepository : IServicesRepository
    {
        private readonly BureauServicesContext _context;
        private readonly ILogger<ServicesRepository> _logger;

        #region Constructors
        public ServicesRepository(BureauServicesContext context, ILogger<ServicesRepository> logger)
        {
            _context = context;
            //_context.Database.SetCommandTimeout(60); //TODO  - Подумать!!!!
            _logger = logger;

        }
        #endregion

        public IQueryable<TdServices> TdServices => _context.TdServices;

        public IQueryable<TdPrices> TdPrices => _context.TdPrices;

        public IQueryable<TdServicesAsyncLog> TdServicesAsyncLog => _context.TdServicesAsyncLog;

        public IQueryable<TeAsyncLogAndCode> TeAsyncLogAndCode => _context.TeAsyncLogAndCode;

        /*
        public async Task SaveCreditCalcData(Guid id, decimal result)
        {
            var entity = new TdServicesAsyncLog();
            try
            {
                entity = await _context.TdServicesAsyncLog.FirstOrDefaultAsync(p => p.Guid == id);
            }
            catch (Exception ex)
            {
                var iuy = ex.Message;
                var ouiy = iuy;
            }
            entity.ResultValue = result.ToString(CultureInfo.InvariantCulture);
            _context.TdServicesAsyncLog.Update(entity);
            await _context.SaveChangesAsync();
        }
        */


        public async Task<int> InsertNewAsyncRequest(Guid newGuid, string resultType, short serviceId, long userId, string serviceName, string serviceDataXml, int timeOut, long? ticketId)
        {
            var newRecord = new TdServicesAsyncLog
            {
                Guid = newGuid,
                ResultType = resultType,
                ServiceId = serviceId,
                UserId = userId,
                Inserted = DateTime.Now,
                ServiceName = serviceName,
                InputData = serviceDataXml,
                TimeOut = timeOut,
                TicketId = ticketId
            };
            _context.TdServicesAsyncLog.Add(newRecord);
            return await _context.SaveChangesAsync();
        }

        public int InsertNewRequest(Guid newGuid, string resultType, short serviceId, long userId, string serviceName, string serviceDataXml, int timeOut, long? ticketId)
        {
            var newRecord = new TdServicesAsyncLog
            {
                Guid = newGuid,
                ResultType = resultType,
                ServiceId = serviceId,
                UserId = userId,
                Inserted = DateTime.Now,
                ServiceName = serviceName,
                InputData = serviceDataXml,
                TimeOut = timeOut,
                TicketId = ticketId
            };
            _context.TdServicesAsyncLog.Add(newRecord);
            return _context.SaveChanges();
        }

        public async Task<IQueryable<DbActionModel>> GetActionsAsync(long? userId = null, string ip = null)
        {
            var dbRequest = new XmlDocument();
            dbRequest.LoadXml("<request req-type=\"list-actions\" />");

            if (userId != null)
            {
                var userIdAttribute = dbRequest.CreateAttribute("user-id");
                userIdAttribute.Value = userId.ToString();
                dbRequest.DocumentElement.Attributes.Append(userIdAttribute);
            }

            if (ip != null)
            {
                var remoteHostAtributre = dbRequest.CreateAttribute("remote-host");
                remoteHostAtributre.Value = ip;
                dbRequest.DocumentElement.Attributes.Append(remoteHostAtributre);
            }

            var tempBuffer = string.Empty;

            //using (var connection = (SqlConnection) _context.Database.GetDbConnection())
            //{
                var connection = (SqlConnection) _context.Database.GetDbConnection();
                connection.Open();

                using (var command = new SqlCommand("[dbo].[pex_dispatchActions]", connection) { CommandType = CommandType.StoredProcedure })
                {
                    command.Parameters.Add("param", SqlDbType.Xml).Value = dbRequest.InnerXml;

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            tempBuffer += reader[0];
                        }
                    }
                }
                connection.Close();
            //}

            var dbResponse = new XmlDocument();
            dbResponse.LoadXml(tempBuffer);

            var actionList = new List<DbActionModel>();

            foreach (XmlNode item in dbResponse.DocumentElement.SelectNodes("/actions[1]/action"))
            {
                var description = item.SelectSingleNode("description");
                var shortImage = item.SelectSingleNode("short-image");
                var fullImage = item.SelectSingleNode("full-image");

                /*var element = new DbActionModel
                {
                    Id = long.Parse(item.Attributes["id"].Value),
                    Type = item.Attributes["type"].Value,
                    ServiceId = short.Parse(item.Attributes["service-id"].Value),
                    Title = description.Attributes["head-text"].Value,
                    Description = description.Attributes["short-text"].Value,
                    Text = description.InnerText,
                    ImageSmall = shortImage?.InnerText,
                    Image = fullImage?.InnerText
                };
                */
                var element = new DbActionModel();
                var elementId = item.Attributes["id"];
                if (elementId != null) element.Id = long.Parse(elementId.Value);
                var elementType = item.Attributes["type"];
                if (elementType != null) element.Type = elementType.Value;

                var elementServiceId = item.Attributes["service-id"];
                if (elementServiceId != null && elementServiceId.Value != "") element.ServiceId = short.Parse(elementServiceId.Value);

                if (description != null)
                {
                    var elementTitle = description.Attributes["head-text"];
                    if (elementTitle != null) element.Title = elementTitle.Value;

                    var elementDescription = description.Attributes["short-text"];
                    if (elementDescription != null) element.Description = elementDescription.Value;

                    element.Text = description.InnerText;
                }
                element.ImageSmall = shortImage?.InnerText;
                element.Image = fullImage?.InnerText;

                if (!actionList.Contains(element))
                    actionList.Add(element);
            }

            return actionList.AsQueryable();
        }


        public async Task<XmlDocument> GetServiceCostAsync(string serviceName, long userId)
        {
            var tempBuffer = string.Empty;
            var message = $"<request service-name=\"{serviceName}\" user-id=\"{userId}\" />";
            var connection = (SqlConnection)_context.Database.GetDbConnection();
            connection.Open();
            using (var command = new SqlCommand("[dbo].[pex_getServicePaymentData]", connection) { CommandType = CommandType.StoredProcedure })
            {
                command.Parameters.Add("request", SqlDbType.Xml).Value = message;
                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        tempBuffer += reader[0];
                    }
                }
            }
            connection.Close();
            XmlDocument dbResponse = new XmlDocument();
            dbResponse.LoadXml(tempBuffer);
            return dbResponse;
        }

        public async Task<XmlDocument> GetServiceDescriptionAsync(string serviceName)
        {
            var tempBuffer = string.Empty;
            var message = $"<request service-name=\"{serviceName}\" />";
            var connection = (SqlConnection)_context.Database.GetDbConnection();
            connection.Open();
            using (var command = new SqlCommand("[dbo].[pex_getServiceDescription]", connection) { CommandType = CommandType.StoredProcedure })
            {
                command.Parameters.Add("request", SqlDbType.Xml).Value = message;
                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        tempBuffer += reader[0];
                    }
                }
            }
            connection.Close();
            XmlDocument dbResponse = new XmlDocument();
            dbResponse.LoadXml(tempBuffer);
            return dbResponse;
        }

        public async Task <string> GetPaymentInfoAsync(string serviceName, long userId)
        {
            var tempBuffer = string.Empty;
            var message = $"<request service-name=\"{serviceName}\" user-id=\"{userId}\" mode=\"check\"/>";
            //using (var connection = (SqlConnection)_context.Database.GetDbConnection())
            //{  //using уничтожает объект connection. Вероятно объект передается по ссылке?
                var connection = (SqlConnection) _context.Database.GetDbConnection();
                connection.Open();
                using (var command = new SqlCommand("[dbo].[pex_verifyPaymentTicketInfo]", connection) { CommandType = CommandType.StoredProcedure })
                {
                    command.Parameters.Add("request", SqlDbType.Xml).Value = message;
                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            tempBuffer += reader[0];
                        }
                    }
                }
                connection.Close();
            //}
            return tempBuffer;
        }

        /// <summary>
        /// Получить TicketID для услуги
        /// </summary>
        public async Task<string> GetTicketIdAsync(string serviceName, long userId)
        {
            var tempBuffer = string.Empty;
            var message = $"<request user-id=\"{userId}\" service-name=\"{serviceName}\" mode=\"query-ticket\" />";
            var connection = (SqlConnection)_context.Database.GetDbConnection();
            connection.Open();
            using (var command = new SqlCommand("[dbo].[pex_verifyPaymentTicketInfo]", connection) { CommandType = CommandType.StoredProcedure })
            {
                command.Parameters.Add("request", SqlDbType.Xml).Value = message;
                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        tempBuffer += reader[0];
                    }
                }
            }
            connection.Close();
            return tempBuffer;
        }

        /// <summary>
        /// Получение настроек платежной системы из БД
        /// </summary>
        /// <param name="accessId">Id настройки в таблице [bureauServices].[dbo].[tr_accessData]</param>
        /// <returns></returns>
        public async Task<XmlDocument> GetAccessDataAsync(string accessId)
        {
            var outXml = new XmlDocument();
            var tempBuffer = "";
            var message = $"<request access-id=\"{accessId}\" />";
            var connection = (SqlConnection)_context.Database.GetDbConnection();
            connection.Open();
            using (var command = new SqlCommand("[dbo].[pex_getAccessData]", connection) { CommandType = CommandType.StoredProcedure })
            {
                command.Parameters.Add("request", SqlDbType.Xml).Value = message;
                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        tempBuffer += reader[0];
                    }
                }
            }
            connection.Close();
            outXml.LoadXml(tempBuffer);
            return outXml;
        }


        public async Task<XmlDocument> GetPaymentIdAsync(string accessId, long userId, string serviceName, string remoteIpAddress)
        {
            var outXml = new XmlDocument();
            var tempBuffer = "";
            var message = $"<payment user-id=\"{userId}\" access-id=\"{accessId}\" service-name=\"{serviceName}\" remote-host=\"{remoteIpAddress}\" />";
            var connection = (SqlConnection)_context.Database.GetDbConnection();
            connection.Open();
            using (var command = new SqlCommand("[dbo].[pex_dispatchPayment]", connection) { CommandType = CommandType.StoredProcedure })
            {
                command.Parameters.Add("payment", SqlDbType.Xml).Value = message;
                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        tempBuffer += reader[0];
                    }
                }
            }
            connection.Close();
            outXml.LoadXml(tempBuffer);
            return outXml;
        }

        public async Task<XmlDocument> DispatchPaymentAsync(string inputParam)
        {
            var outXml = new XmlDocument();
            var tempBuffer = "";
            var connection = (SqlConnection)_context.Database.GetDbConnection();
            connection.Open();
            using (var command = new SqlCommand("[dbo].[pex_dispatchPayment]", connection) { CommandType = CommandType.StoredProcedure })
            {
                command.Parameters.Add("payment", SqlDbType.Xml).Value = inputParam;
                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        tempBuffer += reader[0];
                    }
                }
            }
            connection.Close();
            outXml.LoadXml(tempBuffer);
            return outXml;
        }

/*
        public async Task<DateTime?> GetLastFreeCrDate(long userId)
        {
            DateTime? outData = null;
            var connection = (SqlConnection)_context.Database.GetDbConnection();
            connection.Open();
            var request = "SELECT TOP(1) [creationDatetime] FROM [bureauServices].[dbo].[te_payment] " +
                          $"where serviseName = 'credit-report-for-subject' and userId = {userId} and idPaymentService = -111 order by keyId desc";
            using (var command = new SqlCommand(request, connection) { CommandType = CommandType.Text })
            {
                outData = (DateTime?)await command.ExecuteScalarAsync();
            }
            connection.Close();
            return outData;

        }
*/
        /*
        public async Task<int> GetFreeCreditReportsCount(long userId)
        {
            var outXml = new XmlDocument();
            var tempBuffer = "";
            var message = $"<request user-id=\"{userId}\" />";
            var connection = (SqlConnection)_context.Database.GetDbConnection();
            connection.Open();
            using (var command = new SqlCommand("[dbo].[pex_getFreeCreditReportsCount]", connection) { CommandType = CommandType.StoredProcedure })
            {
                command.Parameters.Add("request", SqlDbType.Xml).Value = message;
                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        tempBuffer += reader[0];
                    }
                }
            }
            connection.Close();
            outXml.LoadXml(tempBuffer);
            return int.Parse(outXml.DocumentElement.GetAttribute("count"));
        }
        */
        public async Task<int> GetFreeCreditReportsReminder(long hid)
        {
            var outXml = new XmlDocument();
            var tempBuffer = "";
            var message = $"<request mode=\"count\" hId =\"{hid}\"/>";
            var connection = (SqlConnection)_context.Database.GetDbConnection();
            connection.Open();
            using (var command = new SqlCommand("[dbo].[pex_workingWithNPFreeReports]", connection) { CommandType = CommandType.StoredProcedure })
            {
                command.Parameters.Add("requestXml", SqlDbType.Xml).Value = message;
                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        tempBuffer += reader[0];
                    }
                }
            }
            connection.Close();
            outXml.LoadXml(tempBuffer);
            return int.Parse(outXml.DocumentElement.GetAttribute("count"));
        }


        public async Task<XmlDocument> GetUserPaymentsInfo(long userId)
        {
            var outXml = new XmlDocument();
            var tempBuffer = "";
            var message = $"<payment user-id=\"{userId}\"  use-details=\"true\" />";
            var connection = (SqlConnection)_context.Database.GetDbConnection();
            connection.Open();
            using (var command = new SqlCommand("[dbo].[pex_getPaymentInfo]", connection) { CommandType = CommandType.StoredProcedure })
            {
                command.Parameters.Add("payment", SqlDbType.Xml).Value = message;
                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        tempBuffer += reader[0];
                    }
                }
            }
            connection.Close();
            if (tempBuffer == "") return null;
            outXml.LoadXml(tempBuffer);
            return outXml;
        }


        public async Task<XmlDocument> GetPaymentTicket(long reportId)
        {
            var outXml = new XmlDocument();
            var tempBuffer = "";
            var message = $"<request report-id=\"{reportId}\" />";
            var connection = (SqlConnection)_context.Database.GetDbConnection();
            connection.Open();
            try
            {
                using (var command = new SqlCommand("[dbo].[pex_getPaymentTicket]", connection)
                    {CommandType = CommandType.StoredProcedure})
                {
                    command.Parameters.Add("request", SqlDbType.Xml).Value = message;
                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            tempBuffer += reader[0];
                        }
                    }
                }
            }
            catch (Exception e)
            {
                _logger.LogError("GetPaymentTicket error:" + e.Message);
                return null;
            }
            finally
            {
                connection.Close();
            }

            if (tempBuffer == "") return null;
            try
            {
                outXml.LoadXml(tempBuffer);
            }
            catch (Exception e)
            {
                _logger.LogError("GetPaymentTicket data error:" + e.Message);
                _logger.LogError("data:" + tempBuffer);
            }

            return outXml;
        }

        public async Task<XmlDocument> GetSubscriptions(string serviceName) 
        {
            var outXml = new XmlDocument();
            var tempBuffer = "";
            var message = $"<request service-name=\"{serviceName}\" />";
            var connection = (SqlConnection)_context.Database.GetDbConnection();
            connection.Open();
            try
            {
                using (var command = new SqlCommand("[dbo].[pex_getSubscriptionsForService]", connection)
                    { CommandType = CommandType.StoredProcedure })
                {
                    command.Parameters.Add("request", SqlDbType.Xml).Value = message;
                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            tempBuffer += reader[0];
                        }
                    }
                }
            }
            catch (Exception e)
            {
                var errMessage = e.Message;
                var t = errMessage;
            }
            finally
            {
                connection.Close();
            }

            if (tempBuffer == "") return null;
            outXml.LoadXml(tempBuffer);
            return outXml;
        }
    }
}
