namespace SistemaSeguroSenhas.Core.Entities;

public class Secret
{
    public Guid Id { get; private set; }
    public string CipherText { get; private set; } = string.Empty;
    public string Nonce { get; private set; } = string.Empty;
    public string Tag { get; private set; } = string.Empty;
    public string? PasswordSalt { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public bool RequiresAccessPassword => !string.IsNullOrEmpty(PasswordSalt);

    protected Secret() { }

    public Secret(string cipherText, string nonce, string tag, string? passwordSalt = null)
    {
        Id = Guid.NewGuid();
        CipherText = cipherText;
        Nonce = nonce;
        Tag = tag;
        PasswordSalt = passwordSalt;
        CreatedAt = DateTime.UtcNow;
    }
}