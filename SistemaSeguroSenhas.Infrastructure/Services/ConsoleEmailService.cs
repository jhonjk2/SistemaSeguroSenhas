using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using SistemaSeguroSenhas.Core.Interfaces;

namespace SistemaSeguroSenhas.Infrastructure.Services;

public class ConsoleEmailService : IEmailService
{
    private readonly ILogger<ConsoleEmailService> _logger;

    public ConsoleEmailService(ILogger<ConsoleEmailService> logger)
    {
        _logger = logger;
    }

    public Task SendOtpEmailAsync(string recipientEmail, string otpCode)
    {
        _logger.LogInformation("==================================================");
        _logger.LogInformation("[SIMULAÇÃO DE E-MAIL] Para: {Email}", recipientEmail);
        _logger.LogInformation("[CÓDIGO OTP DE ACESSO]: {Otp}", otpCode);
        _logger.LogInformation("==================================================");

        return Task.CompletedTask;
    }
}
