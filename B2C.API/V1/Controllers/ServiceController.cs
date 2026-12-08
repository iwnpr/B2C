using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web;
using System.Xml;
using System.Xml.Linq;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;
using B2C.API.V1.Models;
using B2C.API.V1.Models.ServiceModels;
using B2C.API.V1.Models.ServiceModels.Order;
using B2C.API.V1.Models.ServiceModels.Reports;
using B2C.API.V1.Models.ServiceModels.Subscriptions;
using Domain.Abstract;
using Domain.Services;
using Domain.Models;
using Microsoft.AspNetCore.Http;
using System.Runtime.Serialization.Json;
using B2C.API.V1.Controllers.Utils;
using B2C.API.V1.Models.ErrorModels;
using Microsoft.Extensions.Logging;
using Asp.Versioning;
using Serilog.Context;

namespace B2C.API.V1.Controllers
{
    /// <summary>
    /// Работа с сервисами бюро
    /// </summary>

    [ApiController]
    [ApiVersion("1.0")]
    [Produces("application/json")]
    [Route("v1/Service")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "user")]
    public class ServiceController : Controller
    {
        private IServicesRepository ServicesRepository { get; }
        private IUsersRepository UsersRepository { get; }
        private IConfiguration Configuration { get; }
        private ITlService TlService { get; }
        private IScoringService ScoringService { get; }
        private IWebUiRepository WebUiRepository { get; }
        private IPayService PayService { get; }
        private ICreditReportService CreditReportService { get; }
        private IXsltTransformService XsltTransformService { get; }
        private IHtml2PdfService Html2PdfService { get; }
        private IOrderAsyncSaver OrderAsyncSaver { get; }
        private IWebUiService WebUiService { get; }
        private ICcchRequestService CcchRequestService { get; }
        private IHttpExchangeService HttpExchangeService { get; }
        private ISubjectsRepository SubjectsRepository { get; }

        private readonly IHttpContextAccessor _httpContextAccessor;

        private readonly ILogger<ServiceController> _logger;

        #region Constructors
        public ServiceController(IWebUiRepository webUiRepository,
            IServicesRepository servicesRepository,
            IUsersRepository usersRepository,
            IConfiguration configuration,
            ITlService tlService,
            IScoringService scoringService,
            IPayService payService,
            ICreditReportService creditReportService,
            IXsltTransformService xsltTransformService,
            IHtml2PdfService html2PdfService,
            IOrderAsyncSaver orderAsyncSaver,
            IWebUiService webUiService, 
            ICcchRequestService ccchRequestService, 
            IHttpExchangeService httpExchangeService,
            IHttpContextAccessor httpContextAccessor,
            ILogger<ServiceController> logger, 
            ISubjectsRepository subjectsRepository)
        {
            ServicesRepository = servicesRepository;
            UsersRepository = usersRepository;
            Configuration = configuration;
            TlService = tlService;
            ScoringService = scoringService;
            WebUiRepository = webUiRepository;
            PayService = payService;
            CreditReportService = creditReportService;
            XsltTransformService = xsltTransformService;
            Html2PdfService = html2PdfService;
            OrderAsyncSaver = orderAsyncSaver;
            WebUiService = webUiService;
            CcchRequestService = ccchRequestService;
            HttpExchangeService = httpExchangeService;
            _httpContextAccessor = httpContextAccessor;
            _logger = logger;
            SubjectsRepository = subjectsRepository;
        }
        #endregion

        /// <summary>
        /// Список всех услуг бюро
        /// </summary>
        /// <remarks>
        /// - Если не указана стоимость услуги (Cost == null), необходим ее предварительный запрос командой /v1/Service({id})/CostRequest.
        /// Если Cost == 0 и флаг isSubscription == false - значит услуга бесплатная
        /// Если Cost == 0 и флаг isSubscription == true - значит это подписка, значение Cost не имеет смысла, стоимость вариантов подписок можно узнать в подробной информации об услуге в массиве "CostOptions".
        /// - Если стоимость известна, то для заказа услуги будет необходима оплата.
        /// - Для бесплатных услуг поле Paid всегда == null
        /// Для услуг с флагом isSubscription == false в поле Paid содержится дата оплаты услуги (при этом флаг orderRequired будет равен "true") или null (при этом флаг orderRequired будет равен "false").
        /// Для услуг с флагом isSubscription == true в поле Paid содержится дата до которой ОПЛАЧЕНА подписка или null, если услуга не использовалась совсем или удалена. 
        /// Флаг orderRequired (необходим заказ) будет сигнализировать о том нужен или не нужен заказ оплаченной услуги (подписки) при первичной инициализации или продлении подписки. 
        /// orderRequired == true говорит о том, что необходимо произвести заказ оплаченной услуги (подписки).
        /// - Поля "paid", "available", "isSubscription", "orderRequired" имеют смысл только для идентифицированных пользователей.
        /// - Поле "isSubscription" имеет смысл только для "услуги" "подписка на оповещения".  Оно будет упразднено в версии "2".
        /// - Информация о подписках на услуги:
        /// массив "subscriptions" в который, при необходимости, могут быть выведены блоки со следующими данными:
        ///"payId" - ID для оплаты подписки через команду /v1/Service({id})/Pay
        ///"description" - описание подписки(срок) для отображения в интерфейсе
        ///"subscriptionCost": цена подписки
        ///<b>Для одной услуги может быть несколько вариантов подписки.</b>
        ///Индикатором наличия действующей подписки служит поле в краткой и полной информации об услуге - "serviceSubscription".
        ///Если подписки нет - поле равно null. Если подписка оформлена - в поле выводится дата действия подписки.
        ///Если для услуги есть действующая подписка, то, при заказе, услугу НЕОБХОДИМО заказывать сразу, без предварительной оплаты.
        /// </remarks>
        /// <response code="404">Для пользователя не выбраны актуальные ФИО и данные паспорта. Для установки актуальных ФИО необходимо
        ///  воспользоваться парами команд "/v1/Manage/RequestNameData" и "/v1/Manage/RequestNameData/Choose({id})".
        ///  Для установки актуальных документов необходимо воспользоваться парами команд "/v1/Manage/RequestDocumentData" и 
        ///  "/v1/Manage/RequestDocumentData/Choose({id})"</response>
        /// <returns>Список услуг</returns>
        [HttpGet]
        [ProducesResponseType(typeof(Pack<IEnumerable<ServiceSimpleModel>>), 200)]
        [ProducesResponseType(404)]
        [ProducesResponseType(401)]
        public async Task<IActionResult> Service()
        {
            var userId = User.GetUserId();
            if (userId == -1) return Unauthorized();

            var clientId = User.GetClientId();

            //TODO здесь падает тоже.....
            TdNaturalPersons currentUser;
            try
            {
                currentUser = await UsersRepository.NaturalPersons.FirstOrDefaultAsync(u => u.KeyId == userId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,$"Find user process exception message:{ex.Message}, UserId:{userId}");
                return NotFound(new ErrorModel("404", "Ошибка сервера. Попробуйте повторить попытку позднее."));
            }

            var userSettings = new Settings(currentUser.Settings);
            var identified = currentUser.HId != null;

            var serviceSettings = new XmlDocument();
            var serviceList = new List<ServiceSimpleModel>();

            var services = await ServicesRepository.TdServices.ToListAsync();
            foreach (var item in services)
            {

                try
                {
                    serviceSettings.LoadXml(item.Settings);
                }
                catch(Exception ex)
                {
                    _logger.LogError(ex, "Ошибка загрузки настроек сервиса {ServiceKeyId} {ServiceName}", item.KeyId, item.ServiceName);
                    continue;
                }
                  

                var usedInB2C = serviceSettings.DocumentElement?.Attributes["used-in-b2c-api"];
                if (usedInB2C == null) continue;         // Нет атрибута - идем мимо

                var serviceName = item.ServiceName;

                ServiceCost serviceCost = new ServiceCost { Cost = null, OldCost = null };
                if (serviceName != "bureau-report-for-subject")
                {
                    //serviceCost = GetServiceCost(serviceName);
                    serviceCost = await GetServiceCostAsync(serviceName);
                    if (serviceCost.Cost == null) return BadRequest();
                    /*
                    if (serviceName == "credit-report-for-subject")
                    {
                        //if (await GetFreeReport(userId)) serviceCost = 0;
                        //if (await ServicesRepository.GetFreeCreditReportsCount(userId) < 2) serviceCost = 0;
                        if (await ServicesRepository.GetFreeCreditReportsReminder(currentUser.HId) > 0) serviceCost = 0;
                    }
                    */
                }

                bool isSubscr = false;
                var isSubscriptionAttr = serviceSettings.DocumentElement?.Attributes["is-subscription"];
                if (isSubscriptionAttr != null && isSubscriptionAttr.Value == "true") isSubscr = true;

                serviceList.Add(new ServiceSimpleModel
                {
                    Id = item.KeyId,
                    Name = item.ServiceName,
                    Description = serviceSettings.DocumentElement?.Attributes["short-description"].Value,
                    Cost = serviceCost.Cost,
                    OldCost = serviceCost.OldCost,
                    CostInfo = null,
                    Available = false,
                    IsSubscription = isSubscr
                });
                
            }
            if (identified)
            {
                if (serviceList.Count != 0)
                {
                    // Проверим, выбраны ли ФИО и документ по умолчанию (без этого Traffic-Light - никак....)
                    if (string.IsNullOrEmpty(userSettings.HumanFirstName) || string.IsNullOrEmpty(userSettings.DocumentNumber)) return NotFound();

                    //TODO убрать!!!!!!
                    if (string.IsNullOrEmpty(currentUser.Settings)) _logger.LogError("User Settings is Null!!!");

                    var humanData = await ServiceControllerUtils.CreateUserData(userSettings, SubjectsRepository, _logger, currentUser, UsersRepository);
                    // запрос в сервис трафиклайт
                    var trafficLight = await TlService.GetTrafficLightAsync(userId, userSettings, humanData, clientId);
                    var scoreValue = await TlService.GetScoreValueAsync(userId, userSettings, humanData, clientId);
                    //установка флагов Paid и Available 
                    foreach (var service in serviceList)
                    {
                        service.Available = GetAvailableState(service.Name, scoreValue, trafficLight);

                        if(service.Name == "bureau-report-for-subject")
                        {
                            var serviceInfo = await GetBrfsServiceCost(service.Name, userId, trafficLight);
                            if (serviceInfo != null) //Бывает такое?
                            {
                                if (!serviceInfo.Contains('-'))
                                {
                                    service.Cost = int.Parse(serviceInfo);
                                    var userAgreement = await CreateUserAgreement(currentUser, userSettings, userId, service.Name);
                                    service.CostInfo = userAgreement;
                                }
                                else
                                {
                                    service.Cost = null;
                                    service.CostInfo = serviceInfo;
                                }
                            }
                        }
                        // этот кусок работает только для иденифицированных пользователей
                        if (service.Name == "credit-report-for-subject")
                        {
                            //if (await GetFreeReport(userId)) serviceCost = 0;
                            //if (await ServicesRepository.GetFreeCreditReportsCount(userId) < 2) serviceCost = 0;
                            var freeReportsRemainder =
                                await ServicesRepository.GetFreeCreditReportsReminder((long) currentUser.HId);
                            if (freeReportsRemainder > 0)
                            {
                                service.Cost = 0;
                                service.OldCost = null;
                            }
                            service.FreeReportRemainder = (short)freeReportsRemainder;
                        }


                        //Установим refreshTime TODO УБРАТЬ В УТИЛИТЫ ТОЧНАЯ КОПИЯ ИСПОЛЬЗУЕТСЯ ДВАЖДЫ!!!
                        if (service.Name == "credit-report-for-subject"
                            || service.Name == "credit-score-for-subject"
                            || service.Name == "credit-calc"
                            || service.Name == "ccch-request"
                            || service.Name == "bureau-report-for-subject"
                        )  //TODO - IF - переделать!!!!
                        {
                            var dbEntry = await ServicesRepository.TdServicesAsyncLog.Where(p =>
                                p.ServiceId == service.Id && p.UserId == userId && (p.ResultValue == null || p.ResultValue == "-1")).ToListAsync();
                            if (dbEntry.Any())  //есть невыполненные асинхронные процессы
                            {
                                var record = dbEntry.First();
                                var result = record.ResultValue;
                                if (result == null)
                                {
                                    //добавляем возможность перезапуска услуги клиентским приложением при очень долгом ожидании результата
                                    var timeOut = Configuration.GetValue<short>("ExternalService:globalServiseRefreshTime");  //(Таймаут из конфига в минутах)
                                    if ((DateTime.Now - record.Inserted).TotalSeconds < timeOut * 60) //По истечении таймаута услугу можно перезаказать
                                    {
                                        switch (service.Name)
                                        {
                                            case "credit-report-for-subject":
                                                service.RefreshTime =
                                                    Configuration.GetValue<short>("ExternalService:creditReportRefreshTime");
                                                break;
                                            case "credit-score-for-subject":
                                                service.RefreshTime =
                                                    Configuration.GetValue<short>("ExternalService:creditScoreRefreshTime");
                                                break;
                                            case "credit-calc":
                                                service.RefreshTime =
                                                    Configuration.GetValue<short>("ExternalService:creditCalcRefreshTime");
                                                break;
                                            case "ccch-request":
                                                service.RefreshTime =
                                                    Configuration.GetValue<short>("ExternalService:ccchRequestRefreshTime");
                                                break;
                                            case "bureau-report-for-subject":
                                                service.RefreshTime =
                                                    Configuration.GetValue<short>("ExternalService:bureauReportForSubjectRefreshTime");
                                                break;
                                            default:
                                                service.RefreshTime = 5;
                                                break;
                                        }
                                    }

                                }
                            } //Во всех остальных случаях в refreshTime пропишется 0 автоматически при создании объекта.
                            //Установить refreshTime для запроса стоимости
                            if (service.Name == "bureau-report-for-subject") 
                            {
                                //запрашиваем статус процесса
                                var costRequestStatusXml = await WebUiService.GetCostRequestStatus(userId);
                                var costRequestStatus = costRequestStatusXml.SelectSingleNode("/response/@status");
                                if (costRequestStatus != null)
                                {
                                    if (costRequestStatus.Value == "0" || costRequestStatus.Value == "1")
                                    {
                                        service.RefreshTime = Configuration.GetValue<short>("ExternalService:costRequestRefreshTime");
                                    }
                                }
                            }
                        }

                        // проверка оплаты
                        DateTime? paid = null;
                        DateTime? serviceSubscriptionDate = null;
                        var access = await PaymentInfoAsync(service.Name, userId);
                        //paid-by-subscription 10.07.2018
                        if (access != "service-not-paid")
                        {
                            if (service.Name == "event-informing")
                                // костылик для подписок на оповещения
                                paid = DateTime.Parse(access.StartsWith("paid-by-subscription") ? access.Substring(21, 10) : access.Substring(16, 10));
                            else
                            {
                                if (access.StartsWith("paid-by-subscription"))
                                    serviceSubscriptionDate = DateTime.Parse(access.Substring(21, 10));
                                if (access.StartsWith("paid-by-service"))
                                    paid = DateTime.Parse(access.Substring(16, 10));
                            }
                        }
                        service.Paid = paid;
                        service.ServiceSubscription = serviceSubscriptionDate;

                        //Флаг заказа
                        if (service.Name == "event-informing")
                        {
                            if (paid != null)
                            {
                                //Вынимаем дату из БД
                                DateTime? subcriptionEnd = null;
                                var subscriptionDataXml = await WebUiRepository.GetSubscriptionInfoAsync(userId);
                                if (subscriptionDataXml.SelectSingleNode("//@status") != null)
                                {
                                    if (subscriptionDataXml.SelectSingleNode("//@status").Value != "-4")
                                    {
                                        if (subscriptionDataXml.SelectSingleNode("//@monitoring-end") != null)
                                            subcriptionEnd = DateTime.Parse(subscriptionDataXml.SelectSingleNode("//@monitoring-end").Value);
                                        if (subcriptionEnd != paid) service.OrderRequired = true;
                                    }
                                    else
                                    {
                                        service.OrderRequired = true;
                                    }
                                }
                                else
                                {
                                    if (subscriptionDataXml.SelectSingleNode("//@monitoring-end") != null)
                                        subcriptionEnd = DateTime.Parse(subscriptionDataXml.SelectSingleNode("//@monitoring-end").Value);
                                    if (subcriptionEnd != paid) service.OrderRequired = true;
                                }
                            }
                        }
                        else
                        {
                            if (paid != null)
                            {
                                if(service.RefreshTime == 0)
                                    service.OrderRequired = true;
                            }
                        }

                        //Флаг подписки на оповещения TODO Убрать в версии V2--------------
                        var serviceData = await ServicesRepository.TdServices.FirstOrDefaultAsync(s => s.KeyId == service.Id );
                        var serviceDataSettings = new XmlDocument();
                        serviceDataSettings.LoadXml(serviceData.Settings);
                        var isSubscriptionAttr = serviceDataSettings.DocumentElement?.Attributes["is-subscription"];
                        if (isSubscriptionAttr != null && isSubscriptionAttr.Value == "true")
                            service.IsSubscription = true;
                        //------------------------------------------------------------------

                        //Коллекция подписок на услугу TODO - Убрать в утилиты - повтор в Service(id)
                        var subscriptionsList = new List<ServiceSubscriptionModel>(); 
                        XmlDocument subscriptionsXml = await ServicesRepository.GetSubscriptions(service.Name);
                        var subscriptionNodes = subscriptionsXml.SelectNodes("/response/subscription");
                        foreach (XmlNode node in subscriptionNodes)
                        {
                            var subscription = new ServiceSubscriptionModel();
                            var subscriptionXml = new XmlDocument();
                            subscriptionXml.LoadXml(node.OuterXml);
                            subscription.PayId = int.Parse(subscriptionXml.SelectSingleNode("/subscription/@pay-id").Value);
                            subscription.Description = subscriptionXml.SelectSingleNode("/subscription/@description").Value;
                            var serviceName = subscriptionXml.SelectSingleNode("/subscription/@service-name").Value;
                            var serviceCost = await GetServiceCostAsync(serviceName);
                            subscription.SubscriptionCost = (int)serviceCost.Cost;
                            subscription.SubscriptionOldCost = serviceCost.OldCost;
                            subscriptionsList.Add(subscription);
                        }

                        service.Subscriptions = subscriptionsList.ToArray();

                    }
                }
            }

            return Ok(new Pack<IEnumerable<ServiceSimpleModel>>(serviceList.AsEnumerable()));
        }

        /// <summary>
        /// Полная информация по услуге
        /// </summary>
        /// <param name="id">Идентификатор услуги</param>
        /// <response code="404">Услуга с указанным ID недоступна</response>
        /// <response code="424">Необходимо пройти идентификацию</response>
        /// <returns>Информация по услуге</returns>
        [HttpGet("/v1/Service({id})")]
        [ProducesResponseType(typeof(ServiceModel), 200)]
        [ProducesResponseType(404)]
        [ProducesResponseType(401)]
        [ProducesResponseType(typeof(ErrorModel), 424)]
        public async Task<IActionResult> Service(short id)
        {
            var userId = User.GetUserId();
            if (userId == -1) return Unauthorized();

            var clientId = User.GetClientId();
            //  Проверка входных данных!!!  - на уровне модели?  Нужно выработать единый стиль!!!!
            var service = await ServicesRepository.TdServices.FirstOrDefaultAsync(s => s.KeyId == id);
            if (service == null) return NotFound();

            var serviceSettings = new XmlDocument();
            serviceSettings.LoadXml(service.Settings);
            var usedInB2C = serviceSettings.DocumentElement?.Attributes["used-in-b2c-api"];
            if (usedInB2C == null) return NotFound();

            var currentUser = await UsersRepository.NaturalPersons.FirstOrDefaultAsync(u => u.KeyId == userId);
            var userSettings = new Settings(currentUser.Settings);

            // Должен быть идентифицирован
            //if (currentUser.HId == null) return StatusCode(424);
            if (currentUser.HId == null) return StatusCode(424, new ErrorModel("424", "Необходимо пройти идентификацию"));

            // Проверим, выбраны ли ФИО и документ по умолчанию (без этого Traffic-Light - никак....)
            if (string.IsNullOrEmpty(userSettings.HumanFirstName) || string.IsNullOrEmpty(userSettings.DocumentNumber)) return NotFound();

            //TODO убрать!!!!!!
            if (string.IsNullOrEmpty(currentUser.Settings)) _logger.LogError("User Settings is Null!!!");

            var humanData = await ServiceControllerUtils.CreateUserData(userSettings, SubjectsRepository, _logger, currentUser, UsersRepository);

            var trafficLight = await TlService.GetTrafficLightAsync(userId, userSettings, humanData, clientId);
            var scoreValue = await TlService.GetScoreValueAsync(userId, userSettings, humanData, clientId);

            //Расчет цены услуги
            string costInfo = null;
            var serviceCost = new ServiceCost
            {
                Cost = null,
                OldCost = null
            };
            short? freeReportRemainder = null;
            if (service.ServiceName != "bureau-report-for-subject")
            {
                //serviceCost = GetServiceCost(service.ServiceName);
                serviceCost = await GetServiceCostAsync(service.ServiceName);
                if (serviceCost.Cost == null) return BadRequest();
                if (service.ServiceName == "credit-report-for-subject")
                {
                    //if (await GetFreeReport(userId)) serviceCost = 0;
                    //if (await ServicesRepository.GetFreeCreditReportsCount(userId) < 2) serviceCost = 0;
                    freeReportRemainder = (short) await ServicesRepository.GetFreeCreditReportsReminder((long) currentUser.HId);
                    if (freeReportRemainder > 0) serviceCost.Cost = 0;

                }
            }
            else
            {//для сводного отчета - свой метод расчета
                costInfo = await GetBrfsServiceCost(service.ServiceName, userId, trafficLight);
                if (costInfo != null)
                {
                    if (!costInfo.Contains('-'))
                    {
                        serviceCost.Cost = int.Parse(costInfo);
                        //costInfo = null;
                        costInfo = await CreateUserAgreement(currentUser, userSettings, userId, service.ServiceName);
                    }
                }
            }

            // проверка оплаты
            DateTime? paid = null;
            DateTime? serviceSubscriptionDate = null;
            var access = await PaymentInfoAsync(service.ServiceName, userId);
            //paid-by-subscription 10.07.2018
            if (access != "service-not-paid")
            {
                if(service.ServiceName == "event-informing")
                // костылик для подписок на оповещения
                    paid = DateTime.Parse(access.StartsWith("paid-by-subscription") ? access.Substring(21, 10) : access.Substring(16, 10));
                else
                {
                    if(access.StartsWith("paid-by-subscription"))
                        serviceSubscriptionDate = DateTime.Parse(access.Substring(21, 10));
                    if(access.StartsWith("paid-by-service"))
                        paid = DateTime.Parse(access.Substring(16, 10));
                }
            }

            /*
             <settings default-access-type="execute" used-for="np" authentication-required="true" used-in-b2c-api="true" short-description="Кредитный отчет" description="В данном разделе Вы можете ознакомиться с Вашей историей запросов на получение услуги Кредитный Отчет. Кредитный отчет содержит детальную информацию из Вашей кредитной истории."><sub-request http-address="http://localhost/bureau-credit-report/request.ashx" http-timeout-in-msec="60000" data-type="text/xml" input-encoding="utf-8" output-encoding="windows-1251" />
                <subscription-services>
                    <service name="subscription-type-0001" />
                    <service name="subscription-type-0002-prom" ticket-limit="1" />
                </subscription-services>
             </settings>
            */

            var serviceModel = new ServiceModel
            {
                Name = service.ServiceName,
                Available = GetAvailableState(service.ServiceName, scoreValue, trafficLight),
                Cost = serviceCost.Cost,
                OldCost = serviceCost.OldCost,
                CostInfo = costInfo,
                Description = serviceSettings.DocumentElement?.Attributes["description"].Value,
                Id = id,
                Paid = paid,
                ServiceSubscription = serviceSubscriptionDate,
                FreeReportRemainder = freeReportRemainder
            };

            if (service.ServiceName == "event-informing")
            {
                if (paid != null)
                {
                    //Вынимаем дату из БД
                    DateTime? subscriptionEnd = null;
                    var subscriptionDataXml = await WebUiRepository.GetSubscriptionInfoAsync(userId);
                    if (subscriptionDataXml.SelectSingleNode("//@status") != null)
                    {
                        if (subscriptionDataXml.SelectSingleNode("//@status").Value != "-4")
                        {
                            if (subscriptionDataXml.SelectSingleNode("//@monitoring-end") != null)
                                subscriptionEnd = DateTime.Parse(subscriptionDataXml.SelectSingleNode("//@monitoring-end").Value);
                            if (subscriptionEnd != paid) serviceModel.OrderRequired = true;
                        }
                        else
                        {
                            serviceModel.OrderRequired = true;
                        }
                    }
                    else
                    {
                        if (subscriptionDataXml.SelectSingleNode("//@monitoring-end") != null)
                            subscriptionEnd = DateTime.Parse(subscriptionDataXml.SelectSingleNode("//@monitoring-end").Value);
                        if (subscriptionEnd != paid) serviceModel.OrderRequired = true;
                    }
                }
            }
            else
            {
                if (paid != null) serviceModel.OrderRequired = true;
            }

            //Установим refreshTime, если нужно  TODO УБРАТЬ В УТИЛИТЫ ТОЧНАЯ КОПИЯ ИСПОЛЬЗУЕТСЯ ДВАЖДЫ!!!
            if (service.ServiceName == "credit-report-for-subject" 
                || service.ServiceName == "credit-score-for-subject"
                || service.ServiceName == "credit-calc"
                || service.ServiceName == "ccch-request"
                || service.ServiceName == "bureau-report-for-subject"
                )
            {
                var dbEntry = await ServicesRepository.TdServicesAsyncLog.Where(p =>
                    p.ServiceId == id && p.UserId == userId && (p.ResultValue == null || p.ResultValue == "-1")).ToListAsync();
                if (dbEntry.Any())  //есть невыполненные асинхронные процессы
                {
                    var record = dbEntry.First();
                    var result = record.ResultValue;
                    if (result == null)
                    {
                        //добавляем возможность перезапуска услуги клиентским приложением при очень долгом ожидании результата
                        var timeOut = Configuration.GetValue<short>("ExternalService:globalServiseRefreshTime");  //(Таймаут из конфига в минутах)
                        if ((DateTime.Now - record.Inserted).TotalSeconds < timeOut * 60) //По истечении таймаута услугу можно перезаказать
                        {
                            //На время выполнения асинхронного процесса orderRequired гасим
                            serviceModel.OrderRequired = false;
                            // Установим время перезапуска процесса
                            switch (service.ServiceName)
                            {
                                case "credit-report-for-subject":
                                    serviceModel.RefreshTime =
                                        Configuration.GetValue<short>("ExternalService:creditReportRefreshTime");
                                    break;
                                case "credit-score-for-subject":
                                    serviceModel.RefreshTime =
                                        Configuration.GetValue<short>("ExternalService:creditScoreRefreshTime");
                                    break;
                                case "credit-calc":
                                    serviceModel.RefreshTime =
                                        Configuration.GetValue<short>("ExternalService:creditCalcRefreshTime");
                                    break;
                                case "ccch-request":
                                    serviceModel.RefreshTime =
                                        Configuration.GetValue<short>("ExternalService:ccchRequestRefreshTime");
                                    break;
                                case "bureau-report-for-subject":
                                    serviceModel.RefreshTime =
                                        Configuration.GetValue<short>("ExternalService:bureauReportForSubjectRefreshTime");
                                    break;
                                    default:
                                    serviceModel.RefreshTime = 5;
                                    break;
                            }
                        }
                    }
                } //Во всех остальных случаях в refreshTime пропишется 0 автоматически при создании объекта.
                //Установить refreshTime для запроса стоимости
                if (service.ServiceName == "bureau-report-for-subject")
                {
                    //запрашиваем статус процесса
                    var costRequestStatusXml = await WebUiService.GetCostRequestStatus(userId);
                    var costRequestStatus = costRequestStatusXml.SelectSingleNode("/response/@status");
                    if (costRequestStatus != null)
                    {
                        if (costRequestStatus.Value == "0" || costRequestStatus.Value == "1")
                        {
                            serviceModel.RefreshTime = Configuration.GetValue<short>("ExternalService:costRequestRefreshTime");
                        }
                    }
                }
            }

            var isSubscriptionAttr = serviceSettings.DocumentElement?.Attributes["is-subscription"];
            if (isSubscriptionAttr != null && isSubscriptionAttr.Value == "true")
            {
                // устанавливаем флаг
                serviceModel.IsSubscription = true;
                // устанавливаем опции оплаты для различных вариантов подписок
                var subscriptions = serviceSettings.DocumentElement?.SelectNodes("//service");
                var payParamsList = new List<PayParamModel>();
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
                        var childServiceCost = await GetServiceCostAsync(subscriptionName);
                        var payParams = new PayParamModel
                        {
                            Name = subscriptionName,
                            //Cost = GetServiceCost(subscriptionName),
                            Cost = childServiceCost.Cost,
                            OldCost = childServiceCost.OldCost,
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
                serviceModel.SubscriptionParam = new SubscriptionParamModel { CostOptions = payParamsList.ToArray() };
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
                    var alerts = new AlertsModel();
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
                        alerts.HumanTresholdUtilAbsH = int.Parse(htuah.Value.Contains('.')
                            ? htuah.Value.Substring(0, htuah.Value.IndexOf('.'))
                            : htuah.Value);
                    }
                    var htual = subscriptionDataXml.SelectSingleNode("//@human-threshold-util-abs-l");
                    if (htual != null)
                    {
                        alerts.HumanTresholdUtilAbsL = int.Parse(htual.Value.Contains('.')
                            ? htual.Value.Substring(0, htual.Value.IndexOf('.'))
                            : htual.Value);
                    }
                    serviceModel.SubscriptionParam.Alerts = alerts;
                    // Каналы оповещения
                    var notificationMethods = new NotificationMethodsModel
                    {
                        Push = false // Пока недоступно
                    };
                    if (subscriptionDataXml.SelectSingleNode("//@alert-sms-enable") != null &&
                        userSettings.PhoneConfirmed)
                        notificationMethods.Sms = true;
                    if (subscriptionDataXml.SelectSingleNode("//@alert-email-enable") != null &&
                        userSettings.EmailConfirmed)
                        notificationMethods.Email = true;
                    serviceModel.SubscriptionParam.NotificationMethods = notificationMethods;
                }
            }

            //подписки TODO - убрать в утилиты 
            var subscriptionsList = new List<ServiceSubscriptionModel>();
            XmlDocument subscriptionsXml = await ServicesRepository.GetSubscriptions(service.ServiceName);
            var subscriptionNodes = subscriptionsXml.SelectNodes("/response/subscription");
            foreach (XmlNode node in subscriptionNodes)
            {
                var subscription = new ServiceSubscriptionModel();
                var subscriptionXml = new XmlDocument();
                subscriptionXml.LoadXml(node.OuterXml);
                subscription.PayId = int.Parse(subscriptionXml.SelectSingleNode("/subscription/@pay-id").Value);
                subscription.Description = subscriptionXml.SelectSingleNode("/subscription/@description").Value;
                var serviceName = subscriptionXml.SelectSingleNode("/subscription/@service-name").Value;
                var serviceSubscriptionCost = await GetServiceCostAsync(serviceName);
                subscription.SubscriptionCost = (int)serviceSubscriptionCost.Cost;
                subscription.SubscriptionOldCost = serviceSubscriptionCost.OldCost;
                subscriptionsList.Add(subscription);
            }

            serviceModel.Subscriptions = subscriptionsList.ToArray();
            
            return Ok(serviceModel);
        }

        /// <summary>
        /// Предыдущие результаты по услуге списком
        /// </summary>
        /// <param name="id">Идентификатор услуги</param>
        /// <param name="beginDate">Дата услуги от</param>
        /// <param name="endDate">Дата услуги до</param>
        /// <response code="404">Услуга с указанным ID недоступна</response>
        /// <response code="404">Информация по данной услуге отсутствует</response>
        /// <returns>Список ранее полученных отчетов в рамках указанной услуги</returns>
        [HttpGet("/v1/Service({id})/Reports")]
        [ProducesResponseType(typeof(Pack<List<ReportSimpleModel>>), 200)]
        [ProducesResponseType(404)]
        [ProducesResponseType(401)]
        [ProducesResponseType(424)]
        public async Task<IActionResult> History(short id, DateTime? beginDate, DateTime? endDate)
        {
            var userId = User.GetUserId();
            if (userId == -1) return Unauthorized();

            var service = await ServicesRepository.TdServices.FirstOrDefaultAsync(s => s.KeyId == id);
            if (service == null) return NotFound();
            var serviceSettings = new XmlDocument();
            serviceSettings.LoadXml(service.Settings);
            var usedInB2C = serviceSettings.DocumentElement?.Attributes["used-in-b2c-api"];
            if (usedInB2C == null) return NotFound();

            var serviceName = service.ServiceName;

            var rmList = new List<ReportSimpleModel>();

            if (serviceName == "credit-report-for-subject")
            {
                // Получение humanId для дальнейшего получения всех привязанных к нему userId
                var humanId = await UsersRepository.GetHumanIdByUserIdAsync(userId);
                if (humanId == null)
                    return NotFound();

                // Получение списка userId, привязанных к humanId
                var humanUserIds = UsersRepository.NaturalPersons.Where(x => x.HId != null && x.HId == humanId.Value).Select(x => x.KeyId).ToArray();

                // Получение всех кредитных отчетов связанных со списком userId
                var humanReports = new List<XDocument>();
                foreach (var humanUserId in humanUserIds)
                {
                    var userReports = await WebUiRepository.GetReportsInfo(humanUserId);
                    if (userReports == null)
                        continue;
                    humanReports.Add(XDocument.Parse(userReports));
                }
                
                if (!humanReports.Any())
                    return NotFound();

                // Создание единого документа со всеми кредитными отчетами от всех userId
                var reportsAll = new XDocument(new XElement("items"));
                foreach (var item in humanReports.SelectMany(x => x.Descendants("item").ToArray()))
                    reportsAll.Root.Add(item);
                
                var responseXmlAll = new XmlDocument();
                responseXmlAll.LoadXml(reportsAll.ToString());

                //проверка соответствия списков отчетов и генерация Guid в логе для отчетов, которых нет в списке -------------------TODO!!!!  Убрать в Функцию!!!!
                var oldReportCountXml = await WebUiService.GetReportsInfoForUser(userId, serviceName, "count");
                var oldReportCount = int.Parse(oldReportCountXml.SelectSingleNode("//@count")?.Value ?? "0");
                var newReportCount = await ServicesRepository.TdServicesAsyncLog.CountAsync(s =>
                        s.ServiceName == serviceName && s.UserId == userId && s.ResultValue != null && s.ResultValue != "-1");

                var oldReportIdStringList = new List<string>();
                //получаем список id отчетов
                var oldReportsListXml = await WebUiService.GetReportsInfoForUser(userId, serviceName, "list");
                var oldReportsIdList = new List<long>();

                var oldReportsListNodes = oldReportsListXml.SelectNodes("/response/report-id");
                foreach (XmlNode node in oldReportsListNodes)
                {
                    var nodeValue = node.FirstChild.Value;
                    if (nodeValue != null)
                    {
                        oldReportsIdList.Add(long.Parse(nodeValue));
                        oldReportIdStringList.Add(nodeValue);
                    }
                }

                if (newReportCount < oldReportCount) //пользователь настучал отчетов в старом приложении - надо сгенерить GUID-ы для отчетов, созданных в старом приложении
                {
                    var newReportsIdList = new List<long>();
                    var newReportsList = await ServicesRepository.TdServicesAsyncLog
                        .Where(s => s.ServiceId == id && s.UserId == userId).ToListAsync();
                    foreach (var report in newReportsList)
                    {
                        if(report.ResultValue != null && report.ResultValue != "-1")
                            newReportsIdList.Add(long.Parse(report.ResultValue));
                    }
                    
                    foreach (var reportId in oldReportsIdList)
                    {
                        //Подставляем отчет в асинхронную таблицу
                        if (newReportsIdList.Contains(reportId)) 
                            continue;

                        //await OrderAsyncSaver.SaveOrderAsync(Guid.NewGuid(), reportId);
                        //ServicesRepository.InsertNewAsyncRequest(Guid.NewGuid(), "ReportId", id, userId, serviceName, null, 0, long.Parse(ticketId));
                        _logger.LogWarning($"Попытка добавить запрос в таблицу. ReportId: {reportId}, oldReportCuont:{oldReportCount}, newReportCount:{newReportCount}");
                        //var alreadyExist = await ServicesRepository.TdServicesAsyncLog.FirstOrDefaultAsync(s => s.ResultValue == $"{reportId}");

                        XmlDocument ticketXml = await ServicesRepository.GetPaymentTicket(reportId);
                        long? ticketId = null;
                        if (ticketXml != null) ticketId = long.Parse(ticketXml.SelectSingleNode("//response/@ticket-id").Value);
                        if (ticketId != null)
                        {
                            var alreadyExist = await ServicesRepository.TdServicesAsyncLog.FirstOrDefaultAsync(s => s.TicketId == ticketId);
                            if (alreadyExist == null)
                            {
                                _logger.LogWarning($"Добавляем запрос в таблицу. ReportId: {reportId}");
                                //await OrderAsyncSaver.InsertOldOrderAsync(reportId, userId, id, serviceName, "ReportId", null);
                                //Для кредитного отчета ищем и записываем ticketId
                                //XmlDocument ticketXml = await ServicesRepository.GetPaymentTicket(reportId);
                                //long? ticketId = null;
                                //if (ticketXml != null) ticketId = long.Parse(ticketXml.SelectSingleNode("//response/@ticket-id").Value);                                                       
                                await OrderAsyncSaver.InsertOldOrderAsync(reportId, userId, id, serviceName,
                                    "ReportId", ticketId);
                            }
                        }
                    }
                }
                
                var reportsList = await ServicesRepository.TeAsyncLogAndCode
                    .Where(s => s.ServiceId == id && s.ResultValue != null && oldReportIdStringList.Contains(s.ResultValue)).OrderBy(s => s.Inserted).ToListAsync();
                
                foreach (var reportFromLog in reportsList)
                {
                    var rsm = new ReportSimpleModel
                    {
                        Id = reportFromLog.Guid,
                        RefreshTime = 0
                    };

                    var oldReportIdString = reportFromLog.ResultValue;

                    if (!string.IsNullOrEmpty(oldReportIdString)) //данные есть - надо заполнить Breif и дату из XML
                    {
                        if (oldReportIdString != "-1") //Проверяем - нет ли ошибки
                        {
                            var oldReportId = long.Parse(oldReportIdString);
                            var report = responseXmlAll.SelectSingleNode($"/items/item[@id = '{oldReportId}']");

                            //if (!string.IsNullOrEmpty(report.OuterXml))
                            if (report != null)
                            {
                                var reportXml = new XmlDocument();
                                reportXml.LoadXml(report.OuterXml);
                                rsm.Date = DateTime.Parse(reportXml.SelectSingleNode("//item/@cd").Value);
                                var crsbm = new CreditReportShortBreifModel();

                                var ratingXml = reportXml.SelectSingleNode("//traffic-light/@code");
                                crsbm.Rating = ratingXml?.Value;

                                //CurrentDebit TODO - вынести этот кусок в метод. 100% дубль!---------
                                var credits = new List<CurrentDebitModel>();
                                var creditsXmlList = reportXml.SelectNodes("//credits/current-debt");
                                foreach (XmlNode node in creditsXmlList) //проверять на null не нужно?
                                {
                                    var credit = new CurrentDebitModel();
                                    var nodeXml = new XmlDocument();
                                    nodeXml.LoadXml(node.OuterXml);
                                    var amount = nodeXml.SelectSingleNode("//@amount");
                                    if (amount != null)
                                        credit.Amount = decimal.Round(decimal.Parse(amount.Value.Replace('.', ',')), 2);
                                    credit.Currenсy = nodeXml.SelectSingleNode("//@currency")?.Value;
                                    var monthly = nodeXml.SelectSingleNode("//@monthly");
                                    if (monthly != null)
                                        credit.Monthly = decimal.Round(decimal.Parse(monthly.Value.Replace('.', ',')), 2);
                                    credits.Add(credit);
                                }
                                if (credits.Count != 0) crsbm.CurrentDebit = credits.ToArray();
                                //----------------------------------------------------------------------

                                //currentOverdueDebits - null? true false
                                var currentOverdueDebitsXml = reportXml.SelectNodes("//overdue-debts-current/d");
                                if (currentOverdueDebitsXml.Count != 0)  //случай, когда данные есть
                                    crsbm.CurrentOverdueDebit = false;
                                foreach (XmlNode node in currentOverdueDebitsXml)
                                {
                                    var nodeXml = new XmlDocument();
                                    nodeXml.LoadXml(node.OuterXml);
                                    
                                    int.TryParse(nodeXml.SelectSingleNode("//@count").Value, out var countResult);
                                    if (countResult != 0)  //если есть просрочки
                                    {
                                        crsbm.CurrentOverdueDebit = true;
                                        break;
                                    }
                                }

                                var requestsCountXml = reportXml.SelectSingleNode("//requests/@request-count");
                                var requestsCount = requestsCountXml?.Value;
                                if (requestsCount != null) crsbm.RequestsCount = int.Parse(requestsCount);

                                //Признак бесплатного или промо отчета. Тянется из таблицы "te_paiments"
                                crsbm.ReportPaymentStatus = ServiceControllerUtils.GetReportPaymentStatus(reportFromLog.IdPaymentService);
                                rsm.Brief = crsbm;
                            }
                            else
                            {
                                var rfld = reportFromLog.Inserted;
                                rsm.Date = new DateTime(rfld.Year, rfld.Month, rfld.Day, rfld.Hour, rfld.Minute, rfld.Second);
                            }
                        }
                        else
                        {
                            //rsm.Date = reportFromLog.Inserted;
                            var rfld = reportFromLog.Inserted;
                            rsm.Date = new DateTime(rfld.Year, rfld.Month, rfld.Day, rfld.Hour, rfld.Minute, rfld.Second);
                        }
                    }
                    else
                    {
                        rsm.Brief = null;
                        //rsm.Date = reportFromLog.Inserted;
                        var rfld = reportFromLog.Inserted;
                        rsm.Date = new DateTime(rfld.Year, rfld.Month, rfld.Day, rfld.Hour, rfld.Minute, rfld.Second);
                        //добавляем возможность перезапуска услуги клиентским приложением при очень долгом ожидании результата
                        var timeOut = Configuration.GetValue<short>("ExternalService:globalServiseRefreshTime");  //(Таймаут из конфига в минутах)

                        //По истечении таймаута услугу можно перезаказать
                        rsm.RefreshTime = (DateTime.Now - reportFromLog.Inserted).TotalSeconds < timeOut * 60
                            ? Configuration.GetValue<short>("ExternalService:creditReportRefreshTime")
                            : (short) 0;
                    }
                    rmList.Add(rsm);
                }
                return Ok(new Pack<IEnumerable<ReportSimpleModel>>(rmList.AsEnumerable()));
            }
            else if (serviceName == "credit-score-for-subject")
            {
                //Получаем инфо по всем отчетам
                var reportsAll = await WebUiRepository.GetReportsInfo(userId);
                var responseXmlAll = new XmlDocument();
                responseXmlAll.LoadXml(reportsAll);


                //проверка соответствия списков отчетов и генерация GUIG в логе для отчетов, которых нет в списке -------------------!!!! TODO Убрать в Функцию!!!! Такой же кусок в КО!!!
                var oldReportCountXml = await WebUiService.GetReportsInfoForUser(userId, serviceName, "count");
                var oldReportCount = int.Parse(oldReportCountXml.SelectSingleNode("//@count").Value);
                var newReportCount =
                    await ServicesRepository.TdServicesAsyncLog.CountAsync(s =>
                        s.ServiceName == serviceName && s.UserId == userId && s.ResultValue != null && s.ResultValue != "-1");
                //var oldReportCountXml = await WebUiService.GetReportsInfoForUser(userId, serviceName, "count");
                //var oldReportCount = int.Parse(oldReportCountXml.SelectSingleNode("//@count").Value);
                if (newReportCount < oldReportCount
                ) //пользователь настучал отчетов в старом приложении - надо сгенерить GUID-ы для отчетов, созданных в старом приложении
                {
                    //получаем список id отчетов
                    var oldReportsListXml = await WebUiService.GetReportsInfoForUser(userId, serviceName, "list");

                    var oldReportsIdList = new List<long>();
                    var oldReportsListNodes = oldReportsListXml.SelectNodes("/response/report-id");
                    foreach (XmlNode node in oldReportsListNodes)
                    {
                        var nodeValue = node.FirstChild.Value;
                        if(nodeValue != null)
                            oldReportsIdList.Add(long.Parse(nodeValue));
                    }

                    var newReportsIdList = new List<long>();
                    var newReportsList = await ServicesRepository.TdServicesAsyncLog
                        .Where(s => s.ServiceId == id && s.UserId == userId).ToListAsync();
                    foreach (var report in newReportsList)
                    {
                        if(report.ResultValue != null && report.ResultValue != "-1")
                            newReportsIdList.Add(long.Parse(report.ResultValue));
                    }

                    foreach (var reportId in oldReportsIdList)
                    {
                        //Подставляем отчет в асинхронную таблицу
                        if (!newReportsIdList.Contains(reportId))
                        {
                            //await OrderAsyncSaver.SaveOrderAsync(Guid.NewGuid(), reportId);
                            //ServicesRepository.InsertNewAsyncRequest(Guid.NewGuid(), "ReportId", id, userId, serviceName, null, 0, long.Parse(ticketId));
                            _logger.LogInformation($"Insert old report with ID: {reportId}");
                            await OrderAsyncSaver.InsertOldOrderAsync(reportId, userId, id, serviceName, "ReportId", null);
                            //XmlDocument ticketXml = await ServicesRepository.GetPaymentTicket(reportId);
                            //long? ticketId = null;
                            //if (ticketXml != null) ticketId = long.Parse(ticketXml.SelectSingleNode("//response/@ticket-id").Value);
                            //await OrderAsyncSaver.InsertOldOrderAsync(reportId, userId, id, serviceName, "ReportId", ticketId);
                        }

                    }
                }
                //Получаем список из лога
                var reportsList = await ServicesRepository.TdServicesAsyncLog.Where(s => s.ServiceId == id && s.UserId == userId).OrderBy(s => s.Inserted).ToListAsync();
                foreach (var reportFromLog in reportsList)
                {
                    var rsm = new ReportSimpleModel
                    {
                        Id = reportFromLog.Guid,
                        RefreshTime = 0
                    };

                    var oldReportIdString = reportFromLog.ResultValue;

                    if (oldReportIdString != null) //данные есть - надо заполнить Breif и дату из XML
                    {
                        if (oldReportIdString != "-1") //обходим невыполненный процесс 
                        {
                            var oldReportId = long.Parse(oldReportIdString);
                            var report = responseXmlAll.SelectSingleNode($"/items/item[@id = '{oldReportId}']");

                            if(report == null) continue;

                            var reportXml = new XmlDocument();
                            reportXml.LoadXml(report.OuterXml);
                            rsm.Date = DateTime.Parse(reportXml.SelectSingleNode("//item/@cd").Value);

                            var cssbm = new CreditScoreShortBreifModel();

                            var scoreXml = reportXml.SelectSingleNode("//extended/@Score");
                            var score = scoreXml?.Value;
                            if (!String.IsNullOrEmpty(score)) cssbm.Score = int.Parse(score);
                            else cssbm.Title = "Недостаточно данных";
                            if (cssbm.Score != null)
                            {
                                if (cssbm.Score > 490) cssbm.Title = "Отлично";
                                else if (cssbm.Score > 450) cssbm.Title = "Хорошо";
                                else if (cssbm.Score > 430) cssbm.Title = "Удовлетворительно";
                                else if (cssbm.Score > 385) cssbm.Title = "Плохо";
                                else cssbm.Title = "Очень плохо";
                            }
                            rsm.Brief = cssbm;
                        }
                        else
                        {
                            //rsm.Date = reportFromLog.Inserted;
                            var rfld = reportFromLog.Inserted;
                            rsm.Date = new DateTime(rfld.Year, rfld.Month, rfld.Day, rfld.Hour, rfld.Minute, rfld.Second);
                        }
                    }
                    else
                    {
                        rsm.Brief = null;
                        //rsm.Date = reportFromLog.Inserted;
                        var rfld = reportFromLog.Inserted;
                        rsm.Date = new DateTime(rfld.Year, rfld.Month, rfld.Day, rfld.Hour, rfld.Minute, rfld.Second);
                        //добавляем возможность перезапуска услуги клиентским приложением при очень долгом ожидании результата
                        var timeOut = Configuration.GetValue<short>("ExternalService:globalServiseRefreshTime");  //(Таймаут из конфига в минутах)

                        //По истечении таймаута услугу можно перезаказать
                        rsm.RefreshTime = (DateTime.Now - reportFromLog.Inserted).TotalSeconds < timeOut * 60
                            ? Configuration.GetValue<short>("ExternalService:creditScoreRefreshTime")
                            : (short) 0;
                    }
                    rmList.Add(rsm);
                }
                return Ok(new Pack<IEnumerable<ReportSimpleModel>>(rmList.AsEnumerable()));
            }
            else if (serviceName == "event-informing")
            {

                var subscriptionDataXml = await WebUiRepository.GetSubscriptionInfoAsync(userId);
                var x00 = subscriptionDataXml.SelectSingleNode("//@alert-code");
                var currentSubscription = x00 != null; // Подписка существует или существовала (есть запись в te_alerts) - человек впринципе пользовался подпиской
                
                //ищем guid для пользователя в асинхронном логе 
                var guidResp = await ServicesRepository.TdServicesAsyncLog.FirstOrDefaultAsync(s => s.UserId == userId && s.ServiceName == serviceName);
                if (guidResp == null && currentSubscription) //подписка есть, а записи в логе нет - делаем запись
                {
                    var result = $"<last-operation type=\"extend-alert-subscription\" date=\"{DateTime.Now:dd.MM.yyyy HH:mm:ss}\" />";
                    _logger.LogInformation($"Insert old report with ID: {serviceName}");
                    await OrderAsyncSaver.InsertOldOrderAsync(result, userId, id, serviceName, "AlertDataChange", null);
                    //Еще раз ищем GUID
                    guidResp = await ServicesRepository.TdServicesAsyncLog.FirstOrDefaultAsync(s => s.UserId == userId && s.ServiceName == serviceName);
                }
                if (guidResp == null) return Ok(new Pack<IEnumerable<ReportSimpleModel>>(rmList.AsEnumerable())); //возвращаем пустышку
                //читаем данные
                var lastOperationInfo = await ServicesRepository.TdServicesAsyncLog.FirstOrDefaultAsync(s => s.Guid == guidResp.Guid);
                var lastOperationInfoXml = new XmlDocument();
                lastOperationInfoXml.LoadXml(lastOperationInfo.ResultValue);
                var lastOperationType = lastOperationInfoXml.SelectSingleNode("//last-operation/@type").Value;
                var lastOperationDate = lastOperationInfoXml.SelectSingleNode("//last-operation/@date").Value;
                var alertShortBreifModel = new AlertShortBreifModel();
                if (lastOperationType == "extend-alert-subscription") alertShortBreifModel.LastOperationType = "Купить или продлить подписку на оповещения";
                if (lastOperationType == "change-alert-channels") alertShortBreifModel.LastOperationType = "Изменить способы оповещения";
                if (lastOperationType == "change-alert-set") alertShortBreifModel.LastOperationType = "Изменить состав оповещений";
                if (lastOperationType == "delete-alert-subscription") alertShortBreifModel.LastOperationType = "Удалить текущую подписку";

                var reportSimpleModel = new ReportSimpleModel
                {
                    Id = guidResp.Guid,
                    Date = DateTime.Parse(lastOperationDate),
                    Brief = alertShortBreifModel,
                    RefreshTime = 0
                };
                rmList.Add(reportSimpleModel);
                return Ok(new Pack<IEnumerable<ReportSimpleModel>>(rmList.AsEnumerable()));
            }
            else if (serviceName == "credit-calc")
            {
                var calcDataList = await ServicesRepository.TdServicesAsyncLog.Where(s => s.ServiceId == id && s.UserId == userId).OrderBy(s => s.Inserted).ToListAsync();

                foreach (var calcData in calcDataList)
                {
                    var reportSimpleModel = new ReportSimpleModel();
                    var crditCalcShortBreifModel = new CreditCalcShortBreifModel();
                    if (calcData.ResultValue != null) //Если данные есть - заполняем Breif
                    {
                        if (calcData.ResultValue != "-1") //обходим невыполненный процесс 
                        {
                            crditCalcShortBreifModel.CreditCalcResult = decimal.Parse(calcData.ResultValue);
                            reportSimpleModel.RefreshTime = 0;
                            reportSimpleModel.Brief = crditCalcShortBreifModel;
                        }
                        else
                        {
                            reportSimpleModel.Brief = null;
                            reportSimpleModel.RefreshTime = 0;
                        }
                    }
                    else
                    {
                        reportSimpleModel.Brief = null;
                        crditCalcShortBreifModel.CreditCalcResult = null;
                        //добавляем возможность перезапуска услуги клиентским приложением при очень долгом ожидании результата
                        var timeOut = Configuration.GetValue<short>("ExternalService:globalServiseRefreshTime");  //(Таймаут из конфига в минутах)

                        //По истечении таймаута услугу можно перезаказать
                        reportSimpleModel.RefreshTime = (DateTime.Now - calcData.Inserted).TotalSeconds < timeOut * 60
                            ? Configuration.GetValue<short>("ExternalService:creditCalcRefreshTime")
                            : (short) 0;
                    }

                    reportSimpleModel.Id = calcData.Guid; //!!!  Подставляем GUID
                    //reportSimpleModel.Date = calcData.Inserted;
                    var rfld = calcData.Inserted;
                    reportSimpleModel.Date = new DateTime(rfld.Year, rfld.Month, rfld.Day, rfld.Hour, rfld.Minute, rfld.Second);

                    rmList.Add(reportSimpleModel);
                }
                //TODO  !!!! Убрать, когда все переделаем на "ReportSimpleModel2"
                return Ok(new Pack<IEnumerable<ReportSimpleModel>>(rmList.AsEnumerable()));
            }
            else if(serviceName == "ccch-request")
            {
                //Обновляем состояние
                var reportsAll = await WebUiRepository.GetReportsInfo(userId);
                var responseXmlAll = new XmlDocument();
                responseXmlAll.LoadXml(reportsAll);
                //Перезапись extended
                await SaveNewItems(responseXmlAll);
                
                
                
                //перечитаем данные для отображения
                //reportsAll = await WebUiRepository.GetReportsInfo(userId);
                //responseXmlAll.LoadXml(reportsAll);




                // Получение humanId для дальнейшего получения всех привязанных к нему userId
                var humanId = await UsersRepository.GetHumanIdByUserIdAsync(userId);
                if (humanId == null)
                    return NotFound();

                // Получение списка userId, привязанных к humanId
                var humanUserIds = UsersRepository.NaturalPersons.Where(x => x.HId != null && x.HId == humanId.Value).Select(x => x.KeyId).ToArray();

                // Получение всех кредитных отчетов связанных со списком userId
                var humanReports = new List<XDocument>();
                foreach (var humanUserId in humanUserIds)
                {
                    var userReports = await WebUiRepository.GetReportsInfo(humanUserId);
                    if (userReports == null)
                        continue;
                    humanReports.Add(XDocument.Parse(userReports));
                }

                if (!humanReports.Any())
                    return NotFound();

                // Создание единого документа со всеми кредитными отчетами от всех userId
                var reportsAllCCCH = new XDocument(new XElement("items"));
                foreach (var item in humanReports.SelectMany(x => x.Descendants("item").ToArray()))
                    reportsAllCCCH.Root.Add(item);

                responseXmlAll.LoadXml(reportsAllCCCH.ToString());




                //проверка соответствия списков отчетов и генерация GUIG в логе для отчетов, которых нет в списке -------------------TODO!!!!  Убрать в Функцию!!!!
                var oldReportCountXml = await WebUiService.GetReportsInfoForUser(userId, serviceName, "count");
                var oldReportCount = int.Parse(oldReportCountXml.SelectSingleNode("//@count").Value);
                var newReportCount =
                    await ServicesRepository.TdServicesAsyncLog.CountAsync(s =>
                        s.ServiceName == serviceName && s.UserId == userId && s.ResultValue != null && s.ResultValue != "-1");
                //var oldReportCountXml = await WebUiService.GetReportsInfoForUser(userId, serviceName, "count");
                //var oldReportCount = int.Parse(oldReportCountXml.SelectSingleNode("//@count").Value);
                if (newReportCount < oldReportCount) //пользователь настучал отчетов в старом приложении - надо сгенерить GUID-ы для отчетов, созданных в старом приложении
                {
                    //получаем список id отчетов
                    var oldReportsListXml = await WebUiService.GetReportsInfoForUser(userId, serviceName, "list");

                    var oldReportsIdList = new List<long>();
                    var oldReportsListNodes = oldReportsListXml.SelectNodes("/response/report-id");
                    foreach (XmlNode node in oldReportsListNodes)
                    {
                        var nodeValue = node.FirstChild.Value;
                        if (nodeValue != null)
                            oldReportsIdList.Add(long.Parse(nodeValue));
                    }

                    var newReportsIdList = new List<long>();
                    var newReportsList = await ServicesRepository.TdServicesAsyncLog
                        .Where(s => s.ServiceId == id && s.UserId == userId).ToListAsync();
                    foreach (var report in newReportsList)
                    {
                        if (report.ResultValue != null && report.ResultValue != "-1")
                            newReportsIdList.Add(long.Parse(report.ResultValue));
                    }

                    foreach (var reportId in oldReportsIdList)
                    {
                        //Подставляем отчет в асинхронную таблицу
                        if (!newReportsIdList.Contains(reportId))
                        {
                            //await OrderAsyncSaver.SaveOrderAsync(Guid.NewGuid(), reportId);
                            //ServicesRepository.InsertNewAsyncRequest(Guid.NewGuid(), "ReportId", id, userId, serviceName, null, 0, long.Parse(ticketId));
                            _logger.LogInformation($"Insert old report with ID: {reportId}");
                            await OrderAsyncSaver.InsertOldOrderAsync(reportId, userId, id, serviceName, "ReportId", null);
                            //XmlDocument ticketXml = await ServicesRepository.GetPaymentTicket(reportId);
                            //long? ticketId = null;
                            //if (ticketXml != null) ticketId = long.Parse(ticketXml.SelectSingleNode("//response/@ticket-id").Value);                                                       
                            //await OrderAsyncSaver.InsertOldOrderAsync(reportId, userId, id, serviceName, "ReportId", ticketId);
                        }

                    }
                }

                var reportsList = await ServicesRepository.TdServicesAsyncLog.Where(s => s.ServiceId == id && s.UserId == userId).OrderBy(s => s.Inserted).ToListAsync();

                foreach (var reportFromLog in reportsList)
                {
                    var rsm = new ReportSimpleModel
                    {
                        Id = reportFromLog.Guid,
                        RefreshTime = 0
                    };

                    var oldReportIdString = reportFromLog.ResultValue;

                    if (oldReportIdString != null) //данные есть - надо заполнить Breif и дату из XML
                    {
                        var oldReportId = long.Parse(oldReportIdString);
                        var report = responseXmlAll.SelectSingleNode($"/items/item[@id = '{oldReportId}']");
                        //start change 22.12.2021
                        if (report != null)
                        {
                        //end change 22.12.2021
                            var reportXml = new XmlDocument();
                            reportXml.LoadXml(report.OuterXml);
                            rsm.Date = DateTime.Parse(reportXml.SelectSingleNode("//item/@cd").Value);
                            //OUT
                            var ccchModel = new CcchShortBreifModel();

                            //проверим - есть ли вообще тег <extended>
                            var extended = reportXml.SelectSingleNode("//item/data/extended");
                            if (extended != null && extended.InnerXml != "")
                            {
                                var ccchStatus = extended.SelectSingleNode("//ccch-status/part/@status");  //!!!! Читаем сразу статус!!!!! <ccch-status><part id="145165" status="0" /></ccch-status> 
                                if (ccchStatus != null)
                                {
                                    if (ccchStatus.Value == "0")
                                    {
                                        ccchModel.RequestStatus = 0;
                                        ccchModel.StatusTitle = "Обработка";
                                        rsm.RefreshTime = Configuration.GetValue<short>("ExternalService:ccchRequestRefreshTime");
                                    }
                                    else if (ccchStatus.Value == "1")
                                    {
                                        ccchModel.RequestStatus = 0;
                                        ccchModel.StatusTitle = "Обработка";
                                        rsm.RefreshTime = Configuration.GetValue<short>("ExternalService:ccchRequestRefreshTime");
                                    }
                                }
                                else
                                {
                                    var resultNode = extended.SelectSingleNode("//result/@code"); // <extended><result code="910", "900" 
                                    if (resultNode != null)
                                    {
                                        if (resultNode.Value == "900")
                                        {
                                            ccchModel.RequestStatus = 1;
                                            ccchModel.StatusTitle = "Выполнено";
                                            var rType = reportXml.SelectSingleNode("//item/data/extended/result/@request-type");
                                            if (rType != null)
                                                ccchModel.RequestType = rType.Value;
                                            var dataText = new XmlDocument();
                                            dataText.LoadXml(extended.OuterXml);
                                        }
                                        else if (resultNode.Value == "910")
                                        {
                                            ccchModel.RequestStatus = 2;
                                            ccchModel.StatusTitle = extended.SelectSingleNode("//data/@text").Value;
                                        }
                                        else
                                        {
                                            ccchModel.RequestStatus = 101;
                                            ccchModel.StatusTitle = "Ошибка";
                                        }
                                    }
                                    else
                                    {
                                        ccchModel.RequestStatus = 101;
                                        ccchModel.StatusTitle = "Ошибка";
                                    }

                                }
                            }
                            else
                            {
                                ccchModel.RequestStatus = 101;
                                ccchModel.StatusTitle = "Ошибка";
                            }
                            rsm.Brief = ccchModel;
                            rmList.Add(rsm);

                        //start change 22.12.2021
                        }
                        //end change 22.12.2021
                    }
                    else
                    {
                        rsm.Brief = null;
                        //rsm.Date = reportFromLog.Inserted;
                        var rfld = reportFromLog.Inserted;
                        rsm.Date = new DateTime(rfld.Year, rfld.Month, rfld.Day, rfld.Hour, rfld.Minute, rfld.Second);
                        rsm.RefreshTime = Configuration.GetValue<short>("ExternalService:ccchRequestRefreshTime");
                        rmList.Add(rsm);
                    }
                    
                }

                //await RefreshItems(userId);

                return Ok(new Pack<IEnumerable<ReportSimpleModel>>(rmList.AsEnumerable()));
            }
            else if (serviceName == "bureau-report-for-subject")
            {
                //Получаем список отчетов (скопом)
                var reportsAll = await WebUiRepository.GetReportsInfo(userId);
                var responseXmlAll = new XmlDocument();
                responseXmlAll.LoadXml(reportsAll);

                //проверка соответствия списков отчетов и генерация GUIG в логе для отчетов, которых нет в списке -------------------TODO!!!!  Убрать в Функцию!!!!
                var oldReportCountXml = await WebUiService.GetReportsInfoForUser(userId, serviceName, "count");
                var oldReportCount = int.Parse(oldReportCountXml.SelectSingleNode("//@count").Value);
                var newReportCount =
                    await ServicesRepository.TdServicesAsyncLog.CountAsync(s =>
                        s.ServiceName == serviceName && s.UserId == userId && s.ResultValue != null && s.ResultValue != "-1");
                //var oldReportCountXml = await WebUiService.GetReportsInfoForUser(userId, serviceName, "count");
                //var oldReportCount = int.Parse(oldReportCountXml.SelectSingleNode("//@count").Value);
                if (newReportCount < oldReportCount) //пользователь настучал отчетов в старом приложении - надо сгенерить GUID-ы для отчетов, созданных в старом приложении
                {
                    //получаем список id отчетов
                    var oldReportsListXml = await WebUiService.GetReportsInfoForUser(userId, serviceName, "list");

                    var oldReportsIdList = new List<long>();
                    var oldReportsListNodes = oldReportsListXml.SelectNodes("/response/report-id");
                    foreach (XmlNode node in oldReportsListNodes)
                    {
                        var nodeValue = node.FirstChild.Value;
                        if (nodeValue != null)
                            oldReportsIdList.Add(long.Parse(nodeValue));
                    }

                    var newReportsIdList = new List<long>();
                    var newReportsList = await ServicesRepository.TdServicesAsyncLog
                        .Where(s => s.ServiceId == id && s.UserId == userId).ToListAsync();
                    foreach (var report in newReportsList)
                    {
                        if (report.ResultValue != null && report.ResultValue != "-1")
                            newReportsIdList.Add(long.Parse(report.ResultValue));
                    }

                    foreach (var reportId in oldReportsIdList)
                    {
                        //Подставляем отчет в асинхронную таблицу
                        if (!newReportsIdList.Contains(reportId))
                        {
                            //await OrderAsyncSaver.SaveOrderAsync(Guid.NewGuid(), reportId);
                            //ServicesRepository.InsertNewAsyncRequest(Guid.NewGuid(), "ReportId", id, userId, serviceName, null, 0, long.Parse(ticketId));
                            _logger.LogInformation($"Insert old report with ID: {reportId}");

                            //проверим статус для сводного отчета
                            var report = responseXmlAll.SelectSingleNode($"/items/item[@id = '{reportId}']");
                            var reportXml = new XmlDocument();
                            reportXml.LoadXml(report.OuterXml);
                            var requestStatus = reportXml.SelectSingleNode("//data/@status").Value;
                            if(short.TryParse(requestStatus, out var status)){
                                if (status == 3 || status < 0) // занесем в список только завершенные (пусть даже с ошибкой) отчеты
                                {
                                    var alreadyExist = await ServicesRepository.TdServicesAsyncLog.FirstOrDefaultAsync(s => s.ResultValue == $"{reportId}"); 
                                    if(alreadyExist == null)
                                        await OrderAsyncSaver.InsertOldOrderAsync(reportId, userId, id, serviceName, "ReportId", null);
                                }

                                //XmlDocument ticketXml = await ServicesRepository.GetPaymentTicket(reportId);
                                //long? ticketId = null;
                                //if (ticketXml != null) ticketId = long.Parse(ticketXml.SelectSingleNode("//response/@ticket-id").Value);                                                       
                                //await OrderAsyncSaver.InsertOldOrderAsync(reportId, userId, id, serviceName, "ReportId", ticketId);
                            }
                        }
                    }
                }

                var reportsList = await ServicesRepository.TdServicesAsyncLog.Where(s => s.ServiceId == id && s.UserId == userId).OrderBy(s => s.Inserted).ToListAsync();
                foreach (var reportFromLog in reportsList)
                {
                    var rsm = new ReportSimpleModel
                    {
                        Id = reportFromLog.Guid,
                        RefreshTime = 0
                    };

                    var oldReportIdString = reportFromLog.ResultValue;

                    if (oldReportIdString != null) //данные есть - надо заполнить Breif и дату из XML
                    {
                        var oldReportId = long.Parse(oldReportIdString);

                        var report = responseXmlAll.SelectSingleNode($"/items/item[@id = '{oldReportId}']");

                        var reportXml = new XmlDocument();
                        reportXml.LoadXml(report.OuterXml);

                        rsm.Date = DateTime.Parse(reportXml.SelectSingleNode("//item/@cd").Value);

                        //проверим статус запроса 
                        var requestStatus = reportXml.SelectSingleNode("//data/@status").Value;
                        //OUT
                        var crsbModel = new ComplexReportShortBreifModel();
                        if (requestStatus == "3") //все готово
                        {
                            crsbModel.Status = 1;
                            crsbModel.StatusTitle = "Выполнено";
                        }
                        if (int.Parse(requestStatus) < 0)
                        {
                            crsbModel.Status = 101;
                            crsbModel.StatusTitle = "Ошибка";
                        }
                        rsm.RefreshTime = 0;
                        rsm.Brief = crsbModel;

                        rmList.Add(rsm);
                    }
                    else
                    { 
                        rsm.Brief = null;
                        //rsm.Date = reportFromLog.Inserted;
                        var rfld = reportFromLog.Inserted;
                        rsm.Date = new DateTime(rfld.Year, rfld.Month, rfld.Day, rfld.Hour, rfld.Minute, rfld.Second);
                        rsm.RefreshTime = Configuration.GetValue<short>("ExternalService:bureauReportForSubjectRefreshTime");
                        rmList.Add(rsm);
                    }
                    
                }
                return Ok(new Pack<IEnumerable<ReportSimpleModel>>(rmList.AsEnumerable()));
            }

            return NotFound();
            //return Ok(new Pack<IEnumerable<ReportSimpleModel>>(rmList.AsEnumerable()));
        }


        /// <summary>
        /// Данные по конкретному отчету
        /// </summary>
        /// <param name="id">Идентификатор услуги</param>
        /// <param name="guid">Идентификатор отчета</param>
        /// <response code="404">Для данного GUID информация не найдена. Возможно, GUID не соответствует id.</response>
        /// <returns>Информация по услуге</returns>
        [HttpGet("/v1/Service({id})/Reports({guid})")]
        [ProducesResponseType(typeof(ReportModel), 200)]
        [ProducesResponseType(404)]
        [ProducesResponseType(401)]
        public async Task<IActionResult> ResultForReport(short id, Guid guid)
        {
            var userId = User.GetUserId();
            if (userId == -1) return Unauthorized();

            var service = await ServicesRepository.TdServices.FirstOrDefaultAsync(s => s.KeyId == id);
            var serviceName = service.ServiceName;
            var result = new ReportModel
            {
                Id = guid
            };

            var reportInfo = await ServicesRepository.TdServicesAsyncLog.FirstOrDefaultAsync(s => s.Guid == guid);
            if(reportInfo == null) return NotFound();
            
            if (reportInfo.ServiceName != serviceName) return NotFound();

            if (serviceName == "credit-report-for-subject")
            {
                var reportInfoList = await ServicesRepository.TeAsyncLogAndCode.Where(s => s.Guid == guid).ToListAsync();
                if (reportInfoList.Count == 0) return NotFound();
                var reportInfoCr = reportInfoList[0];

                if (reportInfoCr.ResultValue != null) //если данные есть - заполняем бриф
                {
                    if (reportInfoCr.ResultValue == "-1") //предыдущая попытка закончилась с ошибкой
                    {
                        //result.Date = reportInfo.Inserted;
                        var rfld = reportInfoCr.Inserted;
                        result.Date = new DateTime(rfld.Year, rfld.Month, rfld.Day, rfld.Hour, rfld.Minute, rfld.Second);
                        result.RefreshTime = 0;
                        result.Brief = null;
                    }
                    else
                    {
                        var oldReportId = long.Parse(reportInfoCr.ResultValue);

                        var reportsAll = await WebUiRepository.GetReportsInfo(userId);
                        var responseXmlAll = new XmlDocument();
                        responseXmlAll.LoadXml(reportsAll);
                        var report = responseXmlAll.SelectSingleNode($"/items/item[@id = '{oldReportId}']");

                        var reportXml = new XmlDocument();
                        reportXml.LoadXml(report.OuterXml);
                        result.Date = DateTime.Parse(reportXml.SelectSingleNode("//item/@cd").Value);

                        //проверим - есть ли вообще тег <extended>
                        var extended = reportXml.SelectSingleNode("//item/data/extended");

                        // весь бриф собирается из расширенной информации? - похоже, да. 

                        if (extended != null && extended.InnerXml != "")
                        {
                            CreditReportBreifModel crbm = new CreditReportBreifModel();

                            var ratingXml = reportXml.SelectSingleNode("//traffic-light/@code");
                            crbm.Rating = ratingXml?.Value;

                            var creditsCountXml = reportXml.SelectSingleNode("//credits/@count");
                            var creditsCount = creditsCountXml?.Value;
                            if (creditsCount != null) crbm.TotalCreditsCount = int.Parse(creditsCount);

                            var openCreditsCountXml = reportXml.SelectSingleNode("//credits/@open-count");
                            var openCreditsCount = openCreditsCountXml?.Value;
                            if (openCreditsCount != null) crbm.OpenCreditsCount = int.Parse(openCreditsCount);

                            var credits = new List<CurrentDebitModel>();
                            var creditsXmlList = reportXml.SelectNodes("//credits/current-debt");
                            foreach (XmlNode node in creditsXmlList) //проверять на null не нужно?
                            {
                                var credit = new CurrentDebitModel();
                                var nodeXml = new XmlDocument();
                                nodeXml.LoadXml(node.OuterXml);
                                var amount = nodeXml.SelectSingleNode("//@amount");
                                if (amount != null)
                                    credit.Amount = decimal.Round(decimal.Parse(amount.Value.Replace('.', ',')), 2);
                                credit.Currenсy = nodeXml.SelectSingleNode("//@currency")?.Value;
                                var monthly = nodeXml.SelectSingleNode("//@monthly");
                                if (monthly != null)
                                    credit.Monthly = decimal.Round(decimal.Parse(monthly.Value.Replace('.', ',')), 2);
                                credits.Add(credit);
                            }
                            if (credits.Count != 0) crbm.CurrentDebit = credits.ToArray();

                            var totalOverdueDebits = new List<OverdueModel>();
                            var totalOverdueDebitsXml = reportXml.SelectNodes("//overdue-debts/d");
                            foreach (XmlNode node in totalOverdueDebitsXml)
                            {
                                var debit = new OverdueModel();
                                var nodeXml = new XmlDocument();
                                nodeXml.LoadXml(node.OuterXml);
                                debit.Type = int.Parse(nodeXml.SelectSingleNode("//@type").Value);
                                debit.Count = int.Parse(nodeXml.SelectSingleNode("//@count").Value);
                                totalOverdueDebits.Add(debit);
                            }
                            if (totalOverdueDebits.Count != 0) crbm.TotalOverdueDebits = totalOverdueDebits.ToArray();

                            var currentOverdueDebits = new List<OverdueModel>();
                            var currentOverdueDebitsXml = reportXml.SelectNodes("//overdue-debts-current/d");
                            foreach (XmlNode node in currentOverdueDebitsXml)
                            {
                                var debit = new OverdueModel();
                                var nodeXml = new XmlDocument();
                                nodeXml.LoadXml(node.OuterXml);

                                int.TryParse(nodeXml.SelectSingleNode("//@type").Value, out var typeResult);
                                debit.Type = typeResult;

                                int.TryParse(nodeXml.SelectSingleNode("//@count").Value, out var countResult);
                                debit.Count = countResult;

                                currentOverdueDebits.Add(debit);
                            }
                            if (currentOverdueDebits.Count != 0)
                                crbm.CurrentOverdueDebits = currentOverdueDebits.ToArray();

                            var requestsCountXml = reportXml.SelectSingleNode("//requests/@request-count");
                            var requestsCount = requestsCountXml?.Value;
                            if (requestsCount != null) crbm.RequestsCount = int.Parse(requestsCount);

                            var requestorCountXml = reportXml.SelectSingleNode("//requests/@requestor-count");
                            var requestorCount = requestorCountXml?.Value;
                            if (requestorCount != null) crbm.RequestorCount = int.Parse(requestorCount);
                            
                            crbm.ReportPaymentStatus = ServiceControllerUtils.GetReportPaymentStatus(reportInfoCr.IdPaymentService);

                            result.Brief = crbm;
                        }
                        //TODO !!! Переделать на нормальную схему получения Uri (Uri.////)
                        var handMadeUrl = HttpContext.Request.Scheme + "://" + HttpContext.Request.Host + $"/v1/Service({id})/Reports({guid})/Format({ReportFormatType.Pdf})/$value";
                        result.PdfReport = new Uri(handMadeUrl);
                    }
                }
                else //Если данных нет - отдаем refreshTime, если не исте большой таймаут или 0 для возможности перезапуска отчета
                {
                    //result.Date = reportInfo.Inserted;
                    var rfld = reportInfo.Inserted;
                    result.Date = new DateTime(rfld.Year, rfld.Month, rfld.Day, rfld.Hour, rfld.Minute, rfld.Second);
                    result.Brief = null;
                    //добавляем возможность перезапуска услуги клиентским приложением
                    var timeOut = Configuration.GetValue<short>("ExternalService:globalServiseRefreshTime");  //(Таймаут из конфига в минутах)

                    //По истечении таймаута услугу можно перезаказать
                    result.RefreshTime = (DateTime.Now - reportInfo.Inserted).TotalSeconds < timeOut * 60
                        ? Configuration.GetValue<short>("ExternalService:creditReportRefreshTime")
                        : (short) 0;
                }
            }
            else if (serviceName == "credit-score-for-subject")
            {
                if (reportInfo.ResultValue != null) //если данные есть - заполняем бриф
                {
                    if (reportInfo.ResultValue == "-1") //предыдущая попытка закончилась с ошибкой
                    {
                        //result.Date = reportInfo.Inserted;
                        var rfld = reportInfo.Inserted;
                        result.Date = new DateTime(rfld.Year, rfld.Month, rfld.Day, rfld.Hour, rfld.Minute, rfld.Second);
                        result.RefreshTime = 0;
                        result.Brief = null;
                    }
                    else
                    {
                        var oldReportId = long.Parse(reportInfo.ResultValue);

                        var reportsAll = await WebUiRepository.GetReportsInfo(userId);
                        var responseXmlAll = new XmlDocument();
                        responseXmlAll.LoadXml(reportsAll);
                        var report = responseXmlAll.SelectSingleNode($"/items/item[@id = '{oldReportId}']");

                        var reportXml = new XmlDocument();
                        reportXml.LoadXml(report.OuterXml);
                        result.Date = DateTime.Parse(reportXml.SelectSingleNode("//item/@cd").Value);
                        var csbm = new CreditScoreBreifModel();


                        var scoreXml = reportXml.SelectSingleNode("//extended/@Score");
                        var score = scoreXml?.Value;
                        if (!String.IsNullOrEmpty(score)) csbm.Score = int.Parse(score);
                        else
                        {
                            csbm.Title = "Недостаточно данных";
                            csbm.FullDescription = "Недостаточно данных для расчёта кредитного скоринга.";
                            csbm.ShortDescription = "Недостаточно данных для расчёта кредитного скоринга.";
                        }
                        if (csbm.Score != null)
                        {
                            if (csbm.Score > 490)
                            {
                                csbm.Title = "Отлично";
                                csbm.FullDescription =
                                    "Вы имеете высокую вероятность получения кредита на выгодных условиях в большинстве банков и микрофинансовых организациях (МФО). За получением кредита/кредитной карты мы рекомендуем Вам обращаться в банки, т.к. они имеют более выгодные условия по сравнению с МФО. В случае отказа обратитесь в другой банк.";
                                csbm.ShortDescription =
                                    "Вы можете претендовать на максимальную сумму кредита (до 300 тыс. руб.) и выгодные условия.";
                                csbm.GetCreditBtn = true;
                            }
                            else if (csbm.Score > 450)
                            {
                                csbm.Title = "Хорошо";
                                csbm.FullDescription =
                                    "Вы имеете высокую вероятность получения кредита в большинстве банков и МФО. За получением нового кредита мы рекомендуем Вам обращаться в банки, т.к. они имеют более выгодные условия по сравнению с МФО. В случае отказа обратитесь в другой банк.";
                                csbm.ShortDescription =
                                    "Вы можете претендовать на высокую сумму кредита (до 150 тыс. руб.) и выгодные условия.";
                                csbm.GetCreditBtn = true;
                            }
                            else if (csbm.Score > 430)
                            {
                                csbm.Title = "Удовлетворительно";
                                csbm.FullDescription =
                                    "У Вас сохраняется возможность получить кредит в банках и МФО, однако вероятность отказа относительно большая. За кредитом мы рекомендуем Вам обращаться в МФО, которые имеют пониженные требования к заемщикам по сравнению с банками. В случае отказа обратитесь в другие МФО.";
                                csbm.ShortDescription =
                                    "Вы можете претендовать на небольшую сумму кредита (до 50 тыс. руб.) и высокую процентную ставку.";
                                csbm.GetCreditBtn = true;
                            }
                            else if (csbm.Score > 385)
                            {
                                csbm.Title = "Плохо";
                                csbm.FullDescription =
                                    "Вы имеете низкую вероятность получить кредит в банке, но возможность получения кредита в МФО сохраняется. За кредитом мы рекомендуем Вам обращаться в МФО, которые имеют пониженные требования к заемщикам по сравнению с банками. В случае отказа обратитесь в другие МФО.";
                                csbm.ShortDescription =
                                    "Вы можете претендовать на небольшую сумму кредита (до 30 тыс. руб.) и высокую процентную ставку.";
                                csbm.GetCreditBtn = false;
                            }
                            else
                            {
                                csbm.Title = "Очень плохо";
                                csbm.FullDescription =
                                    "Вероятность получить кредит очень низкая. За кредитом мы рекомендуем Вам обращаться в МФО, которые имеют пониженные требования к заемщикам по сравнению с банками. В случае отказа обратитесь в другие МФО.";
                                csbm.ShortDescription =
                                    "Вы можете претендовать на небольшую сумму кредита (до 30 тыс. руб.) и высокую процентную ставку.";
                                csbm.GetCreditBtn = false;
                            }


                            //Вычисляем рекомендации на основании парамеиров из "extended"
                            var scoreRecommendation = "";

                            var param1 = reportXml.SelectSingleNode("//extended/@IR_ID_Num_Cntr").Value;
                            switch (param1)
                            {
                                case "2":
                                    scoreRecommendation = "Вы одновременно имеете существенное количество кредитов. Мы рекомендуем Вам погасить либо консолидировать кредиты. ";
                                    break;
                                case "1":
                                    scoreRecommendation = "Вы имеете одновременно несколько кредитов. Мы рекомендуем Вам погасить либо консолидировать кредиты. ";
                                    break;
                            }
                            
                            var param2 = reportXml.SelectSingleNode("//extended/@IR_MAX_DPD_6M").Value;
                            switch (param2)
                            {
                                case "2":
                                    scoreRecommendation += "У Вас имеются существенные задержки платежей по кредитам. Мы рекомендуем Вам своевременно оплачивать платежи по кредитам. Если задержки платежей были не по Вашей вине, мы рекомендуем обратиться в Банк для исправления кредитной истории. ";
                                    break;
                                case "1":
                                    scoreRecommendation += "У Вас имеются незначительные задержки платежей по кредитам. Мы рекомендуем Вам заблаговременно оплачивать платежи по кредитам. Если задержки платежей были не по Вашей вине, мы рекомендуем обратиться в Банк для исправления кредитной истории. ";
                                    break;
                            }

                            var param3 = reportXml.SelectSingleNode("//extended/@IR_ID_NUM_REQ_6").Value;
                            switch (param3)
                            {
                                case "2":
                                    scoreRecommendation += "За последнее время Вы часто обращались за получением кредита. Мы рекомендуем Вам более внимательно относиться к выбору кредитного предложения (кредитная организация, тип кредитного продукта, срок и др.) для минимизации числа запросов в бюро кредитных историй.";
                                    break;
                                case "1":
                                    scoreRecommendation += "За последнее время Вы несколько раз обращались за получением кредита. Мы рекомендуем Вам более внимательно относиться к выбору кредита (кредитная организация, тип кредитного продукта, срок и др.) для минимизации числа запросов в Бюро Кредитных Историй.";
                                    break;
                            }

                            if (scoreRecommendation != "")
                                scoreRecommendation = "Рекомендации: " + scoreRecommendation;

                            csbm.ScoreRecommendation = scoreRecommendation;
                        }
                        result.Brief = csbm;
                        //TODO !!! Переделать на нормальную схему получения Uri (Uri.////)
                        var handMadeUrl = HttpContext.Request.Scheme + "://" + HttpContext.Request.Host +
                                          $"/v1/Service({id})/Reports({guid})/Format({ReportFormatType.Pdf})/$value";
                        result.PdfReport = new Uri(handMadeUrl);
                    }
                }
                else //Если данных нет - отдаем refreshTime
                {
                    //result.Date = reportInfo.Inserted;
                    var rfld = reportInfo.Inserted;
                    result.Date = new DateTime(rfld.Year, rfld.Month, rfld.Day, rfld.Hour, rfld.Minute, rfld.Second);
                    result.Brief = null;
                    //добавляем возможность перезапуска услуги клиентским приложением
                    var timeOut = Configuration.GetValue<short>("ExternalService:globalServiseRefreshTime");  //(Таймаут из конфига в минутах)

                    //По истечении таймаута услугу можно перезаказать
                    result.RefreshTime = (DateTime.Now - reportInfo.Inserted).TotalSeconds < timeOut * 60
                        ? Configuration.GetValue<short>("ExternalService:creditScoreRefreshTime")
                        : (short) 0;
                }
            }
            else if (serviceName == "event-informing")
            {
                var access = await PaymentInfoAsync(service.ServiceName, userId);

                //paid-by-subscription 10.07.2018
                if (access != "service-not-paid")
                {
                    // костылик для подписок
                    result.Date = DateTime.Parse(access.StartsWith("paid-by-subscription") ? access.Substring(21, 10) : access.Substring(16, 10));
                }
                //result.Date = //найти дату действия в бд?
                result.RefreshTime = 0; //по умолчанию
                var alertsList = new List<AlertBreifModel>();

                
                var reports = await WebUiRepository.GetReportsInfo(userId);
                var responseXml = new XmlDocument();
                responseXml.LoadXml(reports);
                var reportsForService = responseXml.SelectNodes($"/items/item[data/@service = '{serviceName}']");
                var alertsXml = new XmlDocument();
                alertsXml.LoadXml("<items />");
                foreach (XmlNode alertData in reportsForService)
                {
                    alertsXml.DocumentElement.InnerXml += alertData.OuterXml;
                }

                var stringExtracted = await XsltTransformService.TransformXmlOld(Configuration.GetValue<string>("ExternalService:xsltTransformService"), alertsXml, "get-alert-message2.xsl");
                var extracted = new XmlDocument();
                extracted.LoadXml(stringExtracted);

                foreach (XmlNode report in reportsForService)
                {
                    var reportXml = new XmlDocument();
                    reportXml.LoadXml(report.OuterXml);
                    var alertBreifModel = new AlertBreifModel
                    {
                        Date = DateTime.Parse(reportXml.SelectSingleNode("//item/@cd").Value)
                    };

                    var reportId = reportXml.DocumentElement.SelectSingleNode("//item/@id").Value;
                    var xpath = $"/OUT/data[@ID = '{reportId}']";
                    var longDescription = extracted.SelectSingleNode(xpath);
                    alertBreifModel.LongDescription = longDescription.InnerText;

                    var alertXml = reportXml.SelectSingleNode("//extended/@alert-code");
                    var alert = alertXml?.Value;
                    if (alert != null)
                    {
                        alertBreifModel.ShortDescription = "Событие не определено";
                        if (alert == "alert-human-namsurname") alertBreifModel.ShortDescription = "Изменение фамилии";
                        if (alert == "alert-human-namfirstname") alertBreifModel.ShortDescription = "Изменение имени";
                        if (alert == "alert-human-namsecondname") alertBreifModel.ShortDescription = "Изменение отчества";
                        if (alert == "alert-human-datbirthdate") alertBreifModel.ShortDescription = "Изменение даты рождения";
                        if (alert == "alert-human-coddocumentseries") alertBreifModel.ShortDescription = "Изменение серии паспорта";
                        if (alert == "alert-human-coddocumentid") alertBreifModel.ShortDescription = "Изменение номера паспорта";
                        if (alert == "alert-human-datissuedate") alertBreifModel.ShortDescription = "Изменение даты выдачи паспорта";
                        if (alert == "alert-cntr-ofor") alertBreifModel.ShortDescription = "Оформление кредитного договора";
                        if (alert == "alert-cntr-close") alertBreifModel.ShortDescription = "Погашение кредитного договора";
                        if (alert == "alert-cntr-stm") alertBreifModel.ShortDescription = "Следующий платеж по кредитному договору";
                        if (alert == "alert-cntr-limit-inc") alertBreifModel.ShortDescription = "Увеличение кредитного лимита по карте";
                        if (alert == "alert-cntr-limit-dec") alertBreifModel.ShortDescription = "Уменьшение кредитного лимита по карте";
                        if (alert == "alert-cntr-overdue-inc") alertBreifModel.ShortDescription = "Пропущен платеж";
                        if (alert == "alert-cntr-overdue-dec") alertBreifModel.ShortDescription = "Оплачена просроченная задолженность";
                        if (alert == "alert-human-request") alertBreifModel.ShortDescription = "Запрос вашей кредитной истории кредитной организацией";
                        if (alert == "alert-new-request") alertBreifModel.ShortDescription = "Запрос вашей кредитной истории кредитной организацией";
                        if (alert == "alert-human-TrafficLight-inc") alertBreifModel.ShortDescription = "Улучшилось качество кредитной истории";
                        if (alert == "alert-human-TrafficLight-dec") alertBreifModel.ShortDescription = "Ухудшилось качество кредитной истории";
                    }
                    alertsList.Add(alertBreifModel);
                }
                result.Brief = alertsList;
            }
            else if (serviceName == "credit-calc")
            {
                //result.Date = reportInfo.Inserted;
                var rfld1 = reportInfo.Inserted;
                result.Date = new DateTime(rfld1.Year, rfld1.Month, rfld1.Day, rfld1.Hour, rfld1.Minute, rfld1.Second);
                if (reportInfo.ResultValue != null) //если данные есть - заполняем бриф
                {
                    if (reportInfo.ResultValue == "-1") //предыдущая попытка закончилась с ошибкой
                    {
                        //result.Date = reportInfo.Inserted;
                        var rfld = reportInfo.Inserted;
                        result.Date = new DateTime(rfld.Year, rfld.Month, rfld.Day, rfld.Hour, rfld.Minute, rfld.Second);
                        result.RefreshTime = 0;
                        result.Brief = null;
                    }
                    else
                    {
                        var ccbm = new CreditCalcBreifModel
                        {
                            CreditCalcResult = decimal.Parse(reportInfo.ResultValue)
                        };
                        var calcInputString = reportInfo.InputData;
                        var calcInputXml = new XmlDocument();
                        calcInputXml.LoadXml(calcInputString);
                        ccbm.CreditPeriod =
                            int.Parse(calcInputXml.SelectSingleNode("//input-data/@credit-period").Value);
                        ccbm.IncomeAmount =
                            decimal.Parse(calcInputXml.SelectSingleNode("//input-data/@income-amount").Value);

                        result.Brief = ccbm;
                    }
                }
                else
                {
                    //result.Date = reportInfo.Inserted;
                    var rfld = reportInfo.Inserted;
                    result.Date = new DateTime(rfld.Year, rfld.Month, rfld.Day, rfld.Hour, rfld.Minute, rfld.Second);
                    result.Brief = null;
                    //добавляем возможность перезапуска услуги клиентским приложением
                    var timeOut = Configuration.GetValue<short>("ExternalService:globalServiseRefreshTime");  //(Таймаут из конфига в минутах)

                    //По истечении таймаута услугу можно перезаказать
                    result.RefreshTime = (DateTime.Now - reportInfo.Inserted).TotalSeconds < timeOut * 60
                        ? Configuration.GetValue<short>("ExternalService:creditCalcRefreshTime")
                        : (short) 0;
                }

            }
            else if (serviceName == "ccch-request")
            {
                // reportInfo - это то, что достается из асинхронного лога
                // TODO А где обработка -1?????, как в кредитном отчете и скоринге????? - Доделать бы...
                if (reportInfo.ResultValue != null) //если данные есть - заполняем бриф   !!! Для CCCH request данные (старый ID) и extended есть всегда.  Статус опрелеляется по data/extended/ccch-status/part/@status
                {
                    var oldReportId = long.Parse(reportInfo.ResultValue);

                    var reportsAll = await WebUiRepository.GetReportsInfo(userId);
                    var responseXmlAll = new XmlDocument();
                    responseXmlAll.LoadXml(reportsAll);
                    //Перезапись extended
                    await SaveNewItems(responseXmlAll);
                    //перечитаем данные для отображения
                    reportsAll = await WebUiRepository.GetReportsInfo(userId);
                    responseXmlAll.LoadXml(reportsAll);

                    var report = responseXmlAll.SelectSingleNode($"/items/item[@id = '{oldReportId}']");
                    //Парсим информацию по отчету
                    var reportXml = new XmlDocument();
                    reportXml.LoadXml(report.OuterXml);
                    result.Date = DateTime.Parse(reportXml.SelectSingleNode("//item/@cd").Value);

                    //проверим - есть ли вообще тег <extended>
                    var extended = reportXml.SelectSingleNode("//item/data/extended");

                    var ccchModel = new CcchBreifModel();

                    if (extended != null && extended.InnerXml != "")
                    {
                        var ccchStatus = extended.SelectSingleNode("//ccch-status/part/@status");  //!!!! Читаем сразу статус!!!!!   <ccch-status><part id="145165" status="0" /></ccch-status> 

                        if (ccchStatus != null)
                        {
                            if (ccchStatus.Value == "0")
                            {
                                ccchModel.RequestStatus = 0;
                                ccchModel.StatusTitle = "Обработка";
                                ccchModel.Description = "Запрос ожидает отправки в ЦККИ";
                                result.RefreshTime = Configuration.GetValue<short>("ExternalService:ccchRequestRefreshTime");
                            }
                            else if(ccchStatus.Value == "1")
                            {
                                ccchModel.RequestStatus = 0;
                                ccchModel.StatusTitle = "Обработка";
                                ccchModel.Description = "Запрос в ЦККИ выполнен, ответ ожидается";
                                result.RefreshTime = Configuration.GetValue<short>("ExternalService:ccchRequestRefreshTime");
                            }
                        }
                        else
                        {
                            var resultNode = extended.SelectSingleNode("//result/@code"); // <extended><result code="910", "900" 
                            if (resultNode != null)
                            {
                                if (resultNode.Value == "900")
                                {
                                    ccchModel.RequestStatus = 1;
                                    ccchModel.StatusTitle = "Выполнено";

                                    var rType = extended.SelectSingleNode("//result/@request-type");
                                    if (rType != null)
                                        ccchModel.RequestType = rType.Value;

                                    var description = extended.SelectSingleNode("//data/@text").Value;
                                    var dataText = new XmlDocument();
                                    dataText.LoadXml(extended.OuterXml);
                                    var resultInfo = dataText.SelectNodes("/extended/data-ext");
                                    for (int i = 0; i < resultInfo.Count; i++)
                                    {
                                        var nodeText = resultInfo[i].SelectSingleNode("@text").Value;
                                        if(i != resultInfo.Count - 1)
                                            description += " " + nodeText + ",";
                                        else
                                            description += " " + nodeText + ".";
                                    }
                                    ccchModel.Description = description;
                                    //Получаем ответ целиком и "выдергиваем" из него дату ответа
                                    //<db name="bureauWebUI" sp="pex_getResponseService" xml-param="@idRequestFromSubjects"><request id="1682" user-id="8202" access-level="1" /></db>
                                    //ccchModel.ResponseDate = 
                                    var requestResult = await WebUiRepository.GetReportData(userId, oldReportId);

                                    var responseDateXml = new XmlDocument();
                                    responseDateXml.LoadXml(requestResult);
                                    var responseDate = responseDateXml.SelectSingleNode("//REPLY/THEADER/CreateDate").InnerText;
                                    if (!string.IsNullOrEmpty(responseDate))
                                    {
                                        var rDate = DateTime.Parse(responseDate);
                                        ccchModel.ResponseDate = new DateTime(rDate.Year, rDate.Month, rDate.Day, rDate.Hour, rDate.Minute, rDate.Second);
                                    }

                                    //Только в этом случае отдаем ссылку
                                    //TODO !!! Переделать на нормальную схему получения Uri (Uri.////)
                                    var handMadeUrl = HttpContext.Request.Scheme + "://" + HttpContext.Request.Host + $"/v1/Service({id})/Reports({guid})/Format({ReportFormatType.Pdf})/$value";
                                    result.PdfReport = new Uri(handMadeUrl);
                                }
                                else if (resultNode.Value == "910")
                                {
                                    ccchModel.RequestStatus = 2;
                                    ccchModel.StatusTitle = "Предупреждение";
                                    ccchModel.Description = extended.SelectSingleNode("//data/@text").Value;
                                }
                                else
                                {
                                    ccchModel.RequestStatus = 101;
                                    ccchModel.StatusTitle = "Ошибка";
                                }
                            }
                            else
                            {
                                ccchModel.RequestStatus = 101;
                                ccchModel.StatusTitle = "Ошибка";
                            }
                        }
                    }
                    else
                    {
                        ccchModel.RequestStatus = 101;
                        ccchModel.StatusTitle = "Ошибка";
                        result.RefreshTime = 0;
                    }
                    result.Brief = ccchModel;
                }
                else //Если данных нет - отдаем refreshTime
                {
                    //result.Date = reportInfo.Inserted;
                    var rfld = reportInfo.Inserted;
                    result.Date = new DateTime(rfld.Year, rfld.Month, rfld.Day, rfld.Hour, rfld.Minute, rfld.Second);
                    result.RefreshTime = Configuration.GetValue<short>("ExternalService:ccchRequestRefreshTime");
                    result.Brief = null;
                }
            }
            else if (serviceName == "bureau-report-for-subject")
            {
                //Определяем статус запроса

                // reportInfo - это то, что достается из асинхронного лога
                if (reportInfo.ResultValue != null) //если данные есть - заполняем бриф   !!! Для Сводного отчета данные (старый ID) есть всегда.  Статус опрелеляется по data/@status
                    //если не 3 или не меньше нуля - еще не готово если 3 - данные готовы если -1 - ошибка 
                    //Нет данных для определения выполняемого отчета!!!!!! (который не закончился еще)!!!!!!!!
                {
                    var oldReportId = long.Parse(reportInfo.ResultValue);

                    var reportsAll = await WebUiRepository.GetReportsInfo(userId);
                    var responseXmlAll = new XmlDocument();
                    responseXmlAll.LoadXml(reportsAll);
                    //Достаем информацию по отчету
                    var report = responseXmlAll.SelectSingleNode($"/items/item[@id = '{oldReportId}']");
                    //Парсим информацию по отчету
                    var reportXml = new XmlDocument();
                    reportXml.LoadXml(report.OuterXml);
                    result.Date = DateTime.Parse(reportXml.SelectSingleNode("//item/@cd").Value);

                    //проверим статус запроса 
                    var requestStatus = reportXml.SelectSingleNode("//data/@status").Value;
                    //OUT Breif
                    var crbModel = new ComplexReportBreifModel();
                    if (requestStatus == "3") //все готово
                    {
                        crbModel.Status = 1;
                        crbModel.StatusTitle = "Выполнено";
                        crbModel.Description = "Запрос отчета успешно выполнен. Отчет доступен для скачивания.";
                        //Только в этом случае отдаем ссылку
                        var handMadeUrl = HttpContext.Request.Scheme + "://" + HttpContext.Request.Host + $"/v1/Service({id})/Reports({guid})/Format({ReportFormatType.Pdf})/$value";
                        result.PdfReport = new Uri(handMadeUrl);
                        result.RefreshTime = 0;
                    }
                    if (int.Parse(requestStatus) < 0)
                    {
                        crbModel.Status = 101;
                        crbModel.StatusTitle = "Ошибка";
                        crbModel.Description = "Ошибка при запросе отчета. Попробуйте получить отчет позднее.";
                        result.RefreshTime = 0;
                    }
                    result.Brief = crbModel;
                }
                else //Если данных нет - отдаем refreshTime
                {
                    //result.Date = reportInfo.Inserted;
                    var rfld = reportInfo.Inserted;
                    result.Date = new DateTime(rfld.Year, rfld.Month, rfld.Day, rfld.Hour, rfld.Minute, rfld.Second);
                    result.RefreshTime = Configuration.GetValue<short>("ExternalService:bureauReportForSubjectRefreshTime");
                    result.Brief = null;
                }
            }

            return Ok(result);
        }

        /// <summary>
        /// Команда для получения отчетов в виде файла PDF или XML
        /// </summary>
        /// <param name="id">Идентификатор услуги</param>
        /// <param name="reportId">Идентификатор отчета</param>
        /// <param name="reportFormat">Требуемый формат отчета</param>
        /// <returns>Ранее созданный отчет</returns>
        /// <response code="200">Ранее запрошенный отчет</response>
        /// <response code="404">Услуга с указанным ID недоступна</response>
        /// <response code="400">Запрошенный отчет не существует и т. д.</response>
        [HttpGet("/v1/Service({id})/Reports({reportId})/Format({reportFormat})/$value")]
        [ProducesResponseType(404)]
        [ProducesResponseType(401)]
        [ProducesResponseType(typeof(ModelStateDictionary), 400)]
        //public async Task<IActionResult> History(short id, long reportId, ReportFormatType reportFormat)
        public async Task<IActionResult> HistoryReport(short id, Guid reportId, ReportFormatType reportFormat)
        {
            var totalTimer = Stopwatch.StartNew();
            var userId = User.GetUserId();
            using var userIdContext = LogContext.PushProperty("UserId", userId);
            using var serviceIdContext = LogContext.PushProperty("ServiceId", id);
            using var reportIdContext = LogContext.PushProperty("ReportId", reportId);
            using var reportFormatContext = LogContext.PushProperty("ReportFormat", reportFormat);

            try
            {
                if (userId == -1) return Unauthorized();

                var humanId = await UsersRepository.GetHumanIdByUserIdAsync(userId);

                var service = await ServicesRepository.TdServices.FirstOrDefaultAsync(s => s.KeyId == id);
                if (service == null) return NotFound();

                var serviceSettings = new XmlDocument();
                serviceSettings.LoadXml(service.Settings);
                var usedInB2C = serviceSettings.DocumentElement?.Attributes["used-in-b2c-api"];
                if (usedInB2C == null) return NotFound();

                var serviceName = service.ServiceName;
                using var serviceNameContext = LogContext.PushProperty("ServiceName", serviceName);
                //TODO Идентифицирован или нет - нужна проверка?

                switch (serviceName)
                {
                case "credit-score-for-subject":
                    if (reportFormat == ReportFormatType.Pdf)
                    {
                        //Ищем по GUID традиционный id отчета во временной таблице
                        var idForGuidResult = await ServicesRepository.TdServicesAsyncLog.FirstOrDefaultAsync(o => o.Guid == reportId);
                        if(idForGuidResult == null) return NotFound();
                        if (idForGuidResult.ResultValue == null)
                        {
                            ModelState.AddModelError("Service Data", "Service Data Not Found");
                            return BadRequest(ModelState);
                        } 
                        if(idForGuidResult.ServiceName != serviceName) return NotFound();

                        var result = await WebUiRepository.GetReportData(userId, long.Parse(idForGuidResult.ResultValue));
                        if (string.IsNullOrEmpty(result))
                        {
                            ModelState.AddModelError("Service Data", "Service Data Not Found");
                            return BadRequest(ModelState);
                        }
                        var xmlDoc = new XmlDocument();
                        xmlDoc.LoadXml(result);
                        var file = xmlDoc.SelectSingleNode("//Pdf");
                        byte[] data;
                        try
                        {
                            data = Convert.FromBase64String(file != null
                                ? file.InnerText
                                : xmlDoc.SelectSingleNode("//pdf").InnerText);
                        }
                        catch(Exception ex)
                        {
                            _logger.LogError(ex, "Не удалось разобрать xml в credit-score-for-subject");
                            return NotFound();
                        }

                        //var stringFile = file.InnerText;
                        //IActionResult re = new FileContentResult(data, "application/pdf");
                        //IActionResult re = new FileContentResult(array, "application/pdf");
                        //var ms = new MemoryStream(Encoding.UTF8.GetBytes(stringFile));
                        //IActionResult re = new FileStreamResult(ms, "application/pdf");
                        //IActionResult re = new FileStreamResult(new MemoryStream(data), "application/pdf");
                        //IActionResult re = new FileContentResult(array, "application/pdf");
                        //var fs = new FileStream();
                        //return Ok(re);
                        return File(data, "application/pdf", "scoring_report.pdf"); //Скоринг
                    }
                    else
                    {
                        ModelState.AddModelError("Report Format", "Report Format Not Found");
                        return BadRequest(ModelState);
                    }

                case "credit-report-for-subject":
                {
                    var stageTimer = new Stopwatch();
                    _logger.LogDebug(
                        "Начато получение кредитного отчета. Подготовка запроса заняла: {ElapsedMs} мс",
                        totalTimer.ElapsedMilliseconds);

                    if (reportFormat == ReportFormatType.Pdf || reportFormat == ReportFormatType.Xml)
                    {
                        // Получение традиционного id кредитного отчёта
                        stageTimer.Restart();
                        var oldReportIdFound = long.TryParse(await ServicesRepository.TdServicesAsyncLog
                            .Where(x => x.Guid == reportId && x.ServiceName == serviceName && x.ResultValue != null)
                            .Select(x => x.ResultValue)
                            .FirstOrDefaultAsync(), out var oldReportId);
                        _logger.LogDebug(
                            "Поиск идентификатора кредитного отчета завершен. Найден: {Found}, время: {ElapsedMs} мс",
                            oldReportIdFound, stageTimer.ElapsedMilliseconds);
                        if (!oldReportIdFound)
                        {
                            ModelState.AddModelError("Service Data", "Service Data Not Found");
                            return BadRequest(ModelState);
                        }

                        // Так как несколько пользователей могут относиться к одному humanId, то необходимо узнать всех этих пользователей, чтобы у всех был доступ для скачивания кредитного отчёта
                        stageTimer.Restart();
                        var humanUserIds = new List<long> {userId};

                        if (humanId.HasValue)
                            humanUserIds.AddRange(UsersRepository.NaturalPersons.Where(x => x.HId != null && x.HId == humanId.Value && x.KeyId != userId).Select(x => x.KeyId).ToArray());
                        _logger.LogDebug(
                            "Поиск связанных пользователей завершен. Количество пользователей: {UserCount}, время: {ElapsedMs} мс",
                            humanUserIds.Count, stageTimer.ElapsedMilliseconds);

                        // Запрашиваем данные кредитного отчета по всем userId, чтобы избежать отсутствие доступа для какого-нибудь userId из списка
                        // Как только получаем отчет, прерываем поиск отчета
                        var reportSearchTimer = Stopwatch.StartNew();
                        var resultCr = string.Empty;
                        var attempt = 0;
                        foreach (var humanUserId in humanUserIds)
                        {
                            attempt++;
                            stageTimer.Restart();
                            using (LogContext.PushProperty("CheckedUserId", humanUserId))
                            {
                                resultCr = await WebUiRepository.GetReportData(humanUserId, oldReportId);
                                _logger.LogDebug(
                                    "Запрос данных кредитного отчета завершен. Попытка: {Attempt}, отчет найден: {Found}, время: {ElapsedMs} мс",
                                    attempt, !string.IsNullOrEmpty(resultCr), stageTimer.ElapsedMilliseconds);
                            }
                            if (!string.IsNullOrEmpty(resultCr))
                                break;
                        }
                        _logger.LogDebug(
                            "Поиск данных кредитного отчета завершен. Количество попыток: {AttemptCount}, время: {ElapsedMs} мс",
                            attempt, reportSearchTimer.ElapsedMilliseconds);

                        // Если отчет по всем userId так и не был найден, тогда действительно нет доступа к этому отчёту
                        if (string.IsNullOrEmpty(resultCr))
                        {
                            ModelState.AddModelError("Service Data", "Service Data Not Found");
                            return BadRequest(ModelState);
                        }
                        stageTimer.Restart();
                        var xmlDocCr = new XmlDocument();
                        xmlDocCr.LoadXml(resultCr);
                        _logger.LogDebug(
                            "Разбор XML кредитного отчета завершен. Размер XML: {XmlLength}, время: {ElapsedMs} мс",
                            resultCr.Length, stageTimer.ElapsedMilliseconds);

                        // Защита в случае, если перепутан тип отчёта
                        if (!string.IsNullOrEmpty(xmlDocCr.SelectSingleNode("//scoring-process-result")?.Value))
                        {
                            ModelState.AddModelError("Service Data", "Service Data Not Found");
                            return BadRequest(ModelState);
                        }

                        if (reportFormat == ReportFormatType.Pdf)
                        {
                            //Проверка на наличие <Pdf>...</Pdf> в ответе - если есть - ничо не делаем - отдаем PDF, если нет - делаем pdf, сохраняем в БД, отдаем.
                            var filePdfInBase64Xml = xmlDocCr.SelectSingleNode("//Pdf");
                            if (filePdfInBase64Xml != null)
                            {
                                stageTimer.Restart();
                                var file = filePdfInBase64Xml.InnerText;
                                var data = Convert.FromBase64String(file);
                                _logger.LogDebug(
                                    "Готовый PDF кредитного отчета декодирован. Размер PDF: {PdfSize}, время: {ElapsedMs} мс",
                                    data.Length, stageTimer.ElapsedMilliseconds);
                                return File(data, "application/pdf", "credit_report.pdf");
                            }

                            xmlDocCr.DocumentElement.SetAttribute("interactive", "false");
                            xmlDocCr.DocumentElement.SetAttribute("print-mode", "headers;no-request;");
                            var xsltFileName = "";
                            var version = xmlDocCr.DocumentElement.GetAttribute("version");
                            if (string.IsNullOrEmpty(version))
                                xsltFileName =
                                    "response.xsl"; //В оригинальном коде (ЛК) здесь был указан другой файл, которого не существует в природе.

                            if (version == "02.00") xsltFileName = "response.xsl";
                            if (version == "03.00") xsltFileName = "response.v3.xsl";
                            //Получение отчета в формате HTML из RESPONSE, который хранится в БД  (XSLT)
                            //var htmlDoc = await XsltTransformService.TransformXml(Configuration.GetValue<string>("ExternalService:xsltTransformService"), xmlDocCr, xsltFileName);
                            stageTimer.Restart();
                            var htmlDoc = await XsltTransformService.TransformXmlOld(
                                Configuration.GetValue<string>("ExternalService:xsltTransformService"), xmlDocCr,
                                xsltFileName);
                            _logger.LogDebug(
                                "XSLT-преобразование кредитного отчета завершено. Шаблон: {XsltFileName}, время: {ElapsedMs} мс",
                                xsltFileName, stageTimer.ElapsedMilliseconds);
                            //Конвертация HTML в PDF
                            stageTimer.Restart();
                            var reportInPdf =
                                await Html2PdfService.GetPdf(
                                    Configuration.GetValue<string>("ExternalService:html2pdfServiceUrl"), htmlDoc);
                            _logger.LogDebug(
                                "Преобразование кредитного отчета из HTML в PDF завершено. Размер PDF: {PdfSize}, время: {ElapsedMs} мс",
                                reportInPdf.Length, stageTimer.ElapsedMilliseconds);
                            //Сохранение PDF в БД
                            stageTimer.Restart();
                            var reportInPdfBase64 =
                                Convert.ToBase64String(reportInPdf, Base64FormattingOptions.InsertLineBreaks);
                            var respPlasPdf = new XmlDocument();
                            respPlasPdf.LoadXml(resultCr);
                            var serviceAttr = respPlasPdf.DocumentElement.GetAttribute("service");
                            if (serviceAttr != null) respPlasPdf.DocumentElement.RemoveAttribute("service");
                            respPlasPdf.DocumentElement.InnerXml += ("<Pdf>" + reportInPdfBase64 + "</Pdf>");
                            _logger.LogDebug(
                                "PDF кредитного отчета подготовлен к сохранению. Размер PDF: {PdfSize}, время: {ElapsedMs} мс",
                                reportInPdf.Length, stageTimer.ElapsedMilliseconds);
                            stageTimer.Restart();
                            await WebUiRepository.InsertResponseAsync(respPlasPdf.DocumentElement.OuterXml,
                                oldReportId);
                            _logger.LogDebug(
                                "PDF кредитного отчета сохранен. Время: {ElapsedMs} мс",
                                stageTimer.ElapsedMilliseconds);

                            return File(reportInPdf, "application/pdf",
                                "credit_report.pdf"); //Кредитный отчет TODO Stream - byte[] - что правильней???
                        }
                        //убрать PDF, если есть
                        stageTimer.Restart();
                        var pdfNode = xmlDocCr.SelectSingleNode("//Pdf");
                        pdfNode?.ParentNode.RemoveChild(pdfNode);
                        var xmlResult = xmlDocCr.OuterXml;
                        _logger.LogDebug(
                            "XML кредитного отчета подготовлен к отправке. Размер XML: {XmlLength}, время: {ElapsedMs} мс",
                            xmlResult.Length, stageTimer.ElapsedMilliseconds);

                        return Content(xmlResult, "text/xml");
                    }
                    else
                    {
                        ModelState.AddModelError("Report Format", "Report Format Not Found");
                        return BadRequest(ModelState);
                    }
                }
                case "ccch-request":
                    if (reportFormat == ReportFormatType.Pdf || reportFormat == ReportFormatType.Xml)
                    {
                        //Ищем по GUID традиционный id отчета во временной таблице
                        var idForGuidResult = await ServicesRepository.TdServicesAsyncLog.FirstOrDefaultAsync(o => o.Guid == reportId);
                        if (idForGuidResult == null) return NotFound();
                        if (idForGuidResult.ResultValue == null)
                        {
                            ModelState.AddModelError("Service Data", "Service Data Not Found");
                            return BadRequest(ModelState);
                        }
                        if (idForGuidResult.ServiceName != serviceName) return NotFound();

                        var oldReportId = long.Parse(idForGuidResult.ResultValue);
                        var resultCr = await WebUiRepository.GetReportData(userId, oldReportId);
                        if (string.IsNullOrEmpty(resultCr))
                        {
                            ModelState.AddModelError("Service Data", "Service Data Not Found");
                            return BadRequest(ModelState);
                        }
                        var xmlDocCr = new XmlDocument();
                        xmlDocCr.LoadXml(resultCr);

                        var reultCodeNode = xmlDocCr.SelectSingleNode("//REPLY/extended/result/@code");
                        if (reultCodeNode != null)
                        {
                            if (reultCodeNode.Value == "900")
                            {
                                if (reportFormat == ReportFormatType.Pdf)
                                {
                                    xmlDocCr.DocumentElement.SetAttribute("interactive", "false");
                                    xmlDocCr.DocumentElement.SetAttribute("print-mode", "headers;no-request;");
                                    //Получение отчета в формате HTML из RESPONSE, который хранится в БД  (XSLT)
                                    var htmlDoc = await XsltTransformService.TransformXmlOld(
                                        Configuration.GetValue<string>("ExternalService:xsltTransformService"),
                                        xmlDocCr,
                                        "ccch-response.xsl");
                                    //Конвертация HTML в PDF
                                    var reportInPdf =
                                        await Html2PdfService.GetPdf(
                                            Configuration.GetValue<string>("ExternalService:html2pdfServiceUrl"),
                                            htmlDoc);
                                    //выгружаем файл
                                    return File(reportInPdf, "application/pdf", "ccch_request_report.pdf");
                                }
                                return Content(xmlDocCr.OuterXml, "text/xml");
                            }
                            else
                            {
                                ModelState.AddModelError("Service Data", "Service Data Not Found");
                                return BadRequest(ModelState);
                            }
                        }
                        else
                        {
                            ModelState.AddModelError("Service Data", "Service Data Not Found");
                            return BadRequest(ModelState);
                        }
                    }
                    else
                    {
                        ModelState.AddModelError("Report Format", "Report Format Not Found");
                        return BadRequest(ModelState);
                    }
                case "bureau-report-for-subject":
                    if (reportFormat == ReportFormatType.Pdf)
                    {
                        //Ищем по GUID традиционный id отчета во временной таблице
                        var idForGuidResult = await ServicesRepository.TdServicesAsyncLog.FirstOrDefaultAsync(o => o.Guid == reportId);
                        if (idForGuidResult == null) return NotFound();
                        if (idForGuidResult.ResultValue == null)
                        {
                            ModelState.AddModelError("Service Data", "Service Data Not Found");
                            return BadRequest(ModelState);
                        }
                        if (idForGuidResult.ServiceName != serviceName) return NotFound();

                        //var resultCr = await WebUiRepository.GetReportData(userId, reportId);
                        var oldReportId = long.Parse(idForGuidResult.ResultValue);
                        var resultCr = await WebUiRepository.GetReportData(userId, oldReportId);
                        if (string.IsNullOrEmpty(resultCr))
                        {
                            ModelState.AddModelError("Service Data", "Service Data Not Found");
                            return BadRequest(ModelState);
                        }
                        var xmlDocCr = new XmlDocument();
                        xmlDocCr.LoadXml(resultCr);
                        //Выдергиваем PDF
                        var combinedDoc = await XsltTransformService.TransformXmlOld(
                            Configuration.GetValue<string>("ExternalService:xsltTransformService"), xmlDocCr,
                            "combine-pdf-docs-from-response.xsl");
                        var reportInPdf =
                            await Html2PdfService.GetPdf(
                                Configuration.GetValue<string>("ExternalService:combinePdfService"), combinedDoc);

                        XmlDocument resultDoc = new XmlDocument();
                        var stringReport = Encoding.UTF8.GetString(reportInPdf, 0, reportInPdf.Length);
                        resultDoc.LoadXml(stringReport);
                        var reportPdf = Convert.FromBase64String(resultDoc.SelectSingleNode("//result-pdf").InnerText);
                        //Отправляем
                        return File(reportPdf, "application/pdf", "combined_report.pdf");
                    }
                    else
                    {
                        ModelState.AddModelError("Report Format", "Report Format Not Found");
                        return BadRequest(ModelState);
                    }

                default:
                    ModelState.AddModelError("Service Data", "Service Data Not Found");
                    return BadRequest(ModelState);
                }
            }
            finally
            {
                _logger.LogInformation(
                    "Обработка запроса HistoryReport завершена. Общее время: {ElapsedMs} мс",
                    totalTimer.ElapsedMilliseconds);
            }
        }
        /// <summary>
        /// Удаление ранее полученного результата (отчета)
        /// </summary>
        /// <param name="id">Идентификатор услуги</param>
        /// <param name="reportId">Идентификатор отчета</param>
        /// <returns></returns>
        [HttpDelete("/v1/Service({id})/Reports({reportId})")]
        [ProducesResponseType(204)]
        [ProducesResponseType(400)]
        [ProducesResponseType(401)]
        public IActionResult DeleteReport(short id, Guid reportId)
        {
            var userId = User.GetUserId();
            if (userId == -1) return Unauthorized();

            return NoContent();
        }

        /// <summary>
        /// Расчет стоимости
        /// </summary>
        /// <remarks>
        /// Выполняется в случае, когда стоимость услуги не определена.
        /// Стоимость некоторых услуг может зависить от нескольких факторов.
        /// !!! Спустя некоторое время нужно перезапросить список доступных услуг !!!
        /// </remarks>
        /// <param name="id">Идентификатор услуги</param>
        /// <response code="204">Расчет стоимости услуги успешно запущен. Стоимость услуги появится в информации об услуге через некоторое время.</response>
        /// <response code="404">Услуга с указанным id не доступна</response>
        /// <response code="400">Для услуги с указанным id команда не выполняется</response>
        /// <response code="424">Необходима идентификация</response>
        [HttpPost("/v1/Service({id})/CostRequest")]
        [ProducesResponseType(204)]
        [ProducesResponseType(404)]
        [ProducesResponseType(401)]
        [ProducesResponseType(400)]
        [ProducesResponseType(typeof(ModelStateDictionary), 400)]
        [ProducesResponseType(typeof(ErrorModel), 424)]
        public async Task<IActionResult> CostRequest(short id)
        {
            var userId = User.GetUserId();
            if (userId == -1) return Unauthorized();

            //Получение имени сервиса и проверка корректности ID сервиса
            var service = await ServicesRepository.TdServices.FirstOrDefaultAsync(s => s.KeyId == id);
            if (service == null) return NotFound();
            var serviceSettings = new XmlDocument();
            serviceSettings.LoadXml(service.Settings);
            var usedInB2C = serviceSettings.DocumentElement?.Attributes["used-in-b2c-api"];
            if (usedInB2C == null) return NotFound();
            var serviceName = service.ServiceName;
            if (serviceName != "bureau-report-for-subject") return BadRequest();

            var costRequestStatusXml = await WebUiService.GetCostRequestStatus(userId);
            var costRequestStatus = costRequestStatusXml.SelectSingleNode("/response/@status");
            if (costRequestStatus != null)
            {
                if (costRequestStatus.Value == "2")
                {
                    ModelState.AddModelError("Service Cost", "Service cost is already defined.");
                    return BadRequest(ModelState);
                }
                if (costRequestStatus.Value == "0" || costRequestStatus.Value == "1")
                {
                    ModelState.AddModelError("Service Cost", "The process is already running.");
                    return BadRequest(ModelState); 
                }
            }

            // получить данные пользователя
            var user = await UsersRepository.NaturalPersons.FirstOrDefaultAsync(u => u.KeyId == userId);
            if (user == null) return StatusCode(418);
            // Должен быть идентифицирован
            if (user.HId == null) return StatusCode(424, new ErrorModel("424", "Необходима идентификация"));
            var userSettings = new Settings(user.Settings);
            
            
            // позвать сервис
            var response = await CcchRequestService.SendBrfsCcchRequestAsync(Configuration.GetValue<string>("ExternalService:brfsCcchRequestServiceUrl"), userSettings);

            var req = response.SelectSingleNode("//INQ").OuterXml;
            var resp = response.SelectSingleNode("//ccch-status").OuterXml;

            var ids = " name-id=\"1\" document-id=\"1\"";
            var phoneNumber = "";
            if (userSettings.PhoneConfirmed) phoneNumber = " phone-number=\"" + user.MobilePhoneNumber + "\" ";

            /*
            <package" + phoneNumber + ids + "><service name=\"ccch-request-for-bureau-report\">" + requestXml.DocumentElement.OuterXml + "</service></package>
            <package" + ids + "><service name=\"ccch-request-for-bureau-report\">" + responseXml.DocumentElement.OuterXml + "</service></package>
            */
            req = "<package" + phoneNumber + ids + "><service name=\"ccch-request-for-bureau-report\">" + req + "</service></package>";
            resp = "<package" + ids + "><service name=\"ccch-request-for-bureau-report\">" + resp + "</service></package>";

            //сохранение результата работы сервиса в традиционную таблицу
            await WebUiService.InsertReportResponseAsync(serviceName, null, req, resp, null, userId);

            return NoContent();
        }

        /// <summary>
        /// Оплата выбранной услуги
        /// </summary>
        /// <param name="id">Идентификатор услуги</param>
        /// <param name="model">Дополнительные параметры оплаты</param>
        /// <returns>Ссылка для перехода на страницу оплаты</returns>
        /// <response code="200">Ссылка для перехода на страницу оплаты</response>
        /// <response code="404">Услуга с указанным ID недоступна</response>
        /// <response code="400">Услуга не требует оплаты или уже оплачена</response>
        /// <response code="424">Необходима идентификация</response>
        [HttpPost("/v1/Service({id})/Pay")]
        [ProducesResponseType(200)]
        [ProducesResponseType(404)]
        [ProducesResponseType(401)]
        [ProducesResponseType(typeof(ModelStateDictionary), 400)]
        [ProducesResponseType(typeof(ErrorModel), 424)]
        public async Task<IActionResult> Pay(short id, [FromBody]PayModel model)
        {
            // Проверим входные данные
            if (model == null)
            {
                return BadRequest(ModelState);
            }
            var payData = model;

            var userId = User.GetUserId();
            if (userId == -1) return Unauthorized();

            var clientId = User.GetClientId();

            //Получение имени сервиса и проверка корректности ID
            var service = await ServicesRepository.TdServices.FirstOrDefaultAsync(s => s.KeyId == id);
            if (service == null) return NotFound();
            var serviceSettings = new XmlDocument();
            serviceSettings.LoadXml(service.Settings);
            var isSubscription = serviceSettings.DocumentElement?.Attributes["is-subscription"];
            var usedInB2C = serviceSettings.DocumentElement?.Attributes["used-in-b2c-api"];
            var parentService = serviceSettings.DocumentElement?.Attributes["parent-service"];
            if (usedInB2C == null && (isSubscription == null || parentService == null)) return NotFound();

            var serviceName = service.ServiceName;

            // проверить доступность услуги для пользователя
            var user = await UsersRepository.NaturalPersons.FirstOrDefaultAsync(u => u.KeyId == userId);
            if (user == null) return StatusCode(418);

            // Должен быть идентифицирован
            if (user.HId == null) return StatusCode(424, new ErrorModel("424", "Необходима идентификация"));

            var userSettings = new Settings(user.Settings);

            // Проверим, выбраны ли ФИО и документ по умолчанию (без этого Traffic-Light - никак....)
            if (string.IsNullOrEmpty(userSettings.HumanFirstName) || string.IsNullOrEmpty(userSettings.DocumentNumber)) return NotFound();

            //TODO убрать!!!!!!
            if (string.IsNullOrEmpty(user.Settings)) _logger.LogError("User Settings is Null!!!");

            var humanData = await ServiceControllerUtils.CreateUserData(userSettings, SubjectsRepository, _logger, user, UsersRepository);

            var trafficLight = await TlService.GetTrafficLightAsync(userId, userSettings, humanData, clientId);
            var scoreValue = await TlService.GetScoreValueAsync(userId, userSettings, humanData, clientId);
            var available = false;
            available = GetAvailableState(parentService == null 
                    ? serviceName 
                    : parentService.Value, scoreValue, trafficLight);

            if (!available) return NotFound();

            //Костыль для алертов - если алерты - берем имя сервиса из входных данных
            if (serviceName == "event-informing")
            {
                var subscripionName = payData.SubscriptionName;
                if (string.IsNullOrEmpty(subscripionName))
                {
                    ModelState.AddModelError("payData", "Bad Subscription Name");
                    return BadRequest(ModelState);
                }
                if (subscripionName != "subscription-type-0105" &&
                    subscripionName != "subscription-type-0104" &&
                    subscripionName != "subscription-type-0103" &&
                    subscripionName != "subscription-type-0102" &&
                    subscripionName != "subscription-type-0101")
                {
                    ModelState.AddModelError("Subscription Name", "Subscription Name Is Bad");
                    return BadRequest(ModelState);
                }
                serviceName = subscripionName;
            }

            //Узнаем цену TODO Есть хранимая процедура!!!!!!    Переписать!!!!----------pex_getServicePaymentData - ищется в коде поиском--------------

            int? serviceCost = null;
            if (serviceName != "bureau-report-for-subject")
            {
                //serviceCost = GetServiceCost(serviceName);
                serviceCost = (await GetServiceCostAsync(serviceName)).Cost;
                if (serviceCost == -1) return BadRequest();
                if (serviceName == "credit-report-for-subject")
                {
                    //if (await GetFreeReport(userId)) serviceCost = 0;
                    //if(await ServicesRepository.GetFreeCreditReportsCount(userId) < 2) serviceCost = 0;
                    if (await ServicesRepository.GetFreeCreditReportsReminder((long)user.HId) > 0) serviceCost = 0;
                }
            }
            else
            {//для сводного отчета - свой метод расчета
                var costInfo = await GetBrfsServiceCost(serviceName, userId, trafficLight);
                if (costInfo != null)
                {
                    if (!costInfo.Contains('-'))
                    {
                        serviceCost = int.Parse(costInfo);
                    }
                }
            }
            //Проверка наличия цены на услугу
            if (serviceCost == null)
            {
                ModelState.AddModelError("Service Cost", "Service Cost Not Defined.");
                return BadRequest(ModelState);
            }

            //проверка целесообразности оплаты (даже для бесплатных отчетов)
            if (serviceCost == 0)
            {
                ModelState.AddModelError("", "Service Does not Require Payment");
                return BadRequest(ModelState);
            }

            var serviceCostInt = (int)serviceCost;

            //----------------------------------------------------------------------------------------
            if (service.ServiceName != "event-informing")
            {
                //проверим - не оплачена ли услуга
                string access;
                if(parentService == null)
                    access = await PaymentInfoAsync(service.ServiceName, userId);
                else
                    access = await PaymentInfoAsync(parentService.Value, userId);

                if (access != "service-not-paid") // Сервис уже оплачен
                {
                    ModelState.AddModelError("", "Service Is Already Paid");
                    return BadRequest(ModelState);
                }
            }

            var address = _httpContextAccessor.HttpContext.Connection.RemoteIpAddress;
            if (payData.Payment == PayMethodType.Card)
            {
                //TODO !!! Передача настроек платежной системы из БД!!!!!
                var response = await PayService.StartTransactionAsync(address.ToString(), serviceCostInt * 100, userId, serviceName,
                    Configuration.GetValue<string>("ExternalService:rsbEcommServiceRequestUrl"), model.RedirectUrl, clientId);
                if (response.SelectSingleNode("*[1]/@client-redirect-url") == null)
                {
                    return Ok(new PaymentSystemModel { PaymentUri = new Uri("http://payment.service.error") });
                }
                var uri = response.SelectSingleNode("*[1]/@client-redirect-url").Value;
                return Ok(new PaymentSystemModel { PaymentUri = new Uri(uri) });
            }
            if (payData.Payment == PayMethodType.Robokassa)
            {
                string urlPaymentService = "";
                string merchantLogin = "";
                string mrchPass = "";
                string invId = "";
                string signatureValue = "";
                string InvDesc = @"Оплата услуг Бюро.";

                var respXml = await ServicesRepository.GetAccessDataAsync(Configuration.GetValue<string>("ExternalService:idPaymentServiceByRobokassa"));

                XmlNodeList xnl = respXml.SelectNodes(@"payment-settings/MerchantLogin");
                if (xnl != null && xnl.Count > 0)
                    merchantLogin = xnl[0].InnerText;
                xnl = respXml.SelectNodes(@"payment-settings/MrchPass1");
                if (xnl != null && xnl.Count > 0)
                    mrchPass = xnl[0].InnerText;
                xnl = respXml.SelectNodes(@"payment-settings/url");
                if (xnl != null && xnl.Count > 0)
                    urlPaymentService = xnl[0].InnerText;
                // делаем новую запись в БД - получаем ID платежа на нашей стороне
                var respXmlId = await ServicesRepository.GetPaymentIdAsync(
                    Configuration.GetValue<string>("ExternalService:idPaymentServiceByRobokassa"), userId, serviceName,
                    address.ToString());

                invId = respXmlId.DocumentElement.GetAttribute(@"payment-id");
                //формируем чек -----------------------------------------------------------------------------------------------
                var descriptionXml = await ServicesRepository.GetServiceDescriptionAsync(serviceName);
                var descriptor = "";
                XmlNode xn = descriptionXml.SelectSingleNode("*[1]/@short-description");
                if (xn != null && !string.IsNullOrWhiteSpace(xn.InnerText))
                    descriptor = xn.InnerText;

                var basket = new RkPaymentBasket();
                var basketLine = new BasketLine
                {
                    Name = descriptor,
                    PaymentMethod = "full_prepayment",
                    PaymentObject = "service",
                    Quantity = 1,
                    Sum = serviceCostInt,
                    Tax = "vat20"   //TODO  по-хорошему - убрать в параметры
                };

                basket.Sno = "osn";
                basket.items.Add(basketLine);
                var basketJson = ToJson(basket, Encoding.UTF8);
                var encodedBasketJson = HttpUtility.UrlEncode(basketJson);
                //------------ формируем чек END---------------------------------------------------------------------------------

                //формируем подпись
                //string sCrcBase = string.Format(@"{0}:{1}:{2}:{3}:{4}", MerchantLogin, serviceCost, InvId, MrchPass, "Shp_mc=2");
                string sCrcBase = "";
                var urlParam = "";
                if (!string.IsNullOrEmpty(model.RedirectUrl))
                {
                    urlParam = $"{HttpUtility.UrlEncode(model.RedirectUrl)}";
                    sCrcBase = $@"{merchantLogin}:{serviceCost}:{invId}:{encodedBasketJson}:{mrchPass}:{"Shp_mc=2"}:Shp_url={urlParam}";
                }
                else
                {
                    sCrcBase = $@"{merchantLogin}:{serviceCost}:{invId}:{encodedBasketJson}:{mrchPass}:{"Shp_mc=2"}";
                }

                var md5 = MD5.Create();
                byte[] bSignature = md5.ComputeHash(Encoding.UTF8.GetBytes(sCrcBase));

                StringBuilder sbSignature = new StringBuilder();

                foreach (byte b in bSignature)
                    sbSignature.AppendFormat(@"{0:x2}", b);

                signatureValue = sbSignature.ToString();

                // сохранение в базу запроса платежа (для информации)
                StringBuilder sBuilder = new StringBuilder();
                sBuilder.Append(@"<input type=""hidden"" name=""MerchantLogin"" value=""" + merchantLogin + @"""/>" + Environment.NewLine);
                sBuilder.Append(@"<input type=""hidden"" name=""OutSum"" value=""" + serviceCost + @"""/>" + Environment.NewLine);
                sBuilder.Append(@"<input type=""hidden"" name=""InvId"" value=""" + invId + @"""/>" + Environment.NewLine);
                sBuilder.Append(@"<input type=""hidden"" name=""Receipt"" value=""" + encodedBasketJson + @"""/>" + Environment.NewLine);
                sBuilder.Append(@"<input type=""hidden"" name=""Desc"" value=""" + InvDesc + @"""/>" + Environment.NewLine);
                sBuilder.Append(@"<input type=""hidden"" name=""SignatureValue"" value=""" + signatureValue + @"""/>" + Environment.NewLine);
                sBuilder.Append(@"<input type=""hidden"" name=""Shp_mc"" value=""2""/>" + Environment.NewLine); // "2" - API, "1" - старое МП, "0" - WebUI
                if (!string.IsNullOrEmpty(model.RedirectUrl))
                {
                    sBuilder.Append($@"<input type=""hidden"" name=""Shp_url"" value=""{model.RedirectUrl}""/>" + Environment.NewLine);
                }

                XmlDocument xdRequestService = new XmlDocument();
                XmlElement xeRoot = xdRequestService.CreateElement(@"request");

                xeRoot.InnerXml = sBuilder.ToString();
                xdRequestService.AppendChild(xeRoot);

                xeRoot = xdRequestService.CreateElement(@"source");

                xeRoot.InnerText = clientId == 2 ? "B2C-API-WEB" : "B2C-API";

                xdRequestService.FirstChild.AppendChild(xeRoot);

                XmlDocument inParam = new XmlDocument();
                inParam.LoadXml(@"<payment/>");
                inParam.DocumentElement.SetAttribute(@"payment-id", invId);
                inParam.DocumentElement.InnerXml = xdRequestService.OuterXml;
                var pamentXml = await ServicesRepository.DispatchPaymentAsync(inParam.InnerXml);
                //----------- сохранение - end

                // Формирование платежной ссылки
                var returnedUrl = urlPaymentService + "&MerchantLogin=" + merchantLogin + "&OutSum=" + serviceCost +
                                  "&InvId=" + invId +
                                  "&Receipt=" + HttpUtility.UrlEncode(encodedBasketJson) +
                                  "&Desc=" + HttpUtility.UrlEncode(InvDesc) +
                                  "&SignatureValue=" + signatureValue + "&Shp_mc=2";
                if (!string.IsNullOrEmpty(model.RedirectUrl))
                {
                    returnedUrl += $"&Shp_url={HttpUtility.UrlEncode(urlParam)}";
                }

                return Ok(new PaymentSystemModel { PaymentUri = new Uri(returnedUrl) });

            }

            ModelState.AddModelError("Pay Method", "Bad Pay Method");
            return BadRequest(ModelState);
        }

        /// <summary>
        /// Заказ новой, изменение параметров услуги
        /// </summary>
        /// <remarks>
        /// Части сервисов требуются дополнительные параметры. Объект с доп параметрами передается в теле запроса и зависит от сервиса.
        /// <remarks></remarks>
        ///  Объект доп. параметров для кредитного калькулятора имеет вид:
        /// {
        ///   "creditPeriod": 0,
        ///   "incomeAmount": 0
        /// }
        /// <remarks></remarks>
        /// Объекты доп. параметров для сервиса алертов:
        /// Заказ новой подписки:
        /// {
        ///     "orderMode":"extend-alert-subscription",
        ///     "alerts":
        ///     {
        ///         "alertHumanFio": true,
        ///         "alertHumanDocument": true,
        ///         "alertCntrOfor": true,
        ///         "alertCntrClose": true,
        ///         "alertCntrStm": true,
        ///         "alertCntrLimit": true,
        ///         "alertCntrThresholdUtilAbsH": true,
        ///         "alertCntrThresholdUtilAbsL": true,
        ///         "humanTresholdUtilAbsH": 80,
        ///         "humanTresholdUtilAbsL": 25,
        ///         "alertCntrOverdueInc": true,
        ///         "alertCntrOverdueDec": true,
        ///         "alertHumanRequest": true,
        ///         "alertHumanTrafficLightChange": true
        ///     },
        ///     "SubscriptionName":"subscription-type-0105",
        ///     "NotificationMethods":
        ///     {
        ///         "Sms":true,
        ///         "Email":false
        ///     }
        /// }
        /// Важное замечание!
        /// Ключ "SubscriptionName":"subscription-type-0105", необходимо указывать только при заказе подписки «subscription-type-0105» (бесплатная подписка на 2 недели).
        /// При заказе подписок остальных типов ключ "SubscriptionName":"subscription-type-XXXX" указывать не нужно.
        /// <remarks></remarks>
        /// Продление имеющейся подписки:
        /// {
        /// "orderMode":"extend-alert-subscription"
        /// }
        /// <remarks></remarks>
        /// Изменение каналов оповещения:
        /// {
        ///     "orderMode":"change-alert-channels",
        ///     "NotificationMethods":
        ///     {
        ///         "Sms":true,
        ///         "Email":false
        ///     }
        /// }
        /// <remarks></remarks>
        /// Изменение состава оповещений:
        /// {
        ///     "orderMode":"change-alert-set",
        ///     "alerts":
        ///     {
        ///         "alertHumanFio": true,                  // ФИО
        ///         "alertHumanDocument": true,             // Паспортные данные
        ///         "alertCntrOfor": true,                  // Оформлен новый кредит
        ///         "alertCntrClose": true,                 // Погашен кредит
        ///         "alertCntrStm": true,                   // Очередной платеж
        ///         "alertCntrLimit": true,                 // Изменение кредитного лимита
        ///         "alertCntrThresholdUtilAbsH": true,     // Утилизация кредитного лимита превысила пороговое значение
        ///         "alertCntrThresholdUtilAbsL": true,     // Утилизация кредитного лимита превысила пороговое значение (значение)
        ///         "humanTresholdUtilAbsH": 80,            // Утилизация кредитного лимита ниже порогового значения
        ///         "humanTresholdUtilAbsL": 25,            // Утилизация кредитного лимита ниже порогового значения (значение)
        ///         "alertCntrOverdueInc": true,            // Пропуск очередного платежа
        ///         "alertCntrOverdueDec": true,            // Оплата ранее пропущенного платежа / платежей
        ///         "alertHumanRequest": true,              // Запрос кредитной истории
        ///         "alertHumanTrafficLightChange": true    // Изменился кредитный рейтинг
        ///     }
        /// }
        /// <remarks></remarks>
        /// Удаление подписки на уведомления:
        /// {
        ///     "orderMode":"delete-alert-subscription"
        /// }
        /// <remarks></remarks>
        /// Для сервиса "Запрос в ЦККИ":
        /// requestType - Тип запроса ("AnnulCode", "ChangeCode", "InquiryBKI", "ProvisionalCode") - обязательное поле
        /// code - Собственно, код для второго и четвертого типов запросов
        /// {
        ///     "requestType":"InquiryBKI"
        /// }
        /// или
        /// {
        ///     "requestType":"ChangeCode",
        ///     "code":"123456RT"
        /// }
        /// </remarks>
        /// <param name="id">Идентификатор услуги</param>
        /// <param name="data">Дополнительные параметры</param>
        /// <returns>Ссылка на вновь созданный отчет, либо сообщение "подождать"</returns>
        /// <response code="202">Услуга начала выполняться, результат можно получить по ссылке в заголовке ответа "location"</response>
        /// <response code="404">Услуга с указанным ID недоступна</response>
        /// <response code="400">Другие ошибки (нет оплаты, ошибки во входных параметрах и т. д.)</response>
        /// <response code="424">Не выбраны ФИО и/или документ по умолчанию. См. RequestNameData и RequestDocumentData в Manage</response>
        [HttpPost("/v1/Service({id})/Order")]
        [ProducesResponseType(202)]
        [ProducesResponseType(401)]
        [ProducesResponseType(404)]
        [ProducesResponseType(424)]
        [ProducesResponseType(typeof(ModelStateDictionary), 400)]
        public async Task<IActionResult> Order(short id, [FromBody]object data)
        {
            var userId = User.GetUserId();
            if (userId == -1) return Unauthorized();

            var clientId = User.GetClientId();

            var user = await UsersRepository.NaturalPersons.FirstOrDefaultAsync(u => u.KeyId == userId);
            if (user == null) return StatusCode(418);

            // Должен быть идентифицирован
            if (user.HId == null) return StatusCode(424, new ErrorModel("424", "Необходима идентификация"));

            var settings = new Settings(user.Settings);

            // Проверим входные данные
            if (data == null)
            {
                ModelState.AddModelError("data", "Bad data object");
                return BadRequest(ModelState);
            }

            var service = await ServicesRepository.TdServices.FirstOrDefaultAsync(s => s.KeyId == id);
            if (service == null) return NotFound();

            var serviceName = service.ServiceName;

            // Доступен через API?
            var serviceSettings = new XmlDocument();
            serviceSettings.LoadXml(service.Settings);
            var usedInB2C = serviceSettings.DocumentElement?.Attributes["used-in-b2c-api"];
            if (usedInB2C == null) return NotFound();

            // Проверим, выбраны ли ФИО и документ по умолчанию (необходимо для сервиса трафиклайт)
            if (string.IsNullOrEmpty(settings.HumanFirstName) || string.IsNullOrEmpty(settings.DocumentNumber)) return StatusCode(424);

            //TODO убрать!!!!!!
            if (string.IsNullOrEmpty(user.Settings)) _logger.LogError("User Settings is Null!!!");

            var humanData = await ServiceControllerUtils.CreateUserData(settings, SubjectsRepository, _logger, user, UsersRepository);
            
            // проверить доступность услуги для пользователя
            var trafficLight = await TlService.GetTrafficLightAsync(userId, settings, humanData, clientId);
            var scoreValue = await TlService.GetScoreValueAsync(userId, settings, humanData, clientId);
            var available = GetAvailableState(serviceName, scoreValue, trafficLight);
            
            
            if (!available) return NotFound();

            string ticketId = null;
            var guid = Guid.NewGuid();
            var location = Url.Action("ResultForReport", "Service", new {id, guid});
            


            if (serviceName == "credit-report-for-subject")
            {
                var dbEntryAsyncLogs = ServicesRepository.TdServicesAsyncLog.Where(p =>
                    p.ServiceId == id && p.UserId == userId && (p.ResultValue == null || p.ResultValue == "-1"));

                if (!dbEntryAsyncLogs.Any()) //!!!! - Это не ошибка!!! Есть ли незавершенная асинхронная задача - это нужно знать уже в этой точке.
                                             //Иначе будет циклическая самооплата при повторных попытках, т. к счетчик бесплатных отчетов
                                             //сработает только при полностью выполненой задаче.
                {
                    var freeReportsRemainder = await ServicesRepository.GetFreeCreditReportsReminder((long)user.HId);
                    if (freeReportsRemainder > 0) //самооплата бесплатного отчета, если нет подписки
                    {
                        await ServiceControllerUtils.CreateServicePaymentStub(clientId, serviceName, "-111",
                            userId, ServicesRepository, HttpContext.Connection.RemoteIpAddress.ToString());
                    }
                    else
                    {
                        //проверим - нет ли текущей подписки
                        var access = await PaymentInfoAsync(service.ServiceName, userId);
                        if (access.StartsWith("paid-by-subscription"))
                        {
                            //фейковая запись в te_paiments для статистики
                            await ServiceControllerUtils.CreateServicePaymentStub(clientId, serviceName, "-112",
                                userId, ServicesRepository, HttpContext.Connection.RemoteIpAddress.ToString());
                        }
                    }

                    // Проверка оплаты (в этой точке "бесплатный" отчет уже "оплачен")
                    ticketId = await PaymentCheckAsync(serviceName, userId);
                    if (ticketId == null)
                    {
                        ModelState.AddModelError("", "Service not paid.");
                        return BadRequest(ModelState);
                    }
                }

                var checkRes = NewReportCheck(serviceName, id, ref guid, userId, ticketId, ref location, out var timeRem, "<input-data />");
                if(!checkRes) return NotFound(new ErrorModel("404", $"Повторный запрос возможен через {(int)timeRem} сек."));

                //var humanDataList = await CommonUtils.GetHumanList(settings, SubjectsRepository, Logger, user);
                //var humanDocumentsList = await CommonUtils.GetHumanDocuments(settings, SubjectsRepository, Logger, user);

                //запустить сервис на выполнение асинхронно
                //CreditReportForSubjectAsyncVoid(guid, userId, settings, serviceName, ticketId).ConfigureAwait(false);
                //CreditReportForSubjectAsyncVoid(guid, userId, settings, serviceName, ticketId, humanDataList, humanDocumentsList).ConfigureAwait(false);

                _ = CreditReportForSubjectAsyncVoid(guid, userId, settings, serviceName, ticketId, humanData);

            }
            else if (serviceName == "event-informing")
            {
                // Проверка и парсинг входных данных
                if (!JsonParse(data, out AlertsOrderModel alertsOrder))
                    return BadRequest(ModelState);

                // Проверка наличия текущей подписки и получение её параметров в XML
                // Если нет текущей подписки: <subscription><parameters subscription-operation="extend-alert-subscription" /></subscription>
                var subscriptionDataXml = await WebUiRepository.GetSubscriptionInfoAsync(userId);

                var currentSubscription = false;

                var x00 = subscriptionDataXml.SelectSingleNode("//@alert-code");
                if (x00 != null) // Подписка существует или существовала (есть запись в te_alerts) - человек в принципе пользовался подпиской (недоступна 0105)
                {
                    if (subscriptionDataXml.SelectSingleNode("//@status") == null) currentSubscription = true;
                }

                // Проверка наличия необходимых входных данных
                switch (alertsOrder.OrderMode)
                {
                    case "extend-alert-subscription":
                        //if (alertsOrder.SubscriptionName == null) ModelState.AddModelError("SubscriptionName", "The SubscriptionName is empty.");
                        if (!currentSubscription) // Создать новую подписку, иначе - продление
                        {
                            if (alertsOrder.Alerts == null) ModelState.AddModelError("Alerts", "The Alerts is empty.");
                            if (alertsOrder.NotificationMethods == null)
                                ModelState.AddModelError("NotificationMethods", "The NotificationMethods is empty.");
                        }
                        break;
                    case "change-alert-channels": // Изменить каналы оповещения
                        if (!currentSubscription)
                            ModelState.AddModelError("Current subscription", "No active subscriptions found.");
                        if (alertsOrder.NotificationMethods == null)
                            ModelState.AddModelError("NotificationMethods", "The NotificationMethods is empty.");
                        break;
                    case "change-alert-set": // Изменить состав оповещений
                        if (!currentSubscription)
                            ModelState.AddModelError("Current subscription", "No active subscriptions found.");
                        if (alertsOrder.Alerts == null) ModelState.AddModelError("Alerts", "The Alerts is empty.");
                        break;
                    case "delete-alert-subscription":
                        if (!currentSubscription)
                            ModelState.AddModelError("Current subscription", "No active subscriptions found.");
                        break;
                }

                if (!ModelState.IsValid) return BadRequest(ModelState);

                // Поискать GUID для данной услуги и данного пользователя в БД
                var guidResp = await ServicesRepository.TdServicesAsyncLog.FirstOrDefaultAsync(s => s.UserId == userId && s.ServiceName == serviceName);
                if (guidResp != null) //Уже есть запись
                {
                    // Если нашли - перезапишем  ссылку
                    guid = guidResp.Guid;
                    location = Url.Action("ResultForReport", "Service", new {id, guid});

                    var response = await EventInformingAsync(userId, settings, alertsOrder, currentSubscription, subscriptionDataXml, guid);
                    if (!response) return BadRequest(ModelState);

                    //обновим запись  TODO  - такие же данные должен генерить генератор!!!!!!  это можно сделать!!! - данные есть в XML
                    var lastOperation = $"<last-operation type=\"{alertsOrder.OrderMode}\" date=\"{DateTime.Now}\" />";
                    await OrderAsyncSaver.SaveOrderAsync(guid, lastOperation);
                }
                else //если нет - берем новый guid
                {
                    var response = await EventInformingAsync(userId, settings, alertsOrder, currentSubscription, subscriptionDataXml, guid);
                    if (!response) return BadRequest(ModelState);

                    _logger.LogInformation("Insert Data With EF Infrastructure. ServiceController 2836");
                    var insertResult = await ServicesRepository.InsertNewAsyncRequest(guid, "AlertDataChange", id, userId, serviceName, "<input-data />", 0, null);
                    if (insertResult != 1)
                    {
                        ModelState.AddModelError("Insert New Async Request", "Data base error");
                        return BadRequest(ModelState);
                    }

                    var lastOperation = $"<last-operation type=\"{alertsOrder.OrderMode}\" date=\"{DateTime.Now}\" />";
                    await OrderAsyncSaver.SaveOrderAsync(guid, lastOperation);
                }
            }
            else if (serviceName == "credit-score-for-subject")
            {
                //самооплата скоринга
                await ServiceControllerUtils.CreateServicePaymentStub(clientId, serviceName, "-111",
                            userId, ServicesRepository, HttpContext.Connection.RemoteIpAddress.ToString());

                // Проверка оплаты
                ticketId = await PaymentCheckAsync(serviceName, userId);
                if (ticketId == null)
                {
                    ModelState.AddModelError("", "Service not paid.");
                    return BadRequest(ModelState);
                }
                //await CreditScoreForSubjectByUserAsync(userId, settings, serviceName, ticketId);
                //Защита от повторного заказа до выполнения предыдущего
                /*
                var scoringDbEntry = ServicesRepository.TdServicesAsyncLog.Where(p =>
                    p.ServiceId == id && p.UserId == userId && p.ResultValue == null);
                if (scoringDbEntry.Any())
                {
                    ModelState.AddModelError("Service Order Duplicate", "Service already ordered");
                    return BadRequest(ModelState);
                }

                //Делаем запись в асинхронном логе
                var insertResult = await ServicesRepository.InsertNewAsyncRequest(guid, "ReportId", id, userId, serviceName, "<input-data />", 0, long.Parse(ticketId));
                if (insertResult != 1)
                {
                    ModelState.AddModelError("Insert New Async Request", "Data base error");
                    return BadRequest(ModelState);
                }
                */
                var checkRes = NewReportCheck(serviceName, id, ref guid, userId, ticketId, ref location, out var timeRem, "<input-data />");
                if (!checkRes) return NotFound(new ErrorModel("404", $"Повторный запрос возможен через {(int)timeRem} сек."));
                //Асинхронный вызов
                _ = CreditScoreForSubjectByUserAsyncVoid(guid, userId, settings, serviceName, ticketId, humanData);
                //return Ok();
                //return Accepted(location, new { });
            }
            else if (serviceName == "credit-calc")
            {
                if (!JsonParse(data, out CreditCalcModel calcData))
                    return BadRequest(ModelState);
                //Старый синхронный вызов калькулятора
                //var result = await CreditCalcAsync(userId, settings, calcData);
                //Защита от повторного заказа до выполнения предыдущего

                /*
                var dbEntry = ServicesRepository.TdServicesAsyncLog.Where(p => p.ServiceId == id && p.UserId == userId && p.ResultValue == null);
                if (dbEntry.Any())
                {
                    ModelState.AddModelError("Service Order Duplicate", "Service already ordered");
                    return BadRequest(ModelState);
                }
                //Сделать запись в таблице с guid:
                var insertResult = await ServicesRepository.InsertNewAsyncRequest(guid, "CreditAmount", id, userId,
                    serviceName, $"<input-data income-amount=\"{calcData.IncomeAmount}\" credit-period = \"{calcData.CreditPeriod}\" />", 0, null);
                if (insertResult != 1)
                {
                    ModelState.AddModelError("Insert New Async Request", "Data base error");
                    return BadRequest(ModelState);
                }
                */

                var checkRes = NewReportCheck(serviceName, id, ref guid, userId, null, ref location, out var timeRem, $"<input-data income-amount=\"{calcData.IncomeAmount}\" credit-period = \"{calcData.CreditPeriod}\" />");
                if (!checkRes) return NotFound(new ErrorModel("404", $"Повторный запрос возможен через {(int)timeRem} сек."));

                //"Асинхронный" вызов калькулятора.
                _ = CreditCalcAsyncVoid(guid, calcData, trafficLight);

                //return Accepted(location, new { });
            }
            else if (serviceName == "ccch-request")
            {
                
                // Проверка оплаты
                ticketId = await PaymentCheckAsync(serviceName, userId);
                if (ticketId == null)
                {
                    ModelState.AddModelError("", "Service not paid.");
                    return BadRequest(ModelState);
                }
                
                //Проверка входных данных + валидация модели
                if (!JsonParse(data, out CcchCommandModel ccchData))
                    return BadRequest(ModelState);
                if (ccchData.RequestType == null) ModelState.AddModelError("CcchRequest", "The RequestType is empty.");
                if(ccchData.RequestType != "AnnulCode" && 
                    ccchData.RequestType != "ChangeCode" &&
                    ccchData.RequestType != "InquiryBKI" &&
                    ccchData.RequestType != "ProvisionalCode") ModelState.AddModelError("CcchRequest", "The RequestType is rong.");
                // Code для определенных команд обязателен
                if ((ccchData.RequestType == "ChangeCode" || ccchData.RequestType == "ProvisionalCode") && ccchData.Code == null)
                    ModelState.AddModelError("CcchRequest", "For this RequestType Code field is required.");
                // Обнулим ненеужный Code
                if ((ccchData.RequestType == "AnnulCode" || ccchData.RequestType == "InquiryBKI") &&
                    ccchData.Code != null) ccchData.Code = null;
                // проверим код
                if (ccchData.Code != null)
                {
                    var pattern = @"^[A-Za-z0-9А-яа-я]{4,15}$";
                    if (!Regex.IsMatch(ccchData.Code, pattern)) ModelState.AddModelError("CcchRequest", "The Code is rong.");
                }
                
                if (!ModelState.IsValid) return BadRequest(ModelState);

                //Защита от повторного заказа до выполнения предыдущего
                var dbEntry = await ServicesRepository.TdServicesAsyncLog.Where(p =>
                    p.ServiceId == id && p.UserId == userId && p.ResultValue == null).ToListAsync();
                if (dbEntry.Any())
                {
                    ModelState.AddModelError("Service Order Duplicate", "Service already ordered");
                    return BadRequest(ModelState);
                }

                //Сделать запись в асинхронном логе:
                _logger.LogInformation("Insert Data With EF Infrastructure. ServiceController 2968");
                var insertResult = await ServicesRepository.InsertNewAsyncRequest(guid, "ReportId", id, userId,
                    serviceName, "<input-data />", 0, long.Parse(ticketId));
                if (insertResult != 1)
                {
                    ModelState.AddModelError("Insert New Async Request", "Data base error");
                    return BadRequest(ModelState);
                }

                //Этот метод можно было бы запустить асинхронно, но не имеет смысла, т. к. выполняется быстро TODO????
                await CcchRequestAsyncVoid(guid, userId, settings, ccchData, user, serviceName);  

                //return Accepted(location, new { });
            }
            else if (serviceName == "bureau-report-for-subject")  //TODO !!! Переделать GUID по аналогии со всем остальным
            {
                
                //Плучаем результат запроса стоимости
                var costResponse = await ServicesRepository.GetPaymentInfoAsync(serviceName, userId);
                var dbResponse1 = new XmlDocument();
                dbResponse1.LoadXml(costResponse);

                XmlNode extendedXmlNode = dbResponse1.DocumentElement.SelectSingleNode("//extended");
                if (extendedXmlNode == null)
                {
                    ModelState.AddModelError("Bureau Report For Subject", "Cost Of Service Is Not Defined");
                    return BadRequest(ModelState);
                }

                //Получаем request-id (key-id в таблице [bureauWebUI].[dbo].[te_requestsFromSubjects]) если нет - выход?
                var requestId = extendedXmlNode.SelectSingleNode("//@request-id").Value; //!!!!!!!!!!!!!!!!!!!!! Это здесь!!! - в конце всего процесса сохраняем ID в асинхронный лог.
                
                // Проверка оплаты
                ticketId = await PaymentCheckAsync(serviceName, userId);
                if (ticketId == null)
                {
                    ModelState.AddModelError("", "Service not paid.");
                    return BadRequest(ModelState);
                }

                var checkRes = NewReportCheck(serviceName, id, ref guid, userId, ticketId, ref location, out var timeRem, "<input-data />");
                if (!checkRes) return NotFound(new ErrorModel("404", $"Повторный запрос возможен через {(int)timeRem} сек."));

                //Асинхронный вызов
                _ = BureauReportForSubjectAsyncVoid(guid, userId, settings, requestId, trafficLight, extendedXmlNode);
            }
            else
            {
                return NotFound();
            }
            return Accepted(location, new {OrderId = guid});
        }

        private async Task BureauReportForSubjectAsyncVoid(Guid guid, long userId, Settings settings, //string serviceName, string ticketId, 
            string requestId, string trafficLight, XmlNode extendedXmlNode)
        {
            try
            {
                //Получаем текущий ответ (responseXml)
                var response = await WebUiService.GetReportData(userId, int.Parse(requestId));
                var requestState = new XmlDocument();
                requestState.LoadXml(response);

                while (true)
                {
                    var serviceStatus = "3";

                    if (requestState.SelectSingleNode("//service[@name='ccch-request-for-bureau-report']//REPLY") ==
                        null) break; //TODO - а так ли надо???

                    // Соберем XML для запроса 
                    var now = DateTime.Now;
                    var request = XDocument.Parse("<REQUEST version=\"03.00\" />");
                    if (request.Root != null)
                    {
                        var clientId = User.GetClientId();
                        if (clientId == 2)
                        {
                            request.Root.Add(new XElement("HEADER",
                                new XElement("UserID", "0", new XAttribute("UserType", "10"),
                                    new XAttribute("ExternalID", userId)),
                                new XElement("UserDescription", "B2C-API-WEB")));
                        }
                        else
                        {
                            request.Root.Add(new XElement("HEADER",
                                new XElement("UserID", "0", new XAttribute("UserType", "10"),
                                    new XAttribute("ExternalID", userId)),
                                new XElement("UserDescription", "B2C-API")));
                        }

                        request.Root.Add(new XElement("BODY",
                            new XElement("RequestAttributes",
                                new XAttribute("id", "-1"),
                                new XElement("ResponseCapabilities",
                                    new XAttribute("CreditReportDetalization", "-1"),
                                    new XAttribute("SelfRequestInResponse", "true")),
                                new XElement("RequestPurpose",
                                    new XAttribute("type", "3")),
                                new XElement("Consent",
                                    new XAttribute("type", "1"),
                                    new XAttribute("RequestorResponsibility", "true"),
                                    new XAttribute("IssueDate", now.ToString("dd.MM.yyyy")),
                                    new XAttribute("ExpiryDate", now.AddMonths(2).ToString("dd.MM.yyyy")))),
                            new XElement("NaturalPersonSubject",
                                new XAttribute("BirthDate", settings.HumanBirthDate.ToString("dd.MM.yyyy")),
                                new XElement("Title",
                                    new XAttribute("LastName", settings.HumanLastName),
                                    new XAttribute("FirstName", settings.HumanFirstName),
                                    new XAttribute("MiddleName", settings.HumanMiddleName)),
                                new XElement("IdentificationDocument",
                                    new XAttribute("DocTypeID", "1"),
                                    new XAttribute("DocSer", settings.DocumentSeries),
                                    new XAttribute("DocNum", settings.DocumentNumber),
                                    new XAttribute("DocDate", settings.DocumentDate.ToString("dd.MM.yyyy")))
                            )));
                    }
                    var requestXml = new XmlDocument();
                    requestXml.LoadXml(request.ToString());

                    //Начнем "собирать" итоговый XML
                    XmlDocument reportXml = new XmlDocument();
                    reportXml.LoadXml("<data />");
                    reportXml.DocumentElement.SetAttribute("user-id", userId.ToString());
                    reportXml.DocumentElement.SetAttribute("service", "bureau-report-for-subject");
                    reportXml.DocumentElement.SetAttribute("request-id", requestId);

                    //*************** формируем pdf заголовка сводного отчета по информации из ЦККИ ****************
                    if ((XmlElement)requestState.SelectSingleNode(
                            "//service[@name='ccch-request-for-bureau-report']//pdf") == null)
                    {
                        try
                        {
                            XmlDocument ccchReply = new XmlDocument();
                            ccchReply.LoadXml(requestState
                                .SelectSingleNode("//service[@name='ccch-request-for-bureau-report']//REPLY")
                                .OuterXml);
                            ccchReply.DocumentElement.SetAttribute("datetime",
                                DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss"));
                            ccchReply.DocumentElement.InnerXml =
                                requestXml.DocumentElement.OuterXml + ccchReply.DocumentElement.InnerXml;
                            //Вставляем в заголовок (HTML)
                            var stringHeader = await XsltTransformService.TransformXmlOld(
                                Configuration.GetValue<string>("ExternalService:xsltTransformService"), ccchReply,
                                "report-caption.xsl");
                            //Преобразуем в PDF
                            var reportInPdf = await Html2PdfService.GetPdf(
                                Configuration.GetValue<string>("ExternalService:html2pdfServiceUrl"), stringHeader);
                            string pdf = Convert.ToBase64String(reportInPdf);
                            //сохраняем в БД
                            reportXml.DocumentElement.SetAttribute("sub-service", "ccch-request-for-bureau-report");
                            reportXml.DocumentElement.InnerXml =
                                "<service-response>" + requestState
                                    .SelectSingleNode("//service[@name='ccch-request-for-bureau-report']/*")
                                    .OuterXml +
                                "<pdf order=\"0\">" + pdf + "</pdf>" +
                                "</service-response>";
                            //Сохраняем результат в БД
                            await WebUiService.InsertXmlReportResponseAsync(reportXml.DocumentElement.OuterXml);
                        }
                        catch(Exception ex)
                        {
                            _logger.LogError(ex, $"Ошибка в ${nameof(BureauReportForSubjectAsyncVoid)}");
                            serviceStatus = "-1";
                        }
                    }

                    //*************** запрашиваем КО БКИ КредитИнфо, если он существует и не был запрошен, и формируем pdf ****************
                    if (trafficLight != "none")
                    {
                        XmlDocument responseXml = new XmlDocument();

                        XmlElement reportElem =
                            (XmlElement)requestState.SelectSingleNode(
                                "//service[@name='credit-report-for-subject']//Pdf");
                        if (reportElem == null)
                        {
                            try
                            {
                                //подправим запрос
                                requestXml.DocumentElement.SetAttribute("no-sign", "true");
                                ((XmlElement)requestXml.SelectSingleNode("//ResponseCapabilities")).SetAttribute(
                                    "CreditReportDetalization", "-100");
                                //вызовем сервис
                                responseXml = await CreditReportService.GetCreditReportForComplexReportAsync(
                                    requestXml.DocumentElement.OuterXml,
                                    Configuration.GetValue<string>("ExternalService:creditReportForSubjectService"),
                                    userId);
                            }
                            catch(Exception ex)
                            {
                                _logger.LogError(ex, "Не удалось получить кредитный отчет для сводного отчета.");
                            }

                            XmlElement pdfElem = (XmlElement)responseXml.SelectSingleNode("//Pdf");
                            if ((responseXml.DocumentElement != null) && (pdfElem != null))
                            {
                                pdfElem.SetAttribute("order", "1");
                                reportXml.DocumentElement.SetAttribute("sub-service", "credit-report-for-subject");
                                reportXml.DocumentElement.InnerXml =
                                    "<service-request>" + requestXml.DocumentElement.OuterXml +
                                    "</service-request><service-response>" + responseXml.DocumentElement.OuterXml +
                                    "</service-response>";
                                //Сохраняем результат в БД
                                await WebUiService.InsertXmlReportResponseAsync(reportXml.DocumentElement.OuterXml);
                            }
                            else
                            {
                                serviceStatus = "-1";
                            }
                        }
                    }

                    //throw new System.Exception();

                    //*************** запрашиваем КО НБКИ, если он существует и не был запрошен ****************
                    if (extendedXmlNode.SelectSingleNode(
                            "//service[(@name='credit-report-for-subject-from-nbch') and (@access='available')]") !=
                        null)
                    {
                        var reportElem =
                            (XmlElement)requestState.SelectSingleNode(
                                "//service[@name='credit-report-for-subject-from-nbch']//pdf");
                        if (reportElem == null)
                        {
                            //вызовем сервис
                            var responseXml = await CreditReportService.GetCreditReportForComplexReportAsync(
                                requestXml.DocumentElement.OuterXml,
                                Configuration.GetValue<string>("ExternalService:creditReportFromNBCHService"),
                                userId);

                            var pdfElem = (XmlElement)responseXml.SelectSingleNode("//report/pdf");
                            if ((responseXml.DocumentElement != null) && (pdfElem != null))
                            {
                                pdfElem.SetAttribute("order", "2");

                                reportXml.DocumentElement.SetAttribute("sub-service",
                                    "credit-report-for-subject-from-nbch");
                                reportXml.DocumentElement.InnerXml =
                                    "<service-request>" + requestXml.DocumentElement.OuterXml +
                                    "</service-request><service-response>" + responseXml.DocumentElement.OuterXml +
                                    "</service-response>";
                                //Сохраняем результат в БД
                                await WebUiService.InsertXmlReportResponseAsync(reportXml.DocumentElement.OuterXml);
                            }
                            else
                            {
                                serviceStatus = "-1";
                            }
                        }
                    }

                    //throw new System.Exception();

                    //*************** запрашиваем КО Equifax, если он существует и не был запрошен ****************
                    if (extendedXmlNode.SelectSingleNode(
                            "//service[(@name='credit-report-for-subject-from-equifax') and (@access='available')]") !=
                        null)
                    {
                        XmlElement reportElem =
                            (XmlElement)requestState.SelectSingleNode(
                                "//service[@name='credit-report-for-subject-from-equifax']//pdf");
                        if (reportElem == null)
                        {
                            //вызовем сервис
                            var responseXml = await CreditReportService.GetCreditReportForComplexReportAsync(
                                requestXml.DocumentElement.OuterXml,
                                Configuration.GetValue<string>("ExternalService:creditReportFromEquifaxService"),
                                userId);

                            XmlElement pdfElem = (XmlElement)responseXml.SelectSingleNode("//report/pdf");
                            if ((responseXml.DocumentElement != null) && (pdfElem != null))
                            {
                                pdfElem.SetAttribute("order", "3");

                                reportXml.DocumentElement.SetAttribute("sub-service",
                                    "credit-report-for-subject-from-equifax");
                                reportXml.DocumentElement.InnerXml =
                                    "<service-request>" + requestXml.DocumentElement.OuterXml +
                                    "</service-request><service-response>" + responseXml.DocumentElement.OuterXml +
                                    "</service-response>";

                                //Сохраняем результат в БД
                                await WebUiService.InsertXmlReportResponseAsync(reportXml.DocumentElement.OuterXml);

                            }
                            else
                            {
                                serviceStatus = "-1";
                            }
                        }
                    }

                    // Сохранение статуса (гашение платежа в таблице te_paiments).
                    var messsge =
                        $"<data user-id=\"{userId}\" service=\"bureau-report-for-subject\" request-id=\"{requestId}\" mode=\"confirm-payment\" status=\"{serviceStatus}\"></data>";
                    //Сохраняем результат в БД
                    await WebUiService.InsertXmlReportResponseAsync(messsge);
                    break;
                }
                //запись в лог ID отчета - разблокировка выполнения отчета
                await OrderAsyncSaver.SaveOrderAsync(guid, requestId); 
            }
            catch (Exception ex) //в случае аварии пишем в результат -1
            {
                var exception = ex.Message;
                await OrderAsyncSaver.SaveErrorAsync(guid, "-1", exception.Replace("'", "\""));
                _logger.LogError(ex,$"Ошибка в \"асинхронном\" сервисе \"Сводный отчет\" : {exception}");
            }
        }
        
        //TODO  вынесити в ServicesUtilites
        private bool NewReportCheck(string serviceName, short id, ref Guid guid, long userId, string ticketId, ref string location, out double timeRem, string inputData)
        {
            //Защита от повторного заказа до выполнения предыдущего.
            //Перезапуск разрешается только при явной аварии (-1 в результате) или при истечении "большого" таймаута, единого для всех услуг.
            var dbEntry = ServicesRepository.TdServicesAsyncLog.Where(p =>
                p.ServiceId == id && p.UserId == userId && (p.ResultValue == null || p.ResultValue == "-1"));
            if (dbEntry.Any())  //есть незавершенная асинхронная задача
            {
                var record = dbEntry.First();

                var result = record.ResultValue;
                if (result == null)
                {
                    var inserted = record.Inserted;
                    var timeOut = Configuration.GetValue<short>("ExternalService:globalServiseRefreshTime");  //(Таймаут из конфига в минутах)
                    if ((DateTime.Now - inserted).TotalSeconds < timeOut * 60)
                    {
                        timeRem = timeOut * 60 - (DateTime.Now - inserted).TotalSeconds;
                        return false;
                    }
                } // если -1 - повторяем запрос со "старыми" данными
                guid = record.Guid;
                location = Url.Action("ResultForReport", "Service", new { id, guid });
                //перезапишем время старта запроса
                //OrderAsyncSaver.UpdateInsertedAsync(guid, inputData);
                OrderAsyncSaver.UpdateInserted(guid, inputData);
            }
            else
            {
                //TODO !!!!!!    А не здесь ли, собственно, косяк то???????????
                //Сделать НОВУЮ запись в асинхронном логе (запуск новой задачи): (requestId не пишем) !!! inputData - в вызове функции!!!
                _logger.LogInformation("Insert Data With EF Infrastructure. ServiceController 3212");
                if (serviceName == "credit-report-for-subject" || serviceName == "credit-score-for-subject" || serviceName == "bureau-report-for-subject")
                    //ServicesRepository.InsertNewAsyncRequest(guid, "ReportId", id, userId, serviceName, inputData, 0, long.Parse(ticketId));
                    ServicesRepository.InsertNewRequest(guid, "ReportId", id, userId, serviceName, inputData, 0, long.Parse(ticketId));
                if (serviceName == "credit-calc")
                    //ServicesRepository.InsertNewAsyncRequest(guid, "CreditAmount", id, userId, serviceName, inputData, 0, null);
                    ServicesRepository.InsertNewRequest(guid, "CreditAmount", id, userId, serviceName, inputData, 0, null);
                /*
                if (serviceName == "bureau-report-for-subject") //TODO !!!! ДОДЕЛАТЬ для остальных услуг.
                {
                    ServicesRepository.InsertNewAsyncRequest(guid, "ReportId", id, userId, serviceName, "<input-data />", 0, long.Parse(ticketId));
                }
                */
                if (serviceName == "ccch-request") //TODO ???
                {
                }
            }
            timeRem = 0;
            return true;
        }

        private async Task SaveNewItems(XmlDocument responseXmlAll)
        {
            XmlDocument items = new XmlDocument();
            var stringExtracted = await XsltTransformService.TransformXmlOld(Configuration.GetValue<string>("ExternalService:xsltTransformService"), responseXmlAll, "extract-not-extended-items.xsl");
            items.LoadXml(stringExtracted);
            // Обновляем состояние
            if (items.SelectSingleNode("//to-handle") is XmlElement extraction)
            {
                if (int.Parse(extraction.GetAttribute("count")) > 0)
                {
                    var itemsToUpdate = new XmlDocument();
                    itemsToUpdate.LoadXml(extraction.OuterXml);
                    var itemsToHandle = await XsltTransformService.TransformXmlOld(Configuration.GetValue<string>("ExternalService:xsltTransformService"), itemsToUpdate, "reports-to-extended.xsl");
                    itemsToUpdate.LoadXml(itemsToHandle);
                    await WebUiService.InsertExtendedAsync(itemsToUpdate.DocumentElement.OuterXml);
                }
            }
        }

        private async Task CcchRequestAsyncVoid(Guid guid, long userId, Settings settings, CcchCommandModel ccchData, TdNaturalPersons user, string serviceName)
        {
            // позвать сервис
            var response = await CcchRequestService.SendCcchRequestAsync(Configuration.GetValue<string>("ExternalService:ccchRequestServiceUrl"), settings, ccchData.RequestType, ccchData.Code, user.Login, user.Password);

            var req = response.SelectSingleNode("//INQ").OuterXml;
            var resp = response.SelectSingleNode("//ccch-status").OuterXml;

            //сохранение результата работы сервиса в традиционную таблицу
            await WebUiService.InsertReportResponseAsync(serviceName, null, req, resp, null, userId);

            //TODO - БОЛЬШОЙ ФИЛОСОВСКИЙ ВОПРОС - А ТАК ЛИ НАДО ДЕЛАТЬ???  Здесь - Асинхрон в Асинхроне у нас.....
            //Получение нового (последнего) ReportId
            var reports = await WebUiService.GetReportsInfo(userId);
            var responseXml = new XmlDocument();
            responseXml.LoadXml(reports);
            var reportsForService = responseXml.SelectNodes($"/items/item[data/@service = '{serviceName}']");
            var sortedDictionary = new SortedDictionary<long, long>();
            foreach (XmlNode report in reportsForService)
            {
                var reportXml = new XmlDocument();
                reportXml.LoadXml(report.OuterXml);
                var itemId = reportXml.SelectSingleNode("//item/@id").Value;
                sortedDictionary.Add(long.Parse(itemId), long.Parse(itemId));
            }
            var newReportId = sortedDictionary.Last().Value;
            //запись данных в БД (в асинхронный лог) с помощью сервиса  TODO - Может быть, не делать этого здесь и завернуть все в общую схему?
            await OrderAsyncSaver.SaveOrderAsync(guid, newReportId);
        }


        private bool GetAvailableState(string serviceName, string scoreValue, string trafficLight)
        {
            if (serviceName == "credit-score-for-subject" && scoreValue != "none") return true;
            else if (serviceName == "credit-report-for-subject" && trafficLight != "none") return true;
            else if (serviceName == "credit-calc" && (trafficLight == "G" || trafficLight == "Y" || trafficLight == "R")) return true;
            else if (serviceName == "event-informing") return true;
            else if (serviceName == "ccch-request") return true;
            else if (serviceName == "bureau-report-for-subject") return true;
            return false;
        }

        /*
        /// <summary>
        /// Достаем из БД напрямую из таблицы и сортируем
        /// </summary>
        /// <param name="serviceName"></param>
        /// <returns></returns>
        private int GetServiceCost(string serviceName)
        {
            var prices = ServicesRepository.TdPrices.Where(p => p.Service == serviceName);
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

        /*
        /// <summary>
        /// TODO ПЕРЕПИСАТЬ ЭТО СРОЧНО!!!!  Сортировка -> в запрос.
        /// Достаем из БД напрямую из таблицы и сортируем асинхронно
        /// Возвращаем цену, которая была вставлена последней.
        /// </summary>
        /// <param name="serviceName"></param>
        /// <returns></returns>
        private async Task<int> GetServiceCostAsync(string serviceName)
        {
            var prices = await ServicesRepository.TdPrices.Where(p => p.Service == serviceName).ToListAsync();
            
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
        /// <param name="serviceName"></param>
        /// <returns></returns>
        private async Task<ServiceCost> GetServiceCostAsync(string serviceName)
        {
            var prices = await ServicesRepository.TdPrices.Where(p => p.Service == serviceName).ToListAsync();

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
        /// Хитрый расчет цены для bureau-report-for-subject
        /// </summary>
        /// <param name="serviceName"></param>
        /// <param name="userId"></param>
        /// <param name="trafficLight"></param>
        /// <returns></returns>
        private async Task<string> GetBrfsServiceCost(string serviceName, long userId, string trafficLight)
        {
            //------------TODO Повтор, устранить!!!
            var response = await ServicesRepository.GetPaymentInfoAsync(serviceName, userId);
            var dbResponseResult = new XmlDocument();
            dbResponseResult.LoadXml(response);
            XmlNode extendedXmlNode = dbResponseResult.DocumentElement.SelectSingleNode("//extended");
            bool extendedDefined = false;
            var extendedXmlDocument = new XmlDocument();
            if (extendedXmlNode != null)
            {
                extendedDefined = true;
                extendedXmlDocument.LoadXml(extendedXmlNode.OuterXml);
            }
            //---------------------------------- Повтор!!!

            string outAmountStr = null; 


            var dbResponse = await ServicesRepository.GetServiceCostAsync(serviceName, userId);

            string amountStr = dbResponse.DocumentElement.GetAttribute("price");
            if (string.IsNullOrEmpty(amountStr)) amountStr = "0.00";

            if (amountStr == "package")
            {
                string decimalSeparator = (0.1F).ToString().Substring(1, 1);
                float priceFrom = 0;
                float priceTo = 0;

                foreach (XmlElement serviceNode in dbResponse.SelectNodes("//service"))
                {
                    string priceStr = serviceNode.GetAttribute("price").Replace(".", decimalSeparator);
                    float price = Single.Parse(priceStr);

                    switch (serviceNode.GetAttribute("name"))
                    {
                        case "credit-report-for-subject":
                            {
                                //string chs = ((XmlDocument)context.Session["access-parameters"]).DocumentElement.GetAttribute("credit-history-status");
                                string chs = trafficLight;
                                if ((!string.IsNullOrEmpty(chs)) && (chs != "none"))
                                {
                                    priceFrom += price;
                                    priceTo += price;
                                }
                                if (string.IsNullOrEmpty(chs))
                                {
                                    priceTo += price;
                                }
                                break;
                            }
                        case "credit-report-for-subject-from-nbch":
                            {
                                //if (si.extended != null)
                                if(extendedDefined)
                                {
                                    //if (si.extended.DocumentElement.SelectSingleNode("//service[(@name='credit-report-for-subject-from-nbch') and (@access='available')]") != null)
                                    if (extendedXmlDocument.DocumentElement.SelectSingleNode("//service[(@name='credit-report-for-subject-from-nbch') and (@access='available')]") != null)
                                    {
                                        priceFrom += price;
                                        priceTo += price;
                                    }
                                    //else if (si.extended.DocumentElement.SelectSingleNode("//service[(@name='credit-report-for-subject-from-nbch') and (@access='not-available')]") == null)
                                    else if (extendedXmlDocument.DocumentElement.SelectSingleNode("//service[(@name='credit-report-for-subject-from-nbch') and (@access='not-available')]") == null)
                                    {
                                        priceTo += price;
                                    }
                                }
                                else
                                {
                                    priceTo += price;
                                }
                                break;
                            }
                        case "credit-report-for-subject-from-equifax":
                            {
                                //if (si.extended != null)
                                if (extendedDefined)
                                {
                                    //if (si.extended.DocumentElement.SelectSingleNode("//service[(@name='credit-report-for-subject-from-equifax') and (@access='available')]") != null)
                                    if (extendedXmlDocument.DocumentElement.SelectSingleNode("//service[(@name='credit-report-for-subject-from-equifax') and (@access='available')]") != null)
                                    {
                                        priceFrom += price;
                                        priceTo += price;
                                    }
                                    //else if (si.extended.DocumentElement.SelectSingleNode("//service[(@name='credit-report-for-subject-from-equifax') and (@access='not-available')]") == null)
                                    else if (extendedXmlDocument.DocumentElement.SelectSingleNode("//service[(@name='credit-report-for-subject-from-equifax') and (@access='not-available')]") == null)
                                    {
                                        priceTo += price;
                                    }
                                }
                                else
                                {
                                    priceTo += price;
                                }
                                break;
                            }
                        default:
                            {
                                priceFrom += price;
                                priceTo += price;
                                break;
                            }
                    }
                }

                outAmountStr = priceFrom == priceTo ? priceFrom.ToString() : $"{priceFrom}-{priceTo}";

            }
            else
            {
                amountStr = amountStr.Substring(0, amountStr.IndexOf("."));
                outAmountStr = amountStr;
            }

            return outAmountStr;
        }

        /// <summary>
        /// Проверка оплаты сервиса
        /// </summary>
        /// <param name="serviceName">Название сервиса</param>
        /// <param name="userId">Id пользователя</param>
        /// <returns>ticketId (строкой) или null, если оплаты не было</returns>
        private async Task<string> PaymentCheckAsync(string serviceName, long userId)
        {
            if (string.IsNullOrWhiteSpace(serviceName)) return null;

            var response = await ServicesRepository.GetTicketIdAsync(serviceName, userId);
            if (response == null) return null;

            var responseXml = new XmlDocument();
            responseXml.LoadXml(response);

            var ticketId = responseXml.DocumentElement.GetAttribute("ticket-id");
            if (string.IsNullOrWhiteSpace(ticketId)) return null;

            return ticketId;
        }

        /// <summary>
        /// Проверка оплаты
        /// </summary>
        /// <param name="serviceName">Имя услуги или подписки</param>
        /// <param name="userId">Id пользователя</param>
        /// <returns>service-not-paid - если не оплачен</returns>
        private async Task<string> PaymentInfoAsync(string serviceName, long userId)
        {
            if (string.IsNullOrWhiteSpace(serviceName)) return null;

            var response = await ServicesRepository.GetPaymentInfoAsync(serviceName, userId);
            if (response == null) return null;

            var responseXml = new XmlDocument();
            responseXml.LoadXml(response);
            var access = responseXml.DocumentElement.GetAttribute("access");
            if (string.IsNullOrWhiteSpace(access)) return null;
            return access;
        }


        //TODO  убрать в ServicesUtilites
        //Важно!!!  Этот метод выполняется в отдельном потоке.  В нем нельзя использовать "контекстнозависимые" интерфейсы из Domain
        /*
        private async Task CreditReportForSubjectAsyncVoid(Guid id, 
            long userId, 
            Settings settings, 
            string serviceName, 
            string ticketId, 
            List<RequestPeopleModel> humanDataList, 
            List<RequestDocumentModel> humanDocumentList )*/
        private async Task CreditReportForSubjectAsyncVoid(Guid id,
            long userId,
            Settings settings,
            string serviceName,
            string ticketId,
            XElement humanData)
        {
            var clientId = User.GetClientId();
            try
            {

                //########################## Получение скоринга для добавления в КО

                /*// проверить доступность услуги для пользователя

                var svcScore = "credit-score-for-subject";
                *//*var trafficLight = await TlService.GetTrafficLightAsync(userId, settings, humanData, clientId);
                var scoreValue = await TlService.GetScoreValueAsync(userId, settings, humanData, clientId);
                var available = GetAvailableState(svcScore, scoreValue, trafficLight);*//*

                var available = true;

                string scorePdf = string.Empty;

                if (available)
                {
                    var id1 = (await ServicesRepository.TdServices.FirstOrDefaultAsync(s => s.ServiceName.Equals(svcScore))).KeyId;

                    // Самооплата скоринга
                    await ServiceControllerUtils.CreateServicePaymentStub(clientId, svcScore, "-111",
                               userId, ServicesRepository, HttpContext.Connection.RemoteIpAddress.ToString());

                    var guid = Guid.NewGuid();
                    var location = Url.Action("ResultForReport", "Service", new { id1, guid });

                    // Проверка оплаты
                    string ticketId1 = await PaymentCheckAsync(svcScore, userId);

                    if (ticketId1 == null)
                    {
                        ModelState.AddModelError("", "Service not paid.");
                    }
                    else
                    {
                        var checkRes = NewReportCheck(svcScore, id1, ref guid, userId, ticketId1, ref location, out var timeRem, " <input-data />");

                        if (checkRes)
                            //Асинхронный вызов
                            scorePdf = await CreditScoreForSubjectByUserAsyncVoid(guid, userId, settings, svcScore, ticketId1, humanData);
                    }

                }*/

                //####################




                /*
                                var humanData = new XElement("NaturalPersonSubject",
                                    new XAttribute("BirthDate", settings.HumanBirthDate.ToString("dd.MM.yyyy")));
                                foreach (var item in humanDataList)
                                    humanData.Add(new XElement("Title", new XAttribute("LastName", item.LastName), new XAttribute("FirstName", item.FirstName), new XAttribute("MiddleName", item.MiddleName)));

                                foreach (var item in humanDocumentList)
                                    humanData.Add(new XElement("IdentificationDocument", 
                                        new XAttribute("DocTypeID", "1"), 
                                        new XAttribute("DocNum", item.Number), 
                                        new XAttribute("DocSer", item.Seria),
                                        new XAttribute("DocDate", item.Date.ToString("dd.MM.yyyy"))));
                */
                var response = await CreditReportService.GetCreditReportAsyncNew(humanData, Configuration.GetValue<string>("ExternalService:creditReportService"),
                    userId, clientId);

                //await Task.Delay(30000);

                var req = response.SelectSingleNode("//REQUEST").OuterXml;
                var resp = response.SelectSingleNode("//RESPONSE").OuterXml;

                var xmlExtraction = new XmlDocument();

                xmlExtraction.LoadXml("<x><item mode=\"add\"><data service=\"credit-report-for-subject\">" + resp +
                                      "</data></item></x>");
                //xmlExtracted.LoadXml(Utils.TransformXml(xmlExtraction.DocumentElement.InnerXml, fullFileName, "ru"));
                //получение расширеных метаданных для сохранения в БД из ответа
                //var stringExtracted = await XsltTransformService.TransformXml(Configuration.GetValue<string>("ExternalService:xsltTransformService"), xmlExtraction, "reports-to-extended.xsl");
                var stringExtracted = await XsltTransformService.TransformXmlOld(
                    Configuration.GetValue<string>("ExternalService:xsltTransformService"), xmlExtraction,
                    "reports-to-extended.xsl");
                var xmlExtracted = new XmlDocument();
                xmlExtracted.LoadXml(stringExtracted);

                //Получение PDF - переносим сюда из команды получения бумажных отчетов - вставляем в респонз в тег <Pdf>...</Pdf>
                var xmlDocCr = new XmlDocument();
                xmlDocCr.LoadXml(resp);
                xmlDocCr.DocumentElement.SetAttribute("interactive", "false");
                xmlDocCr.DocumentElement.SetAttribute("print-mode", "headers;no-request;");
                var xsltFileName = "";
                var version = xmlDocCr.DocumentElement.GetAttribute("version");
                if (string.IsNullOrEmpty(version))
                    xsltFileName =
                        "response.xsl"; //В оригинальном коде (ЛК) здесь был указан другой файл, которого не существует в природе.

                if (version == "02.00") xsltFileName = "response.xsl";
                if (version == "03.00") xsltFileName = "response.v3.xsl";

                //Получение отчета в формате HTML из RESPONSE, который хранится в БД  (XSLT)
                //var htmlDoc = await XsltTransformService.TransformXml(Configuration.GetValue<string>("ExternalService:xsltTransformService"), xmlDocCr, xsltFileName);
                var htmlDoc = await XsltTransformService.TransformXmlOld(
                    Configuration.GetValue<string>("ExternalService:xsltTransformService"), xmlDocCr,
                    xsltFileName);
                //Конвертация HTML в PDF


                var reportInPdf =
                    await Html2PdfService.GetPdf(Configuration.GetValue<string>("ExternalService:html2pdfServiceUrl"),
                        htmlDoc);


                //var reportInPdfBase64 = Convert.ToBase64String(reportInPdf, Base64FormattingOptions.InsertLineBreaks);

                var reportInPdfBase64 = (await CreditReportService.GetCreditReportPDFAsync(humanData, Configuration.GetValue<string>("ExternalService:creditReportServicePDF"),
                     userId, clientId)).SelectSingleNode("/responseAll/bureau-credit-report/Pdf").InnerText;






                var respPlasPdf = new XmlDocument();
                respPlasPdf.LoadXml(resp);
                respPlasPdf.DocumentElement.InnerXml += ("<Pdf>" + reportInPdfBase64 + "</Pdf>");
                //var reportAsString = await Html2PdfService.GetPdfAsString(Configuration.GetValue<string>("ExternalService:html2pdfServiceUrl"), htmlDoc);

                //throw new System.Exception();

                // Сохранение результатов работы сервиса в традиционную таблицу (гашение платежа)
                //await WebUiService.InsertReportResponseAsync(serviceName, ticketId, req, resp, xmlExtracted.SelectSingleNode("//extended").OuterXml, userId);
                await WebUiService.InsertReportResponseAsync(serviceName, ticketId, req,
                    respPlasPdf.DocumentElement.OuterXml, xmlExtracted.SelectSingleNode("//extended").OuterXml, userId);

                //Получение нового (последнего) ReportId ()------------ TODO !!!!  Переделать!!!!!!  Нужно сделать прямым SQL запросом прямо в БД без EF и контекста.
                var reports = await WebUiService.GetReportsInfo(userId);
                var responseXml = new XmlDocument();
                responseXml.LoadXml(reports);
                var reportsForService = responseXml.SelectNodes($"/items/item[data/@service = '{serviceName}']");
                var sortedDictionary = new SortedDictionary<long, long>();
                foreach (XmlNode report in reportsForService)
                {
                    var reportXml = new XmlDocument();
                    reportXml.LoadXml(report.OuterXml);
                    var itemId = reportXml.SelectSingleNode("//item/@id").Value;
                    sortedDictionary.Add(long.Parse(itemId), long.Parse(itemId));
                }
                var newReportId = sortedDictionary.Last().Value; //--------------------------
                //запись данных в лог (Таким образом осуществляется синхронизация через БД - ReportId есть только у завершенного процесса)
                await OrderAsyncSaver.SaveOrderAsync(id, newReportId);
            }
            catch (Exception ex) //в случае аварии пишем в результат -1
            {
                var exception = ex.Message;
                await OrderAsyncSaver.SaveErrorAsync(id, "-1", exception.Replace("'", "\""));
                _logger.LogError(ex,$"Ошибка в \"асинхронном\" сервисе {serviceName} : {exception}");
            }

        }

        private async Task<bool> EventInformingAsync(long userId, Settings settings, AlertsOrderModel alertsOrder, bool currentSubscription, XmlDocument subscriptionDataXml, Guid guid)
        {// !!!!!Для понимания есть подписка или нет - должны быть две вещи - оплата и наличие подписки в БД!!!!!!!!
            if (alertsOrder.OrderMode == "extend-alert-subscription" && !currentSubscription) // создать новую подписку
            {
                if (alertsOrder.SubscriptionName != "subscription-type-0105")
                    alertsOrder.SubscriptionName = "event-informing";

                //Однократная самооплата для услуги subscription-type-0105
                if (alertsOrder.SubscriptionName == "subscription-type-0105")
                {
                    var statusXml = subscriptionDataXml.SelectSingleNode("//@status"); 
                    if (statusXml == null)
                    {
                        //оплатим
                        XmlDocument inParam = new XmlDocument();
                        inParam.LoadXml(@"<payment/>");
                        inParam.DocumentElement.SetAttribute("user-id", userId.ToString());
                        inParam.DocumentElement.SetAttribute("access-id", "-1");
                        inParam.DocumentElement.SetAttribute("service-name", "subscription-type-0105");
                        inParam.DocumentElement.SetAttribute("remote-host",
                            HttpContext.Connection.RemoteIpAddress.ToString());
                        var pamentXml = await ServicesRepository.DispatchPaymentAsync(inParam.InnerXml);
                    }
                }
                //проверим оплату... <service-state access="service-not-paid" />
                var access = await PaymentInfoAsync(alertsOrder.SubscriptionName, userId);
                //paid-by-subscription 10.07.2018
                if (access == "service-not-paid")
                {   //уходим на оплату
                    ModelState.AddModelError("", "Service Not Paid");
                    return false;
                }

                //сохранение присланных параметров в [bureauWebUI].[dbo].[te_alerts] через ХП
                var saveRequestXml = new XmlDocument();
                saveRequestXml.LoadXml($"<pack request-method=\"dispatch-alert-subscription\" mode=\"set-parameters\" natural-person-id=\"{userId}\" ></pack>");
                var saveParamsXml = new XmlDocument();
                saveParamsXml.LoadXml($"<parameters service=\"{alertsOrder.SubscriptionName}\" local-time-offset=\"{-settings.Timezone}\" " +
                                      $"subscription-operation=\"{alertsOrder.OrderMode}\" name-id=\"1\" document-id=\"1\" lang=\"ru\" " +
                                      //$"package-id=\"{Guid.NewGuid().ToString().ToUpper()}\" />");
                                      $"package-id=\"{guid.ToString().ToUpper()}\" />");
                // Параметры алертов
                if (alertsOrder.Alerts.AlertCntrStm) saveParamsXml.DocumentElement.SetAttribute("alert-cntr-stm", "on");//
                if (alertsOrder.Alerts.AlertCntrThresholdUtilAbsH) saveParamsXml.DocumentElement.SetAttribute("alert-cntr-threshold-util-abs-h", "on");//
                if (alertsOrder.Alerts.AlertCntrThresholdUtilAbsL) saveParamsXml.DocumentElement.SetAttribute("alert-cntr-threshold-util-abs-l", "on");//
                if (alertsOrder.Alerts.AlertHumanDocument)//
                {
                    saveParamsXml.DocumentElement.SetAttribute("alert-human-coddocumentseries", "on");
                    saveParamsXml.DocumentElement.SetAttribute("alert-human-coddocumentid", "on");
                    saveParamsXml.DocumentElement.SetAttribute("alert-human-datissuedate", "on");
                }
                if (alertsOrder.Alerts.AlertHumanFio)//
                {
                    saveParamsXml.DocumentElement.SetAttribute("alert-human-namsurname", "on");
                    saveParamsXml.DocumentElement.SetAttribute("alert-human-namfirstname", "on");
                    saveParamsXml.DocumentElement.SetAttribute("alert-human-namsecondname", "on");
                    saveParamsXml.DocumentElement.SetAttribute("alert-human-datbirthdate", "on");
                }
                if (alertsOrder.Alerts.AlertHumanRequest) saveParamsXml.DocumentElement.SetAttribute("alert-human-request", "on");//
                if (alertsOrder.Alerts.AlertHumanTrafficLightChange)//
                {
                    saveParamsXml.DocumentElement.SetAttribute("alert-human-TrafficLight-inc", "on");
                    saveParamsXml.DocumentElement.SetAttribute("alert-human-TrafficLight-dec", "on");
                }
                if (alertsOrder.Alerts.AlertCntrClose) saveParamsXml.DocumentElement.SetAttribute("alert-cntr-close", "on");//
                if (alertsOrder.Alerts.AlertCntrLimit)//
                {
                    saveParamsXml.DocumentElement.SetAttribute("alert-cntr-limit-inc", "on");
                    saveParamsXml.DocumentElement.SetAttribute("alert-cntr-limit-dec", "on");
                }
                if (alertsOrder.Alerts.AlertCntrOfor) saveParamsXml.DocumentElement.SetAttribute("alert-cntr-ofor", "on");//

                if (alertsOrder.Alerts.AlertCntrOverdueDec) saveParamsXml.DocumentElement.SetAttribute("alert-cntr-overdue-dec", "on");
                if (alertsOrder.Alerts.AlertCntrOverdueInc) saveParamsXml.DocumentElement.SetAttribute("alert-cntr-overdue-inc", "on");

                saveParamsXml.DocumentElement.SetAttribute("human-threshold-util-abs-h", alertsOrder.Alerts.HumanTresholdUtilAbsH.ToString());
                saveParamsXml.DocumentElement.SetAttribute("human-threshold-util-abs-l", alertsOrder.Alerts.HumanTresholdUtilAbsL.ToString());
                // каналы оповещения
                if (alertsOrder.NotificationMethods.Email && settings.EmailConfirmed) saveParamsXml.DocumentElement.SetAttribute("alert-email-enable", "on");
                if (alertsOrder.NotificationMethods.Sms && settings.PhoneConfirmed) saveParamsXml.DocumentElement.SetAttribute("alert-sms-enable", "on");

                saveRequestXml.DocumentElement.InnerXml += saveParamsXml.DocumentElement.OuterXml;
                //запуск процедуры сохранения в [bureauWebUI].[dbo].[te_alerts]
                var response = await WebUiRepository.SetSubscriptionParametersAsync(saveRequestXml.OuterXml);

                
                //TODO  !!! Формирование и отсылка пакета в bureaualerts
                // Подготавливаем запрос для постановки на мониторинг только в случае, если просрочились старые пакеты???
                //

                XmlDocument requestXml = new XmlDocument();
                requestXml.LoadXml("<package external-intstitute-id=\"0\" package-type=\"-1\" contract-type-monitor-id=\"3\" subscriptionOperation = \"extend-alert-subscription\" />");

                // package-id
                XmlAttribute attribute = requestXml.CreateAttribute("package-id");
                //attribute.Value = Guid.NewGuid().ToString();  //Guid теперь тот же, что и в [bureauWebUI].[dbo].[te_alerts].alerts
                attribute.Value = guid.ToString();
                requestXml.DocumentElement.Attributes.Append(attribute);

                // creation-date
                attribute = requestXml.CreateAttribute("creation-date");
                attribute.Value = DateTime.Now.ToShortDateString();
                requestXml.DocumentElement.Attributes.Append(attribute);

                // external-intstitute-package-code
                attribute = requestXml.CreateAttribute("external-intstitute-package-code");
                attribute.Value = userId.ToString();
                requestXml.DocumentElement.Attributes.Append(attribute);

                // monitoring-from
                attribute = requestXml.CreateAttribute("monitoring-from");
                attribute.Value = response.DocumentElement.GetAttribute("monitoring-start");
                requestXml.DocumentElement.Attributes.Append(attribute);

                // monitoring-to
                attribute = requestXml.CreateAttribute("monitoring-to");
                attribute.Value = response.DocumentElement.GetAttribute("monitoring-end");
                requestXml.DocumentElement.Attributes.Append(attribute);

                string alerts = string.Empty;
                string thresholds = string.Empty;

                //foreach (XmlAttribute attr in parametersXml.DocumentElement.Attributes)
                foreach (XmlAttribute attr in saveParamsXml.DocumentElement.Attributes)
                {
                    if (attr.Name.StartsWith("alert") && !attr.Name.Contains("enable") && attr.Value == "on") // "enable" - отсечка параметров alert-sms-enable="on" alert-email-enable="on"
                    {
                        if (attr.Name == "alert-human-request")
                            alerts += "<alert name=\"alert-new-request\" />";
                        else
                            alerts += $"<alert name=\"{attr.Name}\" />";
                    }

                    if (attr.Name.StartsWith("human-threshold") && !string.IsNullOrEmpty(attr.Value))
                    {
                        thresholds += $"<threshold name=\"{attr.Name}\" value=\"{attr.Value}\" />";
                    }
                }

                if (!string.IsNullOrEmpty(alerts))
                    requestXml.DocumentElement.InnerXml = $"<parameters><alerts>{alerts}</alerts></parameters>";

                XmlDocument subscriberData = new XmlDocument();
                subscriberData.LoadXml("<subscriber-data consent-for-processing-personal=\"1\" />");

                // surname
                attribute = subscriberData.CreateAttribute("surname");
                //attribute.Value = parse.Split(' ')[0];
                attribute.Value = settings.HumanLastName;
                subscriberData.DocumentElement.Attributes.Append(attribute);

                // name
                attribute = subscriberData.CreateAttribute("name");
                //attribute.Value = parse.Split(' ')[1];
                attribute.Value = settings.HumanFirstName;
                subscriberData.DocumentElement.Attributes.Append(attribute);

                // patronymic
                attribute = subscriberData.CreateAttribute("patronymic");
                //attribute.Value = parse.Split(' ')[2];
                attribute.Value = settings.HumanMiddleName;
                subscriberData.DocumentElement.Attributes.Append(attribute);

                // birth-date
                attribute = subscriberData.CreateAttribute("birth-date");
                //attribute.Value = authData.SelectSingleNode("//human[@birth-date]").Attributes["birth-date"].Value;
                attribute.Value = settings.HumanBirthDate.ToString("dd.MM.yyyy");
                subscriberData.DocumentElement.Attributes.Append(attribute);
                /*
                tmp = new XmlDocument();
                tmp.LoadXml("<root />");
                tmp.DocumentElement.InnerXml = utils.transformXml((XmlDocument)context.Session["access-parameters"], dispatcher.context.Server.MapPath("~/xslt/document-options-html.xsl"), "ru");
                parse = tmp.SelectSingleNode(string.Format("root/option[@value='{0}']", parametersXml.DocumentElement.GetAttribute("document-id"))).InnerText;

                parse = parse.Replace("Паспорт гражданина РФ", "1");
                parse = parse.Replace("Свидетельство о рождении", "2");
                parse = parse.Replace("Удостоверение личности офицера", "3");
                parse = parse.Replace("Военный билет", "4");
                parse = parse.Replace("Паспорт моряка", "5");
                parse = parse.Replace("Паспорт иностранного гражданина", "6");
                parse = parse.Replace("Иностранное удостоверение личности лица без гражданства", "7");
                parse = parse.Replace("Разрешение на проживание без гражданства", "8");
                parse = parse.Replace("Вид на жительство лица без гражданства", "9");
                parse = parse.Replace("Свидетельство о признании беженца", "11");
                parse = parse.Replace("Удостоверение беженца", "12");
                parse = parse.Replace("Временное удостоверение личности гражданина", "13");
                parse = parse.Replace("Документ", " ");
                parse = parse.Replace(", выдан", "");
                */
                // document-type-id
                attribute = subscriberData.CreateAttribute("document-type-id");
                attribute.Value = "1";
                subscriberData.DocumentElement.Attributes.Append(attribute);

                // document-series
                attribute = subscriberData.CreateAttribute("document-series");
                attribute.Value = settings.DocumentSeries;
                subscriberData.DocumentElement.Attributes.Append(attribute);

                // document-number
                attribute = subscriberData.CreateAttribute("document-number");
                attribute.Value = settings.DocumentNumber;
                subscriberData.DocumentElement.Attributes.Append(attribute);

                // document-issue-date
                attribute = subscriberData.CreateAttribute("document-issue-date");
                attribute.Value = settings.DocumentDate.ToString("dd.MM.yyyy");
                subscriberData.DocumentElement.Attributes.Append(attribute);

                if (!string.IsNullOrEmpty(thresholds))
                    subscriberData.DocumentElement.InnerXml =
                        $"<parameters><thresholds>{thresholds}</thresholds></parameters>";

                requestXml.DocumentElement.InnerXml += subscriberData.OuterXml;
                //requestXml.Save ("d:\\givDebug\\xml_to_monitoring");
                

                //вызовем сервис передачи данных в bureauAlerts
                await HttpExchangeService.HttpExchangeAsyncVoid(
                    requestXml.DocumentElement.OuterXml,
                    Configuration.GetValue<string>("ExternalService:loadAlertsPacket"));
            }
            if (alertsOrder.OrderMode == "extend-alert-subscription" && currentSubscription) // продлить текущую подписку
            {
                DateTime? paid = null;
                alertsOrder.SubscriptionName = "event-informing"; //для всех видов подписок
                //проверим оплату... <service-state access="service-not-paid" />
                var access = await PaymentInfoAsync(alertsOrder.SubscriptionName, userId);
                if (access != "service-not-paid")
                {
                    paid = DateTime.Parse(access.StartsWith("paid-by-subscription")
                        ? access.Substring(21, 10)
                        : access.Substring(16, 10));
                    //Вынимаем дату из БД
                    DateTime? subcriptionEnd = null;
                    if (subscriptionDataXml.SelectSingleNode("//@status") != null)
                    {
                        if (subscriptionDataXml.SelectSingleNode("//@status").Value != "-4")
                        {
                            if (subscriptionDataXml.SelectSingleNode("//@monitoring-end") != null)
                                subcriptionEnd =
                                    DateTime.Parse(subscriptionDataXml.SelectSingleNode("//@monitoring-end").Value);
                            if (subcriptionEnd == paid)
                            {
                                ModelState.AddModelError("", "Service Not Paid");
                                return false;
                            }
                        }
                    }
                    else
                    {
                        if (subscriptionDataXml.SelectSingleNode("//@monitoring-end") != null)
                            subcriptionEnd =
                                DateTime.Parse(subscriptionDataXml.SelectSingleNode("//@monitoring-end").Value);
                        if (subcriptionEnd == paid)
                        {
                            ModelState.AddModelError("", "Service Not Paid");
                            return false;
                        }
                    }
                }
                else
                {
                    ModelState.AddModelError("", "Service Not Paid");
                    return false;
                }
                //заказ услуги
                var inputParamsXml = new XmlDocument();
                inputParamsXml.LoadXml(subscriptionDataXml.DocumentElement.InnerXml);
                //inputParamsXml.DocumentElement.SetAttribute("service", alertsOrder.SubscriptionName);
                inputParamsXml.DocumentElement.SetAttribute("service", "event-informing");
                var setParamsXml = new XmlDocument();
                setParamsXml.LoadXml($"<pack request-method=\"dispatch-alert-subscription\" mode=\"set-parameters\" natural-person-id=\"{userId}\" ></pack>");
                setParamsXml.DocumentElement.InnerXml += inputParamsXml.DocumentElement.OuterXml;

                //попытка продлить подписку
                var response = await WebUiRepository.SetSubscriptionParametersAsync(setParamsXml.OuterXml);

                //TODO  !!! Формирование и отсылка пакета в bureaualerts Здесь тоже надо??? - срочно выяснить. НАДО
                //TODO  !!! Может быть вернуть то, что возвращается в response - даты действия оповещения??? - 
                //Новая дата оповещения - в базу bureauAlerts
                var monitoringEnd = response.SelectSingleNode("//@monitoring-end");
                if (monitoringEnd != null)
                {
                    XmlDocument requestXml = new XmlDocument();
                    requestXml.LoadXml("<request />");
                    requestXml.DocumentElement.InnerXml += response.InnerXml;
                    requestXml.DocumentElement.SetAttribute("package-id", guid.ToString());

                    //вызовем сервис передачи данных в bureauAlerts
                    await HttpExchangeService.HttpExchangeAsyncVoid(
                        requestXml.DocumentElement.OuterXml,
                        Configuration.GetValue<string>("ExternalService:updateAlertsDate"));
                }
            }
            if (alertsOrder.OrderMode == "change-alert-channels") // изменить каналы оповещения
            {
                var inputParamsXml = new XmlDocument();
                inputParamsXml.LoadXml(subscriptionDataXml.DocumentElement.InnerXml);
                if (alertsOrder.NotificationMethods.Email && settings.EmailConfirmed)
                {
                    inputParamsXml.DocumentElement.SetAttribute("alert-email-enable", "on");
                }
                else if (inputParamsXml.DocumentElement.Attributes["alert-email-enable"] != null)
                {
                    inputParamsXml.DocumentElement.Attributes.Remove(inputParamsXml.DocumentElement.Attributes["alert-email-enable"]);
                }
                if (alertsOrder.NotificationMethods.Sms && settings.PhoneConfirmed)
                {
                    inputParamsXml.DocumentElement.SetAttribute("alert-sms-enable", "on");
                }
                else if (inputParamsXml.DocumentElement.Attributes["alert-sms-enable"] != null)
                {
                    inputParamsXml.DocumentElement.Attributes.Remove(inputParamsXml.DocumentElement.Attributes["alert-sms-enable"]);
                }
                var setParamsXml = new XmlDocument();
                setParamsXml.LoadXml($"<pack request-method=\"dispatch-alert-subscription\" mode=\"set-parameters\" natural-person-id=\"{userId}\" ></pack>");
                setParamsXml.DocumentElement.InnerXml += inputParamsXml.DocumentElement.OuterXml;

                await WebUiRepository.SetSubscriptionParametersAsync(setParamsXml.OuterXml);
            }
            if (alertsOrder.OrderMode == "change-alert-set") // изменить состав оповещений нужно отослать в bureauAlerts
            {
                var inputParamsXml = new XmlDocument();
                inputParamsXml.LoadXml(subscriptionDataXml.DocumentElement.InnerXml);

                if (alertsOrder.Alerts.AlertCntrClose) inputParamsXml.DocumentElement.SetAttribute("alert-cntr-close", "on");
                else
                    if (inputParamsXml.DocumentElement.Attributes["alert-cntr-close"] != null)
                    inputParamsXml.DocumentElement.Attributes.Remove(inputParamsXml.DocumentElement.Attributes["alert-cntr-close"]);

                if (alertsOrder.Alerts.AlertCntrLimit)
                {
                    inputParamsXml.DocumentElement.SetAttribute("alert-cntr-limit-inc", "on");
                    inputParamsXml.DocumentElement.SetAttribute("alert-cntr-limit-dec", "on");
                }
                else
                {
                    if (inputParamsXml.DocumentElement.Attributes["alert-cntr-limit-inc"] != null)
                        inputParamsXml.DocumentElement.Attributes.Remove(inputParamsXml.DocumentElement.Attributes["alert-cntr-limit-inc"]);
                    if (inputParamsXml.DocumentElement.Attributes["alert-cntr-limit-dec"] != null)
                        inputParamsXml.DocumentElement.Attributes.Remove(inputParamsXml.DocumentElement.Attributes["alert-cntr-limit-dec"]);
                }

                if (alertsOrder.Alerts.AlertCntrOfor) inputParamsXml.DocumentElement.SetAttribute("alert-cntr-ofor", "on");
                else
                if (inputParamsXml.DocumentElement.Attributes["alert-cntr-ofor"] != null)
                    inputParamsXml.DocumentElement.Attributes.Remove(inputParamsXml.DocumentElement.Attributes["alert-cntr-ofor"]);

                if (alertsOrder.Alerts.AlertCntrOverdueDec) inputParamsXml.DocumentElement.SetAttribute("alert-cntr-overdue-dec", "on");
                else
                if (inputParamsXml.DocumentElement.Attributes["alert-cntr-overdue-dec"] != null)
                    inputParamsXml.DocumentElement.Attributes.Remove(inputParamsXml.DocumentElement.Attributes["alert-cntr-overdue-dec"]);

                if (alertsOrder.Alerts.AlertCntrOverdueInc) inputParamsXml.DocumentElement.SetAttribute("alert-cntr-overdue-inc", "on");
                else
                if (inputParamsXml.DocumentElement.Attributes["alert-cntr-overdue-inc"] != null)
                    inputParamsXml.DocumentElement.Attributes.Remove(inputParamsXml.DocumentElement.Attributes["alert-cntr-overdue-inc"]);

                if (alertsOrder.Alerts.AlertCntrStm) inputParamsXml.DocumentElement.SetAttribute("alert-cntr-stm", "on");
                else
                if (inputParamsXml.DocumentElement.Attributes["alert-cntr-stm"] != null)
                    inputParamsXml.DocumentElement.Attributes.Remove(inputParamsXml.DocumentElement.Attributes["alert-cntr-stm"]);

                if (alertsOrder.Alerts.AlertCntrThresholdUtilAbsH) inputParamsXml.DocumentElement.SetAttribute("alert-cntr-threshold-util-abs-h", "on");
                else
                if (inputParamsXml.DocumentElement.Attributes["alert-cntr-threshold-util-abs-h"] != null)
                    inputParamsXml.DocumentElement.Attributes.Remove(inputParamsXml.DocumentElement.Attributes["alert-cntr-threshold-util-abs-h"]);

                if (alertsOrder.Alerts.AlertCntrThresholdUtilAbsL) inputParamsXml.DocumentElement.SetAttribute("alert-cntr-threshold-util-abs-l", "on");
                else
                if (inputParamsXml.DocumentElement.Attributes["alert-cntr-threshold-util-abs-l"] != null)
                    inputParamsXml.DocumentElement.Attributes.Remove(inputParamsXml.DocumentElement.Attributes["alert-cntr-threshold-util-abs-l"]);

                if (alertsOrder.Alerts.AlertHumanDocument)
                {
                    inputParamsXml.DocumentElement.SetAttribute("alert-human-coddocumentseries", "on");
                    inputParamsXml.DocumentElement.SetAttribute("alert-human-coddocumentid", "on");
                    inputParamsXml.DocumentElement.SetAttribute("alert-human-datissuedate", "on");
                }
                else
                {
                    if (inputParamsXml.DocumentElement.Attributes["alert-human-coddocumentseries"] != null)
                        inputParamsXml.DocumentElement.Attributes.Remove(inputParamsXml.DocumentElement.Attributes["alert-human-coddocumentseries"]);
                    if (inputParamsXml.DocumentElement.Attributes["alert-human-coddocumentid"] != null)
                        inputParamsXml.DocumentElement.Attributes.Remove(inputParamsXml.DocumentElement.Attributes["alert-human-coddocumentid"]);
                    if (inputParamsXml.DocumentElement.Attributes["alert-human-datissuedate"] != null)
                        inputParamsXml.DocumentElement.Attributes.Remove(inputParamsXml.DocumentElement.Attributes["alert-human-datissuedate"]);
                }

                if (alertsOrder.Alerts.AlertHumanFio)
                {
                    inputParamsXml.DocumentElement.SetAttribute("alert-human-namsurname", "on");
                    inputParamsXml.DocumentElement.SetAttribute("alert-human-namfirstname", "on");
                    inputParamsXml.DocumentElement.SetAttribute("alert-human-namsecondname", "on");
                    inputParamsXml.DocumentElement.SetAttribute("alert-human-datbirthdate", "on");
                }
                else
                {
                    if (inputParamsXml.DocumentElement.Attributes["alert-human-namsurname"] != null)
                        inputParamsXml.DocumentElement.Attributes.Remove(inputParamsXml.DocumentElement.Attributes["alert-human-namsurname"]);
                    if (inputParamsXml.DocumentElement.Attributes["alert-human-namfirstname"] != null)
                        inputParamsXml.DocumentElement.Attributes.Remove(inputParamsXml.DocumentElement.Attributes["alert-human-namfirstname"]);
                    if (inputParamsXml.DocumentElement.Attributes["alert-human-namsecondname"] != null)
                        inputParamsXml.DocumentElement.Attributes.Remove(inputParamsXml.DocumentElement.Attributes["alert-human-namsecondname"]);
                    if (inputParamsXml.DocumentElement.Attributes["alert-human-datbirthdate"] != null)
                        inputParamsXml.DocumentElement.Attributes.Remove(inputParamsXml.DocumentElement.Attributes["alert-human-datbirthdate"]);
                }

                if (alertsOrder.Alerts.AlertHumanRequest) inputParamsXml.DocumentElement.SetAttribute("alert-human-request", "on");
                else
                if (inputParamsXml.DocumentElement.Attributes["alert-human-request"] != null)
                    inputParamsXml.DocumentElement.Attributes.Remove(inputParamsXml.DocumentElement.Attributes["alert-human-request"]);

                if (alertsOrder.Alerts.AlertHumanTrafficLightChange)
                {
                    inputParamsXml.DocumentElement.SetAttribute("alert-human-TrafficLight-inc", "on");
                    inputParamsXml.DocumentElement.SetAttribute("alert-human-TrafficLight-dec", "on");
                }
                else
                {
                    if (inputParamsXml.DocumentElement.Attributes["alert-human-TrafficLight-inc"] != null)
                        inputParamsXml.DocumentElement.Attributes.Remove(inputParamsXml.DocumentElement.Attributes["alert-human-TrafficLight-inc"]);
                    if (inputParamsXml.DocumentElement.Attributes["alert-human-TrafficLight-dec"] != null)
                        inputParamsXml.DocumentElement.Attributes.Remove(inputParamsXml.DocumentElement.Attributes["alert-human-TrafficLight-dec"]);
                }

                inputParamsXml.DocumentElement.SetAttribute("human-threshold-util-abs-h", alertsOrder.Alerts.HumanTresholdUtilAbsH.ToString());
                inputParamsXml.DocumentElement.SetAttribute("human-threshold-util-abs-l", alertsOrder.Alerts.HumanTresholdUtilAbsL.ToString());

                var setParamsXml = new XmlDocument();
                setParamsXml.LoadXml($"<pack request-method=\"dispatch-alert-subscription\" mode=\"set-parameters\" natural-person-id=\"{userId}\" ></pack>");
                setParamsXml.DocumentElement.InnerXml += inputParamsXml.DocumentElement.OuterXml;
                await WebUiRepository.SetSubscriptionParametersAsync(setParamsXml.OuterXml);

                //TODO - пакет в bureauAlerts??? да да да
                XmlDocument requestXml = new XmlDocument();
                requestXml.LoadXml("<request />"); //subscriptionOperation == "change-alert-set"
                requestXml.DocumentElement.SetAttribute("package-id", guid.ToString());

                string alerts = string.Empty;
                string thresholds = string.Empty;

                //foreach (XmlAttribute attr in parametersXml.DocumentElement.Attributes)
                foreach (XmlAttribute attr in inputParamsXml.DocumentElement.Attributes)
                {
                    if (attr.Name.StartsWith("alert") && !attr.Name.Contains("enable") && attr.Value == "on") // "enable" - отсечка параметров alert-sms-enable="on" alert-email-enable="on"
                    {
                        if (attr.Name == "alert-human-request")
                            alerts += "<alert name=\"alert-new-request\" />";
                        else
                            alerts += $"<alert name=\"{attr.Name}\" />";
                    }

                    if (attr.Name.StartsWith("human-threshold") && !string.IsNullOrEmpty(attr.Value))
                    {
                        thresholds += $"<threshold name=\"{attr.Name}\" value=\"{attr.Value}\" />";
                    }
                }

                if (!string.IsNullOrEmpty(alerts))
                    requestXml.DocumentElement.InnerXml += $"<alerts>{alerts}</alerts>";
                if (!string.IsNullOrEmpty(thresholds))
                    requestXml.DocumentElement.InnerXml += $"<thresholds>{thresholds}</thresholds>";

                //вызовем сервис передачи данных в bureauAlerts
                await HttpExchangeService.HttpExchangeAsyncVoid(
                    requestXml.DocumentElement.OuterXml,
                    Configuration.GetValue<string>("ExternalService:updateAlertsSettings"));
            }

            //delete-alert-subscription Удаление услуги
            if (alertsOrder.OrderMode == "delete-alert-subscription") // удалить услугу
            {
                var deleteResponse = await WebUiRepository.DeleteAlertSubscriptionAsync(userId);
            }
            // наверное, это нужно....???  - Да. Нужно. TODO - !!! Исследовать дополнительно!!!
            await WebUiRepository.GetReportsInfo(userId);

            return true;
        }

        private async Task<string> CreditScoreForSubjectByUserAsyncVoid(Guid id, long userId, Settings settings, string serviceName, string ticketId, XElement humanData)
        {
            try
            {
                
                
                var clientId = User.GetClientId();

                //await Task.Delay(120000);
                // запрос в сервис
                /*
                var response = await ScoringService.GetScoringDataAsync(settings.HumanFirstName,
                    settings.HumanMiddleName,
                    settings.HumanLastName, settings.HumanBirthDate, settings.DocumentSeries, settings.DocumentNumber,
                    settings.DocumentDate,
                    Configuration.GetValue<string>("ExternalService:scoringService"), clientId);
                */
                var response = await ScoringService.GetScoringDataAsyncNew(humanData, Configuration.GetValue<string>("ExternalService:scoringService"), clientId);

                var req = response.SelectSingleNode("//REQUEST").OuterXml;
                var resp = response.SelectSingleNode("//scoring-process-result").OuterXml;

                var xmlResponse = response.SelectSingleNode("//scoring-process-result");

                // Запись результатов получения услуги
                XmlDocument extended = new XmlDocument();
                extended.LoadXml("<extended />");
                extended.DocumentElement.SetAttribute("servicesUsage", "");
                extended.DocumentElement.SetAttribute("Score", "");
                extended.DocumentElement.SetAttribute("ProbabilityDefault", "");
                extended.DocumentElement.SetAttribute("IR_ID_Num_Cntr", "");
                extended.DocumentElement.SetAttribute("IR_ID_NUM_REQ_6", "");
                extended.DocumentElement.SetAttribute("IR_MAX_DPD_6M", "");

                var item = (XmlElement) xmlResponse.SelectSingleNode("//ScoringData");

                if (item != null)
                {
                    if (item.GetAttribute("servicesUsage") != null)
                        extended.DocumentElement.SetAttribute("servicesUsage", item.GetAttribute("servicesUsage"));

                    if (item.GetAttribute("Score") != null)
                        extended.DocumentElement.SetAttribute("Score", item.GetAttribute("Score"));

                    if (item.GetAttribute("ProbabilityDefault") != null)
                        extended.DocumentElement.SetAttribute("ProbabilityDefault",
                            item.GetAttribute("ProbabilityDefault"));

                    item = (XmlElement) xmlResponse.SelectSingleNode("//IR_ID_Num_Cntr");
                    if (item != null)
                        extended.DocumentElement.SetAttribute("IR_ID_Num_Cntr", item.GetAttribute("v"));

                    item = (XmlElement) xmlResponse.SelectSingleNode("//IR_ID_NUM_REQ_6");
                    if (item != null)
                        extended.DocumentElement.SetAttribute("IR_ID_NUM_REQ_6", item.GetAttribute("v"));

                    item = (XmlElement) xmlResponse.SelectSingleNode("//IR_MAX_DPD_6M");
                    if (item != null)
                        extended.DocumentElement.SetAttribute("IR_MAX_DPD_6M", item.GetAttribute("v"));

                    if (xmlResponse.SelectSingleNode("//Pdf") != null)
                        extended.DocumentElement.SetAttribute("has-pdf", "true");
                }

                //throw new System.Exception();

                // Сохранение результатов работы сервиса (старые таблицы)
                //await WebUiRepository.InsertReportResponseAsync(serviceName, ticketId, req, resp, extended.OuterXml, userId);
                await WebUiService.InsertReportResponseAsync(serviceName, ticketId, req, resp, extended.OuterXml,
                    userId);

                //Получение нового (последнего) ReportId
                var reports = await WebUiService.GetReportsInfo(userId);
                var responseXml = new XmlDocument();
                responseXml.LoadXml(reports);
                var reportsForService = responseXml.SelectNodes($"/items/item[data/@service = '{serviceName}']");
                var sorted = new SortedDictionary<long, long>();
                foreach (XmlNode report in reportsForService)
                {
                    var reportXml = new XmlDocument();
                    reportXml.LoadXml(report.OuterXml);
                    var itemId = reportXml.SelectSingleNode("//item/@id").Value;
                    sorted.Add(long.Parse(itemId), long.Parse(itemId));
                }
                var newReportId = sorted.Last().Value;

                //сохранение результата (reportID) в асинхронный лог (разблокировка повторного запроса)
                await OrderAsyncSaver.SaveOrderAsync(id, newReportId);
                
                //####################
                return xmlResponse.SelectSingleNode("//Pdf")?.ToString() ?? string.Empty;



            }
            catch (Exception ex) //в случае аварии пишем в результат -1
            {
                var exception = ex.Message;
                await OrderAsyncSaver.SaveErrorAsync(id, "-1", exception.Replace("'", "\""));
                _logger.LogError(ex,$"Ошибка в \"асинхронном\" сервисе {serviceName} : {exception}");

                //###############################
                return string.Empty;
            }
        }

        /// <summary>
        /// Получение информации о сумме кредита (кредитный калькулятор)
        /// </summary>
        /// <param name="id">Первичный ключ во временной таблице</param>
        /// <param name="calcData">Объект содержащий данные для расчета</param>
        /// <param name="trafficLight">значение светофора</param>
        /// <returns>Размер кредита</returns>
        private async Task CreditCalcAsyncVoid(Guid id, CreditCalcModel calcData, string trafficLight)
        {
            try
            {
                // Запрос в сервис трафиклайт
                //var currentUser = await UsersRepository.NaturalPersons.FirstOrDefaultAsync(u => u.KeyId == userId);
                //var userSettings = new Settings(currentUser.Settings);

                //throw new System.Exception();

                //var trafficLight = await TlService.GetTrafficLightAsync(userId, userSettings);

                decimal k;
                switch (trafficLight)
                {
                    case "G":
                        k = 4m;
                        break;
                    case "Y":
                        k = 12m;
                        break;
                    case "R":
                        k = 20m;
                        break;
                    default:
                        k = 0m;
                        break;
                }
                decimal result;
                if (k != 0)
                {
                    result = calcData.IncomeAmount * calcData.CreditPeriod / k;
                }
                else result = decimal.MinusOne;
                //запись данных в БД с помощью сервиса
                await OrderAsyncSaver.SaveOrderAsync(id, result);
            }
            catch (Exception ex) //в случае аварии пишем в результат -1
            {
                var exception = ex.Message;
                await OrderAsyncSaver.SaveErrorAsync(id, "-1", exception.Replace("'", "\""));
                _logger.LogError(ex,$"Ошибка в \"асинхронном\" сервисе \"Кредитный калькулятор\" : {exception}");
            }
        }


        /// <summary>
        /// Преобразует строку в формате JSON у указанному объекту
        /// </summary>
        /// <typeparam name="T">Тип объекта</typeparam>
        /// <param name="o">Объект, содержащий JSON</param>
        /// <param name="result">Объект полученный в результате</param>
        /// <returns>Удалось ли преобразование</returns>
        private bool JsonParse<T>(object o, out T result)
        {
            try
            {
                result = JsonConvert.DeserializeObject<T>(o.ToString());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Не удалось преобразовать JSON в модель.");
                result = default(T);
                ModelState.AddModelError("object", "Can't parse JSON");
                return false;
            }

            if (!TryValidateModel(result)) return false;

            return true;
        }

        private string ToJson<T>(T value, Encoding encoding)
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

        /// <summary>
        /// Служебный метод для сводного отчета
        /// </summary>
        /// <param name="currentUser"></param>
        /// <param name="userSettings"></param>
        /// <param name="userId"></param>
        /// <param name="serviceName"></param>
        /// <returns></returns>
        private async Task<string> CreateUserAgreement(TdNaturalPersons currentUser, Settings userSettings, long userId, string serviceName)
        {
            var userAgreement = "<p class=\"header\">Нажимая на кнопку, вы соглашаетесь с приведенным ниже заявлением</p>" +
                                                   $"<p>Я, {currentUser.Caption}, дата рождения {userSettings.HumanBirthDate} г., " +
                                                   $"паспорт гражданина РФ {userSettings.DocumentSeries} {userSettings.DocumentNumber}, выдан {userSettings.DocumentDate} г.</p>" +
                                                   "<ol class=\"numbered-list-agreement\" >" +
                                                   "<li>Прошу предоставить мне Сводный отчет Бюро</li>" +
                                                   "<li>Согласен(-на) с получением услуги Сводный отчет Бюро на платной основе</li>";
            //Получение списка информационных источников
            var response = await ServicesRepository.GetPaymentInfoAsync(serviceName, userId);
            var dbResponseResult = new XmlDocument();
            dbResponseResult.LoadXml(response);
            XmlNode extendedXmlNode =
                dbResponseResult.DocumentElement.SelectSingleNode("//extended");
            var extendedXmlDocument = new XmlDocument();
            if (extendedXmlNode != null)
            {
                extendedXmlDocument.LoadXml(extendedXmlNode.OuterXml);
            }

            if (extendedXmlDocument.DocumentElement.SelectSingleNode("//service[(@name='credit-report-for-subject-from-nbch') and (@access='available')]") != null)
            {
                userAgreement += "<li>Прошу выполнить запрос в НБКИ для получения кредитного отчета для целей формирования Сводного отчета Бюро</li>";
            }

            if (extendedXmlDocument.DocumentElement.SelectSingleNode("//service[(@name='credit-report-for-subject-from-equifax') and (@access='available')]") != null)
            {
                userAgreement += "<li>Прошу выполнить запрос в Equifax для получения кредитного отчета для целей формирования Сводного отчета Бюро</li>";
            }
            userAgreement += "</ol>";
            return userAgreement;
        }
    }
}
