namespace SistemaSeguroSenhas.Core.Interfaces;

public interface IHashService
{
    // Gera um Hash com Salt para proteger e-mails e OTPs no banco de dados
    string HashWithSalt(string input, string salt);

    // Gera um Salt aleatório criptograficamente seguro
    string GenerateSalt();

    // Valida se o texto informado corresponde ao hash armazenado
    bool Verify(string input, string storedHash, string salt);
}