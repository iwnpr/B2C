using System;

namespace Domain.Models
{
    public class DbHumanModel : IEquatable<DbHumanModel>
    {
        /// <summary>
        /// Id набора данных
        /// </summary>
        /// <remarks>MD5-хеш строки составленой из ФИО и ДР</remarks>>
        public string Id => Utils.GetMD5(string.Concat(Surname, '#', Name, '#', Patronymic, '#', BirthDate.ToString("O")));

        public string Surname { get; set; }

        public string Name { get; set; }

        public string Patronymic { get; set; }

        public DateTime BirthDate { get; set; }

        public bool Equals(DbHumanModel other)
        {
            if (other == null)
                return false;

            return Id == other.Id;
        }
    }
}
