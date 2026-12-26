namespace Tetas.Web.Services.Push
{
    using Microsoft.AspNetCore.WebUtilities;
    using Microsoft.Extensions.Configuration;
    using Microsoft.Extensions.Hosting;
    using System;
    using System.IO;
    using System.Linq;
    using System.Security.Cryptography;

    public class PushKeys
    {
        public PushKeys(IConfiguration configuration, IHostEnvironment environment)
        {
            PublicKey = configuration["Push:PublicKey"];
            PrivateKey = configuration["Push:PrivateKey"];
            if (!string.IsNullOrWhiteSpace(PublicKey) && !string.IsNullOrWhiteSpace(PrivateKey))
            {
                return;
            }

            var path = configuration["Push:KeyPath"];
            path = Path.Combine(environment.ContentRootPath, string.IsNullOrWhiteSpace(path) ? "App_Data/avisos.key" : path);
            if (!File.Exists(path))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllLines(path, CreateKeys());
                if (!OperatingSystem.IsWindows())
                {
                    File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
                }
            }

            var keys = File.ReadAllLines(path);
            PublicKey = keys[0];
            PrivateKey = keys[1];
        }

        public string PublicKey { get; }

        public string PrivateKey { get; }

        private static string[] CreateKeys()
        {
            using var pair = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            var key = pair.ExportParameters(true);
            var point = new byte[] { 4 }.Concat(key.Q.X).Concat(key.Q.Y).ToArray();

            return new[] { WebEncoders.Base64UrlEncode(point), WebEncoders.Base64UrlEncode(key.D) };
        }
    }
}
