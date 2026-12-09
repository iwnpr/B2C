using System;
using System.Linq;
using System.Net.Mail;
using System.Security.Claims;
using System.Xml;

namespace B2C.API
{
    public static class UserUtils
    {
        // Один код отказа позволяет обоим клиентам распознать неподтверждённую почту.
        internal const string EmailNotConfirmedCode = "email-not-confirmed";
        internal const string EmailNotConfirmedMessage = "Вход невозможен: электронная почта не подтверждена. Обратитесь в службу поддержки.";

        // В старых настройках атрибут мог отсутствовать.
        internal static bool HasConfirmedEmail(XmlDocument settings)
        {
            var value = settings.DocumentElement?.GetAttribute("email-confirmed");
            return bool.TryParse(value, out var confirmed) && confirmed;
        }

        /// <summary>
        /// Получить Id пользователя
        /// </summary>
        /// <param name="user"></param>
        /// <returns></returns>
        public static long GetUserId(this ClaimsPrincipal user)
        {
            var claimsIdentity = (ClaimsIdentity)user.Identity;
            var nameIdentifier = claimsIdentity.FindFirst(ClaimTypes.NameIdentifier);
            return nameIdentifier == null ? -1 : long.Parse(nameIdentifier.Value);
        }
        
        public static int GetClientId(this ClaimsPrincipal user)
        {
            var claimsIdentity = (ClaimsIdentity)user.Identity;
            string clientId;
            try
            { // для старых токенов, где нет client-id.
                clientId = claimsIdentity.FindFirst("client-id").Value;
            }
            catch(Exception)
            {
                return 0;
            }
            return int.TryParse(clientId, out var ci) ? ci : 0;
        }

        /// <summary>
        /// Генерирует случайную последовательность из 6 цифр
        /// </summary>
        /// <returns></returns>
        public static string GetRandomString()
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

        public static bool IsValidEmail(string email)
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
    }
}
