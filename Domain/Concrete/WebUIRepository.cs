using Domain.Abstract;
using System;
using System.Data;
using Microsoft.Data.SqlClient;
using Domain.Models;
using System.Linq;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;
using Domain.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Domain.Concrete
{
    // ReSharper disable once InconsistentNaming
    public class WebUiRepository : IWebUiRepository
    {
        private readonly BureauWebUIContext _context;
        private readonly ILogger<WebUiRepository> _logger;

        #region Constructors

        public WebUiRepository(BureauWebUIContext context, ILogger<WebUiRepository> logger)
        {
            _context = context;
            _logger = logger;
        }

        #endregion

        /// <summary>
        /// Список активных кодов подтверждений
        /// </summary>
        public IQueryable<TeConfirmationList> Confirmations => _context.TeConfirmationList;

        public async Task<int> SaveConfirmationAsync(TeConfirmationList confirmation)
        {
            var dbEntry = await _context.TeConfirmationList.FindAsync(confirmation.KeyId);

            if (dbEntry != null)
            {
                dbEntry.Count = confirmation.Count;
            }
            else
            {
                _context.TeConfirmationList.Add(confirmation);
            }

            return await _context.SaveChangesAsync();
        }

        public async Task<TeConfirmationList> DeleteConfirmationAsync(long id)
        {
            var dbEntry = await _context.TeConfirmationList.FindAsync(id);

            if (dbEntry == null) return null;

            _context.TeConfirmationList.Remove(dbEntry);
            await _context.SaveChangesAsync();

            return dbEntry;
        }

        /// <summary>
        /// Список типов кодов подтверждения
        /// </summary>
        public IQueryable<TrConfirmationType> ConfirmationTypes => _context.TrConfirmationType;

        /// <summary>
        /// Запуск сохранения результатов работы сервисов (pen_insertSubjectRequest) (Использует контекст)
        /// </summary>
        public async Task InsertReportResponseAsync(string service, string ticketId, string request, string response, string extended, long userId)
        {
            var message = $"<data mobileClient=\"1\" user-id=\"{userId}\" service=\"{service}\" ticket-id=\"{ticketId}\"><request>{request}</request>" +
                          $"<response>{response}</response><eXtended>{extended}</eXtended></data>";
            //using (var connection = (SqlConnection)_context.Database.GetDbConnection())
            //{
            var connection = (SqlConnection) _context.Database.GetDbConnection();
            connection.Open();
            using (var command = new SqlCommand("[dbo].[pen_insertSubjectRequest]", connection) { CommandType = CommandType.StoredProcedure })
            {
                command.Parameters.Add("data", SqlDbType.Xml).Value = message;
                await command.ExecuteNonQueryAsync();
            }
            connection.Close();
            //}
        }

        /// <summary>
        /// Запись в БД ответа на запрос КИ. Необходимо для записи (дополнения) ответа PDF файлом отчета.  
        /// </summary>
        /// <param name="response">ответ с PDF-ом</param>
        /// <param name="reportId">ID отчета в te_requestsFromSubjects</param>
        /// <returns></returns>
        public async Task InsertResponseAsync(string response, long reportId)
        {
            var message = $"<data report-id=\"{reportId}\" ><response>{response}</response></data>";
            var connection = (SqlConnection)_context.Database.GetDbConnection();
            connection.Open();
            using (var command = new SqlCommand("[dbo].[pen_updateReportResponse]", connection) { CommandType = CommandType.StoredProcedure })
            {
                command.Parameters.Add("data", SqlDbType.Xml).Value = message;
                await command.ExecuteNonQueryAsync();
            }
            connection.Close();
        }


        /// <summary>
        /// Использует контекст.
        /// </summary>
        /// <param name="userId"></param>
        /// <returns></returns>
        public async Task<string> GetReportsInfo(long userId)
        {
            var tempBuffer = string.Empty;
            var message = $"<pack request-method=\"update-session-items\" mode=\"refresh-all\" natural-person-id=\"{userId}\" application-id=\"10\" />";
            var connection = (SqlConnection)_context.Database.GetDbConnection();
            connection.Open();
            using (var command = new SqlCommand("[dbo].[pex_dispatchWebUI]", connection) { CommandType = CommandType.StoredProcedure })
            {
                command.Parameters.Add("request", SqlDbType.Xml).Value = message;
                try
                {
                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            tempBuffer += reader[0];
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Ошибка при получении списка отчетов пользователя {UserId}.", userId);
                    return null;
                }
            }
            connection.Close();
            return tempBuffer;
        }


        /// <summary>
        /// Получение данных отчета (запроса). Использует контекст. Не годится для "асинхронных" кусков кода (путаница в терминологии - "асинхронные" - те,
        /// которые выполняются в неконтролируемых тасках). 
        /// Происходит это потому, что контекст репозитория существует только тогда, когда работает метод контроллера.
        /// При выходе из метода контроллера контекст уничтожается. Делаю дубль в сервисе (IWebUiService.cs). 
        /// </summary>
        /// <param name="userId"></param>
        /// <param name="reportId"></param>
        /// <returns></returns>
        public async Task<string> GetReportData(long userId, long reportId)
        {
            var tempBuffer = string.Empty;
            var message = $"<request id=\"{reportId}\" user-id=\"{userId}\" access-level = \"1\" />";
            var connection = (SqlConnection)_context.Database.GetDbConnection();
            connection.Open();
            try
            {
                using (var command = new SqlCommand("[dbo].[pex_getResponseService]", connection)
                    {CommandType = CommandType.StoredProcedure})
                {
                    command.Parameters.Add("idRequestFromSubjects", SqlDbType.Xml).Value = message;
                    using (var reader = command.ExecuteReader())
                    {
                        while (await reader.ReadAsync())
                        {
                            tempBuffer += reader[0];
                        }
                    }
                }
            }
            finally
            {
                connection.Close();
            }

            return tempBuffer;
        }

        public async Task<string> GetAgentReportData(long userId, long reportId, short typeId)
        {
            var tempBuffer = string.Empty;
            var message = $"<request id=\"{reportId}\" user-id=\"{userId}\" access-level = \"1\" typeId=\"{typeId}\" />";
            var connection = (SqlConnection)_context.Database.GetDbConnection();
            connection.Open();
            try
            {
                using (var command = new SqlCommand("[dbo].[pex_getResponseService]", connection)
                    { CommandType = CommandType.StoredProcedure })
                {
                    command.Parameters.Add("idRequestFromSubjects", SqlDbType.Xml).Value = message;
                    using (var reader = command.ExecuteReader())
                    {
                        while (await reader.ReadAsync())
                        {
                            tempBuffer += reader[0];
                        }
                    }
                }
            }
            finally
            {
                connection.Close();
            }

            return tempBuffer;
        }


        public async Task<XmlDocument> GetSubscriptionInfoAsync(long userId)
        {
            var outXml = new XmlDocument();
            var tempBuffer = "";
            var message = $"<pack request-method=\"dispatch-alert-subscription\" mode=\"query-parameters\" natural-person-id=\"{userId}\" />";
            var connection = (SqlConnection)_context.Database.GetDbConnection();
            connection.Open();
            using (var command = new SqlCommand("[dbo].[pex_dispatchWebUI]", connection) { CommandType = CommandType.StoredProcedure })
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

        public async Task<XmlDocument> DeleteAlertSubscriptionAsync(long userId)
        {
            /*
             <pack natural-person-id="7386" mode="set-parameters" request-method="dispatch-alert-subscription"><parameters subscription-operation="delete-alert-subscription"/></pack>
             */
            var outXml = new XmlDocument();
            var tempBuffer = "";
            var message = $"<pack natural-person-id=\"{userId}\" mode=\"set-parameters\" request-method=\"dispatch-alert-subscription\">" +
                          $"<parameters subscription-operation=\"delete-alert-subscription\"/></pack>";
            var connection = (SqlConnection)_context.Database.GetDbConnection();
            connection.Open();
            try
            {
                using (var command = new SqlCommand("[dbo].[pex_dispatchWebUI]", connection)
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
            finally
            {
                connection.Close();
            }

            outXml.LoadXml(tempBuffer);
            return outXml;
        }

        public async Task<XmlDocument> SetSubscriptionParametersAsync(string inputXml)
        {
            var outXml = new XmlDocument();
            var tempBuffer = "";
            var connection = (SqlConnection)_context.Database.GetDbConnection();
            connection.Open();
            using (var command = new SqlCommand("[dbo].[pex_dispatchWebUI]", connection) { CommandType = CommandType.StoredProcedure })
            {
                command.Parameters.Add("request", SqlDbType.Xml).Value = inputXml;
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

        public async Task<XmlDocument> GetEsiaUserData(Guid guid)
        {
            string inputXml = $"<request query-type=\"esia-get-code\" code=\"{guid}\"></request>";
            var outXml = new XmlDocument();
            var tempBuffer = "";
            var connection = (SqlConnection)_context.Database.GetDbConnection();
            connection.Open();
            try
            {
                using (var command = new SqlCommand("[dbo].[pex_queryTemporaryCode]", connection)
                    {CommandType = CommandType.StoredProcedure})
                {
                    command.Parameters.Add("queryParameters", SqlDbType.Xml).Value = inputXml;
                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            tempBuffer += reader[0];
                        }
                    }
                }
            }
            finally
            {
                connection.Close();
            }
            outXml.LoadXml(tempBuffer);
            return outXml;
        }

        public async Task DeleteEsiaUserData(Guid guid)
        {
            string inputXml = $"<request query-type=\"esia-delete-code\" code=\"{guid}\"></request>";
            var outXml = new XmlDocument();
            var tempBuffer = "";
            var connection = (SqlConnection)_context.Database.GetDbConnection();
            connection.Open();
            try
            {
                using (var command = new SqlCommand("[dbo].[pex_queryTemporaryCode]", connection)
                    { CommandType = CommandType.StoredProcedure })
                {
                    command.Parameters.Add("queryParameters", SqlDbType.Xml).Value = inputXml;
                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            tempBuffer += reader[0];
                        }
                    }
                }
            }
            finally
            {
                connection.Close();
            }
            outXml.LoadXml(tempBuffer);
        }


        public async Task ClearTrafficLightData(long userId)
        {
            string inputXml = $"<traffic-light-data user-id=\"{userId}\" mode=\"delete\" />";
            var connection = (SqlConnection)_context.Database.GetDbConnection();
            connection.Open();
            try
            {
                using (var command = new SqlCommand("[dbo].[pex_dispatchTrafficLightData]", connection)
                    {CommandType = CommandType.StoredProcedure})
                {
                    command.Parameters.Add("data", SqlDbType.Xml).Value = inputXml;
                    await command.ExecuteNonQueryAsync();
                }
            }
            catch(Exception ex)
            {
                _logger.LogError(ex,"ClearTrafficLightData Error: " + ex.Message);
            }
            finally
            {
                connection.Close();
            }
        }

        public async Task<XmlDocument> GetUsersForHid(XmlDocument input)
        {
            var connection = (SqlConnection)_context.Database.GetDbConnection();
            var outXml = new XmlDocument();
            var tempBuffer = "";
            connection.Open();
            try
            {
                using (var command = new SqlCommand("[dbo].[pex_getAgentReportsList]", connection)
                    { CommandType = CommandType.StoredProcedure })
                {
                    command.Parameters.Add("request", SqlDbType.Xml).Value = input.InnerXml;
                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            tempBuffer += reader[0];
                        }
                    }

                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,"GetUsersForHid Error: " + ex.Message);
                return null;
            }
            finally
            {
                connection.Close();
            }

            try
            {
                outXml.LoadXml(tempBuffer);
            }
            catch (Exception e)
            {
                _logger.LogError(e, "Ошибка при разборе списка отчетов пользователей.");
                throw;
            }
            
            return outXml;
        }

        public async Task<XDocument> InsertSupportTicket(string ticketSubject, long userId, string userEmail, string question)
        {
            var request = new XDocument(new XDeclaration("1.0", "utf-8", null),
                new XElement("ticket-info", question,
                    new XAttribute("ticket-subject", ticketSubject ?? string.Empty),
                    new XAttribute("user-id", userId),
                    new XAttribute("user-email", userEmail ?? string.Empty)));
            
            var connection = (SqlConnection)_context.Database.GetDbConnection();

            using (var command = new SqlCommand("\"pex_insertSupportTicket\"", connection)
            {
                CommandType = CommandType.StoredProcedure
            })
            {
                command.Parameters.Add("data", SqlDbType.Xml).Value = request.ToString();
                
                try
                {
                    await connection.OpenAsync();
                    var response = await command.ExecuteScalarAsync();
                    switch (response)
                    {
                        case string s:
                            return XDocument.Parse(s);
                        default:
                            return null;
                    }
                }
                finally
                {
                    connection.Close();
                }
            }
        }

    }
}
