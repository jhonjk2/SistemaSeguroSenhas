using System.ComponentModel.DataAnnotations;

namespace SistemaSeguroSenhas.Web.DTOs;

public class CreateSecretRequest
{
    [Required(ErrorMessage = "A senha/segredo é obrigatória.")]
    public string PlainTextPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "O e-mail do destinatário é obrigatório.")]
    [EmailAddress(ErrorMessage = "Formato de e-mail inválido.")]
    public string RecipientEmail { get; set; } = string.Empty;

    [Range(1, 168, ErrorMessage = "A validade deve estar entre 1 e 168 horas (7 dias).")]
    public int ExpirationHours { get; set; } = 24;

    [MaxLength(128, ErrorMessage = "A palavra-passe de acesso não pode exceder 128 caracteres.")]
    public string? AccessPassword { get; set; }
}