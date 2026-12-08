using Asp.Versioning;
﻿using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using B2C.API.V1.Models.IdentificationModels;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.Text.RegularExpressions;
using Domain.Services;
using System.Threading.Tasks;
using Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System;
using System.Linq;
using System.Xml;
using B2C.API.V1.Models;
using B2C.API.V1.Models.ErrorModels;
using Domain.Abstract;
using Microsoft.Extensions.Logging;
using Serilog.Context;

namespace B2C.API.V1.Controllers
{
    // Для избежания кеширования GET-запросов используем POST

    // TODO: В дальнейшем, возможно, потребуется загрузка документов
    [ApiController]
    [ApiVersion("1.0")]
    [Produces("application/json")]
    [Route("v1/[controller]")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "user")]
    public class IdentificationController : Controller
    {
        private const string CodePattern = "^[0-9]{6}$";

        private IConfiguration Configuration { get; }
        private IUserIdentification UserIdentification { get;}
        private IUsersRepository UsersRepository { get; }
        private IWebUiRepository WebUiRepository { get; }
        private IMessageSender MessageSender { get; }
        private ISubjectsRepository RequestData { get; }
        private IUsersService UserService { get; }
        private IHttpExchangeService HttpExchangeService { get; }

        private readonly ILogger<IdentificationController> _logger;

        #region Constructors
        /// <inheritdoc />
        // ReSharper disable once InconsistentNaming
        public IdentificationController(IConfiguration configuration, 
            IUserIdentification userIdentification, 
            IUsersRepository usersRepository, 
            IWebUiRepository webUiRepository, 
            IMessageSender messageSender, 
            ISubjectsRepository requestData,
            IUsersService userService,
            IHttpExchangeService httpExchangeService,
            ILogger<IdentificationController> logger
            )
        {
            Configuration = configuration;
            UserIdentification = userIdentification;
            UsersRepository = usersRepository;
            WebUiRepository = webUiRepository;
            MessageSender = messageSender;
            RequestData = requestData;
            UserService = userService;
            HttpExchangeService = httpExchangeService;
            _logger = logger;
        }
        #endregion

        /// <summary>
        /// Идентификация
        /// </summary>
        /// <remarks>
        /// Большинство услуг бюро доступно только идетифицированным пользователям.
        /// Идентификация выполняется для каждого пользователя однократно.
        /// Если указанный номер телефона не был недавно поддтвержден, на него будет отправлено SMS с кодом подтверждения.
        /// В этом случае, для завершения процедуры необходим вызов IdentificationConfirm.
        /// Получение ошибки 404 означает, что в бюро недостаточно данных для идентификации. Пользователь получит
        /// соответствующее уведомление в случае, когда в бюро поступят недостающие данные.
        /// </remarks>
        /// <param name="model">Данные, необходимые для идентификации</param>
        /// <response code="200">На телефон выслано SMS с кодом подтверждения</response>
        /// <response code="204">Пользователь идентифицирован</response>
        /// <response code="400">Ошибка в предоставленных данных</response>
        /// <response code="404">По предоставленным данным идентификация невозможна</response>
        [HttpPost]
        [ProducesResponseType(200)]
        [ProducesResponseType(204)]
        [ProducesResponseType(typeof(ModelStateDictionary), 400)]
        [ProducesResponseType(401)]
        [ProducesResponseType(typeof(ErrorModel), 404)]
        public async Task<IActionResult> IdentificationRequest([FromBody]IdentificationModel model)
        {
            return NotFound(new ErrorModel("404", "В данный момент сервис идентификация не доступен"));

            // ReSharper disable once HeuristicUnreachableCode
            /*
            var userId = User.GetUserId();
            if (userId == -1) return Unauthorized();

            if (!ModelState.IsValid) return BadRequest(ModelState);
            if (model.Phone.Length != 10)
            {
                ModelState.AddModelError("Phone", "The Phone is incorrect.");
                return BadRequest(ModelState);
            }
            if (model.BirthDate == DateTime.MinValue) return BadRequest(ModelState);
            if(model.DocDate == DateTime.MinValue) return BadRequest(ModelState);

            // Читаем конфигурацию текущего пользователя
            var currentUser = await UsersRepository.NaturalPersons.FirstOrDefaultAsync(u => u.KeyId == userId);
            var settings = new Settings(currentUser.Settings);

            if (currentUser.HId != null) return NoContent(); //пользователь уже идентифицирован
                                                             // var userLogin = User.Identity.Name;

            //TODO  !!! попытка заткнуть возможность идентифицироваться на номер телефона, который уже есть в БД в качестве номера телефона (столбец номер телефона должен быть уникальным)
            var user = await UsersRepository.NaturalPersons.FirstOrDefaultAsync(u => u.MobilePhoneNumber == model.Phone && u.KeyId != userId);
            if(user != null) { return NotFound(new ErrorModel("404", "Учетная запись с указанным номером телефона уже существует. Пройдите процедуру восстановления пароля для этого номера.")); }
            //Учетная запись с указанным номером телефона уже существует. Пройдите процедуру восстановления пароля для этого номера.

            //TODO - переделать вызов!!!!!
            // Запрос на поиск пользователя в бюро по введенным данным (попытка идентификации)
            var clientId = User.GetClientId();
            var response = await UserIdentification.SearchSubjectForIdentificationAsync(model.FirstName, model.MiddleName,
                model.LastName, model.BirthDate, model.DocSeria, model.DocNumber, model.DocDate, model.Phone,
                Configuration.GetValue<string>("ExternalService:identificationBySubject"), clientId, userId);

            if (response == null)
            {
                _logger.LogError(ex,$"Find user identification return NULL, FirstName:{model.FirstName}, Phone:{model.Phone}");
                return NotFound(new ErrorModel("404", "Ошибка сервера. Попробуйте повторить попытку позднее."));
            }

            if (response.DocumentElement.Attributes["status"] == null)
            {
                _logger.LogError(ex,$"Find user identification STATUS IS NULL, FirstName:{model.FirstName}, Phone:{model.Phone}, Response XML:{response.DocumentElement.OuterXml}");
                return NotFound(new ErrorModel("404", "По предоставленным данным идентификация невозможна. Обратитесь в службу поддержки."));
            }

            //TODO здесь возможны другие варианты. Проверить хранимую процедуру!!!! 
            if (response.DocumentElement.Attributes["status"].Value != "ok")
            {return NotFound(new ErrorModel("404","По предоставленным данным идентификация невозможна. Обратитесь в службу поддержки."));}

            var npSubjectInfo = response.SelectSingleNode("//NaturalPersonSubject").OuterXml;
            //смотрим поле phone-confirmed
            if (!settings.PhoneConfirmed || settings.PhoneConfirmed && (currentUser.MobilePhoneNumber != model.Phone)) //телефон не подтвержден - отсылаем SMS и выходим со статусом 200
            {
                //!!!   СОХРАНЕНИЕ ПОЛЬЗОВАТЕЛЯ В БД - пример запроса
                //await UsersRepository.SaveNaturalPersonAsync(user);
                //var confirmation = await WebUiRepository.Confirmations.FirstOrDefaultAsync(c => c.Type == 1 && c.Object == currentUser.Name);
                //if (confirmation != null) await WebUiRepository.DeleteConfirmationAsync(confirmation.KeyId);
                //Сохранение пользователя во временное хранилище для проверки кода
                var confirmation = new TeConfirmationList
                {
                    Type = 4, // identification-data
                    //Code = GetRandomString(),
                    Code = UserUtils.GetRandomString(),
                    Object = npSubjectInfo
                };

                await WebUiRepository.SaveConfirmationAsync(confirmation);

                await MessageSender.SendSmsAsync(model.Phone, $"Подтверждение аккаунта на сайте КредитИнфо: код {confirmation.Code}", currentUser.KeyId.ToString());
                //вызовем сервис немедленной отправки сообщений
                await HttpExchangeService.HttpExchangeAsyncVoid("<request />", Configuration.GetValue<string>("ExternalService:sendMessages"));

                return Ok(); //продолжение процесса в IdentificationConfirm? - нет - сначала идентификация!!!!!!
            }

            try
            {
                // Телефон подтвержден - сохраняем идентификацию
                await UsersRepository.InsertUserIdentificationAsync(npSubjectInfo, userId, 2, 3);
            }
            catch
            {
                _logger.LogError(ex,$"Идентификация закончилась аварийно. Данные пользователя: {npSubjectInfo}. UserId: {UserId}.");
            }
            //Сохранение данных пользователя в сеттинги, при определенных условиях
            var setUserResult = await SetUserData(userId, currentUser, settings);
            if(!setUserResult) return StatusCode(424);

            return NoContent(); //пользователь идентифицирован
            */
        }

        
        /// <summary>
        /// Подтверждение телефона при идентификации
        /// </summary>
        /// <remarks>
        /// Выполняется при необходимости подтверждения телефона при прохождении процедуры идентификации.
        /// </remarks>
        /// <param name="code">SMS-код подтверждения</param>
        /// <response code="204">Пользователь идентифицирован</response>
        /// <response code="400">Введен неправильный код</response>
        [HttpGet("/v1/[controller]/Confirm({code})")]
        [ProducesResponseType(204)]
        [ProducesResponseType(401)]
        [ProducesResponseType(typeof(ModelStateDictionary), 400)]
        public async Task<IActionResult> IdentificationConfirm(string code)
        {
            var userId = User.GetUserId();
            if (userId == -1) return Unauthorized();

            if (!Regex.IsMatch(code, CodePattern))
            {
                ModelState.AddModelError("Code", "Bad code");
                return BadRequest(ModelState);
            }

            var confirmation = await  WebUiRepository.Confirmations.FirstOrDefaultAsync(c => c.Type == 4 && c.Code == code);
            if (confirmation == null)
            {
                ModelState.AddModelError("Code", "Bad code"); //TODO Сообщение по русски
                return BadRequest(ModelState);
            }

            //код найден и совпал с одним из высланных - сохраняем идентификацию
            await UsersRepository.InsertUserIdentificationAsync(confirmation.Object, userId, 2, 3);

            //меняем статус телефонного номера в БД на подтвержденный
            var user = await UsersRepository.NaturalPersons.FirstOrDefaultAsync(u => u.KeyId == userId);
            if (user == null) return StatusCode(418);
            var settings = new Settings(user.Settings) { PhoneConfirmed = true };

            user.Settings = settings.InnerXml;
            await UsersRepository.SaveNaturalPersonAsync(user);

            // Удалим использованный код
            await WebUiRepository.DeleteConfirmationAsync(confirmation.KeyId);

            var setUserResult = await SetUserData(userId, user, settings);
            if (!setUserResult) return StatusCode(424);


            return NoContent();
        }


        /// <summary>
        /// Идентификация через ЕСИА - получение ссылки для перенапрвления пользователя на сайт ЕСИА
        /// </summary>
        /// <remarks>
        /// Этот метод, вместе с методами GET /v1/Identification/Esia/UserData({guid}) и POST /v1/Identification/Esia/UserData({guid})
        /// предоставляет интерфейс для идентификации пользователя через ЕСИА (Единая система идентификации и аутентификации).
        /// Алгоритм работы с ЕСИА:
        /// - Выполняется данный метод. Во входных данных  в параметре сallBackUrl указывается ссылка на страницу клиента, куда бует перенаправлен
        /// пользователь после посещения портала ЕСИА.
        /// При возврате пользователя по сallBackUrl, в конец ссылки системой может быть добавлен либо параметр "error=access_denied"  (в случае отказа пользователя предоставить персональные данные),
        /// либо параметр guid=9bd9af85-70da-4ca6-899b-c8e588096bc2  (в случае, если пользователь согласился предоставить данные).
        /// - Этот параметр необходимо указать в качестве входного в методе GET /v1/Identification/Esia/UserData({guid}) (получение данных пользователя). В случае, если данные, полученные из ЕСИА
        /// будут некорректны или аккаунт пользователя окажется неподтвержденным - вернется статус 404 и сообщение об ошибке.
        /// Сообщение об ошибке необходимо "показать" пользователю на клиентской стороне.
        /// Если данные корректны - необходимо показать их пользователю и попросить пользователя подтвердить данные.
        /// - После подтверждения данных пользователем  необходимо вызвать метод POST /v1/Identification/Esia/UserData({guid}) с тем же значением guid
        /// Этот метод сохранит идентификацию для пользователя и удалит временные данные (guid) из БД.
        /// Возможные ошибки такие же, как в методе GET /v1/Identification/Esia/UserData({guid}).
        /// </remarks>
        /// <param name="model">Данные, необходимые для идентификации</param>
        /// <response code="200">Возвращена ссылка на ЕСИА</response>
        /// <response code="400">Ошибка в предоставленных данных</response>
        /// <response code="204">Пользователь уже идентифицирован</response>
        [HttpPost("/v1/[controller]/Esia")]
        [ProducesResponseType(200)]
        [ProducesResponseType(typeof(ModelStateDictionary), 400)]
        [ProducesResponseType(401)]
        [ProducesResponseType(204)]
        public async Task<IActionResult> EsiaIdentificationRequest([FromBody] EsiaIdentificationModel model)
        {
            var userId = User.GetUserId();
            if (userId == -1) return Unauthorized();

            if (!ModelState.IsValid) return BadRequest(ModelState);

            //Проверяем - не идентифицирован ли пользователь
            var currentUser = await UsersRepository.NaturalPersons.FirstOrDefaultAsync(u => u.KeyId == userId);
            if (currentUser.HId != null) return NoContent(); //пользователь уже идентифицирован

            var esiaRequestLink = await UserIdentification.GetEsiaRequestUrl(model.CallBackUrl, Configuration.GetValue<string>("ExternalService:EsiaIdentStartRequest"));

            return Ok(new { EsiaRequestLink = esiaRequestLink});
        }
        
        
        /// <summary>
        /// Идентификация через ЕСИА - получение данных пользователя
        /// </summary>
        /// <response code="200">Возвращены данные пользователя</response>
        /// <response code="400">Ошибка в предоставленных данных</response>
        /// <response code="404">По предоставленным данным идентификация невозможна</response>
        [HttpGet("/v1/[controller]/Esia/UserData({guid})")]
        [ProducesResponseType(200)]
        [ProducesResponseType(typeof(ModelStateDictionary), 400)]
        [ProducesResponseType(401)]
        [ProducesResponseType(typeof(ErrorModel), 404)]
        public async Task<IActionResult> EsiaGetUserData(Guid guid)
        {
            using var esiaGuidContext = LogContext.PushProperty("EsiaGuid", guid);

            var userId = User.GetUserId();
            if (userId == -1) 
                return Unauthorized();

            if (!ModelState.IsValid) 
                return BadRequest(ModelState);

            var esiaUserData = await WebUiRepository.GetEsiaUserData(guid); 

            var result = esiaUserData.SelectSingleNode("//query-result/@error");
            if (result != null && result.Value == "not-found")
                return StatusCode(418);

            var error = ReadAndValidateEsiaUserData(esiaUserData, out var userDataFromEsia);
            if (error != null)
                return NotFound(error);

            return Ok(userDataFromEsia);
        }

        /// <summary>
        /// Идентификация через ЕСИА - сохранение данных пользователя и его идентификация
        /// </summary>
        /// <response code="204">Данные пользователя сохранены. Идентификация пройдена.</response>
        /// <response code="400">Ошибка в предоставленных данных</response>
        /// <response code="404">По предоставленным данным идентификация невозможна</response>
        [HttpPost("/v1/[controller]/Esia/UserData({guid})")]
        [ProducesResponseType(typeof(ModelStateDictionary), 400)]
        [ProducesResponseType(401)]
        [ProducesResponseType(typeof(ErrorModel), 404)]
        public async Task<IActionResult> EsiaSetUserData(Guid guid)
        {
            using var esiaGuidContext = LogContext.PushProperty("EsiaGuid", guid);

            var userId = User.GetUserId();
            if (userId == -1) return Unauthorized();

            if (!ModelState.IsValid) return BadRequest(ModelState);

            var clientId = User.GetClientId();

            var esiaUserData = await WebUiRepository.GetEsiaUserData(guid);

            var result = esiaUserData.SelectSingleNode("//query-result/@error");
            if (result != null)
            {
                if (result.Value == "not-found") return StatusCode(418);
            }

            var error = ReadAndValidateEsiaUserData(esiaUserData, out var userDataFromEsia);
            if (error != null)
                return NotFound(error);

            var subjectInfo = $"<NaturalPersonSubject BirthDate=\"{userDataFromEsia.BirthDate}\">" +
                          $"<Title LastName=\"{userDataFromEsia.LastName}\" FirstName=\"{userDataFromEsia.FirstName}\" MiddleName=\"{userDataFromEsia.MiddleName}\" />" +
                          $"<IdentificationDocument DocTypeID=\"1\" DocSer=\"{userDataFromEsia.DocSeria}\" DocNum=\"{userDataFromEsia.DocNumber}\" DocDate=\"{userDataFromEsia.DocDate}\" />" +
                          "</NaturalPersonSubject>";
            var message = "";
            if (clientId == 2)
                message = $"<request source-id=\"0\" update-personal-dates=\"1\" user-id=\"{userId}\" identification-result=\"OK\" event-type-id=\"5\" user-type-id=\"2\" >" +
                          subjectInfo + "</request>";
            else
                message = $"<request source-id=\"0\" update-personal-dates=\"1\" user-id=\"{userId}\" identification-result=\"OK\" event-type-id=\"5\" user-type-id=\"3\" >" +
                          subjectInfo + "</request>";
            //Сохраняем идентификацию в БД
            await UsersRepository.InsertEsiaUserIdentificationAsync(message, userId);
            // Удалаяем временные данные из БД
            await WebUiRepository.DeleteEsiaUserData(guid);            
            // Устанавливаем сеттинги
            var currentUser = await UsersRepository.NaturalPersons.FirstOrDefaultAsync(u => u.KeyId == userId);
            if (currentUser == null) return StatusCode(418);
            var settings = new Settings(currentUser.Settings);
            var setUserResult = await SetUserData(userId, currentUser, settings);
            if (!setUserResult) return StatusCode(424);

            return NoContent();
        }
        

        /*
        /// <summary>
        /// Генерирует случайную последовательность из 6 цифр
        /// </summary>
        /// <returns></returns>
        private static string GetRandomString()
        {
            var arr = new int[6];
            var rnd = new Random();
            var code = string.Empty;

            for (var i = 0; i < arr.Length; i++)
            {
                arr[i] = rnd.Next(48, 57);
                code += (char)arr[i];
            }

            return code;
        }
        */

        private ErrorModel ReadAndValidateEsiaUserData(XmlDocument esiaUserDataXml, out EsiaUserDataModel esiaUserData)
        {
            const string esiaInvalidData = "Из ЕСИА получены некорректные данные.";
            esiaUserData = null;
            try
            {
                if (!bool.TryParse(esiaUserDataXml.SelectSingleNode("//data/verified-account")?.InnerText, out var verified))
                {
                    _logger.LogWarning("Из ЕСИА получен отсутствующий или некорректный признак подтверждения аккаунта.");
                    return new ErrorModel("404", esiaInvalidData);
                }

                if (!verified)
                {
                    _logger.LogWarning("Из ЕСИА получены данные неподтверждённого аккаунта.");
                    return new ErrorModel("404", "Мы не смогли Вас идентифицировать, " +
                                                 "так как Ваш аккаунт в ЕСИА не является подтвержденным. " +
                                                 "Предлагаем воспользоваться другими методами идентификации.");
                }

                if (!DateTime.TryParse(esiaUserDataXml.SelectSingleNode("//data/birthDate")?.InnerText, out var birthDate))
                {
                    _logger.LogWarning("Из ЕСИА получена отсутствующая или некорректная дата рождения.");
                    return new ErrorModel("404",  "Из ЕСИА получена некорректная дата рождения. " +
                                                  "Проверьте данные на Госуслугах или воспользуйтесь другим способом идентификации.");
                }

                if (!DateTime.TryParse(esiaUserDataXml.SelectSingleNode("//data/doc/@issueDate")?.Value, out var docDate))
                {
                    _logger.LogWarning("Из ЕСИА получена отсутствующая или некорректная дата выдачи документа.");
                    return new ErrorModel("404", "Из ЕСИА получена некорректная дата выдачи документа. " +
                                                 "Проверьте данные на Госуслугах или воспользуйтесь другим способом идентификации.");
                }

                esiaUserData = new EsiaUserDataModel
                {
                    Verified = verified,
                    BirthDate = birthDate,
                    FirstName = esiaUserDataXml.SelectSingleNode("//data/firstName")?.InnerText,
                    LastName = esiaUserDataXml.SelectSingleNode("//data/lastName")?.InnerText,
                    MiddleName = esiaUserDataXml.SelectSingleNode("//data/middleName")?.InnerText,
                    DocSeria = esiaUserDataXml.SelectSingleNode("//data/doc/@series")?.Value,
                    DocNumber = esiaUserDataXml.SelectSingleNode("//data/doc/@number")?.Value,
                    DocDate = docDate
                };
            }
            catch(Exception ex)
            {
                _logger.LogError(ex, esiaInvalidData);
                return new ErrorModel("404", esiaInvalidData);
            }

            return null;
        }

        private async Task<bool> SetUserData(long userId, TdNaturalPersons currentUser, Settings settings)
        {
            // АВТОМАТИЧЕСКАЯ УСТАНОВКА ДАННЫХ ПОЛЬЗОВАТЕЛЯ ПО УМОЛЧАНИЮ В СЛУЧАЕ ЕДИНСТВЕННОГО ВАРИАНТА ДАННЫХ ИЛИ В СЛУЧАЕ ПОДТВЕРЖДЕНИЯ ДАННЫХ ----
            // ЧЕРЕЗ СЕРВИС ИНН (TODO инн - доделать!)
            var hid = await UsersRepository.GetHumanIdByUserIdAsync(userId);
            if (hid == null) return false;  //лишняя проверка для себя
            // Проверим, выбраны ли ФИО и документ по умолчанию
            if (string.IsNullOrEmpty(settings.HumanFirstName) || string.IsNullOrEmpty(settings.DocumentNumber))
            {// если ничего не установлено

                //Проверим - единственный ли набор документов и ФИО
                var documentList = await RequestData.GetDocumentsAsync(hid);
                var fioList = await RequestData.GetHumansAsync(hid);
                if (documentList.Count() == 1 && fioList.Count() == 1) // если единственный - устанавливаем (прописываем в сеттинги) данные по умолчанию автоматически
                {
                    var uniqueDocument = documentList.First();
                    var uniqueFio = fioList.First();
                    var newSettings = new Settings(currentUser.Settings)
                    {
                        DocumentSeries = uniqueDocument.Seria,
                        DocumentNumber = uniqueDocument.Number,
                        DocumentDate = uniqueDocument.Date,
                        HumanFirstName = uniqueFio.Name,
                        HumanMiddleName = uniqueFio.Patronymic,
                        HumanLastName = uniqueFio.Surname,
                        HumanBirthDate = uniqueFio.BirthDate
                    };
                    currentUser.Settings = newSettings.InnerXml;
                    await UsersRepository.SaveNaturalPersonAsync(currentUser);
                }//TODO Если не единственный набор - пытаемся пробить его по сервису ИНН
                else  
                {

                }
            }
            else return false; // Это "для себя". Для возможного рассогласования тестовых данных. В штатной ситуации ДО идентификации данные по умолчанию не могут быть установлены.
            return true;
        }

    }
}
