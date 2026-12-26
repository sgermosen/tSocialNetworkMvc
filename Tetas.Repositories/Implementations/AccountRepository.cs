namespace Tetas.Repositories.Implementations
{
    using Contracts;
    using Domain.Entities;
    using Domain.Helpers;
    using Infraestructure;
    using Microsoft.EntityFrameworkCore;
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading.Tasks;

    public class AccountRepository : IAccount
    {
        private readonly ApplicationDbContext _context;

        public AccountRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<string>> CloseAsync(ApplicationUser user)
        {
            var id = user.Id;
            using var transaction = await _context.Database.BeginTransactionAsync();

            var staffGroups = await _context.GroupMembers
                .Where(m => m.UserId == id && (m.MemberType == MemberType.Admin || m.MemberType == MemberType.Moderator))
                .Select(m => m.GroupId)
                .ToListAsync();

            var files = await _context.Attachments
                .Where(a => a.OwnerId == id
                            && !(a.PostId != null && a.Post.GroupId != null && staffGroups.Contains(a.Post.GroupId.Value))
                            && !(a.AssignmentId != null))
                .ToListAsync();

            var keys = files.Select(a => a.Key).ToList();
            if (!string.IsNullOrEmpty(user.PictureUrl))
            {
                keys.Add(Path.GetFileName(user.PictureUrl));
            }

            _context.Attachments.RemoveRange(files);
            await _context.SaveChangesAsync();

            await _context.Posts
                .Where(p => p.OwnerId == id && (p.GroupId == null || !staffGroups.Contains(p.GroupId.Value)))
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.Deleted, true).SetProperty(p => p.Body, "").SetProperty(p => p.Name, ""));
            await _context.PostComments.Where(c => c.OwnerId == id)
                .ExecuteUpdateAsync(s => s.SetProperty(c => c.Deleted, true).SetProperty(c => c.Body, ""));
            await _context.ChatMessages.Where(m => m.SenderId == id)
                .ExecuteUpdateAsync(s => s.SetProperty(m => m.Deleted, true).SetProperty(m => m.Body, (string)null));

            await _context.QuizAnswers.Where(a => a.Attempt.UserId == id).ExecuteDeleteAsync();
            await _context.QuizAttempts.Where(a => a.UserId == id).ExecuteDeleteAsync();
            await _context.Submissions.Where(s => s.StudentId == id).ExecuteDeleteAsync();
            await _context.Reactions.Where(r => r.OwnerId == id).ExecuteDeleteAsync();
            await _context.PostReads.Where(r => r.UserId == id).ExecuteDeleteAsync();
            await _context.UserBlocks.Where(b => b.BlockerId == id || b.BlockedId == id).ExecuteDeleteAsync();
            await _context.Notifications.Where(n => n.RecipientId == id || n.ActorId == id).ExecuteDeleteAsync();
            await _context.RefreshTokens.Where(t => t.UserId == id).ExecuteDeleteAsync();
            await _context.Devices.Where(d => d.UserId == id).ExecuteDeleteAsync();

            await _context.Groups.Where(g => g.OwnerId == id)
                .ExecuteUpdateAsync(s => s.SetProperty(g => g.Archived, true).SetProperty(g => g.CodeEnabled, false));
            await _context.GroupMembers.Where(m => m.UserId == id && m.Group.OwnerId != id).ExecuteDeleteAsync();

            var alias = $"eliminada-{Guid.NewGuid():N}@cuenta.invalid";
            user.Name = "Cuenta";
            user.Lastname = "eliminada";
            user.NickName = null;
            user.Bio = null;
            user.PictureUrl = null;
            user.PhoneNumber = null;
            user.Email = alias;
            user.NormalizedEmail = alias.ToUpperInvariant();
            user.UserName = alias;
            user.NormalizedUserName = alias.ToUpperInvariant();
            user.EmailConfirmed = false;
            user.PasswordHash = null;
            user.SecurityStamp = Guid.NewGuid().ToString("N");
            user.OfficeHoursEnabled = false;
            user.LockoutEnabled = true;
            user.LockoutEnd = DateTimeOffset.MaxValue;
            user.Closed = true;

            _context.Update(user);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return keys;
        }

        public async Task<RefreshToken> AddRefreshTokenAsync(string userId, string tokenHash, int days)
        {
            var token = new RefreshToken
            {
                UserId = userId,
                TokenHash = tokenHash,
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddDays(days)
            };
            _context.RefreshTokens.Add(token);
            await _context.SaveChangesAsync();
            return token;
        }

        public async Task<RefreshToken> GetRefreshTokenAsync(string tokenHash)
        {
            return await _context.RefreshTokens
                .Include(t => t.User)
                .FirstOrDefaultAsync(t => t.TokenHash == tokenHash);
        }

        public async Task RevokeRefreshTokensAsync(string userId, string onlyHash = null)
        {
            var now = DateTime.UtcNow;
            await _context.RefreshTokens
                .Where(t => t.UserId == userId && t.RevokedAt == null && (onlyHash == null || t.TokenHash == onlyHash))
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now));

            if (onlyHash == null)
            {
                await _context.Devices.Where(d => d.UserId == userId).ExecuteDeleteAsync();
            }
        }
    }
}
