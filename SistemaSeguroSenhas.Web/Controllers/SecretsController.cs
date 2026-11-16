using System.Security.Cryptography;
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
    /// 1. Encripta a senha, cria o token de compartilhamento e gera o QR Code.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> CreateSecret([FromBody] CreateSecretRequest request)
    {
        // Encripta com AES-256-GCM e instancia via construtor da entidade Secret
        var encrypted = _cryptoService.Encrypt(request.PlainTextPassword, _masterKey);
        var secret = new Secret(encrypted.CipherText, encrypted.Nonce, encrypted.Tag);

        // Gera hash com salt do e-mail (formato "salt:hash")
        string emailCombinedHash = CreateSaltedHash(request.RecipientEmail.Trim().ToLower());

        // Instancia ShareToken via construtor da entidade
        var shareToken = new ShareToken(secret.Id, emailCombinedHash, request.ExpirationHours);

        _context.Secrets.Add(secret);
        _context.ShareTokens.Add(shareToken);
        await _context.SaveChangesAsync();

        
        string shareUrl = $"{Request.Scheme}://{Request.Host}/acesso.html?token={shareToken.Id}";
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
        var token = await _context.ShareTokens.FirstOrDefaultAsync(t => t.Id == tokenId);

        if (token == null)
            return NotFound(new { Message = "Link inválido ou inexistente." });

        if (token.IsUsed)
            return BadRequest(new { Message = "Este link já foi utilizado." });

        if (DateTime.UtcNow > token.ExpiresAt)
            return BadRequest(new { Message = "Este link expirou." });

        // Valida se o e-mail informado corresponde ao destinatário autorizado
        if (!VerifySaltedHash(request.RecipientEmail.Trim().ToLower(), token.RecipientEmailHash))
            return Unauthorized(new { Message = "E-mail não autorizado para este link." });

        // Gera OTP de 6 dígitos e regista na entidade usando SetOtp()
        string otpCode = RandomNumberGenerator.GetInt32(100000, 999999).ToString();
        string otpCombinedHash = CreateSaltedHash(otpCode);

        token.SetOtp(otpCombinedHash, validMinutes: 10);
        await _context.SaveChangesAsync();

        await _emailService.SendOtpEmailAsync(request.RecipientEmail, otpCode);

        return Ok(new { Message = "Código OTP enviado para o e-mail informado (válido por 10 minutos)." });
    }

    /// <summary>
    /// 3. Valida o código OTP, revela a senha uma única vez e destrói o segredo do banco.
    /// </summary>
    [HttpPost("{tokenId:guid}/reveal")]
    public async Task<IActionResult> RevealSecret(Guid tokenId, [FromBody] AccessSecretRequest request)
    {
        var token = await _context.ShareTokens
            .Include(t => t.Secret)
            .FirstOrDefaultAsync(t => t.Id == tokenId);

        if (token == null)
            return NotFound(new { Message = "Link inválido ou inexistente." });

        if (token.IsUsed)
            return BadRequest(new { Message = "Este link já foi utilizado e destruído." });

        if (DateTime.UtcNow > token.ExpiresAt)
            return BadRequest(new { Message = "Este link expirou." });

        if (string.IsNullOrEmpty(token.OtpHash) || token.OtpExpiresAt == null)
            return BadRequest(new { Message = "Nenhum código OTP foi solicitado para este link." });

        if (DateTime.UtcNow > token.OtpExpiresAt)
            return BadRequest(new { Message = "O código OTP expirou. Solicite um novo código." });

        if (!VerifySaltedHash(request.OtpCode, token.OtpHash))
            return Unauthorized(new { Message = "Código OTP inválido." });

        // Marca o token como usado via método de domínio e desencripta
        token.MarkAsUsed();

        var payload = new EncryptedPayloadDto(token.Secret.CipherText, token.Secret.Nonce, token.Secret.Tag);
        string decryptedPassword = _cryptoService.Decrypt(payload, _masterKey);

        // Zero-Retention: remove o registo criptografado da base de dados
        _context.Secrets.Remove(token.Secret);
        await _context.SaveChangesAsync();

        return Ok(new
        {
            Password = decryptedPassword,
            Warning = "Esta senha foi removida permanentemente do servidor."
        });
    }

    // Métodos auxiliares para empacotar e verificar "salt:hash"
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