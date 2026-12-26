namespace Tetas.Web.Helpers
{
    using Microsoft.AspNetCore.Http;

    public class BrandOptions
    {
        public string Name { get; set; } = "Tetas";

        public string LegalName { get; set; }

        public string Owner => string.IsNullOrWhiteSpace(LegalName) ? Name : LegalName;

        public string ContactEmail { get; set; }

        public string UrlBase { get; set; }

        public string SourceUrl { get; set; }

        public string TimeZone { get; set; } = "America/Santo_Domingo";

        public string Culture { get; set; } = "es-DO";

        public string Link(HttpRequest request, string path)
        {
            var root = string.IsNullOrWhiteSpace(UrlBase) ? $"{request.Scheme}://{request.Host}" : UrlBase.TrimEnd('/');
            return root + path;
        }
    }
}
