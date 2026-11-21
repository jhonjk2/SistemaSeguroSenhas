namespace SistemaSeguroSenhas.Core.Entities;

public class ShareToken
{
    public const int MaxFailedAttempts = 2;

    public Guid Id { get; private set; }
    public Guid SecretId { get; private set; }
    public Secret Secret { get; private set; } = null!;
    public string RecipientEmailHash { get; private set; } = string.Empty;
    public DateTime ExpiresAt { get; private set; }
    public bool IsUsed { get; private set; }
    public string? OtpHash { get; private set; }
    public DateTime? OtpExpiresAt { get; private set; }
    public int FailedAttempts { get; private set; }

    protected ShareToken() { }

    public ShareToken(Guid secretId, string recipientEmailHash, int expirationHours = 24)
    {
        Id = Guid.NewGuid();
        SecretId = secretId;
        RecipientEmailHash = recipientEmailHash;
        ExpiresAt = DateTime.UtcNow.AddHours(expirationHours);
        IsUsed = false;
        FailedAttempts = 0;
    }

    public void SetOtp(string otpHash, int validMinutes = 10)
    {
        OtpHash = otpHash;
        OtpExpiresAt = DateTime.UtcNow.AddMinutes(validMinutes);
    }

    /// <summary>
    /// Incrementa falhas. Retorna true se atingiu o limite (3) e deve destruir o segredo.
    /// </summary>
    public bool RegisterFailedAttempt()
    {
        FailedAttempts++;
        if (FailedAttempts >= MaxFailedAttempts)
        {
            IsUsed = true;
            return true;
        }
        return false;
    }

    public void MarkAsUsed()
    {
        IsUsed = true;
    }
}