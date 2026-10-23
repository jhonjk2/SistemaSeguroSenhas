namespace SistemaSeguroSenhas.Core.Enums;

public enum TokenStatus
{
    Active = 1,      // Token válido e dentro do prazo de expiração
    Expired = 2,     // Token ultrapassou o prazo de 24h/48h
    Used = 3,        // Senha já foi lida (queimado)
    InvalidOtp = 4   // Excedeu o número de tentativas do código OTP
}