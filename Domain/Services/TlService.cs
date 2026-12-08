using System;
using System.Data;
using Microsoft.Data.SqlClient;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;
using Microsoft.Extensions.Configuration;
using Domain.Models;
using Microsoft.Extensions.Logging;


namespace Domain.Services
{
    /// <summary>
    /// Класс для работы с сервисами "Светофор" и "Скоринг".
    /// Большинство методов имеют две перегрузки. В случае,
    /// если настройки пользователя уже известны, нужно использовать
    /// методы с двумя параметрами. Это позволит уменьшить число
    /// обращений а БД.
    /// </summary>
    public class TlService : ITlService
    {
        private IConfiguration Configuration { get; }
        private readonly ILogger<TlService> _logger;

        #region Constructors
        public TlService(IConfiguration configuration, ILogger<TlService> logger)
        {
            Configuration = configuration;
            _logger = logger;
        }
        #endregion

        /*  В таком виде не использовалась...
        /// <summary>
        /// Инициация обновления светофора и скорингового бала
        /// </summary>
        /// <param name="userId">Id пользователя</param>
        /// <returns></returns>
        public async Task UpdateDataAsync(long userId)
        {
            var userSettings = await GetUserSettings(userId);

            await UpdateDataAsync(userId, userSettings);
        }
        */
        public bool IsExpire(long userId, Settings userSettings)
        {
            return !((DateTime.Now - userSettings.TrafficLightTimestamp).TotalMinutes < Configuration.GetValue<int>("ExternalService:trafficLightTimeout"));
        }

        /// <summary>
        /// Инициация обновления светофора и скорингового бала
        /// </summary>
        /// <param name="userId">Id пользователя</param>
        /// <param name="userSettings">Класс настроек пользователя</param>
        /// <param name="clientId">Id пользователя, выполняющего запрос - веб-приложение FL, мобильное приложение, и т. д.</param>
        /// <param name="humanData">Данные клиента</param>
        /// <returns></returns>
        public async Task UpdateDataAsync(long userId, Settings userSettings, XElement humanData, int clientId)
        {
            // Если таймаут не прошел, ничего не делаем
            if ((DateTime.Now - userSettings.TrafficLightTimestamp).TotalMinutes < Configuration.GetValue<int>("ExternalService:trafficLightTimeout")) return;

            //await Task.Delay(12000);

            // Соберем XML для запроса идентификации
            var request = XDocument.Parse("<REQUEST version=\"03.00\" />");
            if (request.Root != null)
            {
                if (clientId == 2)
                    request.Root.Add(new XElement("HEADER",
                        new XElement("UserID", "0"),
                        new XElement("UserDescription", "B2C-API-WEB")));
                else
                    request.Root.Add(new XElement("HEADER",
                        new XElement("UserID", "0"),
                        new XElement("UserDescription", "B2C-API")));

                request.Root.Add(new XElement("BODY",
                    new XElement("RequestAttributes",
                        new XElement("ResponseCapabilities",
                            new XAttribute("CreditReportDetalization", "-1"),
                            new XAttribute("SelfRequestInResponse", "true")),
                        new XElement("RequestPurpose", new XAttribute("type", "3"))), humanData
                    /*
                    new XElement("NaturalPersonSubject",
                        new XAttribute("BirthDate", userSettings.HumanBirthDate.ToString("dd.MM.yyyy")),
                        new XElement("Title",
                            new XAttribute("LastName", userSettings.HumanLastName),
                            new XAttribute("FirstName", userSettings.HumanFirstName),
                            new XAttribute("MiddleName", userSettings.HumanMiddleName)),
                        new XElement("IdentificationDocument",
                            new XAttribute("DocTypeID", "1"),
                            new XAttribute("DocSer", userSettings.DocumentSeries),
                            new XAttribute("DocNum", userSettings.DocumentNumber),
                            new XAttribute("DocDate", userSettings.DocumentDate.ToString("dd.MM.yyyy")))) */
                    ));
            }

            // Выполним запрос
            var responseXml = new XmlDocument();
            using (var client = new HttpClient())
            {
                var response = await client.PostAsync($"{Configuration.GetValue<string>("ExternalService:trafficLightService")}?user-id={userId}",
                //var response = await client.PostAsync($"{Configuration.GetValue<string>("ExternalService:trafficLightService")}",
                    new StringContent(request.ToString(), Encoding.UTF8, "application/xml"));
                var responseString = await response.Content.ReadAsStringAsync();

                responseXml.LoadXml(responseString); //здесь падает, когда "лежит" сервис - запрос - в лог!!!
            }

            // Сохраним значение светофора
            // TODO - сохранить факт отсутствия данных в лог!!!  Этот факт говорит о нарушениях работы сети или БД?
            var codeXml = responseXml.DocumentElement.Attributes["code"];
            userSettings.TrafficLight = codeXml == null ? "none" : codeXml.Value;

            // Сохраним значение скорингово бала
            // TODO - сохранить факт отсутствия данных в лог!!!  Этот факт говорит о нарушениях работы сети или БД?
            var scoreValueXml = responseXml.DocumentElement.Attributes["score-value"];
            userSettings.Scorring = scoreValueXml == null ? "none" : scoreValueXml.Value;

            // Обновим временную метку
            userSettings.TrafficLightTimestamp = DateTime.Now;

            // Сохраним результат в БД
            await SetUserSettings(userId, userSettings);
        }

