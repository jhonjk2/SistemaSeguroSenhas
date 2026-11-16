namespace SistemaSeguroSenhas.Core.Interfaces;

public interface ICryptographyService
{
    // Criptografa o texto limpo e devolve o texto cifrado, nonce e tag do AES-GCM
    EncryptedPayloadDto Encrypt(string plainText, byte[] masterKey);

    // depois de ultilizar a chave, vai desencriptar o texto cifrado e devolver o texto limpo
    string Decrypt(EncryptedPayloadDto payload, byte[] masterKey);
}

public record EncryptedPayloadDto(string CipherText, string Nonce, string Tag);

