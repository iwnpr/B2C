using System.Threading.Tasks;
using System.Xml;
using System;

namespace Domain.Services
{
    public interface IUserIdentification
    {
        Task<XmlDocument> SearchSubjectForIdentificationAsync(string firstName, string middleName, string lastName, DateTime birthDate,
            string docSeria, string docNumber, DateTime docDate, string phone, string serviceUrl, int clientId, long? userId = null);

        Task<string> GetEsiaRequestUrl(string esiaCallBackLink, string serviceUrl);
    }
}