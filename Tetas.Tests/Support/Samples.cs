using SkiaSharp;
using System.Text;

namespace Tetas.Tests.Support;

public static class Samples
{
    public static byte[] Picture(int width = 640, int height = 480)
    {
        using var bitmap = new SKBitmap(width, height);
        bitmap.Erase(SKColors.Teal);
        using var data = SKImage.FromBitmap(bitmap).Encode(SKEncodedImageFormat.Png, 90);
        return data.ToArray();
    }

    public static byte[] Pdf()
    {
        return Encoding.ASCII.GetBytes("%PDF-1.4\n1 0 obj<</Type/Catalog>>endobj\ntrailer<</Root 1 0 R>>\n%%EOF");
    }

    public static byte[] Html()
    {
        return Encoding.UTF8.GetBytes("<html><script>alert(document.cookie)</script></html>");
    }
}