        /*
        /// <summary>
        /// Получить значение светофора
        /// </summary>
        /// <param name="userId">Id пользователя</param>
        /// <returns></returns>
        public async Task<string> GetTrafficLightAsync(long userId)
        {
            var userSettings = await GetUserSettings(userId);

            return await GetTrafficLightAsync(userId, userSettings);
        }
        */
        /// <summary>
        /// Получить значение светофора. Этот медод синхронный. Выполняется долго, если нет значения в кэше.
        /// </summary>
        /// <param name="userId">Id пользователя</param>
        /// <param name="userSettings">Класс с настройками пользователя</param>
        /// <param name="clientId">Идентификатор клиента</param>
        /// <param name="humanData">Данные клиента</param>
        /// <returns></returns>
        public async Task<string> GetTrafficLightAsync(long userId, Settings userSettings, XElement humanData, int clientId)
        {
            
            await UpdateDataAsync(userId, userSettings, humanData, clientId);

            return userSettings.TrafficLight;
        }

        /*

        /// <summary>
        /// Получить текущий скоринговый бал пользователя
        /// </summary>
        /// <param name="userId">Id пользователя</param>
        /// <param name="clientId">Id клиента</param>
        /// <returns></returns>
        public async Task<string> GetScoreValueAsync(long userId, int clientId)
        {
            var userSettings = await GetUserSettings(userId);

            return await GetScoreValueAsync(userId, userSettings, clientId);
        }
        */

        /// <summary>
        /// Получить текущий скоринговый бал пользователя
        /// </summary>
        /// <param name="userId">Id пользователя</param>
        /// <param name="userSettings">Класс с настройками пользователя</param>
        /// <param name="clientId">id клиента</param>
        /// <param name="humanData">Данные клиента</param>
        /// <returns></returns>
        public async Task<string> GetScoreValueAsync(long userId, Settings userSettings, XElement humanData, int clientId)
        {
            await UpdateDataAsync(userId, userSettings, humanData, clientId);

            return userSettings.Scorring;
        }

        ///// <summary>
        ///// Получить класс с настройками пользователя
        ///// </summary>
        ///// <param name="userId">Id пользователя</param>
        ///// <returns></returns>
        //private async Task<Settings> GetUserSettings(long userId)
        //{
        //    var tmp = string.Empty;

        //    using (var connection = new SqlConnection(Configuration.GetConnectionString("bureauUsers")))
        //    {
        //        using (var command = new SqlCommand($"SELECT T.[settings] FROM [dbo].[td_naturalPersons] AS T WHERE T.[keyId] = @userId;", connection) { CommandType = CommandType.Text })
        //        {
        //            command.Parameters.Add("userId", SqlDbType.BigInt).Value = userId;

        //            await connection.OpenAsync();
        //            using (var reader = await command.ExecuteReaderAsync())
        //            {
        //                while (await reader.ReadAsync())
        //                {
        //                    tmp += reader[0];
        //                }
        //            }
        //        }
        //    }

        //    return new Settings(tmp);
        //}

        /// <summary>
        /// Сохранить настройки пользователя в БД
        /// </summary>
        /// <param name="userId">Id пользователя</param>
        /// <param name="userSettings">Класс с настройками пользователя</param>
        /// <returns></returns>
        private async Task<int> SetUserSettings(long userId, Settings userSettings)
        {
            var result = 0;
            
            try
            {
                using (var connection = new SqlConnection(Configuration.GetConnectionString("bureauUsers")))
                {
                    connection.Open();
                    using (var command = new SqlCommand("\"pin_setUserSettings\"", connection)
                    {
                        CommandType = CommandType.StoredProcedure,
                        CommandTimeout = 20000
                    })
                    {
                        command.Parameters.Add("userType", SqlDbType.VarChar).Value = "np";
                        command.Parameters.Add("userId", SqlDbType.BigInt).Value = userId;
                        command.Parameters.Add("settings", SqlDbType.Xml).Value = userSettings.InnerXml;

                        result = await command.ExecuteNonQueryAsync();
                    }

                    connection.Close();

                    //using (var command = new SqlCommand($"UPDATE [dbo].[td_naturalPersons] SET [settings] = @data WHERE [keyId] = @userId;", connection) { CommandType = CommandType.Text })
                    //{
                    //    command.Parameters.Add("userId", SqlDbType.BigInt).Value = userId;
                    //    command.Parameters.Add("data", SqlDbType.Xml).Value = userSettings.InnerXml;

                    //    await connection.OpenAsync();
                    //    result = await command.ExecuteNonQueryAsync();
                    //}
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при сохранении настроек пользователя {UserId}.", userId);
            }

            return result;
        }
    }
}
