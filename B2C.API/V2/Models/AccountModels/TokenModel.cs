using System.ComponentModel.DataAnnotations;

namespace B2C.API.V2.Models.AccountModels
{
    public class TokenModel
    {
        /// <summary>
        /// Токен
        /// </summary>
        [Required]
        public string AccessToken { get; set; }

        /// <summary>
        /// Тип токена
        /// </summary>
        [Required]
        public string TokenType { get; set; }

        /// <summary>
        /// Время устаревания токена в секундах
        /// </summary>
        [Required]
        public int ExpiresIn { get; set; }

        /// <inheritdoc />
        public TokenModel(string accessToken, string tokenType, int expiresIn)
        {
            AccessToken = accessToken;
            TokenType = tokenType;
            ExpiresIn = expiresIn;
        }
    }
}
