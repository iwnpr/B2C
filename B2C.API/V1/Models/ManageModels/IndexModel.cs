using System.ComponentModel.DataAnnotations;
using Domain.Models;

namespace B2C.API.V1.Models.ManageModels
{
    public class IndexModel
    {
        /// <summary>
        /// Id
        /// </summary>
        [Required]
        public long Id { get; set; }

        /// <summary>
        /// Имя пользователя
        /// </summary>
        [Required]
        public string Username { get; set; }

        /// <summary>
        /// Имя
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Адрес электронной почты
        /// </summary>
        [EmailAddress]
        public string Email { get; set; }

        /// <summary>
        /// Адрес электронной почты подтвержден
        /// </summary>
        public bool IsEmailConfirmed { get; set; }

        /// <summary>
        /// Номер телефона
        /// </summary>
        [Phone]
        public string PhoneNumber { get; set; }

        /// <summary>
        /// Номер телефона подтвержден
        /// </summary>
        public bool IsPhoneNumberConfirmed { get; set; }

        /// <summary>
        /// Предпочтительный способ доставки уведомлений
        /// </summary>
        public DeliveryMethodType? DeliveryMethod { get; set; }

        /// <summary>
        /// Часовой пояс
        /// </summary>
        public int? Timezone { get; set; }

        /// <summary>
        /// Получать маркетинговые рассылки
        /// </summary>
        public bool? Newsletters { get; set; }

        /// <summary>
        /// Пользователь идентифицирован
        /// </summary>
        public bool Identified { get; set; }
        /// <summary>
        /// Значение светофора
        /// </summary>
        public string TrafficLight { get; set; }

        /// <summary>
        /// Таймаут для перезапроса данных
        /// </summary>
        public short RefreshTime { get; set; }

        /// <summary>
        /// ФИО по умолчанию установлены 
        /// </summary>
        public bool NameDataChosen { get; set; }

        /// <summary>
        /// Документы по умолчанию установлены
        /// </summary>
        public bool DocumentDataChosen { get; set; }
        /// <summary>
        /// Предпочитаемый язык интерфейса
        /// </summary>
        public string Language { get; set; }

        public bool IsPasswordTemporary { get; set; }

        public static explicit operator IndexModel(TdNaturalPersons user)
        {
            var settings = new Settings(user.Settings);

            return new IndexModel
            {
                Id = user.KeyId,
                Username = user.Login,
                Name = user.Caption,
                Email = user.EmailAddress,
                IsEmailConfirmed = settings.EmailConfirmed,
                PhoneNumber = user.MobilePhoneNumber,
                IsPhoneNumberConfirmed = settings.PhoneConfirmed,
                DeliveryMethod = settings.DeliveryMethod,
                Timezone = settings.Timezone,
                Newsletters = settings.Newsletters,
                Identified = user.HId != null,
                TrafficLight = settings.TrafficLight,
                // Scoring наружу не показываем. Для внутреннего использования
                Language = settings.Language,
                IsPasswordTemporary = settings.IsPasswordTemporary
            };
        }
    }
}
