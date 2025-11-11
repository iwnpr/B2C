using System.IO;
using System.Threading.Tasks;

namespace Domain.Services
{
    public interface IHtml2PdfService
    {
        //Task<Stream> GetPdf(string serviceUrl, string input);
        Task<byte[]> GetPdf(string serviceUrl, string input);

        Task<string> GetPdfAsString(string serviceUrl, string input);


    }
}