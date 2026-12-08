using System.Linq;
using System.Net.Mail;
using System.Threading.Tasks;
using Domain.Models;

namespace Domain.Services
{
    public interface IHeskGate
    {
        Task<string> GetChatIssueIdAsync(long userId);
        Task<string> CreateIssueAsync(long userId, MailAddress email, string fullName, string subject, string text);
        Task<IQueryable<DbIssueModel>> GetIssuesAsync(long userId);
    }
}
