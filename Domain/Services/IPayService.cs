using System;
using System.Threading.Tasks;
using System.Xml;

namespace Domain.Services
{
    public interface IPayService
    {
        Task<XmlDocument> StartTransactionAsync(string remoteAdress, decimal amount, double userId, string serviceName, string ecomServiceName, string redirectUrl, int clientId);
    }
}