using System;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;
using SQLitePCL;

namespace Domain.Services
{
    public interface IScoringService
    {
        Task<XmlDocument> GetScoringDataAsync(string firstName, string middleName, string lastName, DateTime birthDate,
            string docSeria, string docNumber, DateTime docDate, string serviceUrl, int clientId);
        Task<XmlDocument> GetScoringDataAsyncNew(XElement humanData, string serviceUrl, int clientId);
    }
}