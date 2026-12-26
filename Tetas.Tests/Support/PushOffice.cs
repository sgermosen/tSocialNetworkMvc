using System.Collections.Concurrent;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;

namespace Tetas.Tests.Support;

public record Delivery(string Endpoint, string Scheme, string Token, string Key, JsonElement Content);

public class PushOffice : HttpMessageHandler
{
    private readonly ConcurrentDictionary<string, Subscriber> _subscribers = new();

    public ConcurrentQueue<Delivery> Deliveries { get; } = new();

    public Subscriber Subscribe(string host = "fcm.googleapis.com")
    {
        var subscriber = new Subscriber($"https://{host}/fcm/send/{Guid.NewGuid():N}");
        _subscribers[subscriber.Endpoint] = subscriber;
        return subscriber;
    }

    public List<Delivery> For(Subscriber subscriber)
    {
        return Deliveries.Where(d => d.Endpoint == subscriber.Endpoint).ToList();
    }

    public async Task<Delivery> WaitAsync(Subscriber subscriber, int number = 1)
    {
        for (var i = 0; i < 100; i++)
        {
            var received = For(subscriber);
            if (received.Count >= number)
            {
                return received[number - 1];
            }

            await Task.Delay(50);
        }

        throw new TimeoutException($"No llegó el aviso {number}");
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var endpoint = request.RequestUri!.AbsoluteUri;
        if (!_subscribers.TryGetValue(endpoint, out var subscriber) || subscriber.Gone)
        {
            return new HttpResponseMessage(HttpStatusCode.Gone);
        }

        var body = await request.Content!.ReadAsByteArrayAsync(cancellationToken);
        var values = request.Headers.Authorization!.Parameter!.Split(',')
            .Select(p => p.Trim().Split('=', 2)).ToDictionary(p => p[0], p => p[1]);

        Deliveries.Enqueue(new Delivery(endpoint, request.Headers.Authorization.Scheme, values["t"], values["k"],
            JsonDocument.Parse(subscriber.Open(body)).RootElement));
        return new HttpResponseMessage(HttpStatusCode.Created);
    }
}

public class Subscriber
{
    private readonly ECDiffieHellman _keys = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256);
    private readonly byte[] _secret = RandomNumberGenerator.GetBytes(16);
    private readonly byte[] _public;

    public Subscriber(string endpoint)
    {
        Endpoint = endpoint;
        var point = _keys.ExportParameters(false).Q;
        _public = new byte[] { 4 }.Concat(point.X!).Concat(point.Y!).ToArray();
    }

    public string Endpoint { get; }

    public bool Gone { get; set; }

    public (string, string?)[] Fields =>
    [
        ("Endpoint", Endpoint), ("PublicKey", WebEncoders.Base64UrlEncode(_public)), ("Secret", WebEncoders.Base64UrlEncode(_secret))
    ];

    public string Open(byte[] body)
    {
        var salt = body[..16];
        var senderKey = body[21..(21 + body[20])];
        var sealedText = body[(21 + body[20])..];

        using var sender = ECDiffieHellman.Create(new ECParameters
        {
            Curve = ECCurve.NamedCurves.nistP256,
            Q = new ECPoint { X = senderKey[1..33], Y = senderKey[33..65] }
        });

        var shared = _keys.DeriveRawSecretAgreement(sender.PublicKey);
        var info = Encoding.ASCII.GetBytes("WebPush: info\0").Concat(_public).Concat(senderKey).ToArray();
        var material = HKDF.DeriveKey(HashAlgorithmName.SHA256, shared, 32, _secret, info);
        var key = HKDF.DeriveKey(HashAlgorithmName.SHA256, material, 16, salt, Encoding.ASCII.GetBytes("Content-Encoding: aes128gcm\0"));
        var nonce = HKDF.DeriveKey(HashAlgorithmName.SHA256, material, 12, salt, Encoding.ASCII.GetBytes("Content-Encoding: nonce\0"));

        var text = new byte[sealedText.Length - 16];
        using var cipher = new AesGcm(key, 16);
        cipher.Decrypt(nonce, sealedText[..^16], sealedText[^16..], text);
        return Encoding.UTF8.GetString(text).TrimEnd('\0').TrimEnd('\u0002');
    }
}
