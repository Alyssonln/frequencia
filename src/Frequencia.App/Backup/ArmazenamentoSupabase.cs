using System.IO;
using System.Net.Http;
using System.Text.Json;
using Frequencia.Nucleo;
using Supabase.Gotrue;
using Supabase.Gotrue.Exceptions;
using Supabase.Storage.Exceptions;
using GotrueFailureHint = Supabase.Gotrue.Exceptions.FailureHint;
using StorageFailureHint = Supabase.Storage.Exceptions.FailureHint;
using ArquivosDoBucket = Supabase.Storage.Interfaces.IStorageFileApi<Supabase.Storage.FileObject>;
using FileOptions = Supabase.Storage.FileOptions;

namespace Frequencia.App.Backup;

/// <summary>Endereço do projeto, publishable key e bucket privado do backup. Nenhum deles é segredo.</summary>
public sealed record ConfiguracaoDoSupabase(string Url, string ChavePublicavel, string Bucket)
{
    /// <summary>O supabase.json ao lado do .exe (ver docs/configurar-supabase.md).</summary>
    public static string CaminhoPadrao { get; } = Path.Combine(AppContext.BaseDirectory, "supabase.json");

    /// <summary>
    /// Lê o supabase.json. Nulo se o arquivo não existir; erro com a explicação se estiver incompleto
    /// ou se trouxer uma chave secreta no lugar da publishable key.
    /// </summary>
    public static ConfiguracaoDoSupabase? Carregar(string caminho)
    {
        if (!File.Exists(caminho)) return null;
        var configuracao = JsonSerializer.Deserialize<ConfiguracaoDoSupabase>(File.ReadAllText(caminho));
        if (configuracao is null || string.IsNullOrWhiteSpace(configuracao.Url)
            || string.IsNullOrWhiteSpace(configuracao.ChavePublicavel) || string.IsNullOrWhiteSpace(configuracao.Bucket))
            throw new InvalidOperationException($"{caminho} está incompleto: preencha Url, ChavePublicavel e Bucket.");
        if (configuracao.ChavePublicavel.StartsWith("sb_secret_", StringComparison.Ordinal))
            throw new InvalidOperationException($"{caminho} traz uma chave secreta. Use a publishable key (sb_publishable_...).");
        return configuracao;
    }
}

/// <summary>
/// O armazenamento dos backups no Supabase Storage: a pasta do usuário dedicado (o id dele) dentro do bucket privado.
/// Usa só a publishable key e a sessão do usuário; nunca secret/service_role nem chaves S3.
/// Conecta na primeira operação, e toda falha sai como <see cref="FalhaNoArmazenamentoException"/> com o motivo
/// provável, para o núcleo registrar e o aviso explicar ao Empregador.
/// </summary>
public sealed class ArmazenamentoSupabase(ConfiguracaoDoSupabase configuracao, SessaoProtegida sessao) : IArmazenamentoDeBackup
{
    private (Supabase.Client Cliente, string Pasta)? _conexao;

    /// <summary>Faz o login do usuário dedicado e guarda a sessão. Usado pela tela "Configurar backup".</summary>
    public static async Task EntrarAsync(ConfiguracaoDoSupabase configuracao, SessaoProtegida sessao, string email, string senha)
    {
        try
        {
            var cliente = await CriarClienteAsync(configuracao, sessao);
            if (await cliente.Auth.SignIn(email, senha) is null)
                throw new InvalidOperationException("O Supabase não devolveu uma sessão.");
        }
        catch (Exception e) when (Classificar(e) is { } motivo && motivo != MotivoDaFalhaDoBackup.AcessoNegado)
        {
            throw new InvalidOperationException(motivo == MotivoDaFalhaDoBackup.SemConexao
                ? "Não foi possível falar com o Supabase: verifique a internet."
                : "O Supabase não respondeu: o projeto pode estar pausado ou fora do ar.", e);
        }
        catch (GotrueException e)
        {
            throw new InvalidOperationException($"Não foi possível entrar com esse e-mail e senha: {e.Reason}.", e);
        }
    }

    private static async Task<Supabase.Client> CriarClienteAsync(ConfiguracaoDoSupabase configuracao, SessaoProtegida sessao)
    {
        var cliente = new Supabase.Client(configuracao.Url, configuracao.ChavePublicavel, new Supabase.SupabaseOptions
        {
            AutoConnectRealtime = false,
            AutoRefreshToken = true,
            SessionHandler = sessao,
        });
        // Restaura a sessão do SessaoProtegida e a renova.
        await cliente.InitializeAsync();
        return cliente;
    }

