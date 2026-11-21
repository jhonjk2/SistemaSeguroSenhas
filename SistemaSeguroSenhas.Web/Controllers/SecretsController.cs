using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemaSeguroSenhas.Core.Entities;
using SistemaSeguroSenhas.Core.Interfaces;
using SistemaSeguroSenhas.Infrastructure.Persistence;
using SistemaSeguroSenhas.Web.DTOs;

namespace SistemaSeguroSenhas.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SecretsController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ICryptographyService _cryptoService;
    private readonly IHashService _hashService;
    private readonly IQrCodeService _qrCodeService;
    private readonly IEmailService _emailService;
    private readonly byte[] _masterKey;

    public SecretsController(
        AppDbContext context,
        ICryptographyService cryptoService,
        IHashService hashService,
        IQrCodeService qrCodeService,
        IEmailService emailService,
        IConfiguration configuration)
    {
        _context = context;
        _cryptoService = cryptoService;
        _hashService = hashService;
        _qrCodeService = qrCodeService;
        _emailService = emailService;

        var keyBase64 = configuration["Security:MasterKeyBase64"]
            ?? throw new InvalidOperationException("MasterKey não configurada.");
        _masterKey = Convert.FromBase64String(keyBase64);
    }

    /// <summary>
    /// 1. Encripta a senha (com 2ª camada opcional), cria o token e gera o QR Code.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> CreateSecret([FromBody] CreateSecretRequest request)
    {
        string payloadToEncrypt = request.PlainTextPassword;
        string? passwordSaltBase64 = null;

        // 2ª Camada de Encriptação (Zero-Knowledge) se o remetente definiu palavra-passe combinada
        if (!string.IsNullOrWhiteSpace(request.AccessPassword))
        {
            byte[] saltBytes = RandomNumberGenerator.GetBytes(16);
            passwordSaltBase64 = Convert.ToBase64String(saltBytes);
            byte[] userDerivedKey = DeriveKeyFromPassword(request.AccessPassword.Trim(), saltBytes);

            var innerEncrypted = _cryptoService.Encrypt(request.PlainTextPassword, userDerivedKey);
            payloadToEncrypt = $"{innerEncrypted.CipherText}:{innerEncrypted.Nonce}:{innerEncrypted.Tag}";
        }

        // 1ª Camada de Encriptação (MasterKey do Servidor)
        var encrypted = _cryptoService.Encrypt(payloadToEncrypt, _masterKey);
        var secret = new Secret(encrypted.CipherText, encrypted.Nonce, encrypted.Tag, passwordSaltBase64);

        string emailCombinedHash = CreateSaltedHash(request.RecipientEmail.Trim().ToLower());
        var shareToken = new ShareToken(secret.Id, emailCombinedHash, request.ExpirationHours);

        _context.Secrets.Add(secret);
        _context.ShareTokens.Add(shareToken);
        await _context.SaveChangesAsync();

        // Garante HTTPS em produção (Render) e mantém o scheme local em localhost
        string scheme = Request.Host.Host.Contains("localhost", StringComparison.OrdinalIgnoreCase)
            ? Request.Scheme
            : "https";
        string shareUrl = $"{scheme}://{Request.Host}/acesso.html?token={shareToken.Id}";
        byte[] qrBytes = _qrCodeService.GenerateQrCodePng(shareUrl);

        return Ok(new
        {
            TokenId = shareToken.Id,
            ShareUrl = shareUrl,
            ExpiresAt = shareToken.ExpiresAt,
            QrCodeBase64 = $"data:image/png;base64,{Convert.ToBase64String(qrBytes)}"
        });
    }

    /// <summary>
    /// 2. Destinatário informa o e-mail para receber o código OTP de 6 dígitos.
    /// </summary>
    [HttpPost("{tokenId:guid}/request-otp")]
    public async Task<IActionResult> RequestOtp(Guid tokenId, [FromBody] RequestOtpRequest request)
    {
        var token = await _context.ShareTokens
            .Include(t => t.Secret)
            .FirstOrDefaultAsync(t => t.Id == tokenId);

        if (token == null || token.Secret == null)
            return NotFound(new { Message = "Link inválido, inexistente ou já destruído." });

        if (token.IsUsed)
            return BadRequest(new { Message = "Este link já foi utilizado." });

        if (DateTime.UtcNow > token.ExpiresAt)
            return BadRequest(new { Message = "Este link expirou." });

        if (!VerifySaltedHash(request.RecipientEmail.Trim().ToLower(), token.RecipientEmailHash))
            return Unauthorized(new { Message = "E-mail não autorizado para este link." });

        string otpCode = RandomNumberGenerator.GetInt32(100000, 999999).ToString();
        string otpCombinedHash = CreateSaltedHash(otpCode);

        token.SetOtp(otpCombinedHash, validMinutes: 10);
        await _context.SaveChangesAsync();

        await _emailService.SendOtpEmailAsync(request.RecipientEmail, otpCode);

        return Ok(new
        {
            Message = "Código OTP enviado para o e-mail informado (válido por 10 minutos).",
            RequiresAccessPassword = !string.IsNullOrEmpty(token.Secret.PasswordSalt)
        });
    }

    /// <summary>
    /// 3. Valida OTP (+ palavra-passe combinada se existir), destrói após 2 falhas e revela 1 única vez.
    /// </summary>
    [HttpPost("{tokenId:guid}/reveal")]
    public async Task<IActionResult> RevealSecret(Guid tokenId, [FromBody] AccessSecretRequest request)
    {
        var token = await _context.ShareTokens
            .Include(t => t.Secret)
            .FirstOrDefaultAsync(t => t.Id == tokenId);

        if (token == null || token.Secret == null)
            return NotFound(new { Message = "Link inválido, inexistente ou já destruído." });

        if (token.IsUsed)
            return BadRequest(new { Message = "Este link já foi utilizado e destruído." });

        if (DateTime.UtcNow > token.ExpiresAt)
            return BadRequest(new { Message = "Este link expirou." });

        if (string.IsNullOrEmpty(token.OtpHash) || token.OtpExpiresAt == null)
            return BadRequest(new { Message = "Nenhum código OTP foi solicitado para este link." });

        if (DateTime.UtcNow > token.OtpExpiresAt)
            return BadRequest(new { Message = "O código OTP expirou. Solicite um novo código." });

        // Valida o código OTP (máximo 2 tentativas antes da autodestruição)
        if (!VerifySaltedHash(request.OtpCode.Trim(), token.OtpHash))
        {
            return await HandleFailedAttemptAsync(token, "Código OTP inválido.");
        }

        // Desencripta a 1ª camada (MasterKey)
        var outerPayload = new EncryptedPayloadDto(token.Secret.CipherText, token.Secret.Nonce, token.Secret.Tag);
        string decryptedPassword = _cryptoService.Decrypt(outerPayload, _masterKey);

        // Se houver 2ª camada (PasswordSalt preenchido), desencripta com a palavra-passe combinada
        if (!string.IsNullOrEmpty(token.Secret.PasswordSalt))
        {
            if (string.IsNullOrWhiteSpace(request.AccessPassword))
                return BadRequest(new { Message = "Este segredo exige a palavra-passe combinada com o remetente." });

            try
            {
                var parts = decryptedPassword.Split(':');
                if (parts.Length != 3)
                    throw new CryptographicException("Formato de payload interno inválido.");

                byte[] saltBytes = Convert.FromBase64String(token.Secret.PasswordSalt);
                byte[] userDerivedKey = DeriveKeyFromPassword(request.AccessPassword.Trim(), saltBytes);

                var innerPayload = new EncryptedPayloadDto(parts[0], parts[1], parts[2]);
                decryptedPassword = _cryptoService.Decrypt(innerPayload, userDerivedKey);
            }
            catch
            {
                return await HandleFailedAttemptAsync(token, "Palavra-passe combinada incorreta.");
            }
        }

        // Sucesso: marca como usado e apaga o registo criptografado imediatamente (Zero-Retention)
        token.MarkAsUsed();
        _context.Secrets.Remove(token.Secret);
        await _context.SaveChangesAsync();

        return Ok(new
        {
            Password = decryptedPassword,
            Warning = "Esta senha foi removida permanentemente do servidor."
        });
    }

    private async Task<IActionResult> HandleFailedAttemptAsync(ShareToken token, string reason)
    {
        bool destroyed = token.RegisterFailedAttempt(maxAttempts: 2);

        if (destroyed)
        {
            _context.Secrets.Remove(token.Secret);
            await _context.SaveChangesAsync();
            return Unauthorized(new
            {
                Message = $"{reason} Limite de 2 tentativas excedido: o segredo foi destruído permanentemente."
            });
        }

        await _context.SaveChangesAsync();
        return Unauthorized(new
        {
            Message = $"{reason} Atenção: resta apenas 1 tentativa antes da autodestruição do segredo."
        });
    }

    private static byte[] DeriveKeyFromPassword(string password, byte[] salt)
    {
        return Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(password),
            salt,
            iterations: 600_000,
            HashAlgorithmName.SHA256,
            outputLength: 32);
    }

    private string CreateSaltedHash(string input)
    {
        string salt = _hashService.GenerateSalt();
        string hash = _hashService.HashWithSalt(input, salt);
        return $"{salt}:{hash}";
    }

    private bool VerifySaltedHash(string input, string combinedSaltAndHash)
    {
        var parts = combinedSaltAndHash.Split(':');
        if (parts.Length != 2) return false;
        return _hashService.Verify(input, parts[1], parts[0]);
    }
}