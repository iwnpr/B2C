using System;
using B2C.API.V1.Models.СampaignModels;
using Domain.Models;

namespace B2C.API.V1.Models.ManageModels
{
    public class RequestPeopleModel
    {
        /// <summary>
        /// Id
        /// </summary>
        public string Id { get; set; }

        /// <summary>
        /// Имя
        /// </summary>
        public string FirstName { get; set; }

        /// <summary>
        /// Отчество
        /// </summary>
        public string MiddleName { get; set; }

        /// <summary>
        /// Фамилия
        /// </summary>
        public string LastName { get; set; }

        /// <summary>
        /// Дата рождения
        /// </summary>
        public DateTime BirthDate { get; set; }

        /// <summary>
        /// Использовать по умолчанию для запросов
        /// </summary>
        public bool Default { get; set; } = false;

        public static explicit operator RequestPeopleModel(DbHumanModel obj)
        {
            return new RequestPeopleModel
            {
                Id = obj.Id,
                FirstName = obj.Name,
                MiddleName = obj.Patronymic,
                LastName =  obj.Surname,
                BirthDate = obj.BirthDate
            };
        }
    }
}