    /// <summary>O bucket e a pasta do usuário, conectando na primeira vez.</summary>
    private async Task<(ArquivosDoBucket Bucket, string Pasta)> AbrirAsync()
    {
        if (_conexao is null)
        {
            var cliente = await CriarClienteAsync(configuracao, sessao);
            if (cliente.Auth.CurrentUser?.Id is not { } id)
                throw new FalhaNoArmazenamentoException(MotivoDaFalhaDoBackup.AcessoNegado,
                    "A sessão do usuário de backup não vale mais. Use \"Configurar backup\" e entre de novo.");
            _conexao = (cliente, id);
        }
        var (conectado, pasta) = _conexao.Value;
        return (conectado.Storage.From(configuracao.Bucket), pasta);
    }

    /// <summary>Executa uma operação no Storage; qualquer falha sai classificada.</summary>
    private async Task<T> ExecutarAsync<T>(Func<ArquivosDoBucket, string, Task<T>> operacao)
    {
        try
        {
            var (bucket, pasta) = await AbrirAsync();
            return await operacao(bucket, pasta);
        }
        catch (Exception e) when (e is not FalhaNoArmazenamentoException)
        {
            throw Classificar(e) is { } motivo ? new FalhaNoArmazenamentoException(motivo, e.Message, e) : e;
        }
    }

    /// <summary>
    /// O motivo provável de uma falha do cliente do Supabase: sem resposta (DNS, rede, tempo esgotado) é falta de
    /// conexão; 5xx (inclusive o projeto pausado) é indisponibilidade; sessão recusada é acesso negado. Nulo se não
    /// dá para dizer.
    /// </summary>
    private static MotivoDaFalhaDoBackup? Classificar(Exception falha)
    {
        for (var e = falha; e is not null; e = e.InnerException)
        {
            switch (e)
            {
                case GotrueException { Reason: GotrueFailureHint.Reason.Offline }:
                    return MotivoDaFalhaDoBackup.SemConexao;
                // NetworkError (502-504) e CloudflareNetworkError (520-530) são respostas de servidor: o projeto está fora.
                case GotrueException g when g.StatusCode >= 500 || g.Reason is GotrueFailureHint.Reason.NetworkError
                                                                    or GotrueFailureHint.Reason.CloudflareNetworkError:
                    return MotivoDaFalhaDoBackup.ArmazenamentoIndisponivel;
                case GotrueException g when g.Reason is GotrueFailureHint.Reason.InvalidRefreshToken or GotrueFailureHint.Reason.ExpiredRefreshToken
                                                      or GotrueFailureHint.Reason.NoSessionFound or GotrueFailureHint.Reason.InvalidJwt:
                    return MotivoDaFalhaDoBackup.AcessoNegado;
                case SupabaseStorageException s when s.StatusCode >= 500 || s.Reason == StorageFailureHint.Reason.Internal:
                    return MotivoDaFalhaDoBackup.ArmazenamentoIndisponivel;
                case SupabaseStorageException s when s.Reason == StorageFailureHint.Reason.NotAuthorized:
                    return MotivoDaFalhaDoBackup.AcessoNegado;
                case HttpRequestException h when h.StatusCode is null:
                    return MotivoDaFalhaDoBackup.SemConexao;
                case HttpRequestException h when (int)h.StatusCode! >= 500:
                    return MotivoDaFalhaDoBackup.ArmazenamentoIndisponivel;
                case TimeoutException or TaskCanceledException:
                    return MotivoDaFalhaDoBackup.SemConexao;
            }
        }
        return null;
    }

    /// <summary>O caminho no bucket: a pasta do usuário de backup e o nome do arquivo.</summary>
    private static string Caminho(string pasta, string nome) => $"{pasta}/{nome}";

    /// <inheritdoc/>
    public Task EnviarAsync(string nome, byte[] conteudo, CancellationToken cancelamento = default) =>
        ExecutarAsync((bucket, pasta) => bucket.Upload(conteudo, Caminho(pasta, nome),
            new FileOptions { Upsert = false, ContentType = "application/vnd.sqlite3" }, cancellationToken: cancelamento));

    /// <inheritdoc/>
    public Task<IReadOnlyList<string>> ListarAsync(CancellationToken cancelamento = default) =>
        ExecutarAsync<IReadOnlyList<string>>(async (bucket, pasta) =>
        {
            var arquivos = await bucket.ListAsync(pasta, cancellationToken: cancelamento);
            // Subpastas vêm com Id nulo: só os arquivos interessam.
            return (arquivos ?? []).Where(a => a.Id is not null && a.Name is not null).Select(a => a.Name!).ToList();
        });

    /// <inheritdoc/>
    public Task<byte[]> BaixarAsync(string nome, CancellationToken cancelamento = default) =>
        ExecutarAsync((bucket, pasta) => bucket.DownloadAsync(Caminho(pasta, nome), cancellationToken: cancelamento));

    /// <inheritdoc/>
    public Task ApagarAsync(string nome, CancellationToken cancelamento = default) =>
        ExecutarAsync((bucket, pasta) => bucket.RemoveAsync(Caminho(pasta, nome), cancelamento));
}
