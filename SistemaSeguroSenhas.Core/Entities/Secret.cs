namespace SistemaSeguroSenhas.Core.Entities;

public class Secret
{
    // aqui vai ser criado um  identificador único universal para cada senha armazenada na DB
    public Guid Id { get; private set; }

    // vai guardat~r o resultado final da criptografia em texto ilegível (senha criptografada em Base64)
    public string CipherText { get; private set; } = string.Empty;

    // Vetor de Inicialização do AES-GCM (necessário para desencriptar),
    // sem ele nao é possível recuperar a senha original
    public string Nonce { get; private set; } = string.Empty;

    // aqui é para garantir que a AES-GCM não foi adulterada
    // e se alguém tentar alterar o CIPHERTEXT direto
    // no banco de dados, a Tag invalida o processo e o C# recusa a leitura.

    public string Tag { get; private set; } = string.Empty;

    // é usado DateTime.UtcNow para evitar problemas com fusos horários.
    public DateTime CreatedAt { get; private set; }

    
    protected Secret() { }

    // construtor para instanciar uma nova senha com dados válidos
    public Secret(string cipherText, string nonce, string tag)
    {
        Id = Guid.NewGuid();
        CipherText = cipherText;
        Nonce = nonce;
        Tag = tag;
        CreatedAt = DateTime.UtcNow;
    }
}