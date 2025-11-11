using System.ComponentModel.DataAnnotations;
using Domain.Models;

namespace B2C.API.V2.Models.СampaignModels
{
    public class СampaignSimpleModel
    {
        /// <summary>
        /// Идентификатор акции
        /// </summary>
        [Required]
        public long Id { get; set; }

        /// <summary>
        /// Название акции
        /// </summary>
        [Required]
        public string Title { get; set; }

        /// <summary>
        /// Тип акции
        /// </summary>
        [Required]
        public string Type { get; set; }

        public short? ServiceId { get; set; }

        public static explicit operator СampaignSimpleModel(DbActionModel obj)
        {
            return new СampaignSimpleModel
            {
                Id = obj.Id,
                Title = obj.Title,
                Type = obj.Type,
                ServiceId = obj.ServiceId
            };
        }
    }
}