using System.Linq;
using System.Threading.Tasks;
using System.Xml;
using B2C.API.V1.Models.ErrorModels;
using Domain.Abstract;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;

namespace B2C.API.V1.Controllers.Utils
{
    // Веб-кабинет проверяет текущий адрес даже в уже открытом сеансе.
    internal sealed class ConfirmedEmailFilter : IAsyncResourceFilter
    {
        // Адрес и подтверждение читаются из одной записи пользователя.
        private readonly IUsersRepository _users;

        public ConfirmedEmailFilter(IUsersRepository users)
        {
            _users = users;
        }

        public async Task OnResourceExecutionAsync(ResourceExecutingContext context, ResourceExecutionDelegate next)
        {
            if (!RequiresConfirmedEmail(context))
            {
                await next();
                return;
            }

            var userId = context.HttpContext.User.GetUserId();
            if (userId == -1)
            {
                context.Result = new UnauthorizedResult();
                return;
            }

            var user = await _users.NaturalPersons
                .Where(user => user.KeyId == userId)
                .Select(user => new { user.EmailAddress, user.Settings })
                .FirstOrDefaultAsync(context.HttpContext.RequestAborted);

            if (user == null)
            {
                context.Result = new UnauthorizedResult();
                return;
            }

            // Проверяем до выполнения операции, в том числе при прямом вызове API.
            if (!HasConfirmedEmail(user.EmailAddress, ReadConfirmation(user.Settings)))
            {
                context.Result = ConfirmationRequired(user.EmailAddress);
                return;
            }

            await next();
        }

        // Одного подтверждения в старых настройках недостаточно, если адрес отсутствует.
        internal static bool HasConfirmedEmail(string email, bool confirmed)
        {
            return confirmed && !string.IsNullOrWhiteSpace(email);
        }

        // Старые учётные записи могут не иметь атрибута в настройках.
        internal static bool ReadConfirmation(XmlDocument settings)
        {
            var value = settings.DocumentElement?.GetAttribute("email-confirmed");
            return bool.TryParse(value, out var confirmed) && confirmed;
        }

        // Клиент различает обязательное подтверждение и остальные причины отказа.
        internal static ObjectResult ConfirmationRequired(string email)
        {
            var message = string.IsNullOrWhiteSpace(email)
                ? "Укажите и подтвердите электронную почту, чтобы открыть доступ к личному кабинету."
                : "Подтвердите электронную почту, чтобы открыть доступ к личному кабинету.";
            return new ObjectResult(new ErrorModel("email-not-confirmed", message))
            {
                StatusCode = StatusCodes.Status403Forbidden
            };
        }

        // Предусмотренные ТЗ шаги доступны после входа и до подтверждения.
        private static bool RequiresConfirmedEmail(ResourceExecutingContext context)
        {
            var metadata = context.HttpContext.GetEndpoint()?.Metadata;
            if (context.ActionDescriptor is not ControllerActionDescriptor action
                || action.ControllerTypeInfo.Namespace != typeof(ManageController).Namespace
                || metadata?.GetMetadata<IAuthorizeData>() == null
                || metadata.GetMetadata<IAllowAnonymous>() != null)
            {
                return false;
            }

            var controller = action.ControllerTypeInfo.AsType();
            if (controller == typeof(IdentificationController))
            {
                return false;
            }

            return controller != typeof(ManageController)
                || (action.MethodInfo.Name != nameof(ManageController.Index)
                    && action.MethodInfo.Name != nameof(ManageController.SendVerificationEmail)
                    && action.MethodInfo.Name != nameof(ManageController.VerificationEmailConfirm));
        }

        // Некорректные или отсутствующие настройки не подтверждают почту.
        private static bool ReadConfirmation(string settings)
        {
            if (string.IsNullOrWhiteSpace(settings))
            {
                return false;
            }

            var document = new XmlDocument();
            try
            {
                document.LoadXml(settings);
            }
            catch (XmlException)
            {
                return false;
            }

            return ReadConfirmation(document);
        }
    }
}
