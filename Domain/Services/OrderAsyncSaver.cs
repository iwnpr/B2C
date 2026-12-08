using System;
using System.Data;
using Microsoft.Data.SqlClient;
using System.Threading.Tasks;
using System.Xml.Linq;
using Microsoft.Extensions.Logging;

namespace Domain.Services
{
    public class OrderAsyncSaver:IOrderAsyncSaver
    {
        private string ConnectionString { get; }
        private readonly ILogger<OrderAsyncSaver> _logger;

        #region Constructors
        public OrderAsyncSaver(string connectionString, ILogger<OrderAsyncSaver> logger)
        {
            ConnectionString = connectionString;
            _logger = logger;
        }
        #endregion

        public async Task SaveOrderAsync(Guid id, object result)
        {
            var requestDocument = new XDocument(new XDeclaration("1.0", "utf-8", null),
                new XElement("request",
                    new XAttribute("mode", "update"),
                    new XElement("guid", $"{id}"),
                    new XElement("resultValue", $"{result}"),
                    new XElement("errMessage", "")));

            using (var connection = new SqlConnection(ConnectionString))
            {
                try
                {
                    connection.Open();

                    using (var command = new SqlCommand("\"pex_queryServicesAsyncLog\"", connection)
                    {
                        CommandType = CommandType.StoredProcedure,
                        CommandTimeout = 20000
                    })
                    {
                        command.Parameters.Add("request", SqlDbType.Xml).Value = requestDocument.ToString();
                        var responseDocument = XDocument.Load(await command.ExecuteXmlReaderAsync());
                    }
                }

                catch (Exception ex)
                {
                    _logger.LogError(ex, "Ошибка при сохранении результата заказа {OrderId}.", id);
                }
                finally
                {
                    connection.Close();
                }
            }

            //var request = $"update [td_services_async_log] set resultValue = '{result.ToString()}', errMessage = null where guid = '{id}'"; 
            //using (var command = new SqlCommand(request, connection) { CommandType = CommandType.Text })
            //{
            //    await command.ExecuteNonQueryAsync();
            //}
        }

        public async Task InsertOldOrderAsync(object result, long userId, short serviceId, string serviceName, string resultType, long? ticketId)
        {
            var requestDocument = new XDocument(new XDeclaration("1.0", "utf-8", null),
                new XElement("request",
                    new XAttribute("mode", "insert"),
                    new XElement("serviceId", $"{serviceId}"),
                    new XElement("userId", $"{userId}"),
                    new XElement("resultType", resultType),
                    new XElement("resultValue", $"{result}"),
                    new XElement("serviceName", serviceName),
                    new XElement("ticketId", $"{ticketId}"),
                    new XElement("inputData", XElement.Parse("<input-data />")),
                    new XElement("timeOut", "0"),
                    new XElement("errMessage", "")));

            using (var connection = new SqlConnection(ConnectionString))
            {
                try
                {
                    connection.Open();

                    using (var command = new SqlCommand("\"pex_queryServicesAsyncLog\"", connection)
                    {
                        CommandType = CommandType.StoredProcedure,
                        CommandTimeout = 20000
                    })
                    {
                        command.Parameters.Add("request", SqlDbType.Xml).Value = requestDocument.ToString();
                        var responseDocument = XDocument.Load(await command.ExecuteXmlReaderAsync());
                    }
                }

                catch (Exception ex)
                {
                    _logger.LogError(ex, "Ошибка при сохранении старого заказа пользователя {UserId}.", userId);
                }
                finally
                {
                    connection.Close();
                }
            }

            //using (var connection = new SqlConnection(ConnectionString))
            //{
            //    connection.Open();
            //    var request = "";
            //    if(ticketId == null)
            //        request = "insert into [td_services_async_log] ([guid],[serviceId],[userId],[resultType],[resultValue],[inserted],[serviceName]," +
            //                  "[ticketId],[inputData],[timeOut]) " +
            //                  $"values (NEWID(), {serviceId}, {userId}, \'{resultType}\', \'{result.ToString()}\', GETDATE(), '{serviceName}\', null, \'<input-data />\', 0)";
            //    else
            //        request = "insert into [td_services_async_log] ([guid],[serviceId],[userId],[resultType],[resultValue],[inserted],[serviceName]," +
            //                  "[ticketId],[inputData],[timeOut]) " +
            //                  $"values (NEWID(), {serviceId}, {userId}, \'{resultType}\', \'{result.ToString()}\', GETDATE(), '{serviceName}\', {ticketId}, \'<input-data />\', 0)";
            //    using (var command = new SqlCommand(request, connection) { CommandType = CommandType.Text })
            //    {
            //        await command.ExecuteNonQueryAsync();
            //    }
            //}
        }

