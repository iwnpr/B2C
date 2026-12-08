using System;
using System.Data;
using Microsoft.Data.SqlClient;
using System.Runtime.Serialization.Formatters;
using System.Threading.Tasks;
using System.Xml;
using Microsoft.Extensions.Logging;

namespace Domain.Services
{
    public class WebUiService: IWebUiService
    {
        private string ConnectionString { get; }
        private readonly ILogger<WebUiService> _logger;

        #region Constructors
        public WebUiService(string connectionString, ILogger<WebUiService> logger)
        {
            ConnectionString = connectionString;
            _logger = logger;
        }
        #endregion

        /// <summary>
        /// Запуск сохранения результатов работы сервисов (pen_insertSubjectRequest) (не использует контекст)
        /// На входе - готовый XML в виде строки
        /// </summary>
        public async Task InsertXmlReportResponseAsync(string message)
        {
            using (var connection = new SqlConnection(ConnectionString))
            {
                connection.Open();
                using (var command =
                    new SqlCommand("[dbo].[pen_insertSubjectRequest]", connection)
                    {
                        CommandType = CommandType.StoredProcedure
                    })
                {
                    command.Parameters.Add("data", SqlDbType.Xml).Value = message;
                    await command.ExecuteNonQueryAsync();
                }
            }
        }

        /// <summary>
        /// Запуск сохранения результатов работы сервисов (pen_insertSubjectRequest) (не использует контекст)
        /// Флаг mobileClient="1" работает только для кредитного отчета и скоринга. Назначение его непонятно.
        /// </summary>
        public async Task InsertReportResponseAsync(string service, string ticketId, string request, string response, string extended, long userId)
        {
            var message = $"<data mobileClient=\"1\" user-id=\"{userId}\" service=\"{service}\" ";
            if (ticketId != null) 
                message += $"ticket-id=\"{ticketId}\" ";

            message += $"><request>{request}</request>" + $"<response>{response}</response>";

            if(extended != null) 
                message += $"<eXtended>{extended}</eXtended>";

            message += "</data>";
            using (var connection = new SqlConnection(ConnectionString))
            {
                connection.Open();
                using (var command =
                    new SqlCommand("[dbo].[pen_insertSubjectRequest]", connection)
                    {
                        CommandType = CommandType.StoredProcedure
                    })
                {
                    command.Parameters.Add("data", SqlDbType.Xml).Value = message;
                    await command.ExecuteNonQueryAsync();
                }
            }
        }


        /// <summary>
        /// Запись extended. На входе - XML с данными.
        /// </summary>
        public async Task InsertExtendedAsync(string message)
        {
            using (var connection = new SqlConnection(ConnectionString))
            {
                connection.Open();
                using (var command =
                    new SqlCommand("[dbo].[pex_updateExtendedForSubjectRequest]", connection)
                    {
                        CommandType = CommandType.StoredProcedure
                    })
                {
                    command.Parameters.Add("data", SqlDbType.Xml).Value = message;
                    await command.ExecuteNonQueryAsync();
                }
            }
        }

        /// <summary>
        /// не использует контекст. Используется при заказе услуг.
        /// </summary>
        /// <param name="userId"></param>
        /// <returns></returns>
        public async Task<string> GetReportsInfo(long userId)
        {
            var tempBuffer = string.Empty;
            var message = $"<pack request-method=\"update-session-items\" mode=\"refresh-all\" natural-person-id=\"{userId}\" application-id=\"10\" />";
            using (var connection = new SqlConnection(ConnectionString))
            {
                connection.Open();
                using (var command =
                    new SqlCommand("[dbo].[pex_dispatchWebUI]", connection) {CommandType = CommandType.StoredProcedure})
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
            return tempBuffer;
        }


        public async Task<XmlDocument> GetReportsInfoForUser(long userId, string serviceName, string mode)
        {
            var outXml = new XmlDocument();
            var tempBuffer = "";
            var message = $"<request mode=\"{mode}\" user-id=\"{userId}\" service-name=\"{serviceName}\" />";
            using (var connection = new SqlConnection(ConnectionString))
            {
                connection.Open();
                using (var command = new SqlCommand("[dbo].[pex_getReportsInfo]", connection)
                    {CommandType = CommandType.StoredProcedure})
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
                    catch (DataException ex)
                    {
                        _logger.LogError(ex, $"Ошибка в {nameof(GetReportsInfoForUser)}.");
                    }
                }
            }

            outXml.LoadXml(tempBuffer);
            return outXml;
        }

        public async Task<XmlDocument> GetCostRequestStatus(long userId)
        {
            var outXml = new XmlDocument();
            var tempBuffer = "";
            var message = $"<request user-id=\"{userId}\" />";
            using (var connection = new SqlConnection(ConnectionString))
            {
                connection.Open();
                using (var command =
                    new SqlCommand("[dbo].[pex_getCostRequestStatus]", connection) {CommandType = CommandType.StoredProcedure}
                )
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
                    catch (DataException ex)
                    {
                        _logger.LogError(ex, $"Ошибка в {nameof(GetCostRequestStatus)}.");
                    }

                }
            }
            outXml.LoadXml(tempBuffer);
            return outXml;
        }

        /// <summary>
        /// Получение данных отчета (запроса). Не использует контекст.
        /// </summary>
        /// <param name="userId"></param>
        /// <param name="reportId"></param>
        /// <returns></returns>
        public async Task<string> GetReportData(long userId, long reportId)
        {
            var tempBuffer = string.Empty;
            var message = $"<request id=\"{reportId}\" user-id=\"{userId}\" access-level = \"1\" />";
            using (var connection = new SqlConnection(ConnectionString))
            {
                connection.Open();
                using (var command = new SqlCommand("[dbo].[pex_getResponseService]", connection) { CommandType = CommandType.StoredProcedure })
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
            return tempBuffer;
        }
    }
}
