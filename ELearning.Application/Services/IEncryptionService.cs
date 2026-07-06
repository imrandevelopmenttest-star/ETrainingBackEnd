namespace ELearning.Application.Services;

public interface IEncryptionService
{
    EncryptedPayload Encrypt(string plainText);
    string Decrypt(EncryptedPayload payload);
}

public class EncryptedPayload
{
    public string Data { get; set; } = string.Empty;
}
