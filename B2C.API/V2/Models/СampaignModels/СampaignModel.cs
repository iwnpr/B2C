using System.ComponentModel.DataAnnotations;
using Domain.Models;

namespace B2C.API.V2.Models.СampaignModels
{
    public class СampaignModel : СampaignSimpleModel
    {
        /// <summary>
        /// Краткое описание акции
        /// </summary>
        [Required]
        public string Description { get; set; }

        /// <summary>
        /// Полное описание акции
        /// </summary>
        public string Text { get; set; }

        /// <summary>
        /// Ссылка на уменьшенную версию изображения
        /// </summary>
        public string ImageSmall { get; set; }

        /// <summary>
        /// Ссылка на полное изображение
        /// </summary>
        public string Image { get; set; }

        public static explicit operator СampaignModel(DbActionModel obj)
        {
            return new СampaignModel
            {
                Id = obj.Id,
                Type = obj.Type,
                ServiceId = obj.ServiceId,
                Title = obj.Title,
                Description = obj.Description,
                Text = obj.Text,
                ImageSmall = obj.ImageSmall,
                Image = obj.Image
            };
        }
    }
}