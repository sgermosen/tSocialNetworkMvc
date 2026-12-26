using System.Threading.Tasks;

namespace Tetas.Web.Helpers
{
    public interface IMailHelper
    {
        bool CanDeliver { get; }

        Task<bool> SendMailAsync(string to, string subject, string title, string text, string buttonText, string buttonUrl);
    }
}
