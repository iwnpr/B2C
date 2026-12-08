using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Threading.Tasks;
using System.Xml;
using B2C.API.V2.Models.ManageModels;
using B2C.API.V2.Models.ServiceModels;
using Domain.Abstract;
using Domain.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Serilog.Core;

namespace B2C.API.V2.Controllers.Utils
{
    public static class CommonUtils
    {
        public static async Task <List<RequestPeopleModel>> GetHumanList(
            Settings settings, 
            ISubjectsRepository subjectsRepository, 
            ILogger logger, 
            TdNaturalPersons user, 
            IUsersRepository usersRepository)
        {
            var result = new List<RequestPeopleModel>();

            IQueryable<DbHumanModel> humanList;

            try
            {
                humanList = await subjectsRepository.GetHumansAsync(user.HId);
            }
            catch (Exception ex)
            {
                logger.LogError(ex,
                    $"Method CommonUtils.GetHumanList Error. По данному HID возвращаются неправильные данные - HumanID:{user.HId}, Error Message: {ex.Message}");
                return result;
            }
            //если была ошибка при чтении БД
            if (humanList == null) return result;

            if (humanList.Count() != 0)
            {
                foreach (var human in humanList)
                {
                    var item = (RequestPeopleModel)human;

                    item.Default = item.FirstName == settings.HumanFirstName &&
                                   item.MiddleName == settings.HumanMiddleName &&
                                   item.LastName == settings.HumanLastName &&
                                   item.BirthDate == settings.HumanBirthDate;
                    //отсекаем одинаковые наборы
                    if (!result.Contains(item)) result.Add(item);
                }
            }
            else
            {
                logger.LogError(
                    $"Method RequestData.GetHumansAsync do not rerurn data. По данному HID не возвращаются данные - HumanID:{user.HId}, CommonUtils.GetHumanList.Line:56 ");

                //Ищем актуальный HID для этого пользователя
                long? actualHid = await subjectsRepository.GetActualHidAsync(user.HId);
                if (actualHid != null)
                {
                    //Если он отличается от текущего - сохраняем актуальный HID
                    if (user.HId != actualHid)
                    {
                        logger.LogError($"Меняем HID: {user.HId} на {actualHid}");
                        user.HId = actualHid;
                        await usersRepository.SaveNaturalPersonAsync(user);
                    }
                }

            }

            return result;
        }

        public static async Task<List<RequestDocumentModel>> GetHumanDocuments(
            Settings settings, 
            ISubjectsRepository subjectsRepository, 
            ILogger logger, TdNaturalPersons user, IUsersRepository usersRepository)
        {
            var result = new List<RequestDocumentModel>();

            IQueryable<DbDocumentModel> documentList;
            try
            {
                documentList = await subjectsRepository.GetDocumentsAsync(user.HId);
            }
            catch (Exception ex)
            {
                logger.LogError(ex,
                    $"Method CommonUtils.GetHumanList Error. По данному HID возвращаются неправильные паспортные данные - HumanID:{user.HId}, Error Message: {ex.Message}, Line:28");
                return result;
            }
            //если была ошибка при чтении БД
            if (documentList == null) return result;
            
            //Приложение падает при пустом списке. 30.01.2019 - просто устраняем.
            if (documentList.Count() != 0)
            {
                foreach (var document in documentList)
                {
                    var item = (RequestDocumentModel)document;

                    item.Default = item.Seria == settings.DocumentSeries &&
                                   item.Number == settings.DocumentNumber &&
                                   item.Date == settings.DocumentDate;
                    //отсекаем одинаковые наборы
                    if (!result.Contains(item)) result.Add(item);
                }
            }
            else
            { 
                logger.LogError($"Отсутствуют паспортные данные по пользователю с HID: {user.HId}");

                //Ищем актуальный HID для этого пользователя
                long? actualHid = await subjectsRepository.GetActualHidAsync(user.HId);
                if (actualHid != null)
                {
                    //Если он отличается от текущего - сохраняем актуальный HID
                    if(user.HId != actualHid)
                    {
                        logger.LogError($"Меняем HID: {user.HId} на {actualHid}");
                        user.HId = actualHid;
                        await usersRepository.SaveNaturalPersonAsync(user);
                    }
                }
            }

            return result;
        }

