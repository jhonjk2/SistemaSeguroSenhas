using System.ComponentModel.DataAnnotations;

namespace SistemaSeguroSenhas.Web.DTOs;

public class AccessSecretRequest
{
    [Required]
    [StringLength(6, MinimumLength = 6, ErrorMessage = "O código OTP deve ter 6 dígitos.")]
    public string OtpCode { get; set; } = string.Empty;

    [MaxLength(128, ErrorMessage = "A palavra-passe de acesso não pode exceder 128 caracteres.")]
    public string? AccessPassword { get; set; }
}