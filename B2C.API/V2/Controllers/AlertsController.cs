using Asp.Versioning;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Xml;
using B2C.API.V2.Controllers.Utils;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Domain.Abstract;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Domain.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using B2C.API.V2.Models.AlertsModels;

namespace B2C.API.V2.Controllers
{
    [ApiController]
    [ApiVersion("2.0")]
    [Produces("application/json")]
    [Route("v{version:apiVersion}/[controller]")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "user")]
    public class AlertsController : ControllerBase
    {

        private IServicesRepository ServicesRepository { get; }
        private IWebUiRepository WebUiRepository { get; }
        private readonly ILogger<ServiceController> Logger;
        private IUsersRepository UsersRepository { get; }

        #region Constructors
        public AlertsController(IWebUiRepository webUiRepository,
            IServicesRepository servicesRepository,
            IUsersRepository usersRepository,
            ILogger<ServiceController> logger)
        {
            ServicesRepository = servicesRepository;
            WebUiRepository = webUiRepository;
            Logger = logger;
            UsersRepository = usersRepository;
        }
        #endregion

        /// <summary>
        /// Получение текущих параметров подписки на оповещения
        /// </summary>
        [HttpGet]
        [ProducesResponseType(200)]
        public async Task<IActionResult> Get()
        {
            //Достаем из БД конфигурацию оповещений для пользователя
            var userId = User.GetUserId();
            if (userId == -1) return Unauthorized();

            var clientId = User.GetClientId();
            //  Проверка входных данных!!!  - на уровне модели?  Нужно выработать единый стиль!!!!
            var service = await ServicesRepository.TdServices.FirstOrDefaultAsync(s => s.KeyId == 16);
            if (service == null) return NotFound();

            var serviceSettings = new XmlDocument();
            serviceSettings.LoadXml(service.Settings);

            var currentUser = await UsersRepository.NaturalPersons.FirstOrDefaultAsync(u => u.KeyId == userId);
            if (currentUser == null) return StatusCode(418);
            var userSettings = new Settings(currentUser.Settings);

            //Заполняем объект для вывода
            var subscriptionParam = new AlertsParamModel();

            // устанавливаем опции оплаты для различных вариантов подписок
            var subscriptions = serviceSettings.DocumentElement?.SelectNodes("//service");
            var payParamsList = new List<AlertsPayParamModel>();
            var subscriptionDataXml = await WebUiRepository.GetSubscriptionInfoAsync(userId);
            var x00 = subscriptionDataXml.SelectSingleNode("//@alert-code");
            var currentSubscription = x00 != null; // Подписка существует или существовала (есть запись в te_alerts) - человек впринципе пользовался подпиской
            foreach (XmlNode itemSubscription in subscriptions)
            {
                var subscriptionXml = new XmlDocument();
                subscriptionXml.LoadXml(itemSubscription.OuterXml);
                var subscriptionName = subscriptionXml.SelectSingleNode("//@name").Value;
                if (subscriptionName == "subscription-type-0101" || subscriptionName == "subscription-type-0102" || subscriptionName == "subscription-type-0103" ||
                    subscriptionName == "subscription-type-0104" || subscriptionName == "subscription-type-0105")
                {
                    var childService = await ServicesRepository.TdServices.FirstOrDefaultAsync(s => s.ServiceName == subscriptionName);
                    var childSettingsXml = new XmlDocument();
                    childSettingsXml.LoadXml(childService.Settings);
                    var alertsCost = await CommonUtils.GetServiceCostAsync(subscriptionName, ServicesRepository);
                    var payParams = new AlertsPayParamModel
                    {
                        Name = subscriptionName,
                        //Cost = GetServiceCost(subscriptionName),
                        //Cost = await CommonUtils.GetServiceCostAsync(subscriptionName, ServicesRepository),
                        Cost = alertsCost.Cost,
                        OldCost = alertsCost.OldCost,
                        Description = childSettingsXml.SelectSingleNode("//@description").Value
                    };
                    //здесь должна быть проверка (костыль) - если имя сервиса равно "subscription-type-0105" (бесплатный старт)
                    // - идем - смотрим на предмет наличия оплат - если оплаты были - не включаем в список - оплаты. похоже не работают...
                    if (subscriptionName == "subscription-type-0105")
                    {
                        //Такой способ находит любую подписку. Даже удаленную. В данном случае подходит - если была впринципе когда то подписка, то бесплатной в меню не должно быть.
                        //TODO - посмотреть проверку при заказе услуги subscription-type-0105!!!
                        if (!currentSubscription) payParamsList.Add(payParams);
                    }
                    else
                        payParamsList.Add(payParams);
                }
            }
            subscriptionParam = new AlertsParamModel { CostOptions = payParamsList.ToArray() };
            //Если есть текущая подписка - читаем её параметры и выводим в OUT
            //if (access.StartsWith("paid-by-subscription")) // Проверка наличия текущей подписки !!!! Вот это - правильная проверка!!!!!

            var showParameters = false;
            //проверяем - не удалена ли подписка (если null - значит не удалена)
            if (currentSubscription)
            {
                var statusXml = subscriptionDataXml.SelectSingleNode("//@status");
                if (statusXml == null) showParameters = true;
            }
            //if (access.StartsWith("paid-by-subscription"))
            if (showParameters) // - подписка есть впринципе и не удалена - рисуем параметры в вывод
            {
                //Достаем параметры оповещений
                var alerts = new AlertsTypesModel();
                if (subscriptionDataXml.SelectSingleNode("//@alert-cntr-close") != null)
                    alerts.AlertCntrClose = true;
                if (subscriptionDataXml.SelectSingleNode("//@alert-cntr-limit-inc") != null ||
                    subscriptionDataXml.SelectSingleNode("//@alert-cntr-limit-dec") != null)
                    alerts.AlertCntrLimit = true;
                if (subscriptionDataXml.SelectSingleNode("//@alert-cntr-ofor") != null)
                    alerts.AlertCntrOfor = true;
                if (subscriptionDataXml.SelectSingleNode("//@alert-cntr-overdue-dec") != null)
                    alerts.AlertCntrOverdueDec = true;
                if (subscriptionDataXml.SelectSingleNode("//@alert-cntr-overdue-inc") != null)
                    alerts.AlertCntrOverdueInc = true;
                if (subscriptionDataXml.SelectSingleNode("//@alert-cntr-stm") != null)
                    alerts.AlertCntrStm = true;
                if (subscriptionDataXml.SelectSingleNode("//@alert-cntr-threshold-util-abs-h") != null)
                    alerts.AlertCntrThresholdUtilAbsH = true;
                if (subscriptionDataXml.SelectSingleNode("//@alert-cntr-threshold-util-abs-l") != null)
                    alerts.AlertCntrThresholdUtilAbsL = true;
                if (subscriptionDataXml.SelectSingleNode("//@alert-human-coddocumentseries") != null ||
                    subscriptionDataXml.SelectSingleNode("//@alert-human-coddocumentid") != null ||
                    subscriptionDataXml.SelectSingleNode("//@alert-human-datissuedate") != null)
                    alerts.AlertHumanDocument = true;
                if (subscriptionDataXml.SelectSingleNode("//@alert-human-namsurname") != null ||
                    subscriptionDataXml.SelectSingleNode("//@alert-human-namfirstname") != null ||
                    subscriptionDataXml.SelectSingleNode("//@alert-human-namsecondname") != null ||
                    subscriptionDataXml.SelectSingleNode("//@alert-human-datbirthdate") != null)
                    alerts.AlertHumanFio = true;
                if (subscriptionDataXml.SelectSingleNode("//@alert-human-request") != null)
                    alerts.AlertHumanRequest = true;
                if (subscriptionDataXml.SelectSingleNode("//@alert-human-TrafficLight-inc") != null ||
                    subscriptionDataXml.SelectSingleNode("//@alert-human-TrafficLight-dec") != null)
                    alerts.AlertHumanTrafficLightChange = true;
                var htuah = subscriptionDataXml.SelectSingleNode("//@human-threshold-util-abs-h");
                if (htuah != null)
                {
                    if (htuah.Value.Contains('.'))
                        alerts.HumanTresholdUtilAbsH = int.Parse(htuah.Value.Substring(0, htuah.Value.IndexOf('.')));
                    else
                        alerts.HumanTresholdUtilAbsH = int.Parse(htuah.Value);

                }
                var htual = subscriptionDataXml.SelectSingleNode("//@human-threshold-util-abs-l");
                if (htual != null)
                {
                    if (htual.Value.Contains('.'))
                        alerts.HumanTresholdUtilAbsL = int.Parse(htual.Value.Substring(0, htual.Value.IndexOf('.')));
                    else
                        alerts.HumanTresholdUtilAbsL = int.Parse(htual.Value);
                }
                subscriptionParam.Alerts = alerts;
                // Каналы оповещения
                var notificationMethods = new AlertsNotificationMethodsModel
                {
                    Push = false // Пока недоступно
                };
                if (subscriptionDataXml.SelectSingleNode("//@alert-sms-enable") != null &&
                    userSettings.PhoneConfirmed)
                    notificationMethods.Sms = true;
                if (subscriptionDataXml.SelectSingleNode("//@alert-email-enable") != null &&
                    userSettings.EmailConfirmed)
                    notificationMethods.Email = true;
                subscriptionParam.NotificationMethods = notificationMethods;
            }

            //Установим флаги оплаты и необходимости закакза 
            // проверка оплаты
            DateTime? paid = null;
            //DateTime? serviceSubscriptionDate = null;
            var access = await CommonUtils.PaymentInfoAsync("event-informing", userId, ServicesRepository);
            //paid-by-subscription 10.07.2018
            if (access != "service-not-paid")
            {
                 paid = DateTime.Parse(access.StartsWith("paid-by-subscription") ? access.Substring(21, 10) : access.Substring(16, 10));
            }

            subscriptionParam.Paid = paid;



            if (paid != null)
            {
                
                //Вынимаем дату из БД
                DateTime? subcriptionEnd = null;
                //var subscriptionDataXml = await WebUiRepository.GetSubscriptionInfoAsync(userId);
                if (subscriptionDataXml.SelectSingleNode("//@status") != null)
                {
                    if (subscriptionDataXml.SelectSingleNode("//@status").Value != "-4")
                    {
                        if (subscriptionDataXml.SelectSingleNode("//@monitoring-end") != null)
                            subcriptionEnd = DateTime.Parse(subscriptionDataXml.SelectSingleNode("//@monitoring-end").Value);
                        if (subcriptionEnd != paid) subscriptionParam.OrderRequired = true;
                    }
                    else
                    {
                        subscriptionParam.OrderRequired = true;
                    }
                }
                else
                {
                    if (subscriptionDataXml.SelectSingleNode("//@monitoring-end") != null)
                        subcriptionEnd = DateTime.Parse(subscriptionDataXml.SelectSingleNode("//@monitoring-end").Value);
                    if (subcriptionEnd != paid) subscriptionParam.OrderRequired = true;
                }
                
            }
            


            return Ok(subscriptionParam);
        }


        /// <summary>
        /// Заказ (продление) подписки на оповещения
        /// </summary>
        [HttpPost("/v{version:apiVersion}/[controller]/AlertsSet")]
        [ProducesResponseType(200)]
        [ProducesResponseType(401)]
        [ProducesResponseType(400)]
        public async Task<IActionResult> Set([FromBody]OrderAlertsModel data)
        {
            /*
            ModelStateDictionary modelState = ModelState;
            if (!CommonUtils.JsonParse(data, out NotificationMethodsModel alertsData, ref modelState, this, Logger))
                return BadRequest(modelState);

            if (!ModelState.IsValid) return BadRequest(ModelState);
            */
            /*
             ModelState.AddModelError("", "Service Is Already Paid");
             return BadRequest(ModelState);
             */

            return Ok();
        }

        /// <summary>
        /// Изменение кналов (способов доставки) оповещений
        /// </summary>
        [HttpPut("/v{version:apiVersion}/[controller]/ChangeChannels")]
        [ProducesResponseType(200)]
        [ProducesResponseType(401)]
        [ProducesResponseType(400)]
        public async Task<IActionResult> ChangeChannels([FromBody]AlertsNotificationMethodsModel data)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState); 
            
            return Ok();
        }

        /// <summary>
        /// Изменение состава оповещений
        /// </summary>
        [HttpPut("/v{version:apiVersion}/[controller]/ChangeAlers")]
        [ProducesResponseType(200)]
        [ProducesResponseType(401)]
        [ProducesResponseType(400)]
        public async Task<IActionResult> ChangeAlerts([FromBody]AlertsTypesModel data)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            return Ok();
        }

        /*
        /// <summary>
        /// Заказ новой подписки
        /// </summary>
        [HttpPut("/v{version:apiVersion}/[controller]/OrderAlers")]
        [ProducesResponseType(200)]
        [ProducesResponseType(401)]
        [ProducesResponseType(400)]
        public async Task<IActionResult> OrderAlerts([FromBody]OrderAlertsModel data)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            return Ok();
        }
        */

        [HttpDelete]
        public void Delete()
        {
            // Пишем статус -4
        }
    }
}
