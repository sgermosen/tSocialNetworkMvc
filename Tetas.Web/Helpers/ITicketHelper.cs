namespace Tetas.Web.Helpers
{
    public interface ITicketHelper
    {
        string Create(string key, string userId);

        (string Key, string UserId) Read(string ticket);
    }
}
