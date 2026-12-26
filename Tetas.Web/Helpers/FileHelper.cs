namespace Tetas.Web.Helpers
{
    using Microsoft.AspNetCore.Hosting;
    using Microsoft.AspNetCore.Http;
    using Microsoft.Extensions.Configuration;
    using SkiaSharp;
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading.Tasks;
    using Tetas.Domain.Entities;

    public class FileException : Exception
    {
        public FileException(string message) : base(message)
        {
        }
    }

    public class FileHelper : IFileHelper
    {
        public const int MaxFiles = 10;
        public const string PicturePrefix = "p";
        private const int MaxImageSide = 2000;
        private const int MaxImagePixels = 60_000_000;
        private const int PictureSide = 320;

        private static readonly Dictionary<string, string> Types = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [".jpg"] = "image/jpeg",
            [".jpeg"] = "image/jpeg",
            [".png"] = "image/png",
            [".webp"] = "image/webp",
            [".gif"] = "image/gif",
            [".pdf"] = "application/pdf",
            [".doc"] = "application/msword",
            [".docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            [".xls"] = "application/vnd.ms-excel",
            [".xlsx"] = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            [".ppt"] = "application/vnd.ms-powerpoint",
            [".pptx"] = "application/vnd.openxmlformats-officedocument.presentationml.presentation",
            [".odt"] = "application/vnd.oasis.opendocument.text",
            [".ods"] = "application/vnd.oasis.opendocument.spreadsheet",
            [".odp"] = "application/vnd.oasis.opendocument.presentation",
            [".txt"] = "text/plain",
            [".csv"] = "text/csv",
            [".zip"] = "application/zip",
            [".mp3"] = "audio/mpeg",
            [".m4a"] = "audio/mp4",
            [".ogg"] = "audio/ogg",
            [".wav"] = "audio/wav",
            [".mp4"] = "video/mp4"
        };

        private readonly string _root;
        private readonly long _maxBytes;
        private readonly long _maxTotalBytes;

        public FileHelper(IConfiguration configuration, IWebHostEnvironment environment)
        {
            var path = configuration["Storage:Path"];
            _root = Path.GetFullPath(Path.Combine(environment.ContentRootPath,
                string.IsNullOrWhiteSpace(path) ? "App_Data/archivos" : path));
            _maxBytes = configuration.GetValue("Storage:MaxMegabytes", 20) * 1024L * 1024L;
            _maxTotalBytes = configuration.GetValue("Storage:MaxTotalMegabytes", 60) * 1024L * 1024L;
            Directory.CreateDirectory(_root);
        }

        public string Accept => string.Join(",", Types.Keys);

        public string Validate(IReadOnlyCollection<IFormFile> files)
        {
            if (files == null || files.Count == 0)
            {
                return null;
            }

            if (files.Count > MaxFiles)
            {
                return $"Puedes adjuntar hasta {MaxFiles} archivos.";
            }

            foreach (var file in files)
            {
                var name = Path.GetFileName(file.FileName);
                if (file.Length == 0)
                {
                    return $"El archivo «{name}» está vacío.";
                }

                if (file.Length > _maxBytes)
                {
                    return $"«{name}» pesa más de {_maxBytes / 1024 / 1024} MB.";
                }

                if (!Types.ContainsKey(Path.GetExtension(name)))
                {
                    return $"No podemos aceptar el archivo «{name}». Usa fotos, PDF, documentos, audio o video.";
                }
            }

            return files.Sum(f => f.Length) > _maxTotalBytes
                ? $"Entre todos pesan más de {_maxTotalBytes / 1024 / 1024} MB. Envíalos en partes."
                : null;
        }

        public async Task<List<Attachment>> SaveAsync(IReadOnlyCollection<IFormFile> files, string ownerId)
        {
            var saved = new List<Attachment>();
            if (files == null)
            {
                return saved;
            }

            try
            {
                foreach (var file in files)
                {
                    saved.Add(await SaveOneAsync(file, ownerId));
                }
            }
            catch
            {
                Delete(saved.Select(x => x.Key));
                throw;
            }

            return saved;
        }

        private async Task<Attachment> SaveOneAsync(IFormFile file, string ownerId)
        {
            var name = Path.GetFileName(file.FileName);
            var extension = Path.GetExtension(name).ToLowerInvariant();
            var type = Types[extension];
            var attachment = new Attachment
            {
                Key = Guid.NewGuid().ToString("N"),
                FileName = Shorten(name),
                ContentType = type,
                OwnerId = ownerId,
                CreatedAt = DateTime.UtcNow
            };

            using var buffer = new MemoryStream();
            await file.CopyToAsync(buffer);
            var bytes = buffer.ToArray();

            if (!MatchesSignature(extension, bytes))
            {
                throw new FileException($"El archivo «{name}» está dañado o no es del tipo que dice ser.");
            }

            if (type.StartsWith("image/"))
            {
                using var bitmap = Decode(bytes) ?? throw new FileException($"No pudimos abrir la imagen «{name}».");

                if (type == "image/gif")
                {
                    attachment.Width = bitmap.Width;
                    attachment.Height = bitmap.Height;
                }
                else
                {
                    using var resized = Resize(bitmap, MaxImageSide);
                    attachment.Width = resized.Width;
                    attachment.Height = resized.Height;
                    attachment.ContentType = type == "image/png" ? "image/png" : "image/jpeg";
                    bytes = Encode(resized, attachment.ContentType == "image/png");
                    attachment.FileName = Path.ChangeExtension(attachment.FileName,
                        attachment.ContentType == "image/png" ? ".png" : ".jpg");
                }
            }

            attachment.Size = bytes.Length;
            await File.WriteAllBytesAsync(PathOf(attachment.Key), bytes);
            return attachment;
        }

        public async Task<string> SavePictureAsync(IFormFile file)
        {
            using var buffer = new MemoryStream();
            await file.CopyToAsync(buffer);

            using var bitmap = Decode(buffer.ToArray())
                               ?? throw new FileException("No pudimos abrir esa foto. Prueba con un JPG o PNG.");

            var side = Math.Min(bitmap.Width, bitmap.Height);
            var source = SKRectI.Create((bitmap.Width - side) / 2, (bitmap.Height - side) / 2, side, side);

            using var square = new SKBitmap(PictureSide, PictureSide);
            using (var canvas = new SKCanvas(square))
            using (var image = SKImage.FromBitmap(bitmap))
            {
                canvas.Clear(SKColors.White);
                canvas.DrawImage(image, source, SKRect.Create(PictureSide, PictureSide),
                    new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
            }

            var key = PicturePrefix + Guid.NewGuid().ToString("N");
            await File.WriteAllBytesAsync(PathOf(key), Encode(square, false));
            return key;
        }

        public Stream Open(string key)
        {
            var path = PathOf(key);
            return File.Exists(path) ? File.OpenRead(path) : null;
        }

        public void Delete(IEnumerable<string> keys)
        {
            foreach (var key in keys)
            {
                var path = PathOf(key);
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
        }

        private string PathOf(string key)
        {
            if (string.IsNullOrEmpty(key) || !key.All(char.IsAsciiLetterOrDigit))
            {
                return Path.Combine(_root, "no-existe");
            }

            return Path.Combine(_root, key);
        }

        private static string Shorten(string name)
        {
            var extension = Path.GetExtension(name);
            var stem = Path.GetFileNameWithoutExtension(name);
            return (stem.Length > 120 ? stem.Substring(0, 120) : stem) + extension;
        }

        private static bool MatchesSignature(string extension, byte[] bytes)
        {
            bool Starts(params byte[] signature) => bytes.Length >= signature.Length
                                                    && bytes.Take(signature.Length).SequenceEqual(signature);

            return extension switch
            {
                ".pdf" => Starts(0x25, 0x50, 0x44, 0x46),
                ".docx" or ".xlsx" or ".pptx" or ".odt" or ".ods" or ".odp" or ".zip" => Starts(0x50, 0x4B),
                ".doc" or ".xls" or ".ppt" => Starts(0xD0, 0xCF, 0x11, 0xE0),
                ".gif" => Starts(0x47, 0x49, 0x46, 0x38),
                _ => true
            };
        }

        private static SKBitmap Decode(byte[] bytes)
        {
            using var data = SKData.CreateCopy(bytes);
            using var codec = SKCodec.Create(data);
            if (codec == null || (long)codec.Info.Width * codec.Info.Height > MaxImagePixels)
            {
                return null;
            }

            var bitmap = SKBitmap.Decode(codec);
            return bitmap == null ? null : Straighten(bitmap, codec.EncodedOrigin);
        }

        private static SKBitmap Straighten(SKBitmap bitmap, SKEncodedOrigin origin)
        {
            var angle = origin switch
            {
                SKEncodedOrigin.RightTop or SKEncodedOrigin.LeftTop => 90,
                SKEncodedOrigin.BottomRight or SKEncodedOrigin.BottomLeft => 180,
                SKEncodedOrigin.LeftBottom or SKEncodedOrigin.RightBottom => 270,
                _ => 0
            };

            if (angle == 0)
            {
                return bitmap;
            }

            var swap = angle != 180;
            var rotated = new SKBitmap(swap ? bitmap.Height : bitmap.Width, swap ? bitmap.Width : bitmap.Height);
            using (var canvas = new SKCanvas(rotated))
            {
                canvas.Translate(rotated.Width / 2f, rotated.Height / 2f);
                canvas.RotateDegrees(angle);
                canvas.Translate(-bitmap.Width / 2f, -bitmap.Height / 2f);
                canvas.DrawBitmap(bitmap, 0, 0, new SKSamplingOptions(SKFilterMode.Linear));
            }

            bitmap.Dispose();
            return rotated;
        }

        private static SKBitmap Resize(SKBitmap bitmap, int maxSide)
        {
            var scale = Math.Min(1d, (double)maxSide / Math.Max(bitmap.Width, bitmap.Height));
            var info = new SKImageInfo(Math.Max(1, (int)(bitmap.Width * scale)), Math.Max(1, (int)(bitmap.Height * scale)));
            return bitmap.Resize(info, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
        }

        private static byte[] Encode(SKBitmap bitmap, bool png)
        {
            using var image = SKImage.FromBitmap(bitmap);
            using var data = png ? image.Encode(SKEncodedImageFormat.Png, 100) : image.Encode(SKEncodedImageFormat.Jpeg, 84);
            return data.ToArray();
        }
    }
}
