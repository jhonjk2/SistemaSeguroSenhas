using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SistemaSeguroSenhas.Core.Interfaces;

namespace SistemaSeguroSenhas.Infrastructure.Services;

public class SmtpEmailService : IEmailService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<SmtpEmailService> _logger;
    private static readonly HttpClient _httpClient = new();

    public SmtpEmailService(IConfiguration configuration, ILogger<SmtpEmailService> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task SendOtpEmailAsync(string recipientEmail, string otpCode)
    {
        var apiKey = _configuration["EmailSettings:Password"]
            ?? throw new InvalidOperationException("API Key do Brevo não configurada.");
        var senderName = _configuration["EmailSettings:SenderName"] ?? "KryptoZero";
        var senderEmail = _configuration["EmailSettings:SenderEmail"] ?? "jhonbrito.moraes@gmail.com";

        var htmlBody = $@"
            <div style='font-family: Arial, sans-serif; max-width: 480px; margin: 0 auto; padding: 24px; background-color: #0f172a; color: #f8fafc; border-radius: 12px;'>
                <h2 style='color: #38bdf8; margin-top: 0;'>🛡️ Verificação de Segurança - KryptoZero</h2>
                <p style='color: #cbd5e1; font-size: 15px;'>Recebemos um pedido para aceder a uma senha partilhada consigo.</p>
                <p style='color: #cbd5e1; font-size: 15px;'>Utilize o código de uso único abaixo (válido por <strong>10 minutos</strong>):</p>
                <div style='background-color: #1e293b; border: 1px dashed #10b981; padding: 16px; text-align: center; border-radius: 8px; margin: 20px 0;'>
                    <span style='font-size: 28px; font-weight: bold; letter-spacing: 8px; color: #10b981;'>{otpCode}</span>
                </div>
                <p style='color: #94a3b8; font-size: 12px;'>⚠️ Após a visualização, a senha será destruída permanentemente do servidor.</p>
            </div>";

        var payload = new
        {
            sender = new { name = senderName, email = senderEmail },
            to = new[] { new { email = recipientEmail } },
            subject = "🔐 O seu código de verificação (OTP) - KryptoZero",
            htmlContent = htmlBody
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.resend.com/emails");
        request.RequestUri = new Uri("https://api.brevo.com/v3/smtp/email");
        request.Headers.Add("api-key", apiKey);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

        try
        {
            var response = await _httpClient.SendAsync(request);
            var responseBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Erro da API Brevo ({StatusCode}): {Body}", response.StatusCode, responseBody);
                throw new InvalidOperationException($"Falha ao enviar e-mail: {responseBody}");
            }

            _logger.LogInformation("E-mail OTP enviado com sucesso via Brevo para {Email}", recipientEmail);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Falha ao enviar e-mail OTP para {Email}", recipientEmail);
            throw;
        }
    }
}