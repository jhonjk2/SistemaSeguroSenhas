using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SistemaSeguroSenhas.Core.Interfaces;

namespace SistemaSeguroSenhas.Infrastructure.Services;

public class SmtpEmailService : IEmailService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<SmtpEmailService> _logger;

    public SmtpEmailService(IConfiguration configuration, ILogger<SmtpEmailService> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task SendOtpEmailAsync(string recipientEmail, string otpCode)
    {
        var smtpServer = _configuration["EmailSettings:SmtpServer"]
            ?? throw new InvalidOperationException("SmtpServer não configurado.");
        var smtpPort = int.Parse(_configuration["EmailSettings:SmtpPort"] ?? "2525");
        var senderName = _configuration["EmailSettings:SenderName"] ?? "Cofre Efêmero";
        var senderEmail = _configuration["EmailSettings:SenderEmail"] ?? "noreply@cofreefemeromail.com";
        var username = _configuration["EmailSettings:Username"]
            ?? throw new InvalidOperationException("Username SMTP não configurado.");
        var password = _configuration["EmailSettings:Password"]
            ?? throw new InvalidOperationException("Password SMTP não configurada.");

        using var client = new SmtpClient(smtpServer, smtpPort)
        {
            Credentials = new NetworkCredential(username, password),
            EnableSsl = true
        };

        var mailMessage = new MailMessage
        {
            From = new MailAddress(senderEmail, senderName),
            Subject = "🔐 O seu código de verificação (OTP) - Cofre Efêmero",
            IsBodyHtml = true,
            Body = $@"
                <div style='font-family: Arial, sans-serif; max-width: 480px; margin: 0 auto; padding: 24px; background-color: #0f172a; color: #f8fafc; border-radius: 12px;'>
                    <h2 style='color: #38bdf8; margin-top: 0;'>🛡️ Verificação de Segurança</h2>
                    <p style='color: #cbd5e1; font-size: 15px;'>Recebemos um pedido para aceder a uma senha partilhada consigo.</p>
                    <p style='color: #cbd5e1; font-size: 15px;'>Utilize o código de uso único abaixo (válido por <strong>10 minutos</strong>):</p>
                    <div style='background-color: #1e293b; border: 1px dashed #10b981; padding: 16px; text-align: center; border-radius: 8px; margin: 20px 0;'>
                        <span style='font-size: 28px; font-weight: bold; letter-spacing: 8px; color: #10b981;'>{otpCode}</span>
                    </div>
                    <p style='color: #94a3b8; font-size: 12px;'>⚠️ Após a visualização, a senha será destruída permanentemente do servidor.</p>
                </div>"
        };

        mailMessage.To.Add(recipientEmail);

        try
        {
            await client.SendMailAsync(mailMessage);
            _logger.LogInformation("E-mail OTP enviado com sucesso para {Email}", recipientEmail);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Falha ao enviar e-mail OTP via SMTP para {Email}", recipientEmail);
            throw;
        }
    }
}