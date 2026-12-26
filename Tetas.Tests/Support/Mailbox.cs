using System.Collections.Concurrent;
using Tetas.Web.Helpers;

namespace Tetas.Tests.Support;

public record Mail(string To, string Subject, string Url);

public class Mailbox : IMailHelper
{
    private readonly ConcurrentQueue<Mail> _mails = new();

    public bool CanDeliver { get; set; } = true;

    public IReadOnlyCollection<Mail> Mails => _mails;

    public Task<bool> SendMailAsync(string to, string subject, string title, string text, string buttonText, string buttonUrl)
    {
        _mails.Enqueue(new Mail(to, subject, buttonUrl));
        return Task.FromResult(true);
    }

    public Mail Last(string to, string subject)
    {
        return _mails.Last(m => m.To == to && m.Subject == subject);
    }
}
