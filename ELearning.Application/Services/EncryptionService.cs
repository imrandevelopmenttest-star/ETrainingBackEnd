using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;

namespace ELearning.Application.Services;

public class EncryptionService : IEncryptionService
{
    private readonly byte[] _key;
    private const int IvLength = 12;
    private const int TagLength = 16;

    public EncryptionService(IConfiguration configuration)
    {
        var keyString = configuration["Encryption:Key"] ?? "YourSecure32CharacterKeyHere!!";
        _key = Encoding.UTF8.GetBytes(keyString.PadRight(32, '0')[..32]);
    }

    public EncryptedPayload Encrypt(string plainText)
    {
        using var aes = new AesGcm(_key, TagLength);

        var nonce = new byte[IvLength];
        RandomNumberGenerator.Fill(nonce);

        var plainBytes = Encoding.UTF8.GetBytes(plainText);
        var ciphertext = new byte[plainBytes.Length];
        var tag = new byte[TagLength];

        aes.Encrypt(nonce, plainBytes, ciphertext, tag);

        // Combine: IV (12 bytes) + ciphertext + tag (16 bytes)
        var combined = new byte[nonce.Length + ciphertext.Length + tag.Length];
        Buffer.BlockCopy(nonce, 0, combined, 0, nonce.Length);
        Buffer.BlockCopy(ciphertext, 0, combined, nonce.Length, ciphertext.Length);
        Buffer.BlockCopy(tag, 0, combined, nonce.Length + ciphertext.Length, tag.Length);

        return new EncryptedPayload
        {
            Data = Convert.ToBase64String(combined)
        };
    }

    public string Decrypt(EncryptedPayload payload)
    {
        var combined = Convert.FromBase64String(payload.Data);

        // Extract IV (first 12 bytes), ciphertext (middle), and tag (last 16 bytes)
        var nonce = new byte[IvLength];
        var tag = new byte[TagLength];
        var ciphertext = new byte[combined.Length - IvLength - TagLength];

        Buffer.BlockCopy(combined, 0, nonce, 0, IvLength);
        Buffer.BlockCopy(combined, IvLength, ciphertext, 0, ciphertext.Length);
        Buffer.BlockCopy(combined, combined.Length - TagLength, tag, 0, TagLength);

        using var aes = new AesGcm(_key, TagLength);
        var plainBytes = new byte[ciphertext.Length];

        aes.Decrypt(nonce, ciphertext, tag, plainBytes);

        return Encoding.UTF8.GetString(plainBytes);
    }
}
