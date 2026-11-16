using System.ComponentModel.DataAnnotations;

namespace SistemaSeguroSenhas.Web.DTOs;

public class RequestOtpRequest
{
    [Required]
    [EmailAddress]
    public string RecipientEmail { get; set; } = string.Empty;
}