        public async Task SaveErrorAsync(Guid id, object result, string errMessage)
        {
            if (errMessage.Length > 990)
                errMessage = errMessage.Substring(0, 990);

            var requestDocument = new XDocument(new XDeclaration("1.0", "utf-8", null),
                new XElement("request",
                    new XAttribute("mode", "update"),
                    new XElement("guid", $"{id}"),
                    new XElement("resultValue", $"{result}"),
                    new XElement("errMessage", errMessage)));

            using (var connection = new SqlConnection(ConnectionString))
            {
                try
                {
                    connection.Open();

                    using (var command = new SqlCommand("\"pex_queryServicesAsyncLog\"", connection)
                    {
                        CommandType = CommandType.StoredProcedure,
                        CommandTimeout = 20000
                    })
                    {
                        command.Parameters.Add("request", SqlDbType.Xml).Value = requestDocument.ToString();
                        var responseDocument = XDocument.Load(await command.ExecuteXmlReaderAsync());
                    }
                }

                catch (Exception ex)
                {
                    _logger.LogError(ex, "Ошибка при сохранении ошибки заказа {OrderId}.", id);
                }
                finally
                {
                    connection.Close();
                }
            }

            //using (var connection = new SqlConnection(ConnectionString))
            //{
            //    connection.Open();
            //    if (errMessage.Length > 990)
            //        errMessage = errMessage.Substring(0, 990);
            //    var request = $"update [td_services_async_log] set resultValue = '{result.ToString()}', errMessage = '{errMessage}' where guid = '{id}'"; 
            //    using (var command = new SqlCommand(request, connection) { CommandType = CommandType.Text })
            //    {
            //        try
            //        {
            //            await command.ExecuteNonQueryAsync();
            //        }
            //        catch (Exception ex)
            //        {
            //            var mess = ex.Message;
            //        }
            //    }
            //}
        }
        
        //public async Task UpdateInsertedAsync(Guid id, string inputData)
        //{
        //    using (var connection = new SqlConnection(ConnectionString))
        //    {
        //        connection.Open();
        //        var request = $"update [td_services_async_log] set inserted = '{DateTime.Now}', resultValue = null " ;
        //        if (inputData != null)
        //            request += $" , inputData = '{inputData}' ";
        //        request += $" where guid = '{id}'";
        //        using (var command = new SqlCommand(request, connection) { CommandType = CommandType.Text })
        //        {
        //            await command.ExecuteNonQueryAsync();
        //        }
        //    }
        //}

        public void UpdateInserted(Guid id, string inputData)
        {
            var requestDocument = new XDocument(new XDeclaration("1.0", "utf-8", null),
                new XElement("request",
                    new XAttribute("mode", "update"),
                    new XElement("guid", $"{id}"),
                    new XElement("inserted", $"{DateTime.Now}"),
                    new XElement("resultValue", "")));

            if (inputData != null)
                requestDocument.Root?.Add(new XElement("inputData", XElement.Parse("<input-data />")));
            
            using (var connection = new SqlConnection(ConnectionString))
            {
                try
                {
                    connection.Open();

                    using (var command = new SqlCommand("\"pex_queryServicesAsyncLog\"", connection)
                    {
                        CommandType = CommandType.StoredProcedure,
                        CommandTimeout = 20000
                    })
                    {
                        command.Parameters.Add("request", SqlDbType.Xml).Value = requestDocument.ToString();
                        var responseDocument = XDocument.Load(command.ExecuteXmlReader());
                    }
                }

                catch (Exception ex)
                {
                    _logger.LogError(ex, "Ошибка при обновлении времени заказа {OrderId}.", id);
                }
                finally
                {
                    connection.Close();
                }
            }

            //using (var connection = new SqlConnection(ConnectionString))
            //{
            //    connection.Open();
            //    var request = $"update [td_services_async_log] set inserted = '{DateTime.Now}', resultValue = null ";
            //    if (inputData != null)
            //        request += $" , inputData = '{inputData}' ";
            //    request += $" where guid = '{id}'";
            //    using (var command = new SqlCommand(request, connection) { CommandType = CommandType.Text })
            //    {
            //        command.ExecuteNonQuery();
            //    }
            //}
        }
    }
}
