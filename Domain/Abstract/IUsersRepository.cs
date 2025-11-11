using System.Linq;
using System.Threading.Tasks;
using Domain.Models;

namespace Domain.Abstract
{
    public interface IUsersRepository
    {
        IQueryable<TdLegalPersons> LegalPersons { get; }

        IQueryable<TdNaturalPersons> NaturalPersons { get; }
        Task<int> SaveNaturalPersonAsync(TdNaturalPersons naturalPersons);

        IQueryable<TrAccessLevel> AccessLevels { get; }

        Task InsertUserIdentificationAsync(string npSubjectInfo, long userId, short eventTypeId, short userTypeId);

        Task InsertEsiaUserIdentificationAsync(string message, long userId);

        Task<long?> GetHumanIdByUserIdAsync(long userId);
    }
}
