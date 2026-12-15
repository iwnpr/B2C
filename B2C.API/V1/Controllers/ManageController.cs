using Asp.Versioning;
﻿using System;
using System.Collections.Generic;
//using System.Globalization;
using System.Linq;
using System.Net.Mail;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Xml;
//using System.Xml.Linq;
//using System.Xml.Linq;
using B2C.API.Controllers.Utils;
using B2C.API.V1.Controllers.Utils;
using B2C.API.V1.Models;
using B2C.API.V1.Models.ErrorModels;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;
using B2C.API.V1.Models.ManageModels;
//using B2C.API.V1.Models.ServiceModels;
using Domain.Abstract;
//using Domain.Concrete;
using Domain.Models;
using Domain.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;


namespace B2C.API.V1.Controllers
{
    // Удаление аккаунта убрал умышленно. Если просто удалить будет много "хвостов". // Петрачук А. В. 20.04.2018

    [ApiController]
    [ApiVersion("1.0")]
    [Produces("application/json")]
    [Route("v1/[controller]")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "user")]
    public class ManageController : Controller
    {
        private const string CodePattern = "^[0-9]{6}$";
        private const string PhonePattern = "^[2-9]{1}[0-9]{9}$";

        private IUsersRepository UsersRepository { get; }
        private IWebUiRepository WebUiRepository { get; }
        private IServicesRepository ServicesRepository { get; }
        private IMessageSender MessageSender { get; }
        private ISubjectsRepository SubjectsRepository { get; }
        private ITlService TlService { get; }
        private IConfiguration Configuration { get; }
        private IHttpExchangeService HttpExchangeService { get; }

        private readonly ILogger<ManageController> _logger;

        #region Constructors

        // ReSharper disable once InconsistentNaming
        public ManageController(IUsersRepository usersRepository,
            IWebUiRepository webUiRepository,
            IMessageSender messageSender,
            ISubjectsRepository subjectsRepository,
            ITlService tlService,
            IConfiguration configuration,
            IHttpExchangeService httpExchangeService,
            IServicesRepository servicesRepository,
            ILogger<ManageController> logger)
        {
            UsersRepository = usersRepository;
            WebUiRepository = webUiRepository;
            MessageSender = messageSender;
            SubjectsRepository = subjectsRepository;
            TlService = tlService;
            Configuration = configuration;
            HttpExchangeService = httpExchangeService;
            ServicesRepository = servicesRepository;
            _logger = logger;
        }

        #endregion

        /// <summary>
        /// Информация об аккаунте
        /// </summary>
        /// <remarks>Полная информация об аккаунте</remarks>
        [HttpGet]
        [ProducesResponseType(typeof(IndexModel), 200)]
        [ProducesResponseType(401)]
        public async Task<IActionResult> Index()
        {
            var userId = User.GetUserId();
            if (userId == -1) return Unauthorized();

            TdNaturalPersons user = null;
            try
            {
                user = await UsersRepository.NaturalPersons.FirstOrDefaultAsync(u => u.KeyId == userId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,$"Ошибка при поиске пользователя {userId} :{ex.Message}");
                if (user == null) return NotFound(new ErrorModel("404", "Пользователь с указанным именем не найден"));
            }

            if (user == null) return StatusCode(418);

            var userSettings = new Settings(user.Settings);

            // До подтверждения нужен только адрес, без данных остального профиля.
            if (!ConfirmedEmailFilter.HasConfirmedEmail(user.EmailAddress, userSettings.EmailConfirmed))
            {
                return Ok(EmailState(user.EmailAddress));
            }

            var userIndexModel = (IndexModel) user;
            // Проверим, выбраны ли ФИО и документ по умолчанию (без этого Traffic-Light - никак....)
            if (!(string.IsNullOrEmpty(userSettings.HumanFirstName) ||
                  string.IsNullOrEmpty(userSettings.DocumentNumber)))
            {
                //TODO убрать!!!!!!
                if (string.IsNullOrEmpty(user.Settings))
                    _logger.LogError("User Settings is Null!!! ManageComtroller line:92");

                var humanData = await ServiceControllerUtils.CreateUserData(userSettings, SubjectsRepository, _logger,
                    user, UsersRepository);

                var clientId = User.GetClientId();
                //Асинхронный запуск светофора
                _ = TlService.UpdateDataAsync(user.KeyId, userSettings, humanData, clientId);

                userIndexModel.RefreshTime = TlService.IsExpire(userId, userSettings)
                    ? Configuration.GetValue<short>("ExternalService:trafficLightRefreshTime")
                    : (short) 0;
            }
            else
            {
                userIndexModel.RefreshTime = 0;
                userIndexModel.TrafficLight = "none";
            }

            // Проверим, выбраны ли ФИО и документ по умолчанию
            userIndexModel.NameDataChosen = !string.IsNullOrEmpty(userSettings.HumanFirstName);
            userIndexModel.DocumentDataChosen = !string.IsNullOrEmpty(userSettings.DocumentNumber);

            return Ok(userIndexModel);
        }

        /// <summary>
        /// Светофор
        /// </summary>
        /// <remarks>Позволяет получить значение светофора</remarks>
        [HttpGet("/v1/[controller]/TrafficLight")]
        [ProducesResponseType(200)]
        [ProducesResponseType(401)]
        public async Task<IActionResult> TrafficLight()
        {
            var userId = User.GetUserId();
            if (userId == -1) return Unauthorized();

            TdNaturalPersons user;

            try
            {
                user = await UsersRepository.NaturalPersons.FirstOrDefaultAsync(u => u.KeyId == userId);
                if (user == null) return StatusCode(418);
            }
            catch(Exception ex)
            {
                _logger.LogError(ex, $"Ошибка в {nameof(TrafficLight)}");
                return StatusCode(418);
            }

            //var trafficLight = await TlService.GetTrafficLightAsync(user.KeyId, new Settings(user.Settings));

            var userSettings = new Settings(user.Settings);

            short refreshTime;
            // Проверим, выбраны ли ФИО и документ по умолчанию (без этого Traffic-Light - никак....)
            if (!(string.IsNullOrEmpty(userSettings.HumanFirstName) ||
                  string.IsNullOrEmpty(userSettings.DocumentNumber)))
            {
                //TODO убрать!!!!!!
                if (string.IsNullOrEmpty(user.Settings))
                    _logger.LogError("User Settings is Null!!! ManageController 161");

                var humanData = await ServiceControllerUtils.CreateUserData(userSettings, SubjectsRepository, _logger,
                    user, UsersRepository);

                var clientId = User.GetClientId();
                //Асинхронный запуск светофора
                _ = TlService.UpdateDataAsync(user.KeyId, userSettings, humanData, clientId);

                refreshTime = TlService.IsExpire(userId, userSettings)
                    ? Configuration.GetValue<short>("ExternalService:trafficLightRefreshTime")
                    : (short) 0;
            }
            else
            {
                refreshTime = 0;
                return Ok(new {value = "none", refreshTime});
            }

            return Ok(new {value = ((IndexModel) user).TrafficLight, refreshTime});

            //return Ok(new { value = trafficLight });
        }

        /// <summary>
        /// Изменение данных аккаунта
        /// </summary>
        /// <remarks>В случае изменения номера телефона и/или email, подребуется их повторное подтверждение.</remarks>
        /// <param name="model">Новые данные</param>
        /// <response code="200">Переданные данные установлены</response>
        /// <response code="400">Телефон или e-mail не соответствуют общепринятому формату и другие ошибки во входных данных</response>
        /// <response code="409">Телефон или e-mail уже есть в БД</response>
        /// <remarks>Полная информация об аккаунте после изменения</remarks>
        [HttpPost]
        [ProducesResponseType(typeof(IndexModel), 200)]
        [ProducesResponseType(typeof(ModelStateDictionary), 400)]
        [ProducesResponseType(typeof(ErrorModel), 409)]
        [ProducesResponseType(401)]
        public async Task<IActionResult> Index([FromBody] IndexChangeModel model)
        {
            var userId = User.GetUserId();
            if (userId == -1) return Unauthorized();

            if (!ModelState.IsValid) return BadRequest(ModelState);

            var user = await UsersRepository.NaturalPersons.FirstOrDefaultAsync(u => u.KeyId == userId);
            if (user == null) return StatusCode(418);

            var settings = new Settings(user.Settings);

            // До подтверждения разрешено заполнить только адрес почты.
            if (!ConfirmedEmailFilter.HasConfirmedEmail(user.EmailAddress, settings.EmailConfirmed)
                && (model.Name != null || model.Phone != null || model.DeliveryMethod.HasValue
                    || model.Timezone.HasValue || model.Newsletters.HasValue))
            {
                return ConfirmedEmailFilter.ConfirmationRequired(user.EmailAddress);
            }

            if (!string.IsNullOrWhiteSpace(model.Name) && user.Caption != model.Name)
            {
                user.Caption = model.Name;
            }

            if (!string.IsNullOrWhiteSpace(model.Email) && user.EmailAddress != model.Email)
            {
                //проверка корректности e-mail адреса 
                var isEmail = UserUtils.IsValidEmail(model.Email);
                if (!isEmail) return BadRequest();

                //проверка почты на дубль
                var repeatedUser =
                    await UsersRepository.NaturalPersons.FirstOrDefaultAsync(u =>
                        u.EmailAddress == model.Email && u.KeyId != userId);
                if (repeatedUser != null)
                    return StatusCode(409, new ErrorModel("409", "Введенный e-mail принадлежит другому пользователю."));

                user.EmailAddress = model.Email;

                // Изменился email - нужно заново подтверждать
                settings.EmailConfirmed = false;
            }

            if (!string.IsNullOrWhiteSpace(model.Phone) && user.MobilePhoneNumber != model.Phone)
            {
                //проверка корректности номера телефона
                var isPhone = Regex.IsMatch(model.Phone, PhonePattern);
                if (!isPhone) return BadRequest();
                //проверка телефона на на дубль 
                var repeatedUser =
                    await UsersRepository.NaturalPersons.FirstOrDefaultAsync(u =>
                        u.MobilePhoneNumber == model.Phone && u.KeyId != userId);
                if (repeatedUser != null)
                    return StatusCode(409,
                        new ErrorModel("409", "Введенный номер телефона принадлежит другому пользователю."));

                user.MobilePhoneNumber = model.Phone;

                // Изменился телефон - необходимо подтверждение
                settings.PhoneConfirmed = false;
            }

            if (model.DeliveryMethod != null && settings.DeliveryMethod != model.DeliveryMethod)
            {
                settings.DeliveryMethod = (DeliveryMethodType) model.DeliveryMethod;
            }

            if (model.Timezone != null && settings.Timezone != model.Timezone)
            {
                settings.Timezone = (int) model.Timezone;
            }

            if (model.Newsletters != null && settings.Newsletters != model.Newsletters)
            {
                settings.Newsletters = (bool) model.Newsletters;
            }

            user.Settings = settings.InnerXml;

            await UsersRepository.SaveNaturalPersonAsync(user);

            // Смена адреса сразу переводит профиль обратно на шаг подтверждения.
            if (!ConfirmedEmailFilter.HasConfirmedEmail(user.EmailAddress, settings.EmailConfirmed))
            {
                return Ok(EmailState(user.EmailAddress));
            }

            return Ok((IndexModel) user);
        }

        // Существующие поля профиля, нужные веб-форме до подтверждения.
        private static object EmailState(string email)
        {
            return new { Email = email, IsEmailConfirmed = false };
        }

        /// <summary>
        /// Отправить на email пользователя письмо с кодом подтверждения
        /// </summary>
        /// <response code="204">Код подтверждения выслан на Email</response>
        /// <response code="404">У пользователя нет email</response>
        /// <response code="410">Email уже подтвержден</response>
        [HttpPost("VerificationEmail")]
        [ProducesResponseType(204)]
        [ProducesResponseType(401)]
        [ProducesResponseType(typeof(ErrorModel), 404)]
        [ProducesResponseType(typeof(ErrorModel), 410)]
        public async Task<IActionResult> SendVerificationEmail()
        {
            var userId = User.GetUserId();
            if (userId == -1) return Unauthorized();

            var user = await UsersRepository.NaturalPersons.FirstOrDefaultAsync(u => u.KeyId == userId);
            if (user == null) return StatusCode(418);

            if (string.IsNullOrWhiteSpace(user.EmailAddress))
                return NotFound(new ErrorModel("404", "У пользователя нет email"));

            var settings = new Settings(user.Settings);

            if (settings.EmailConfirmed) return StatusCode(410, new ErrorModel("410", "Email уже подтвержден"));

            // Сгенерируем код подтверждения
            var confirmation =
                await WebUiRepository.Confirmations.FirstOrDefaultAsync(c =>
                    c.Type == 3 && c.Object == user.EmailAddress);
            if (confirmation != null) await WebUiRepository.DeleteConfirmationAsync(confirmation.KeyId);

            confirmation = new TeConfirmationList
            {
                Type = 3, // email
                Code = UserUtils.GetRandomString(),
                Object = user.EmailAddress
            };

            await WebUiRepository.SaveConfirmationAsync(confirmation);

            // Отправим код клиенту
            var confirmUrl = Url.Action("VerificationEmailConfirm", "Manage",
                new {confirmation.Code},
                HttpContext.Request.Scheme, HttpContext.Request.Host.Host);

            //var message =
            //$"<p><b>Уважаемый клиент!</b></p><p>Для подтверждения адреса электронной почты вам необходимо пройти по ссылке " +
            //$"<b><a href=\"{confirmUrl}\">{confirmUrl}</a></b></p>";

            var message =
                $"<p><b>Уважаемый клиент!</b></p><p>Для подтверждения электронного адреса вам необходимо на странице сайта ввести следующий код: <b>{confirmation.Code}</b>.</p>";

            await MessageSender.SendEmailAsync(new MailAddress(user.EmailAddress), "Подтверждение электронного адреса",
                message,
                user.KeyId.ToString());

            return NoContent();
        }

        /// <summary>
        /// Отправить на телефон пользователя SMS с кодом подтверждения
        /// </summary>
        /// <response code="204">Код подтверждения выслан в SMS</response>
        /// <response code="404">У пользователя не указан номер телефона</response>
        /// <response code="410">Номер уже подтвержден</response>
        [HttpPost("VerificationSms")]
        [ProducesResponseType(204)]
        [ProducesResponseType(401)]
        [ProducesResponseType(typeof(ErrorModel), 404)]
        [ProducesResponseType(typeof(ErrorModel), 410)]
        public async Task<IActionResult> SendVerificationSms()
        {
            var userId = User.GetUserId();
            if (userId == -1) return Unauthorized();

            var user = await UsersRepository.NaturalPersons.FirstOrDefaultAsync(u => u.KeyId == userId);
            if (user == null) return StatusCode(418);

            if (string.IsNullOrWhiteSpace(user.MobilePhoneNumber))
                return NotFound(new ErrorModel("404", "У пользователя не указан номер телефона"));

            var settings = new Settings(user.Settings);

            if (settings.PhoneConfirmed) return StatusCode(410, new ErrorModel("410", "Номер уже подтвержден"));

            // Сгенерируем код подтверждения
            var confirmation =
                await WebUiRepository.Confirmations.FirstOrDefaultAsync(c =>
                    c.Type == 2 && c.Object == user.MobilePhoneNumber);
            if (confirmation != null) await WebUiRepository.DeleteConfirmationAsync(confirmation.KeyId);

            confirmation = new TeConfirmationList
            {
                Type = 2, // phone
                Code = UserUtils.GetRandomString(),
                Object = user.MobilePhoneNumber
            };

            await WebUiRepository.SaveConfirmationAsync(confirmation);

            // Отправим код клиенту
            await MessageSender.SendSmsAsync(user.MobilePhoneNumber, $"Подтверждение аккаунта на сайте КредитИнфо: код {confirmation.Code}",
                user.KeyId.ToString());

            //вызовем сервис немедленной отправки сообщений
            await HttpExchangeService.HttpExchangeAsyncVoid("<request />",
                Configuration.GetValue<string>("ExternalService:sendMessages"));

            return NoContent();
        }

        /// <summary>
        /// Подтверждение кода из email
        /// </summary>
        /// <param name="code">Код подтверждения</param>
        /// <response code="204">Email успешно подтвержден</response>
        /// <response code="400">Неверный код</response>
        /// <response code="404">Код подтверждения недействителен</response>
        [HttpGet("/v1/[controller]/VerificationEmail/Confirm({code})")]
        [ProducesResponseType(204)]
        [ProducesResponseType(401)]
        [ProducesResponseType(typeof(ModelStateDictionary), 400)]
        [ProducesResponseType(typeof(ErrorModel), 404)]
        public async Task<IActionResult> VerificationEmailConfirm(string code)
        {
            var userId = User.GetUserId();
            if (userId == -1) return Unauthorized();

            if (!Regex.IsMatch(code, CodePattern))
            {
                ModelState.AddModelError("Code", "Bad code");
                return BadRequest(ModelState);
            }

            var user = await UsersRepository.NaturalPersons.FirstOrDefaultAsync(u => u.KeyId == userId);
            if (user == null) return StatusCode(418);

            var confirmation =
                await WebUiRepository.Confirmations.FirstOrDefaultAsync(c =>
                    c.Type == 3 && c.Object == user.EmailAddress);
            if (confirmation == null)
            {
                return NotFound(new ErrorModel("404", "Неверный код или код устарел"));
            }

            // Проверим код
            if (confirmation.Code != code)
            {
                return NotFound(new ErrorModel("404", "Неверный код или код устарел"));
            }

            var settings = new Settings(user.Settings) {EmailConfirmed = true};

            user.Settings = settings.InnerXml;
            await UsersRepository.SaveNaturalPersonAsync(user);

            // Удалим использованный код
            await WebUiRepository.DeleteConfirmationAsync(confirmation.KeyId);

            return NoContent();
        }

        /// <summary>
        /// Подтверждение кода из SMS
        /// </summary>
        /// <param name="code">Код подтверждения</param>
        /// <response code="204">Номер телефона успешно подтвержден</response>
        /// <response code="400">Неверный код</response>
        /// <response code="404">Код подтверждения не действителен</response>
        [HttpGet("/v1/[controller]/VerificationSms/Confirm({code})")]
        [ProducesResponseType(204)]
        [ProducesResponseType(401)]
        [ProducesResponseType(typeof(ModelStateDictionary), 400)]
        [ProducesResponseType(typeof(ErrorModel), 404)]
        public async Task<IActionResult> VerificationSmsConfirm(string code)
        {
            var userId = User.GetUserId();
            if (userId == -1) return Unauthorized();

            if (!Regex.IsMatch(code, CodePattern))
            {
                ModelState.AddModelError("Code", "Bad code");
                return BadRequest(ModelState);
            }

            var user = await UsersRepository.NaturalPersons.FirstOrDefaultAsync(u => u.KeyId == userId);
            if (user == null) return StatusCode(418);

            var confirmation =
                await WebUiRepository.Confirmations.FirstOrDefaultAsync(c =>
                    c.Type == 2 && c.Object == user.MobilePhoneNumber);
            if (confirmation == null)
            {
                return NotFound(new ErrorModel("404", "Код подтверждения не действителен"));
            }

            // Проверим код
            if (confirmation.Code != code)
            {
                return NotFound(new ErrorModel("404", "Код подтверждения не действителен"));
            }

            var settings = new Settings(user.Settings) {PhoneConfirmed = true};

            user.Settings = settings.InnerXml;
            await UsersRepository.SaveNaturalPersonAsync(user);

            // Удалим использованный код
            await WebUiRepository.DeleteConfirmationAsync(confirmation.KeyId);

            return NoContent();
        }

        /// <summary>
        /// Изменение пароля
        /// </summary>
        /// <param name="model">Необходимо указать старый и новый пароль</param>
        [HttpPost("ChangePassword")]
        [ProducesResponseType(204)]
        [ProducesResponseType(401)]
        [ProducesResponseType(typeof(ModelStateDictionary), 400)]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordModel model)
        {
            var userId = User.GetUserId();
            if (userId == -1) return Unauthorized();

            if (!ModelState.IsValid) return BadRequest(ModelState);
            TdNaturalPersons user;
            try
            {
                user = await UsersRepository.NaturalPersons.FirstOrDefaultAsync(u => u.KeyId == userId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    $"Do not find user in database. UserId:{userId}, Exception Message:{ex.Message}, Line:447");
                return BadRequest();
            }

            if (user == null) return StatusCode(418);

            if (user.Password != model.OldPassword)
            {
                ModelState.AddModelError("OldPassword", "Incorrect password.");
                return BadRequest(ModelState);
            }

            user.Password = model.NewPassword;
            var settings = new Settings(user.Settings)
            {
                IsPasswordTemporary = false
            };
            user.Settings = settings.InnerXml;
            await UsersRepository.SaveNaturalPersonAsync(user);

            return NoContent();
        }

        /// <summary>
        /// Сброс пароля
        /// </summary>
        /// <remarks>Не требует знание старого пароля</remarks>
        /// <param name="model">Новый пароль</param>
        [HttpPost("SetPassword")]
        [ProducesResponseType(204)]
        [ProducesResponseType(401)]
        [ProducesResponseType(typeof(ModelStateDictionary), 400)]
        public async Task<IActionResult> SetPassword([FromBody] SetPasswordModel model)
        {
            var userId = User.GetUserId();
            if (userId == -1) return Unauthorized();

            if (!ModelState.IsValid) return BadRequest(ModelState);

            var user = await UsersRepository.NaturalPersons.FirstOrDefaultAsync(u => u.KeyId == userId);
            if (user == null) return StatusCode(418);

            user.Password = model.NewPassword;
            var settings = new Settings(user.Settings)
            {
                IsPasswordTemporary = false
            };
            user.Settings = settings.InnerXml;
            await UsersRepository.SaveNaturalPersonAsync(user);

            return NoContent();
        }

        /// <summary>
        /// Список перс. данных доступных для осуществления запросов
        /// </summary>
        /// <remarks>
        /// Список доступных для использования перс. данных (ФИО и ДР) для осуществления автоматических запросов.
        /// Один из них должен быть установлен в качестве используемого по умолчанию (default) вызовом Choose.
        /// </remarks>
        /// <returns>Список ФИО и ДР</returns>
        /// <response code="424">Необходима идентификация</response>
        [HttpGet("RequestNameData")]
        [ProducesResponseType(typeof(Pack<IEnumerable<RequestPeopleModel>>), 200)]
        [ProducesResponseType(401)]
        [ProducesResponseType(typeof(ErrorModel), 424)]
        public async Task<IActionResult> GetRequestNameData()
        {
            var userId = User.GetUserId();
            if (userId == -1) return Unauthorized();
            TdNaturalPersons user = null;
            try
            {
                user = await UsersRepository.NaturalPersons.FirstOrDefaultAsync(u => u.KeyId == userId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,$"Не находим пользователя в БД. KeyId:{userId}" + ex.Message);
            }

            if (user == null) return StatusCode(418);

            // Должен быть идентифицирован
            if (user.HId == null) return StatusCode(424, new ErrorModel("424", "Необходима идентификация"));

            var settings = new Settings(user.Settings);

            var result = await CommonUtils.GetHumanList(settings, SubjectsRepository, _logger, user, UsersRepository);

            return Ok(new Pack<IEnumerable<RequestPeopleModel>>(result.AsEnumerable()));
        }

        /// <summary>
        /// Установить перс. данные для использования по умолчанию
        /// </summary>
        /// <param name="id">Id набора перс. данных</param>
        /// <response code="204">Набор данных выбран</response>
        /// <response code="404">Указанный Id не найден</response>
        /// <response code="424">Необходимо пройти идентификацию</response>
        [HttpPut("/v1/[controller]/RequestNameData/Choose({id})")]
        [ProducesResponseType(204)]
        [ProducesResponseType(401)]
        [ProducesResponseType(typeof(ModelStateDictionary), 400)]
        [ProducesResponseType(typeof(ErrorModel), 404)]
        [ProducesResponseType(typeof(ErrorModel), 424)]
        public async Task<IActionResult> PutRequestNameData(string id)
        {
            var userId = User.GetUserId();
            if (userId == -1) return Unauthorized();

            if (id != null && id.Trim().Length != 32)
            {
                ModelState.AddModelError("id", "Id is bad.");
                return BadRequest(ModelState);
            }

            var user = await UsersRepository.NaturalPersons.FirstOrDefaultAsync(u => u.KeyId == userId);
            if (user == null) return StatusCode(418);

            // Должен быть идентифицирован
            if (user.HId == null) return StatusCode(424, new ErrorModel("424", "Необходимо пройти идентификацию"));

            var humanList = await SubjectsRepository.GetHumansAsync((long) user.HId);
            var dataSet = humanList.FirstOrDefault(h => h.Id == id);
            if (dataSet == null) return NotFound(new ErrorModel("404", "Указанный Id не найден"));

            user.Name = dataSet.Name;
            user.Patronymic = dataSet.Patronymic;
            user.Surname = dataSet.Surname;

            var settings = new Settings(user.Settings)
            {
                HumanFirstName = dataSet.Name,
                HumanMiddleName = dataSet.Patronymic,
                HumanLastName = dataSet.Surname,
                HumanBirthDate = dataSet.BirthDate,
                //Сбрасываем кэш светофора
                //TrafficLight = "none",
                //TrafficLightTimestamp = DateTime.MinValue
            };

            //Сохраняем новые данные пользователя
            user.Settings = settings.InnerXml;
            await UsersRepository.SaveNaturalPersonAsync(user);
            //сбрасываем второй кэш светофора (в БД)
            //await WebUiRepository.ClearTrafficLightData(userId);

            return NoContent();
        }

        /// <summary>
        /// Список документов доступных для осуществления запросов
        /// </summary>
        /// <remarks>
        /// Список документов доступных для осуществления автоматических запросов.
        /// Один должен быть установлен в качестве используемого по умолчанию (default) вызовом Choose.
        /// </remarks>
        /// <returns>Список известных документов пользователя</returns>
        /// <response code="424">Необходима идентификация</response>
        [HttpGet("RequestDocumentData")]
        [ProducesResponseType(typeof(Pack<IEnumerable<RequestDocumentModel>>), 200)]
        [ProducesResponseType(401)]
        [ProducesResponseType(typeof(ErrorModel), 424)]
        public async Task<IActionResult> GetRequestDocumentData()
        {
            var userId = User.GetUserId();
            if (userId == -1) return Unauthorized();

            var user = await UsersRepository.NaturalPersons.FirstOrDefaultAsync(u => u.KeyId == userId);
            if (user == null) return StatusCode(418);

            // Должен быть идентифицирован
            if (user.HId == null) return StatusCode(424, new ErrorModel("424", "Необходима идентификация"));

            var settings = new Settings(user.Settings);
            var documents = await CommonUtils.GetHumanDocuments(settings, SubjectsRepository, _logger, user, UsersRepository);

            // Две записи одного паспорта могут иметь разные коды типа, но в ЛК нужен один вариант выбора.
            var uniqueDocuments = documents
                .GroupBy(document => (document.Seria, document.Number, IssueDate: document.Date.Date))
                .Select(group => RequestDocumentSelection.SelectPreferredDocument(
                    group, document => document.TypeCode, document => document.Default));

            return Ok(new Pack<IEnumerable<RequestDocumentModel>>(uniqueDocuments));
        }

        /// <summary>
        /// Установить документ для использования по умолчанию
        /// </summary>
        /// <param name="id">Id документа</param>
        /// <returns>No content</returns>
        /// <response code="204">Документ выбран</response>
        /// <response code="404">Указанный Id не найден</response>
        /// <response code="424">Необходима идентификация</response>
        [HttpPut("/v1/[controller]/RequestDocumentData/Choose({id})")]
        [ProducesResponseType(204)]
        [ProducesResponseType(401)]
        [ProducesResponseType(typeof(ModelStateDictionary), 400)]
        [ProducesResponseType(typeof(ErrorModel), 424)]
        [ProducesResponseType(typeof(ErrorModel), 404)]
        public async Task<IActionResult> PutRequestDocumentData(string id)
        {
            var userId = User.GetUserId();
            if (userId == -1) return Unauthorized();

            if (id != null && id.Trim().Length != 32)
            {
                ModelState.AddModelError("id", "Id is bad.");
                return BadRequest(ModelState);
            }

            var user = await UsersRepository.NaturalPersons.FirstOrDefaultAsync(u => u.KeyId == userId);
            if (user == null) return StatusCode(418);

            // Должен быть идентифицирован
            if (user.HId == null) return StatusCode(424, new ErrorModel("424", "Необходима идентификация"));

            var documentList = await SubjectsRepository.GetDocumentsAsync((long) user.HId);
            var dataSet = documentList.FirstOrDefault(h => h.Id == id);
            if (dataSet == null) return NotFound(new ErrorModel("404", "Указанный Id не найден"));

            var settings = new Settings(user.Settings)
            {
                DocumentSeries = dataSet.Seria,
                DocumentNumber = dataSet.Number,
                DocumentDate = dataSet.Date,
                //Сбрасываем кэш светофора.
                //TrafficLight = "none",
                //TrafficLightTimestamp = DateTime.MinValue
            };

            user.Settings = settings.InnerXml;
            await UsersRepository.SaveNaturalPersonAsync(user);
            //сбрасываем второй кэш светофора (в БД)
            //await WebUiRepository.ClearTrafficLightData(userId);

            return NoContent();
        }

        /// <summary>
        /// Список платежей пользователя
        /// </summary>
        /// <returns>Список платежей</returns>
        /// <response code="424">Необходима идентификация</response>
        [HttpGet("GetPayments")]
        [ProducesResponseType(typeof(Pack<IEnumerable<PaymentsModel>>), 200)]
        [ProducesResponseType(401)]
        [ProducesResponseType(typeof(ErrorModel), 424)]
        public async Task<IActionResult> GetPaymentsData()
        {
            var userId = User.GetUserId();
            if (userId == -1) return Unauthorized();
            var user = await UsersRepository.NaturalPersons.FirstOrDefaultAsync(u => u.KeyId == userId);
            if (user == null) return StatusCode(418);
            // Должен быть идентифицирован
            if (user.HId == null) 
                return StatusCode(424, new ErrorModel("424", "Необходима идентификация"));

            var result = new List<PaymentsModel>();

            var resultXml = await ServicesRepository.GetUserPaymentsInfo(userId);

            var paymentNodes = resultXml?.SelectNodes("//payment");
            if (paymentNodes != null && paymentNodes.Count != 0)
            {
                foreach (XmlNode paymentNodeS in paymentNodes)
                {
                    var paymentNode = new XmlDocument();
                    paymentNode.LoadXml(paymentNodeS.OuterXml);

                    var paymentAmountNode = paymentNode.SelectSingleNode("/payment/details/@paid-amount");


                    if (paymentAmountNode == null
                    ) //Если нет цены - значит это фиктивный платеж и он нам в списке не нужен совсем
                        continue;
                    var paymentAmount = paymentNode.SelectSingleNode("/payment/details/@paid-amount").Value;

                    var payment = new PaymentsModel();
                    var paid = paymentNode.SelectSingleNode("/payment/details/@paid-string").Value;
                    payment.PayDateTime = DateTime.Parse(paid);
                    var paymentDescription = paymentNode.SelectSingleNode("/payment/details/@service").Value;
                    //TODO - делаем некрасиво, т. к. готового кода нет - нужно переделать - добавить теги с доп. описанием???
                    switch (paymentDescription)
                    {
                        case "credit-report-for-subject":
                            payment.PaimentDescription = "Единоразовый кредитный отчет";
                            break;
                        case "bureau-report-for-subject":
                            payment.PaimentDescription = "Сводный отчёт бюро";
                            break;
                        case "credit-score-for-subject":
                            payment.PaimentDescription = "Кредитный скоринг";
                            break;
                        case "ccch-request":
                            payment.PaimentDescription = "Запрос в ЦККИ";
                            break;
                        case "event-informing":
                            payment.PaimentDescription = "Подписка на оповещения";
                            break;
                        case "subscription-type-0001":
                            payment.PaimentDescription =
                                "Годовая подписка на кредитный отчет(через отделение ЗАО «Банк Русский Стандарт»)";
                            break;
                        case "subscription-type-0101":
                            payment.PaimentDescription = "Подписка на оповещения - один год";
                            break;
                        case "subscription-type-0102":
                            payment.PaimentDescription = "Подписка на оповещения - полгода";
                            break;
                        case "subscription-type-0103":
                            payment.PaimentDescription = "Подписка на оповещения - три месяца";
                            break;
                        case "subscription-type-0104":
                            payment.PaimentDescription = "Подписка на оповещения - один месяц";
                            break;
                        case "subscription-type-0105":
                            payment.PaimentDescription = "Подписка на оповещения - бесплатно";
                            break;
                        case "subscription-type-0106-prom":
                            payment.PaimentDescription = "Акция";
                            break;
                        case "subscription-type-0002-prom":
                            payment.PaimentDescription = "Акция";
                            break;
                        case "subscription-type-0201-prom":
                            payment.PaimentDescription = "Акция";
                            break;
                        default:
                            payment.PaimentDescription = "Неизвестный платеж";
                            break;
                    }

                    /*
                        var paymentAmountNode = paymentNode.SelectSingleNode("/payment/details/@paid-amount");
                        var paymentAmount = "0";
                        if(paymentAmountNode != null)
                            paymentAmount = paymentNode.SelectSingleNode("/payment/details/@paid-amount").Value;
                        */
                    var decimalSeparator = (0.1F).ToString().Substring(1, 1);
                    payment.PaySum = (int) decimal.Parse(paymentAmount.Replace(".", decimalSeparator));
                    result.Add(payment);
                }
            }

            return Ok(new Pack<IEnumerable<PaymentsModel>>(result.AsEnumerable()));
        }


        /// <summary>
        /// Список отчетов, полученных через агентов. 
        /// </summary>
        /// <returns>Список отчетов</returns>
        /// <response code="424">Необходима идентификация</response>
        //"/v1/Service({id})/Reports"
        [HttpGet("AgentsReports")]
        [ProducesResponseType(typeof(Pack<IEnumerable<AgentReportsModel>>), 200)]
        [ProducesResponseType(401)]
        [ProducesResponseType(typeof(ErrorModel), 424)]
        public async Task<IActionResult> AgentsReportsList()
        {
            var userId = User.GetUserId();
            if (userId == -1) return Unauthorized();
            var user = await UsersRepository.NaturalPersons.FirstOrDefaultAsync(u => u.KeyId == userId);
            if (user == null) return StatusCode(418);
            // Должен быть идентифицирован
            if (user.HId == null) return StatusCode(424, new ErrorModel("424", "Необходима идентификация"));

            var result = new List<AgentReportsModel>();

            //Получваем список возможных ID пользователей по hid пользователя
            var usersPerHid = await UsersRepository.NaturalPersons.Where(u => u.HId == user.HId).ToListAsync();


            /*
            var reportsRequest = XDocument.Parse("<request />");
            foreach (var userIdPerHid in usersPerHid)
            {
                reportsRequest.Root?.Add(new XElement("id", userIdPerHid.KeyId));
            }
            */

            var reportsRequest = new XmlDocument();
            reportsRequest.LoadXml("<request />");

            foreach (var userIdPerHid in usersPerHid)
            {
                var elem = reportsRequest.CreateElement("id");
                elem.InnerText = userIdPerHid.KeyId.ToString();
                reportsRequest.DocumentElement?.AppendChild(elem);
            }


            var agentsReports = await WebUiRepository.GetUsersForHid(reportsRequest);
            var responseNodes =
                agentsReports.SelectNodes("/items/item[data/@service = 'credit-report-for-subject-by-agent']");

            //var uu = usersPerHid;

            //var reportsAll = await WebUiRepository.GetReportsInfo(userId);

            //if (reportsAll == null) return Ok(new Pack<IEnumerable<AgentReportsModel>>(result.AsEnumerable()));
            //var responseXmlAll = new XmlDocument();
            //responseXmlAll.LoadXml(reportsAll);
            //var responseNodes =
            //    responseXmlAll.SelectNodes("/items/item[data/@service = 'credit-report-for-subject-by-agent']");

            if (responseNodes.Count == 0) return Ok(new Pack<IEnumerable<AgentReportsModel>>(result.AsEnumerable()));
            foreach (XmlNode node in responseNodes)
            {
                var agentReport = new AgentReportsModel();
                var nodeXml = new XmlDocument();
                nodeXml.LoadXml(node.OuterXml);

                agentReport.ReportDate = DateTime.Parse(nodeXml.SelectSingleNode("//item/@cd").Value);
                agentReport.ReportId = long.Parse(nodeXml.DocumentElement.SelectSingleNode("//item/@id").Value);

                agentReport.AgentName = nodeXml.DocumentElement.SelectSingleNode("//item/data/@operatorCaption").Value;

                var reports = new List<AgentReportModel>();
                var actions = nodeXml.SelectNodes("//item/data/extended/action");
                foreach (XmlNode action in actions)
                {
                    var report = new AgentReportModel();
                    var actionXml = new XmlDocument();
                    actionXml.LoadXml(action.OuterXml);
                    var typeId = actionXml.SelectSingleNode("//action/@typeId").Value;
                    if (typeId == "0")
                    {
                        report.Id = 0;
                        report.Description = "отчет БКИ КредитИнфо в формате PDF";
                        reports.Add(report);
                        continue;
                    }

                    if (typeId == "1")
                    {
                        report.Id = 1;
                        report.Description = "отчет НБКИ в формате PDF";
                        reports.Add(report);
                        continue;
                    }

                    if (typeId == "2")
                    {
                        report.Id = 2;
                        report.Description = "отчет Эквифакс в формате PDF";
                        reports.Add(report);
                    }
                }

                agentReport.Reports = reports.ToArray();
                result.Add(agentReport);
            }


            return Ok(new Pack<IEnumerable<AgentReportsModel>>(result.AsEnumerable()));
        }

        /*
         <items mode="refresh-all" user-id="7105" application-id="10">
            <item id="200000001" mode="add" cd="11.11.2014 10:35:46" ud="11.11.2014 10:35:46">
                <data service="credit-report-for-subject-by-agent" operatorId="1" operatorCaption="АО «БАНК РУССКИЙ СТАНДАРТ»">
                    <extended>
                        <action completed="true" type="credit-report-for-subject-by-user" typeId="0" />
                    </extended>
                </data>
            </item>
            <item id="200000067" mode="add" cd="01.02.2019 09:38:22" ud="01.02.2019 09:38:22">
                <data service="credit-report-for-subject-by-agent" operatorId="1" operatorCaption="АО «БАНК РУССКИЙ СТАНДАРТ»">
                    <extended>
                        <action completed="true" type="credit-report-for-subject-from-equifax-by-user" typeId="2" />
                        <action completed="true" type="credit-report-for-subject-from-nbch-by-user" typeId="1" />
                        <action completed="true" type="credit-report-for-subject-by-user" typeId="0" />
                    </extended>
                </data>
            </item>
         </items>

<items>
  <item id="200000001" cd="2014-11-11T10:35:46.613">
    <data service="credit-report-for-subject-by-agent" operatorId="1" operatorCaption="АО «БАНК РУССКИЙ СТАНДАРТ»">
      <extended>
        <action completed="true" type="credit-report-for-subject-by-user" typeId="0" />
      </extended>
    </data>
  </item>
  <item id="200000067" cd="2019-02-01T09:38:22.830">
    <data service="credit-report-for-subject-by-agent" operatorId="1" operatorCaption="АО «БАНК РУССКИЙ СТАНДАРТ»">
      <extended>
        <action completed="true" type="credit-report-for-subject-from-equifax-by-user" typeId="2" />
        <action completed="true" type="credit-report-for-subject-from-nbch-by-user" typeId="1" />
        <action completed="true" type="credit-report-for-subject-by-user" typeId="0" />
      </extended>
    </data>
  </item>
</items>


         */

        /// <summary>
        /// Команда для получения (скачивания) отчетов в формате PDF
        /// </summary>
        /// <param name="id">Идентификатор отчета</param>
        /// <param name="typeId">Идентификатор типа отчета</param>
        /// <returns>Ранее созданный отчет</returns>
        /// <response code="200">запрошенный отчет</response>
        /// <response code="404">Услуга с указанным ID недоступна</response>
        /// <response code="400">Ошибки в параметрах запроса</response>
        [HttpGet("/v1/AgentsReport({id})/Types({typeId})/$value")]
        [ProducesResponseType(404)]
        [ProducesResponseType(401)]
        //public async Task<IActionResult> History(short id, long reportId, ReportFormatType reportFormat)
        //<request id="200000067" user-id="7105" access-level="1" typeId="1" />
        public async Task<IActionResult> AgentsReport(long id, short typeId)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var userId = User.GetUserId();
            if (userId == -1) return Unauthorized();

            var user = await UsersRepository.NaturalPersons.FirstOrDefaultAsync(u => u.KeyId == userId);
            var usersPerHid = await UsersRepository.NaturalPersons.Where(u => u.HId == user.HId).ToListAsync();

            string result = null;

            foreach (var currentUser in usersPerHid)
            {
                //Получаем первый "непустой" отчет
                result = await WebUiRepository.GetAgentReportData(currentUser.KeyId, id, typeId);
                if (!string.IsNullOrEmpty(result)) break;
            }

            if (string.IsNullOrEmpty(result)) return NotFound();

            var xmlDoc = new XmlDocument();
            xmlDoc.LoadXml(result);
            var file = xmlDoc.SelectSingleNode("//Pdf");
            var data = Convert.FromBase64String(file != null
                ? file.InnerText
                : xmlDoc.SelectSingleNode("//pdf").InnerText);
            return File(data, "application/pdf", "agent_report.pdf");
        }
    }
}
