using System.Linq;
using System.Net.Mail;
using System.Threading.Tasks;
using Domain.Models;

namespace Domain.Services
{
    public interface IRedmineGate
    {
        Task<string> GetChatIssueIdAsync(long userId);
        Task<string> CreateIssueAsync(long userId, MailAddress email, string fullName, string subject, string text);
        Task AddNoteAsync(string issueId, string message);
        Task<IQueryable<DbMessageModel>> GetNotesAsync(string issueId);
        Task<IQueryable<DbIssueModel>> GetIssuesAsync(long userId);
    }
}
