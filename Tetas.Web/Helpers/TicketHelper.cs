namespace Tetas.Web.Helpers
{
    using Microsoft.AspNetCore.DataProtection;
    using System;
    using System.Security.Cryptography;

    public class TicketHelper : ITicketHelper
    {
        private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(5);

        private readonly ITimeLimitedDataProtector _protector;

        public TicketHelper(IDataProtectionProvider provider)
        {
            _protector = provider.CreateProtector("Tetas.Descargas").ToTimeLimitedDataProtector();
        }

        public string Create(string key, string userId)
        {
            return _protector.Protect($"{key}|{userId}", Lifetime);
        }

        public (string Key, string UserId) Read(string ticket)
        {
            try
            {
                var parts = _protector.Unprotect(ticket).Split('|');
                return (parts[0], parts[1]);
            }
            catch (CryptographicException)
            {
                return (null, null);
            }
        }
    }
}
