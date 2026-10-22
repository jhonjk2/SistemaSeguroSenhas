namespace SistemaSeguroSenhas.Core.Entities;

public class ShareToken
{
    // Este ID é o próprio GUID que vai na URL do Link/QR Code
    public Guid Id { get; private set; }

    // Chave estrangeira ligando o token à senha correspondente
    public Guid SecretId { get; private set; }
    public Secret Secret { get; private set; } = null!;

    // Hash do e-mail do destinatário (protege a privacidade do e-mail no banco)
    public string RecipientEmailHash { get; private set; } = string.Empty;

    // Data de expiração do link (ex: 24h ou 48h após a criação)
    public DateTime ExpiresAt { get; private set; }

    // Controla se a senha já foi acessada (mecanismo de leitura única)
    public bool IsUsed { get; private set; }

    // Hash do código de confirmação (OTP de 6 dígitos) enviado ao e-mail
    public string? OtpHash { get; private set; }

    // Data limite para o usuário digitar o OTP enviado
    public DateTime? OtpExpiresAt { get; private set; }

    protected ShareToken() { }

    public ShareToken(Guid secretId, string recipientEmailHash, int expirationHours = 24)
    {
        Id = Guid.NewGuid();
        SecretId = secretId;
        RecipientEmailHash = recipientEmailHash;
        ExpiresAt = DateTime.UtcNow.AddHours(expirationHours);
        IsUsed = false;
    }
    
    // metodo para registrar a geração de um novo OTP
    public void SetOtp(string otpHash, int validMinutes = 10)
    {
        OtpHash = otpHash;
        OtpExpiresAt = DateTime.UtcNow.AddMinutes(validMinutes);
    }

    // esse metodo sera usado para apagar o token depois a leitura da senha
    public void MarkAsUsed()
    {
        IsUsed = true;
    }
}