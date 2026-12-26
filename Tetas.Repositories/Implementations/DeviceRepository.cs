namespace Tetas.Repositories.Implementations
{
    using Contracts;
    using Domain.Entities;
    using Domain.Helpers;
    using Infraestructure;
    using Microsoft.EntityFrameworkCore;
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Security.Cryptography;
    using System.Text;
    using System.Threading.Tasks;
    using Tetas.Common.ViewModels;

    public class DeviceRepository : IDevice
    {
        private const int MaxPerUser = 10;

        private readonly ApplicationDbContext _context;

        public DeviceRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task SaveAsync(string userId, DeviceKind kind, string address, string publicKey = null, string secret = null)
        {
            var hash = Hash(address);
            var device = await _context.Devices.FirstOrDefaultAsync(d => d.AddressHash == hash);
            if (device == null)
            {
                device = new Device { Kind = kind, Address = address, AddressHash = hash };
                _context.Devices.Add(device);
            }

            device.UserId = userId;
            device.PublicKey = publicKey;
            device.Secret = secret;
            device.SeenAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            var extra = await _context.Devices
                .Where(d => d.UserId == userId)
                .OrderByDescending(d => d.SeenAt)
                .Skip(MaxPerUser)
                .Select(d => d.Id)
                .ToListAsync();
            await RemoveAsync(extra);
        }

        public async Task RemoveAsync(string userId, string address)
        {
            var hash = Hash(address);
            await _context.Devices.Where(d => d.UserId == userId && d.AddressHash == hash).ExecuteDeleteAsync();
        }

        public async Task RemoveAsync(IReadOnlyCollection<long> ids)
        {
            if (ids.Count > 0)
            {
                await _context.Devices.Where(d => ids.Contains(d.Id)).ExecuteDeleteAsync();
            }
        }

        public async Task<List<Device>> GetUnawareAsync(PushNotice notice)
        {
            var devices = _context.Devices.AsNoTracking()
                .Include(d => d.User)
                .Where(d => notice.UserIds.Contains(d.UserId) && !d.User.Closed);

            if (notice.MessageId.HasValue)
            {
                devices = devices.Where(_ => _context.ChatMessages.Any(m => m.Id == notice.MessageId && m.ReadAt == null && !m.Deleted));
            }
            else if (!notice.IsSummary)
            {
                devices = devices.Where(d => _context.Notifications.Any(n => n.RecipientId == d.UserId && n.Url == notice.Url && !n.IsRead));
            }

            return await devices.ToListAsync();
        }

        private static string Hash(string address)
        {
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(address)));
        }
    }
}
