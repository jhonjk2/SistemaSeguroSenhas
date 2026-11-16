using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SistemaSeguroSenhas.Core.Interfaces;

public interface IEmailService
{
    /// <summary>
    /// Envia o código OTP de verificação para o destinatário.
    /// </summary>
    Task SendOtpEmailAsync(string recipientEmail, string otpCode);
}
