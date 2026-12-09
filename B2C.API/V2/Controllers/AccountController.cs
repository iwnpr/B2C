using Asp.Versioning;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Net.Mail;
using System.Security.Claims;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Xml;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using B2C.API.V2.Models.AccountModels;
using Domain.Abstract;
using Domain.Models;
using Domain.Services;
using B2C.API.V2.Models.ErrorModels;
using Microsoft.Extensions.Logging;

namespace B2C.API.V2.Controllers
{
    // Контроллер реализующий аутентификацию пользователей.
    // Обеспечивает регистрацию, вход и восстановление учетных данных.

    // TODO: Также обсуждался матчинг аккаунтов. Вызов хендлера на отправку, сразу после добавления

    /// <inheritdoc />

    [ApiController]
    [ApiVersion("2.0")]
    [Produces("application/json")]
    [Route("v{version:apiVersion}/[controller]")]
    [AllowAnonymous]
    public class AccountController : ControllerBase
    {
        private const string PhonePattern = "^[2-9]{1}[0-9]{9}$";
        private const string CodePattern = "^[0-9]{6}$";

        private IConfiguration Configuration { get; }
        private IUsersRepository UsersRepository { get; }
        // ReSharper disable once InconsistentNaming
        private IWebUiRepository WebUIRepository { get; }
        private IMessageSender MessageSender { get; }
        private IHttpExchangeService HttpExchangeService { get; }

        private ISubjectsRepository SubjectsRepository { get; }

        private readonly ILogger<AccountController> Logger;

        #region Constructors
        /// <inheritdoc />
        // ReSharper disable once InconsistentNaming
        public AccountController(
            IConfiguration configuration, 
            IUsersRepository usersRepository, 
            IWebUiRepository webUIRepository, 
            IMessageSender messageSender, 
            ISubjectsRepository subjectsRepository, 
            IHttpExchangeService httpExchangeService, 
            ILogger<AccountController> logger)
        {
            Configuration = configuration;
            UsersRepository = usersRepository;
            WebUIRepository = webUIRepository;
            MessageSender = messageSender;
            SubjectsRepository = subjectsRepository;
            HttpExchangeService = httpExchangeService;
            Logger = logger;
        }
        #endregion

