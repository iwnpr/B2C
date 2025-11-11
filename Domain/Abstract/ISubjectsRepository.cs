using System.Linq;
using System.Threading.Tasks;
using System.Xml;
using Domain.Models;

namespace Domain.Abstract
{
    public interface ISubjectsRepository
    {
        Task<IQueryable<DbHumanModel>> GetHumansAsync(long? humanId);

        Task<IQueryable<DbDocumentModel>> GetDocumentsAsync(long? humanId);

        Task<XmlDocument> GetIdentificationData(long humanId);

        Task<long?> GetActualHidAsync(long? humanId);
    }
}
