using System.Security.Cryptography;
using System.Text;
using SistemaSeguroSenhas.Core.Interfaces;

namespace SistemaSeguroSenhas.Infrastructure.Cryptography;

public class AesEncryptionService : ICryptographyService
{
    private const int KeySize = 32;   // 256 bits
    private const int NonceSize = 12; // 96 bits (padrão recomendado para AES-GCM)
    private const int TagSize = 16;   // 128 bits

    public EncryptedPayloadDto Encrypt(string plainText, byte[] masterKey)
    {
        if (masterKey.Length != KeySize)
            throw new ArgumentException($"A chave mestra deve ter exatos {KeySize} bytes (256 bits).");

        byte[] plainBytes = Encoding.UTF8.GetBytes(plainText);
        byte[] nonce = new byte[NonceSize];
        byte[] tag = new byte[TagSize];
        byte[] cipherText = new byte[plainBytes.Length];

        // Preenche o nonce com bytes aleatórios criptograficamente seguros
        RandomNumberGenerator.Fill(nonce);

        using (var aes = new AesGcm(masterKey, TagSize))
        {
            aes.Encrypt(nonce, plainBytes, cipherText, tag);
        }

        return new EncryptedPayloadDto(
            Convert.ToBase64String(cipherText),
            Convert.ToBase64String(nonce),
            Convert.ToBase64String(tag)
        );
    }

    public string Decrypt(EncryptedPayloadDto payload, byte[] masterKey)
    {
        if (masterKey.Length != KeySize)
            throw new ArgumentException($"A chave mestra deve ter exatos {KeySize} bytes (256 bits).");

        byte[] cipherText = Convert.FromBase64String(payload.CipherText);
        byte[] nonce = Convert.FromBase64String(payload.Nonce);
        byte[] tag = Convert.FromBase64String(payload.Tag);
        byte[] plainBytes = new byte[cipherText.Length];

        using (var aes = new AesGcm(masterKey, TagSize))
        {
            // Tenta desencriptar e validar o carimbo de integridade (Tag).
            // Lança CryptographicException se a chave, nonce ou tag forem inválidos.
            aes.Decrypt(nonce, cipherText, tag, plainBytes);
        }

        return Encoding.UTF8.GetString(plainBytes);
    }
}