        /// <summary>
        /// Регистрация
        /// </summary>
        /// <remarks>
        /// Регистрация в системе осуществляется с использованием email или телефона (10 цифр) в качестве имени пользователя.
        /// Пароль не может быть пустым и должен отвечать минимальным требованиям сложности.
        /// В случае успеха, на email или телефон будет выслан код подтверждения. Для завершения регистрации необходим вызов Register/Confirm с указанным кодом.
        /// Не подтвержденные аккаунты будут удалены через 24 часа.
        /// </remarks>
        /// <param name="model">Имя пользователя и пароль</param>
        /// <response code="204">Код подтверждения выслан</response>
        /// <response code="409">Пользователь с таким email или номером телефона уже зарегистрирован. Пройдите процедуру восстановления пароля</response>
        [HttpPost("Register")]
        [ProducesResponseType(204)]
        [ProducesResponseType(typeof(ModelStateDictionary), 400)]
        [ProducesResponseType(typeof(ErrorModel), 409)]
        public async Task<IActionResult> Register([FromBody]RegisterModel model)
        {
            Logger.LogInformation($"Start processing request: {Request.Path} ");

            if (!ModelState.IsValid) return BadRequest(ModelState);

            var isEmail = UserUtils.IsValidEmail(model.Username);
            var isPhone = Regex.IsMatch(model.Username, PhonePattern);

            if (!isEmail && !isPhone)
            {
                ModelState.AddModelError("Username", "The username is incorrect.");
                return BadRequest(ModelState);
            }

            var user = await UsersRepository.NaturalPersons.FirstOrDefaultAsync(u => u.Login == model.Username);
            if (user == null && isEmail)
                user = await UsersRepository.NaturalPersons.FirstOrDefaultAsync(u => u.EmailAddress == model.Username);
            if (user == null && isPhone)
                user = await UsersRepository.NaturalPersons.FirstOrDefaultAsync(u => u.MobilePhoneNumber == model.Username);

            if (user != null) return StatusCode(409, new ErrorModel("409", "Пользователь с таким email или номером телефона уже зарегистрирован. Пройдите процедуру восстановления пароля"));

            user = new TdNaturalPersons
            {
                Login = model.Username,
                Password = model.Password,
                AccessLevel = 1,
                Settings = new Settings().InnerXml
            };
            if (isEmail) user.EmailAddress = model.Username;
            if (isPhone) user.MobilePhoneNumber = model.Username;

            await UsersRepository.SaveNaturalPersonAsync(user);

            var confirmation = await WebUIRepository.Confirmations.FirstOrDefaultAsync(c => c.Type == 1 && c.Object == model.Username);
            if (confirmation != null) await WebUIRepository.DeleteConfirmationAsync(confirmation.KeyId);

            confirmation = new TeConfirmationList
            {
                Type = 1, // username
                Code = UserUtils.GetRandomString(),
                Object = model.Username
            };

            await WebUIRepository.SaveConfirmationAsync(confirmation);

            // Отправим код клиенту
            if (isEmail)
            {
                var confirmUrl = Url.Action("LoginWithRecoveryCode", "Account", new {username = model.Username, confirmation.Code},
                    HttpContext.Request.Scheme, HttpContext.Request.Host.Host);

                //var message = $"<p><b>Уважаемый клиент!</b></p><p>Для завершения регистрации вам необходимо ввести код <b>{confirmation.Code}</b> или пройти по ссылке " +
                //$"<b><a href=\"{confirmUrl}\">{confirmUrl}</a></b></p>";

                var message = $"<p><b>Уважаемый клиент!</b></p><p>Для завершения регистрации вам необходимо на странице сайта ввести следующий код: <b>{confirmation.Code}</b>.</p>";
                
                await MessageSender.SendEmailAsync(new MailAddress(model.Username), "Завершение регистрации", message, user.KeyId.ToString());
            }

            if (isPhone)
            {
                await MessageSender.SendSmsAsync(model.Username, $"Подтверждение аккаунта на сайте КредитИнфо: код {confirmation.Code}", user.KeyId.ToString());
                //вызовем сервис немедленной отправки сообщений
                await HttpExchangeService.HttpExchangeAsyncVoid("<request />", Configuration.GetValue<string>("ExternalService:sendMessages"));
            }

            return NoContent();
        }

        /// <summary>
        /// Подтверждение регистрации
        /// </summary>
        /// <remarks>
        /// Для подтверждения регистрации требуется код подтверждения {code}.
        /// Число попыток ввода кода для каждого {username} ограничено (3).
        /// </remarks>
        /// <param name="username">Имя пользователя</param>
        /// <param name="code">Код подтверждения</param>
        /// <response code="204">Регистрация успешно завершена</response>
        /// <response code="400">Неверный ввод</response>
        /// <response code="404">Пользователь с указанным именем не найден</response>
        /// <response code="410">Неверный код, код устарел, неверный формат кода подтверждения</response>
        [HttpGet("/v{version:apiVersion}/[controller]/Register('{username}')/Confirm({code})")]
        [ProducesResponseType(204)]
        [ProducesResponseType(typeof(ModelStateDictionary), 400)]
        [ProducesResponseType(typeof(ErrorModel), 404)]
        [ProducesResponseType(typeof(ErrorModel), 410)]
        public async Task<IActionResult> LoginWithRecoveryCode(string username, string code)
        {
            if (string.IsNullOrWhiteSpace(username))
                ModelState.AddModelError("Username", "The username is empty.");

            if (!Regex.IsMatch(code, CodePattern))
                //ModelState.AddModelError("Code", "Bad code");
                return StatusCode(410, new ErrorModel("410", "Неверный формат кода подтверждения"));

            if (!ModelState.IsValid) return BadRequest(ModelState);

            var isEmail = UserUtils.IsValidEmail(username);
            var isPhone = Regex.IsMatch(username, PhonePattern);

            if (!isEmail && !isPhone)
                ModelState.AddModelError("Username", "The username is incorrect.");

            if (!ModelState.IsValid) return BadRequest(ModelState);

            TdNaturalPersons user = null;
            try
            {
                user = await UsersRepository.NaturalPersons.FirstOrDefaultAsync(u => u.Login == username);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex,$"Ошибка при поиске пользователя {username} :{ex.Message}");
                if (user == null) return NotFound(new ErrorModel("404", "Пользователь с указанным именем не найден"));
            }

