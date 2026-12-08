using Asp.Versioning;
using System.Collections.Generic;
using System.Linq;
using System.Net.Mail;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;
using B2C.API.V1.Models;
using B2C.API.V1.Models.ErrorModels;
using B2C.API.V1.Models.SupportModels;
using Domain.Abstract;
using Domain.Models;
using Domain.Services;
using Microsoft.Extensions.Logging;

namespace B2C.API.V1.Controllers
{
    [ApiController]
    [ApiVersion("1.0")]
    [Produces("application/json")]
    [Route("v1/Support")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "user")]
    public class SupportController : Controller
    {
        private IUsersRepository UsersRepository { get; }
        private readonly IWebUiRepository _webUiRepository;
        private IRedmineGate RedmineGate { get; }
        private IHeskGate HeskGate { get; }
        private readonly ILogger<SupportController> _logger;

        #region Constructors
        public SupportController(IUsersRepository usersRepository, IRedmineGate redmineGate, IHeskGate heskGate, ILogger<SupportController> logger, IWebUiRepository webUiRepository)
        {
            UsersRepository = usersRepository;
            _webUiRepository = webUiRepository;
            RedmineGate = redmineGate;
            HeskGate = heskGate;
            _logger = logger;
        }
        #endregion

        /// <summary>
        /// Получить сообщения чата
        /// </summary>
        /// <returns>Список ChatModel</returns>
        [HttpGet("Chat")]
        [ProducesResponseType(typeof(Pack<IEnumerable<ChatModel>>), 200)]
        [ProducesResponseType(401)]
        public async Task<IActionResult> GetMessages()
        {
            var userId = User.GetUserId();

            _logger.LogInformation($"Start processing request: {Request.Path}; UserId: {userId}");

            if (userId == -1) return Unauthorized();

            var user = await UsersRepository.NaturalPersons.FirstOrDefaultAsync(u => u.KeyId == userId);

            // Получим Id чата (заявки)
            var issueId = await RedmineGate.GetChatIssueIdAsync(userId)
                          ?? await RedmineGate.CreateIssueAsync(userId,
                              new MailAddress(user.EmailAddress, user.Caption), user.Caption, "Чат",
                              "Общение с клиентом в режиме чата");

            // Получим переписку
            var result = await RedmineGate.GetNotesAsync(issueId);

            _logger.LogInformation($"End processing request: {Request.Path}");

            return Ok(new Pack<IEnumerable<ChatModel>>(result.Select(u => (ChatModel) u)));
        }

        /// <summary>
        /// Отправить сообщение в чат
        /// </summary>
        /// <param name="model">Вопрос клиента</param>
        [HttpPost("Chat")]
        [ProducesResponseType(204)]
        [ProducesResponseType(401)]
        [ProducesResponseType(typeof(ModelStateDictionary), 400)]
        public async Task<IActionResult> PostMessage([FromBody] SendMessageModel model)
        {
            var userId = User.GetUserId();

            _logger.LogInformation($"Start processing request: {Request.Path}; UserId: {userId}");

            if (userId == -1) return Unauthorized();

            if (!ModelState.IsValid) return BadRequest(ModelState);

            var user = await UsersRepository.NaturalPersons.FirstOrDefaultAsync(u => u.KeyId == userId);

            // Получим Id заявки с перепиской
            var issueId = await RedmineGate.GetChatIssueIdAsync(userId)
                          ?? await RedmineGate.CreateIssueAsync(userId,
                              new MailAddress(user.EmailAddress, user.Caption),
                              user.Caption, "Чат", "Общение с клиентом в режиме чата");

            await RedmineGate.AddNoteAsync(issueId, model.Message);

            _logger.LogInformation($"End processing request: {Request.Path}");

            return NoContent();
        }

        /// <summary>
        /// Список заявок
        /// </summary>
        /// <returns>Список заявок</returns>
        [HttpGet("Issues")]
        [ProducesResponseType(typeof(Pack<IEnumerable<IssueSimpleModel>>), 200)]
        [ProducesResponseType(401)]
        public async Task<IActionResult> GetIssuesAsync()
        {
            var userId = User.GetUserId();

            _logger.LogInformation($"Start processing request: {Request.Path}; UserId: {userId}");

            if (userId == -1) return Unauthorized();

            var result = new List<IssueSimpleModel>();

            /*foreach (var item in await RedmineGate.GetIssuesAsync(userId))
            {
                if (item.Subject == "Чат") continue;
                if (item.Status == "Выполнена") item.Status = "Закрыта";
                result.Add((IssueSimpleModel)item);
            }*/

            foreach (var item in await HeskGate.GetIssuesAsync(userId))
            {
                if (item.Subject == "Чат") continue;
                if (item.Status == "Выполнена") item.Status = "Закрыта";
                result.Add((IssueSimpleModel)item);
            }


            _logger.LogInformation($"End processing request: {Request.Path}");

            return Ok(new Pack<IEnumerable<IssueSimpleModel>>(result));
        }

        /// <summary>
        /// Информация по заявке
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        /// <response code="404">Заявка не найдена</response>
        [HttpGet("/v1/Support/Issues({id})")]
        [ProducesResponseType(typeof(IssueModel), 200)]
        [ProducesResponseType(401)]
        [ProducesResponseType(typeof(ErrorModel), 404)]
        public async Task<IActionResult> GetIssue(long id)
        {
            var userId = User.GetUserId();

            _logger.LogInformation($"Start processing request: {Request.Path}; UserId: {userId}");

            if (userId == -1) return Unauthorized();

            var result = new IssueModel();

            /*foreach (var item in await RedmineGate.GetIssuesAsync(userId))
            {
                if(item.Id != id) continue;
                if (item.Status == "Выполнена") item.Status = "Закрыта";
                result = (IssueModel) item;
                break;
            }*/

            foreach (var item in await HeskGate.GetIssuesAsync(userId))
            {
                if (item.Id != id) continue;
                if (item.Status == "Выполнена") item.Status = "Закрыта";
                result = (IssueModel)item;
                break;
            }

            if (result.Id == 0)
                return NotFound(new ErrorModel("404", "Заявка не найдена"));

            _logger.LogInformation($"End processing request: {Request.Path}");

            return Ok(result);
        }

        /// <summary>
        /// Создать заявку
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        [HttpPost("Issues")]
        [ProducesResponseType(204)]
        [ProducesResponseType(401)]
        [ProducesResponseType(typeof(ModelStateDictionary), 400)]
        public async Task<IActionResult> PostIssue([FromBody]IssueSendModel model)
        {
            var userId = User.GetUserId();
            
            if (userId == -1) return Unauthorized();

            if (!ModelState.IsValid) return BadRequest(ModelState);

            var user = await UsersRepository.NaturalPersons.FirstOrDefaultAsync(u => u.KeyId == userId);
            var userSettings = new Settings(user.Settings);

            await _webUiRepository.InsertSupportTicket(model.Subject, user.KeyId, user.EmailAddress, model.Question);

            if (user.EmailAddress != null && userSettings.EmailConfirmed)
                await HeskGate.CreateIssueAsync(userId, new MailAddress(user.EmailAddress, user.Caption), user.Caption,
                    model.Subject, model.Question);
            else
                await HeskGate.CreateIssueAsync(userId, null, user.Caption,
                    model.Subject, model.Question);

            return NoContent();
        }
    }
}