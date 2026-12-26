namespace Tetas.Web.Services.Push
{
    using System.Threading;
    using System.Threading.Tasks;
    using Tetas.Common.ViewModels;
    using Tetas.Domain.Entities;
    using Tetas.Domain.Helpers;

    public interface IPushSender
    {
        DeviceKind Kind { get; }

        Task<bool> SendAsync(Device device, PushNotice notice, CancellationToken token);
    }
}