            if (user == null) return NotFound(new ErrorModel("404", "Пользователь с указанным именем не найден"));

            var confirmation = await WebUIRepository.Confirmations.FirstOrDefaultAsync(c => c.Type == 1 && c.Object == username);
            if (confirmation == null)
            {
                return StatusCode(410, new ErrorModel("410", "Неверный код или код устарел"));
            }

            var blockAccount = false;
            var confirmed = confirmation.Code == code;

            var error = new ErrorModel();

            if (!confirmed)
            {
                confirmation.Count++;
                if (confirmation.Count < 4)
                {
                    await WebUIRepository.SaveConfirmationAsync(confirmation);
                }
                else
                {
                    blockAccount = true;
                    await WebUIRepository.DeleteConfirmationAsync(confirmation.KeyId);
                    //error.Error.Details.Add(new ErrorDetailModel { Code = "403", Message = "Пользователь заблокирован", Target = "Username" });
                    
                    error.Error.Details = new List<ErrorDetailModel>
                    {
                        new ErrorDetailModel {Code = "403", Message = "Пользователь заблокирован", Target = "Username"}
                    };
                    
                }

                error.Error.Code = "410";
                error.Error.Message = "Неверный код или код устарел";
                error.Error.Target = "Code";
            }

            if (blockAccount) user.AccessLevel = -1;

            var settings = new Settings(user.Settings)
            {
                AccountConfirmed = confirmed,
                EmailConfirmed = confirmed && isEmail,
                PhoneConfirmed = confirmed && isPhone
            };

            if (confirmed) settings.DeliveryMethod = isEmail ? DeliveryMethodType.Email : DeliveryMethodType.Phone;
            
            user.Settings = settings.InnerXml;
            await UsersRepository.SaveNaturalPersonAsync(user);

            if (!string.IsNullOrWhiteSpace(error.Error.Code)) return StatusCode(410, error);

            // Если подтверждение успешно - удалим использованный код
            if (confirmed) await WebUIRepository.DeleteConfirmationAsync(confirmation.KeyId);

            return NoContent();
        }

