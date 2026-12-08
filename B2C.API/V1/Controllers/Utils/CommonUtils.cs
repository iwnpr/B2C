using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using B2C.API.V1.Models.ManageModels;
using Domain.Abstract;
using Domain.Models;
using Microsoft.Extensions.Logging;
using Serilog.Core;

namespace B2C.API.V1.Controllers.Utils
{
    public static class CommonUtils
    {
        public static async Task <List<RequestPeopleModel>> GetHumanList(
            Settings settings, 
            ISubjectsRepository subjectsRepository, 
            ILogger logger, 
            TdNaturalPersons user, 
            IUsersRepository usersRepository)
        {
            var result = new List<RequestPeopleModel>();

            IQueryable<DbHumanModel> humanList;

            try
            {
                humanList = await subjectsRepository.GetHumansAsync(user.HId);
            }
            catch (Exception ex)
            {
                logger.LogError(ex,
                    $"Method CommonUtils.GetHumanList Error. По данному HID возвращаются неправильные данные - HumanID:{user.HId}, Error Message: {ex.Message}");
                return result;
            }
            //если была ошибка при чтении БД
            if (humanList == null) return result;

            if (humanList.Count() != 0)
            {
                foreach (var human in humanList)
                {
                    var item = (RequestPeopleModel)human;

                    item.Default = item.FirstName == settings.HumanFirstName &&
                                   item.MiddleName == settings.HumanMiddleName &&
                                   item.LastName == settings.HumanLastName &&
                                   item.BirthDate == settings.HumanBirthDate;
                    //отсекаем одинаковые наборы
                    if (!result.Contains(item)) result.Add(item);
                }
            }
            else
            {
                logger.LogError(
                    $"Method RequestData.GetHumansAsync do not rerurn data. По данному HID не возвращаются данные - HumanID:{user.HId}, CommonUtils.GetHumanList.Line:56 ");

                //Ищем актуальный HID для этого пользователя
                long? actualHid = await subjectsRepository.GetActualHidAsync(user.HId);
                if (actualHid != null)
                {
                    //Если он отличается от текущего - сохраняем актуальный HID
                    if (user.HId != actualHid)
                    {
                        logger.LogError($"Меняем HID: {user.HId} на {actualHid}");
                        user.HId = actualHid;
                        await usersRepository.SaveNaturalPersonAsync(user);
                    }
                }

            }

            return result;
        }

        public static async Task<List<RequestDocumentModel>> GetHumanDocuments(
            Settings settings, 
            ISubjectsRepository subjectsRepository, 
            ILogger logger, TdNaturalPersons user, IUsersRepository usersRepository)
        {
            var result = new List<RequestDocumentModel>();

            IQueryable<DbDocumentModel> documentList;
            try
            {
                documentList = await subjectsRepository.GetDocumentsAsync(user.HId);
            }
            catch (Exception ex)
            {
                logger.LogError(ex,
                    $"Method CommonUtils.GetHumanList Error. По данному HID возвращаются неправильные паспортные данные - HumanID:{user.HId}, Error Message: {ex.Message}, Line:28");
                return result;
            }
            //если была ошибка при чтении БД
            if (documentList == null) return result;
            
            //Приложение падает при пустом списке. 30.01.2019 - просто устраняем.
            if (documentList.Count() != 0)
            {
                foreach (var document in documentList)
                {
                    var item = (RequestDocumentModel)document;

                    item.Default = item.Seria == settings.DocumentSeries &&
                                   item.Number == settings.DocumentNumber &&
                                   item.Date == settings.DocumentDate;
                    //отсекаем одинаковые наборы
                    if (!result.Contains(item)) result.Add(item);
                }
            }
            else
            { 
                logger.LogError($"Отсутствуют паспортные данные по пользователю с HID: {user.HId}");

                //Ищем актуальный HID для этого пользователя
                long? actualHid = await subjectsRepository.GetActualHidAsync(user.HId);
                if (actualHid != null)
                {
                    //Если он отличается от текущего - сохраняем актуальный HID
                    if(user.HId != actualHid)
                    {
                        logger.LogError($"Меняем HID: {user.HId} на {actualHid}");
                        user.HId = actualHid;
                        await usersRepository.SaveNaturalPersonAsync(user);
                    }
                }
            }

            return result;
        }
    }
}
