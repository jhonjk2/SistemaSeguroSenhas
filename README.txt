====================================================================
GUIA DE DESENVOLVIMENTO E INSTRUÇÕES DO PROJETO
====================================================================

Este documento contém as diretrizes técnicas, padrões de arquitetura e instruções para o desenvolvimento do Sistema Seguro de Criptografia e Compartilhamento de Senhas.

--------------------------------------------------------------------
 1. PRÉ-REQUISITOS DO AMBIENTE
--------------------------------------------------------------------
Para compilar e executar o projeto localmente, garanta que tem instalado na sua máquina:

- IDE: Visual Studio 2022 (versão 17.8 ou superior).
- SDK: .NET 8.0 SDK ou .NET 9.0 SDK.
- Carga de Trabalho (Visual Studio Installer): Desenvolvimento Web e ASP.NET.

--------------------------------------------------------------------
 2. ESTRUTURA DE PASTAS E RESPONSABILIDADES
--------------------------------------------------------------------
A solução segue rigorosamente os princípios da Clean Architecture:

* src/SistemaSeguroSenhas.Core/
  - Entities/: Modelos de dados do domínio (Secret.cs, ShareToken.cs). Não dependem de nenhuma biblioteca externa.
  - Interfaces/: Contratos abstratos para serviços de criptografia, repositórios e e-mail.
  - Enums/: Enumeradores globais de estado do sistema.
  - DTOs/: Objetos de transferência de dados para requisições e respostas.

* src/SistemaSeguroSenhas.Infrastructure/
  - Cryptography/: Algoritmos de encriptação (AES-256-GCM), geração de Nonce, Tag e Hashes com Salt.
  - Persistence/: Configuração do Entity Framework Core (AppDbContext) e Migrations.
  - Email/: Integração com serviços de SMTP/SendGrid para envio de OTP e links.
  - Repositories/: Implementação do acesso ao banco de dados.

* src/SistemaSeguroSenhas.Web/
  - Controllers/: Endpoints RESTful (SecretController, AccessController).
  - Pages/: Páginas HTML/Razor para o fluxo final do utilizador (validação do e-mail, inserção do OTP e leitura da senha).
  - Middlewares/: Tratamento global de exceções e Rate Limiting.

--------------------------------------------------------------------
 3. PADRÕES OBRIGATÓRIOS DE SEGURANÇA E CÓDIGO
--------------------------------------------------------------------
Para manter o nível de segurança do sistema, todas as contribuições de código devem seguir as regras abaixo:

1. Zero-Trust com Senhas: Nunca armazenar senhas em texto puro. Utilizar sempre a classe AesEncryptionService para encriptar com AES-256-GCM.
2. Proteção da Privacidade (LGPD): Não guardar e-mails de destinatários em texto limpo nas tabelas de banco de dados. Salvar sempre o Hash + Salt.
3. Datas e Horários: Todas as datas devem ser manipuladas e salvas obrigatoriamente no fuso horário UTC (DateTime.UtcNow).
4. Encapsulamento de Entidades: As propriedades das entidades na pasta Core/Entities devem ter set privado (private set) e ser modificadas apenas através de métodos explícitos.

--------------------------------------------------------------------
 4. COMO EXECUTAR A APLICAÇÃO NO VISUAL STUDIO
--------------------------------------------------------------------
1. Abra o arquivo "SistemaSeguroSenhas.sln" no Visual Studio 2022.
2. Define o projeto "SistemaSeguroSenhas.Web" como projeto de arranque (Startup Project):
   - Clica com o botão direito sobre SistemaSeguroSenhas.Web > Set as Startup Project.
3. Compila a solução:
   - Atalho: Ctrl + Shift + B ou menu Build > Build Solution.
4. Executa o projeto:
   - Atalho: F5 (com depuração) ou Ctrl + F5 (sem depuração).

--------------------------------------------------------------------
 5. PRÓXIMAS SPRINTS E ROADMAP DE TAREFAS
--------------------------------------------------------------------
Acompanhamento do progresso de desenvolvimento:

[X] Sprint 1 (Concluída): Configuração da arquitetura, criação dos projetos, pastas e entidades principais (Secret.cs e ShareToken.cs).
[X] Sprint 2 (Próxima): Criação dos Enums, DTOs, Interfaces no Core e implementação do motor de criptografia AES-GCM na Infrastructure.
[X] Sprint 3: Configuração do Entity Framework Core e persistência no banco de dados.
[X] Sprint 4: Implementação do serviço de e-mail (envio de OTP) e gerador de QR Code.
[ ] Sprint 5: Criação dos Controllers da Web API e telas de validação.
[ ] Sprint 6: Testes de segurança, validação do fluxo completo e documentação final.