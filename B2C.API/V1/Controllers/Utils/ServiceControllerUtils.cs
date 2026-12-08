using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;
using B2C.API.V1.Models.ServiceModels.Reports;
using Domain.Abstract;
using Domain.Concrete;
using Domain.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace B2C.API.V1.Controllers.Utils
{
    public static class ServiceControllerUtils
    {
        /// <summary>
        /// 
        /// </summary>
        /// <param name="paymentStatus"></param>
        /// <returns></returns>
        public static ReportPaymentStatus GetReportPaymentStatus(long paymentStatus)
        {
            var status = ReportPaymentStatus.Paid;
            if (paymentStatus == -111) //бесплатный кредитный отчет по закону
                status = ReportPaymentStatus.Free;
            if (paymentStatus == -113) //Бесплатно по акции 
                status = ReportPaymentStatus.Promo;
            if (paymentStatus == -112) //По платной подписке
                status = ReportPaymentStatus.Subscription;
            return status;
        }

        /// <summary>
        /// Формируется XML "липового" платежа и платеж записывается в БД
        /// </summary>
        /// <param name="clientId"></param>
        /// <param name="serviceName"></param>
        /// <param name="accessId"></param>
        /// <param name="userId"></param>
        /// <param name="servicesRepository"></param>
        /// <param name="remoteHost"></param>
        /// <returns></returns>
        public static async Task CreateServicePaymentStub(int clientId, string serviceName, string accessId, double userId, IServicesRepository servicesRepository, string remoteHost)
        {
            XmlDocument inParam = new XmlDocument();

            //разные записи для статистики (2 - веб интерфейс)
            inParam.LoadXml(clientId == 2
                ? @"<payment><request><source>B2C-API-WEB</source></request></payment>"
                : @"<payment><request><source>B2C-API</source></request></payment>");

            inParam.DocumentElement.SetAttribute("user-id", userId.ToString(CultureInfo.InvariantCulture));
            inParam.DocumentElement.SetAttribute("access-id", accessId);
            inParam.DocumentElement.SetAttribute("service-name", serviceName);
            inParam.DocumentElement.SetAttribute("remote-host", remoteHost);
            await servicesRepository.DispatchPaymentAsync(inParam.InnerXml);
        }

        /// <summary>
        /// Формирует кусок XML со всеми данными пользователя
        /// </summary>
        /// <param name="settings"></param>
        /// <param name="subjectsRepository"></param>
        /// <param name="logger"></param>
        /// <param name="user"></param>
        /// <param name="usersRepository"></param>
        /// <returns></returns>
        public static async Task<XElement> CreateUserData(Settings settings, ISubjectsRepository subjectsRepository, ILogger logger, TdNaturalPersons user, IUsersRepository usersRepository)
        {
            var humanDataList = await CommonUtils.GetHumanList(settings, subjectsRepository, logger, user, usersRepository);
            var humanDocumentsList = await CommonUtils.GetHumanDocuments(settings, subjectsRepository, logger, user, usersRepository);
            var humanData = new XElement("NaturalPersonSubject",
                new XAttribute("BirthDate", settings.HumanBirthDate.ToString("dd.MM.yyyy")));
            
            foreach (var item in humanDataList)
                humanData.Add(new XElement("Title", new XAttribute("LastName", item.LastName), new XAttribute("FirstName", item.FirstName), new XAttribute("MiddleName", item.MiddleName)));

            foreach (var item in humanDocumentsList)
                humanData.Add(new XElement("IdentificationDocument",
                    new XAttribute("DocTypeID", "1"),
                    new XAttribute("DocNum", item.Number),
                    new XAttribute("DocSer", item.Seria),
                    new XAttribute("DocDate", item.Date.ToString("dd.MM.yyyy"))));

            /*Забираем данные пользователя только выбранные по умолчанию 16.05.2023*/
            
            humanData = new XElement("NaturalPersonSubject",
                new XAttribute("BirthDate", settings.HumanBirthDate.ToString("dd.MM.yyyy")),
                new XElement("Title",
                    new XAttribute("LastName", settings.HumanLastName),
                    new XAttribute("FirstName", settings.HumanFirstName),
                    new XAttribute("MiddleName", settings.HumanMiddleName)),
                new XElement("IdentificationDocument",
                        new XAttribute("DocTypeID", "1"),
                        new XAttribute("DocNum", settings.DocumentNumber),
                        new XAttribute("DocSer", settings.DocumentSeries),
                        new XAttribute("DocDate", settings.DocumentDate.ToString("dd.MM.yyyy"))));





            return humanData;
        }
    }
}
