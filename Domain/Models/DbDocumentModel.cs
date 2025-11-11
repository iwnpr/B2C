using System;

namespace Domain.Models
{
    public class DbDocumentModel : IEquatable<DbDocumentModel>
    {
        /// <summary>
        /// Id набора данных
        /// </summary>
        /// <remarks>MD5-хеш строки составленой из ФИО и ДР</remarks>>
        public string Id => Utils.GetMD5(string.Concat(Type, '#', Seria, '#', Number, '#', Date.ToString("O")));

        public string Type { get; set; }

        public string Seria { get; set; }

        public string Number { get; set; }

        public DateTime Date { get; set; }

        public bool Equals(DbDocumentModel other)
        {
            if (other == null) return false;

            return Id == other.Id;
        }
    }
}