        public static bool GetAvailableState(string serviceName, string scoreValue, string trafficLight)
        {
            if (serviceName == "credit-score-for-subject" && scoreValue != "none") return true;
            else if (serviceName == "credit-report-for-subject" && trafficLight != "none") return true;
            else if (serviceName == "credit-calc" && (trafficLight == "G" || trafficLight == "Y" || trafficLight == "R")) return true;
            else if (serviceName == "event-informing") return true;
            else if (serviceName == "ccch-request") return true;
            else if (serviceName == "bureau-report-for-subject") return true;
            return false;
        }


        /// <summary>
        /// Преобразует строку в формате JSON у указанному объекту
        /// </summary>
        /// <typeparam name="T">Тип объекта</typeparam>
        /// <param name="o">Объект, содержащий JSON</param>
        /// <param name="result">Объект полученный в результате</param>
        /// <param name="modelState">Объект полученный в результате</param>
        /// <param name="controller">Объект полученный в результате</param>
        /// <param name="logger">Логгер ошибок преобразования</param>
        /// <returns>Удалось ли преобразование</returns>
        public static bool JsonParse<T>(object o, out T result, ref ModelStateDictionary modelState, ControllerBase controller, ILogger logger)
        {
            try
            {
                result = JsonConvert.DeserializeObject<T>(o.ToString());
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Не удалось преобразовать JSON в модель.");
                result = default(T);
                modelState.AddModelError("object", "Can't parse JSON");
                return false;
            }

            if (!controller.TryValidateModel(result)) return false;

            return true;
        }

        public static string ToJson<T>(T value, Encoding encoding)
        {
            var serializer = new DataContractJsonSerializer(typeof(T));

            using (var stream = new MemoryStream())
            {
                using (var writer = JsonReaderWriterFactory.CreateJsonWriter(stream, encoding))
                {
                    serializer.WriteObject(writer, value);
                }

                return encoding.GetString(stream.ToArray());
            }
        }

        /*
        public static async Task<int> GetServiceCostAsync(string serviceName, IServicesRepository servicesRepository)
        {
            var prices = await servicesRepository.TdPrices.Where(p => p.Service == serviceName).ToListAsync();

            var pricesForService = new SortedDictionary<int, decimal>();
            foreach (var price in prices)
            {
                pricesForService.Add(price.KeyId, price.Price);
            }
            if (pricesForService.Count == 0)
            {
                return -1;
            }
            return (int)pricesForService.Last().Value;
        }
        */


        /// <summary>
        /// Достаем из БД напрямую из таблицы и сортируем асинхронно
        /// Возвращаем цену, которая была вставлена последней.
        /// </summary>
        /// <param name="serviceName">имя сервиса</param>
        /// <param name="servicesRepository">ССылка на контекст БД</param>
        /// <returns></returns>
        public static async Task<ServiceCost> GetServiceCostAsync(string serviceName, IServicesRepository servicesRepository)
        {
            var prices = await servicesRepository.TdPrices.Where(p => p.Service == serviceName).ToListAsync();

            var pricesForService = new SortedDictionary<int, decimal>();
            foreach (var price in prices)
            {
                pricesForService.Add(price.KeyId, price.Price);
            }

            var serviceCost = new ServiceCost { Cost = null, OldCost = null };
            if (pricesForService.Count == 0)
            {
                return serviceCost;
            }

            if (pricesForService.Count == 1)
            {
                serviceCost.Cost = (int)pricesForService.Last().Value;
                return serviceCost;
            }
            if (pricesForService.Count > 1)
            {
                serviceCost.Cost = (int)pricesForService.Last().Value;
                var lastKey = pricesForService.Last().Key;
                var lastValue = pricesForService.Last().Value;
                pricesForService.Remove(lastKey);
                var lastLastValue = pricesForService.Last().Value;
                if (lastLastValue > lastValue)
                {
                    serviceCost.OldCost = (int)lastLastValue;
                }
            }
            return serviceCost;
        }


        /// <summary>
        /// Проверка оплаты
        /// </summary>
        /// <param name="serviceName">Имя услуги или подписки</param>
        /// <param name="userId">Id пользователя</param>
        /// <param name="servicesRepository">Контекст БД</param>
        /// <returns>service-not-paid - если не оплачен</returns>
        public static async Task<string> PaymentInfoAsync(string serviceName, long userId, IServicesRepository servicesRepository)
        {
            if (string.IsNullOrWhiteSpace(serviceName)) return null;

            var response = await servicesRepository.GetPaymentInfoAsync(serviceName, userId);
            if (response == null) return null;

            var responseXml = new XmlDocument();
            responseXml.LoadXml(response);
            var access = responseXml.DocumentElement.GetAttribute("access");
            if (string.IsNullOrWhiteSpace(access)) return null;
            return access;
        }

    }
}
