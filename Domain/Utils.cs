using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Domain
{
    public class Utils
    {
        
        /// <summary>
        /// Получает MD5-хеш строки
        /// </summary>
        /// <param name="str">Исходная строка</param>
        /// <returns>MD5-хеш</returns>
        // ReSharper disable once InconsistentNaming
        public static string GetMD5(string str)
        {
            // Переводим строку в байт-массив
            var bytes = Encoding.Unicode.GetBytes(str);

            // Создаем объект шифрования
            var csp = new MD5CryptoServiceProvider();

            // Вычисляем хеш-представление в байтах
            var byteHash = csp.ComputeHash(bytes);

            return byteHash.Aggregate(string.Empty, (current, b) => current + $"{b:x2}");
        }

    }
}
