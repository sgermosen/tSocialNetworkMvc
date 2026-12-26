namespace Tetas.Web.Controllers.Api
{
    using Microsoft.AspNetCore.Mvc;
    using Microsoft.Extensions.Options;
    using System;
    using System.Threading.Tasks;
    using Tetas.Common.ViewModels;
    using Tetas.Repositories.Contracts;
    using Tetas.Web.Helpers;
    using Tetas.Web.Services;

    public class FilesApiController : ApiBaseController
    {
        private readonly IAttachment _attachments;
        private readonly ITicketHelper _tickets;
        private readonly BrandOptions _brand;

        public FilesApiController(IUserHelper userHelper, IAttachment attachments, ITicketHelper tickets,
            IOptions<BrandOptions> brand) : base(userHelper)
        {
            _attachments = attachments;
            _tickets = tickets;
            _brand = brand.Value;
        }

        [HttpPost("files/{key}/ticket")]
        public async Task<IActionResult> CreateTicket(string key)
        {
            var file = await _attachments.GetReadableAsync(key, UserId);
            if (file == null)
            {
                return Reject(Result.NotFound());
            }

            var path = $"/descargas/{_tickets.Create(file.Key, UserId)}/{Uri.EscapeDataString(file.FileName)}";
            return Ok(new TicketModel { Url = _brand.Link(Request, path) });
        }
    }
}
