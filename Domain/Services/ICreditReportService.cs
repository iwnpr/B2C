using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;

namespace Domain.Services
{
    public interface ICreditReportService
    {
        Task<XmlDocument> GetCreditReportAsync(string firstName, string middleName, string lastName,
            DateTime birthDate, string docSeria, string docNumber,
            DateTime docDate, string serviceUrl, long userId, int clientId);

        Task<XmlDocument> GetCreditReportAsyncNew(XElement humanData,
            string serviceUrl, long userId, int externalClientId);



        //Все методы для сводного отчета тоже будут здесь.
        Task<XmlDocument> GetCreditReportForComplexReportAsync(string inputXml, string serviceUrl, long userId);

        //***************************************//
        Task<XmlDocument> GetCreditReportPDFAsync(XElement humanData, string serviceUrl, long userId, int externalClientId);
        //***************************************//




    }
}
