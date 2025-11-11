using System;
using System.Threading.Tasks;

namespace Domain.Services
{
    public interface IOrderAsyncSaver
    {
        Task SaveOrderAsync(Guid id, object result);

        ///// <summary>
        ///// Асинхронная перезапись даты
        ///// </summary>
        ///// <param name="id"></param>
        ///// <param name="inputData"></param>
        ///// <returns></returns>
        //Task UpdateInsertedAsync(Guid id, string inputData);

        /// <summary>
        /// Синхронная перезапись даты
        /// </summary>
        /// <param name="id"></param>
        /// <param name="inputData"></param>
        void UpdateInserted(Guid id, string inputData);

        Task SaveErrorAsync(Guid id, object result, string errMessage);

        Task InsertOldOrderAsync(object result, long userId, short serviceId, string serviceName, string resultType, long? ticketId);
    }
}