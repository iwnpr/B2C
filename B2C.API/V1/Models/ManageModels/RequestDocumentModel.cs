using System;
using Domain.Models;

namespace B2C.API.V1.Models.ManageModels
{
    public class RequestDocumentModel
    {
        /// <summary>
        /// Id документа
        /// </summary>
        public string Id { get; set; }

        /// <summary>
        /// Серия документа
        /// </summary>
        public string Seria { get; set; }

        /// <summary>
        /// Номер документа
        /// </summary>
        public string Number { get; set; }

        /// <summary>
        /// Дата выдачи документа
        /// </summary>
        public DateTime Date { get; set; }

        /// <summary>
        /// Использовать документ для запросов по умолчанию
        /// </summary>
        public bool Default { get; set; } = false;

        // Код типа нужен для выбора записи, когда реквизиты паспортов совпадают.
        internal string TypeCode { get; private set; }

        public static explicit operator RequestDocumentModel(DbDocumentModel obj)
        {
            return new RequestDocumentModel
            {
                Id = obj.Id,
                Seria = obj.Seria,
                Number = obj.Number,
                Date = obj.Date,
                TypeCode = obj.Type
            };
        }
    }
}
