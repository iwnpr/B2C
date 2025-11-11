using Domain.Models;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace Domain.Services
{
    public interface ITlService
    {
        //Task UpdateDataAsync(long userId);

        Task UpdateDataAsync(long userId, Settings userSettings, XElement humanData, int clientId);

        //Task<string> GetTrafficLightAsync(long userId);

        Task<string> GetTrafficLightAsync(long userId, Settings userSettings, XElement humanData, int clientId);

        //Task<string> GetScoreValueAsync(long userId, int clientId);

        Task<string> GetScoreValueAsync(long userId, Settings userSettings, XElement humanData, int clientId);

        bool IsExpire(long userId, Settings userSettings);
    }
}