        /// <summary>
        /// Вход
        /// </summary>
        /// <remarks>Проверяет учетные данные пользователя и возвращает токен в случае успеха</remarks>
        /// <param name="model">Имя пользователя и пароль</param>
        /// <returns>Токен для аутентификации запросов</returns>
        /// <response code="400">Ошибка в имени пользователя или пароле</response>
        /// <response code="403">Аккаунт заблокирован или электронная почта не подтверждена</response>
        /// <response code="404">Указаны неправильные имя пользователя и (или) пароль</response>
        /// <response code="424">Аккаунт не подтвержден</response>
        [HttpPost("Login")]
        [ProducesResponseType(typeof(TokenModel), 200)]
        [ProducesResponseType(typeof(ModelStateDictionary), 400)]
        [ProducesResponseType(typeof(ErrorModel), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ErrorModel), 404)]
        [ProducesResponseType(typeof(ErrorModel), 424)]
        public async Task<IActionResult> Login([FromBody]LoginModel model)
        {
            Logger.LogInformation($"Start processing request: {Request.Path} ");

            if (!ModelState.IsValid) return BadRequest(ModelState);

            if (string.IsNullOrWhiteSpace(model.Username) || string.IsNullOrWhiteSpace(model.Password))
                return BadRequest(ModelState);
            TdNaturalPersons user = null;
            try
            {
                user = await UsersRepository.NaturalPersons.FirstOrDefaultAsync(u =>
                    (u.Login == model.Username || u.EmailAddress == model.Username ||
                     u.MobilePhoneNumber == model.Username)
                    && u.Password == model.Password);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex,$"Find user process exception message:{ex.Message}, Login:{model.Username}");
                return NotFound(new ErrorModel("404", "Ошибка сервера. Попробуйте повторить попытку позднее."));
            }

            Settings settings = null;
            // Если пользователя не найдено по старому паролю - проверяем возможный временный (восстанавливаем пароль)
            if (user == null)
            {
                var userWithoutPassword = await UsersRepository.NaturalPersons.FirstOrDefaultAsync(u =>
                    (u.Login == model.Username || u.EmailAddress == model.Username || u.MobilePhoneNumber == model.Username));
                if(userWithoutPassword == null)
                    return NotFound(new ErrorModel("404", "Указаны неправильные имя пользователя и (или) пароль"));
                var tempSettings = new Settings();
                try
                {
                    tempSettings = new Settings(userWithoutPassword.Settings);
                }
                catch (Exception ex)
                {
                    Logger.LogError(ex, $"Ошибочный XML в 'settings'. UserId:{userWithoutPassword.KeyId}");
                }

                if (!string.IsNullOrEmpty(tempSettings.TempPassword))
                {
                    if (tempSettings.TempPassword == model.Password) // если юзер ввел правильный новый пароль 
                    {
                        if (userWithoutPassword.AccessLevel == -1)
                            return Forbid();

                        // Отказ во входе не должен расходовать временный пароль.
                        if (!tempSettings.EmailConfirmed)
                        {
                            return StatusCode(StatusCodes.Status403Forbidden,
                                new ErrorModel(UserUtils.EmailNotConfirmedCode, UserUtils.EmailNotConfirmedMessage));
                        }

                        //перезаписываем временный пароль на постоянный
                        userWithoutPassword.Password = model.Password;
                        //убиваем временный пароль
                        tempSettings.TempPassword = null;
                        tempSettings.IsPasswordTemporary = true; //поднимаем флаг замены пароля
                        //Делаем аккаунт подтвержденным в сеттингах
                        tempSettings.AccountConfirmed = true;
                        //Перезаписываем сеттинги
                        userWithoutPassword.Settings = tempSettings.InnerXml;
                        await UsersRepository.SaveNaturalPersonAsync(userWithoutPassword);
                        user = userWithoutPassword;
                    }
                    else
                    {
                        // если временный пароль есть, но пользователь ввел его неправильно - убиваем временный пароль - пусть еще раз восстанавливает
                        tempSettings.TempPassword = null;
                        tempSettings.IsPasswordTemporary = false;
                        userWithoutPassword.Settings = tempSettings.InnerXml;
                        await UsersRepository.SaveNaturalPersonAsync(userWithoutPassword);
                        return NotFound(new ErrorModel("404", "Указаны неправильные имя пользователя и (или) пароль"));
                    }
                }
                else
                {
                    return NotFound(new ErrorModel("404", "Указаны неправильные имя пользователя и (или) пароль")); //нет вообще временного пароля (не устанавливался или удален) 
                }
            }
            else  
            {
                if (user.AccessLevel == -1)
                    return Forbid();

                // Проверяем пользователя на наличие Settings, соответствующих B2C-API. Если сеттингов нет - для идентифицированного пользователя создаем.
                var settingsXml = new XmlDocument();
                try
                {
                    settingsXml.LoadXml(user.Settings);
                }
                catch (Exception ex)
                {
                    Logger.LogError(ex, $"Ошибочный XML в 'settings'. UserId:{user.KeyId}, Line 344");
                    //todo - может быть созлать новые сетинги????
                }

                // При инициализации старой учётной записи может быть доступен только адрес.
                bool emailConfirmed = UserUtils.HasConfirmedEmail(settingsXml);

                if (!emailConfirmed)
                {
                    return StatusCode(StatusCodes.Status403Forbidden,
                        new ErrorModel(UserUtils.EmailNotConfirmedCode, UserUtils.EmailNotConfirmedMessage));
                }

                var confirmAttribute = settingsXml.DocumentElement.GetAttribute("account-confirmed");

                if (string.IsNullOrEmpty(confirmAttribute)) // пользователь залогинился, а сеттингов нет - создаем сеттинги (при условии, что он идентифицирован)
                {
                    var userHid = user.HId;
                    if(userHid != null)
                    {
                        if (!await CreatePersonalDataFromIdentification((long) userHid, user, emailConfirmed)) // создание сеттингов с личными данными по идентификации.
                        {
                            //если данные в te_events информация не найдена и сеттинги не созданы - создаем сеттинги без личных данных   
                            settings = new Settings();
                            settings.AccountConfirmed = true;
                            settings.EmailConfirmed = emailConfirmed;
                            if (!string.IsNullOrEmpty(user.EmailAddress))
                            {
                                settings.DeliveryMethod = DeliveryMethodType.Email;
                            }
                            if (!string.IsNullOrEmpty(user.MobilePhoneNumber))
                            {
                                settings.PhoneConfirmed = true;
                                settings.DeliveryMethod = DeliveryMethodType.Phone;
                            }
                            user.Settings = settings.InnerXml;
                            await UsersRepository.SaveNaturalPersonAsync(user);
                        }
                    }
                }
                //Пользователь залогинился старым паролем - смотрим возможный временный пароль (если есть вообще сеттинги).  Если есть - убиваем.
                // - это ситуация, когда пользователь запросил изменение паролья, но потом вошел под старым паролем
                settings = new Settings(user.Settings);
                if (!string.IsNullOrEmpty(settings.TempPassword))
                {
                    settings.TempPassword = null;
                    settings.IsPasswordTemporary = false;
                    user.Settings = settings.InnerXml;
                    await UsersRepository.SaveNaturalPersonAsync(user);
                }
            }

            //var identity = await GetIdentityAsync(model.Username, model.Password);

            if(settings == null)
                settings = new Settings(user.Settings);

            // Аккаунт не подтвержден
            if (!settings.AccountConfirmed) return StatusCode(424, new ErrorModel("424", "Аккаунт не подтвержден"));

            var identity = GetIdentity(user, settings, model.ClientId);

            //if (identity == null) return Forbid();

            var now = DateTime.UtcNow;

            var secretKey = Configuration.GetValue<string>("Authentication:SecretKey");
            var signingKey = new SymmetricSecurityKey(Encoding.ASCII.GetBytes(secretKey));

            var expiration = TimeSpan.FromMinutes(Configuration.GetValue<int>("Authentication:Expiration"));

            // Создаем JWT-токен
            var jwt = new JwtSecurityToken(
                issuer: Configuration.GetValue<string>("Authentication:Issuer"),
                audience: Configuration.GetValue<string>("Authentication:Audience"),
                notBefore: now,
                claims: identity.Claims,
                expires: now.Add(expiration),
                signingCredentials: new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256)
            );

            var encodedJwt = new JwtSecurityTokenHandler().WriteToken(jwt);

            var response = new TokenModel(encodedJwt, "bearer", (int)expiration.TotalSeconds);

            return Ok(response);
        }

        /// <summary>
        /// Восстановление пароля (должно работать как со старыми, так и с новыми пользователями)
        /// </summary>
        /// <remarks>Высылает на указанный email или телефон временный пароль</remarks>
        /// <param name="model">Имя пользователя</param>
        /// <response code="204">Временный пароль выслан</response>
        /// <response code="403">Пользователь заблокирован</response>
        /// <response code="404">Указанный email или телефон не найден</response>
        [HttpPost("ForgotPassword")]
        [ProducesResponseType(204)]
        [ProducesResponseType(typeof(ModelStateDictionary), 400)]
        [ProducesResponseType(403)]
        [ProducesResponseType(typeof(ErrorModel), 404)]
        public async Task<IActionResult> ForgotPassword([FromBody]ForgotPasswordModel model)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var contact = model.Username;
            var isEmail = UserUtils.IsValidEmail(model.Username);
            var isPhone = Regex.IsMatch(model.Username, PhonePattern);

            var user = await UsersRepository.NaturalPersons.FirstOrDefaultAsync(u => u.Login == model.Username);
            if (user == null && isEmail) user = await UsersRepository.NaturalPersons.FirstOrDefaultAsync(u => u.EmailAddress == model.Username);
            if (user == null && isPhone) user = await UsersRepository.NaturalPersons.FirstOrDefaultAsync(u => u.MobilePhoneNumber == model.Username);
            if (user == null) return NotFound(new ErrorModel("404", "Указанный email или телефон не найден"));

            // Проверим, не заблокирован ли пользователь
            if (user.AccessLevel == -1) return Forbid();
            
            // Если указали имя пользователя (пришел старый старый пользователь с текстовым логином)
            if (!isEmail && !isPhone)
            {
                // Сперва ищем email
                if (!string.IsNullOrWhiteSpace(user.EmailAddress))
                {
                    contact = user.EmailAddress;
                    isEmail = true;
                }

                // Затем номер телефона
                if (!isEmail && !string.IsNullOrWhiteSpace(user.MobilePhoneNumber))
                {
                    contact = user.MobilePhoneNumber;
                    isEmail = true;
                }
            }

            if (!isEmail && !isPhone) return NotFound(new ErrorModel("404", "Указанный email или телефон не найден"));

            // Проверяем пользователя на наличие Settings, соответствующих B2C-API. Если сеттингов нет - для идентифицированного пользователя создаем хорошие, для неидентифицированного - плохие
            var settingsXml = new XmlDocument();
            try
            {
                settingsXml.LoadXml(user.Settings);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, $"Ошибочный XML в 'settings'. UserId:{user.KeyId}, Line 483");
                //todo - может быть созлать новые сетинги????
            }

            var confirmAttribute = "";
            try
            {
                confirmAttribute = settingsXml.DocumentElement.GetAttribute("account-confirmed");
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, $"Ошибочный XML в 'settings'. Settings: {user.Settings}. UserId: {user.KeyId}, Line 498");
            }

            if (string.IsNullOrEmpty(confirmAttribute)) // пользователь ввел телефон или e-mail из бд, а сеттингов нет - создаем сеттинги (при условии, что он идентифицирован)
            {
                // Запрос временного пароля сохраняет прежний статус почты.
                bool emailConfirmed = UserUtils.HasConfirmedEmail(settingsXml);
                var userHid = user.HId;
                if (userHid != null)
                {
                    if (!await CreatePersonalDataFromIdentification((long)userHid, user, emailConfirmed)) // создание сеттингов по идентификации.
                    {//если данные в te_events информация не найдена или она некорректна - создаем сеттинги без личных данных, но аккаунт подтверждаем
                        Settings newSettings = new Settings();
                        newSettings.AccountConfirmed = true;
                        newSettings.EmailConfirmed = emailConfirmed;
                        if (isEmail)
                        {
                            newSettings.DeliveryMethod = DeliveryMethodType.Email;
                        }
                        if (isPhone)
                        {
                            newSettings.PhoneConfirmed = true;
                            newSettings.DeliveryMethod = DeliveryMethodType.Phone;
                        }

                        user.Settings = newSettings.InnerXml;
                        await UsersRepository.SaveNaturalPersonAsync(user);
                    }
                }
                else
                {
                    user.Settings = new Settings { EmailConfirmed = emailConfirmed }.InnerXml;
                    await UsersRepository.SaveNaturalPersonAsync(user);
                }
            }


            // Установим пользователю новый пароль
            //user.Password = UserUtils.GetRandomString(); //так было изначально
            //await UsersRepository.SaveNaturalPersonAsync(user);  //так было изначально

            // Установим пользователю новый временный пароль, если у него есть сеттинги!!!!
            // Читаем сеттинги  TODO  !!!!  Проверить!!!!!!!
            var settings = new Settings(user.Settings);
            //var settingsXml = new XmlDocument();
            //settingsXml.LoadXml(user.Settings);
            //var confirmAttribute = settingsXml.DocumentElement.GetAttribute("account-confirmed");
            //if (!string.IsNullOrEmpty(confirmAttribute)) // если у пользователя есть сеттинги, соответствующие API (пользователь создан через API) - генерим временный пароль
            //{
            settings.TempPassword = UserUtils.GetRandomString();
            settings.IsPasswordTemporary = false;
            user.Settings = settings.InnerXml;
            await UsersRepository.SaveNaturalPersonAsync(user);
            //}
            //else
                //return NotFound(new ErrorModel("404", "Новый пароль может быть сформирован только для аккаунта, созданного в данном мобильном приложении"));
            // Вышлем новый пароль пользователю
            if (isEmail)
            {
                var message = "<p><b>Уважаемый клиент!</b></p><p>Ваш новый временный пароль БКИ КредитИнфо: " +
                              $"<b>{settings.TempPassword}</b><br />В целях безопасности Вашего аккаунта необходимо сменить временный пароль после входа.</p>";

                await MessageSender.SendEmailAsync(new MailAddress(contact, user.Caption), "Бюро Кредитных Историй КредитИнфо: Новый пароль", message, user.KeyId.ToString());
            }
            
            if(isPhone)
            {
                var message = $"Временный пароль КредитИнфо: {settings.TempPassword}. Смените после входа.";

                await MessageSender.SendSmsAsync(contact, message, user.KeyId.ToString());
                //вызовем сервис немедленной отправки сообщений
                await HttpExchangeService.HttpExchangeAsyncVoid("<request />", Configuration.GetValue<string>("ExternalService:sendMessages"));

            }

            return NoContent();
        }

        //private async Task<ClaimsIdentity> GetIdentityAsync(string username, string password)  //Чепланов. 06.02. убрал async
        private ClaimsIdentity GetIdentity(TdNaturalPersons user, Settings settings, int clientId)
        {
            //if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
                //return null;

            //var user = await UsersRepository.NaturalPersons.FirstOrDefaultAsync(u => u.Login == username && u.Password == password);

            
            // Если пользователя не найдено
            //if (user == null) return null;

            //var settings = new Settings(user.Settings);

            // Заблокирован
            //if (user.AccessLevel == -1) return null;

            // Аккаунт не подтвержден
            //if (!settings.AccountConfirmed) return null;

            var claims = new List<Claim>
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.KeyId.ToString()),
                new Claim("roles", "user")
            };

            if (clientId != 0)
            {
                claims.Add(new Claim("client-id", clientId.ToString()));
            }

            if (!string.IsNullOrWhiteSpace(settings.Role))
            {
                claims.Add(new Claim("roles", settings.Role));
            }

            var claimsIdentity = new ClaimsIdentity(claims, "Token", ClaimsIdentity.DefaultNameClaimType, ClaimsIdentity.DefaultRoleClaimType);

            return claimsIdentity;
        }

        /*
        private static bool IsValidEmail(string email)
        {
            try
            {
                var addr = new MailAddress(email);
                return addr.Address == email;
            }
            catch
            {
                return false;
            }
        }
        */

        // Данные идентификации не меняют ранее сохранённый статус почты.
        private async Task<bool> CreatePersonalDataFromIdentification(long hid, TdNaturalPersons user, bool emailConfirmed)
        {
            var identificationData = await SubjectsRepository.GetIdentificationData((long)hid);
            if (identificationData == null) return false;
            /*
<result>
<eventData>
<NaturalPersonSubject BirthDate="08.02.1971">
<SourceData />
<Title LastName="Сенькин " FirstName="Игорь" MiddleName="Валерьевич" />
<IdentificationDocument DocTypeID="1" DocSer="1234" DocNum="844850" DocDate="05.01.2017" />
<Phone ID="1" Text="Мобильный телефон" Number="9653244201" />
</NaturalPersonSubject>
</eventData>
</result>
             */
            if (identificationData.SelectSingleNode("/result/eventData/NaturalPersonSubject/@BirthDate") != null &&
                identificationData.SelectSingleNode("/result/eventData/NaturalPersonSubject/Title/@LastName") != null &&
                identificationData.SelectSingleNode("/result/eventData/NaturalPersonSubject/Title/@FirstName") !=
                null &&
                identificationData.SelectSingleNode("/result/eventData/NaturalPersonSubject/Title/@MiddleName") !=
                null &&
                identificationData.SelectSingleNode(
                    "/result/eventData/NaturalPersonSubject/IdentificationDocument/@DocSer") != null &&
                identificationData.SelectSingleNode(
                    "/result/eventData/NaturalPersonSubject/IdentificationDocument/@DocNum") != null &&
                identificationData.SelectSingleNode(
                    "/result/eventData/NaturalPersonSubject/IdentificationDocument/@DocDate") != null)
            {

                if (!string.IsNullOrEmpty(identificationData
                        .SelectSingleNode("/result/eventData/NaturalPersonSubject/@BirthDate").Value) &&
                    !string.IsNullOrEmpty(identificationData
                        .SelectSingleNode("/result/eventData/NaturalPersonSubject/Title/@LastName").Value) &&
                    !string.IsNullOrEmpty(identificationData
                        .SelectSingleNode("/result/eventData/NaturalPersonSubject/Title/@FirstName").Value) &&
                    !string.IsNullOrEmpty(identificationData
                        .SelectSingleNode("/result/eventData/NaturalPersonSubject/Title/@MiddleName").Value) &&
                    !string.IsNullOrEmpty(identificationData
                        .SelectSingleNode("/result/eventData/NaturalPersonSubject/IdentificationDocument/@DocSer")
                        .Value) &&
                    !string.IsNullOrEmpty(identificationData
                        .SelectSingleNode("/result/eventData/NaturalPersonSubject/IdentificationDocument/@DocNum")
                        .Value) &&
                    !string.IsNullOrEmpty(identificationData
                        .SelectSingleNode("/result/eventData/NaturalPersonSubject/IdentificationDocument/@DocDate")
                        .Value))
                {

                    var newSettings = new Settings
                    {
                        PhoneConfirmed = true,
                        AccountConfirmed = true,
                        EmailConfirmed = emailConfirmed,
                        DeliveryMethod = DeliveryMethodType.Phone,
                        TrafficLight = "none",
                        TrafficLightTimestamp = DateTime.MinValue,
                        Scorring = "none",
                        TempPassword = "",
                        HumanBirthDate =
                            DateTime.Parse(identificationData
                                .SelectSingleNode("//result/eventData/NaturalPersonSubject/@BirthDate")
                                .Value),
                        HumanLastName =
                            identificationData
                                .SelectSingleNode("//result/eventData/NaturalPersonSubject/Title/@LastName")
                                .Value,
                        HumanFirstName =
                            identificationData
                                .SelectSingleNode(
                                    "//result/eventData/NaturalPersonSubject/Title/@FirstName").Value,
                        HumanMiddleName =
                            identificationData
                                .SelectSingleNode(
                                    "//result/eventData/NaturalPersonSubject/Title/@MiddleName").Value,
                        DocumentSeries =
                            identificationData
                                .SelectSingleNode(
                                    "//result/eventData/NaturalPersonSubject/IdentificationDocument/@DocSer")
                                .Value,
                        DocumentNumber =
                            identificationData
                                .SelectSingleNode(
                                    "//result/eventData/NaturalPersonSubject/IdentificationDocument/@DocNum")
                                .Value,
                        DocumentDate = DateTime.Parse(identificationData
                            .SelectSingleNode(
                                "//result/eventData/NaturalPersonSubject/IdentificationDocument/@DocDate")
                            .Value)
                    };

                    user.Settings = newSettings.InnerXml;
                    await UsersRepository.SaveNaturalPersonAsync(user);

                    /* account-confirmed="True" 
                     * email -confirmed="False" 
                     * phone-confirmed="True" 
                     * delivery-method="Phone" 
                     * timezone="3" 
                     * newsletters="False" 
                     * lang="" traffic-light="G" 
                     * traffic-light-timestamp="12.11.2018 18:51:13" 
                     * scoring="508" role="" 
                     * temp-password="">*/

                    //newSettings.
                }
                else
                    return false;
            }
            else
                return false;
            return true;
        }
    }
}
