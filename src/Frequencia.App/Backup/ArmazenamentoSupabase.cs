using System.IO;
using System.Text.Json;
using Frequencia.Nucleo;
using Supabase.Gotrue;
using Supabase.Gotrue.Exceptions;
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
/// </summary>
public sealed class ArmazenamentoSupabase : IArmazenamentoDeBackup
{
    private readonly Supabase.Client _cliente;
    private readonly string _bucket;
    private readonly string _pasta;

    private ArmazenamentoSupabase(Supabase.Client cliente, string bucket, string pasta)
    {
        _cliente = cliente;
        _bucket = bucket;
        _pasta = pasta;
    }

    /// <summary>Faz o login do usuário dedicado e guarda a sessão. Usado pela tela "Configurar backup".</summary>
    public static async Task EntrarAsync(ConfiguracaoDoSupabase configuracao, SessaoProtegida sessao, string email, string senha)
    {
        var cliente = await CriarClienteAsync(configuracao, sessao);
        try
        {
            if (await cliente.Auth.SignIn(email, senha) is null)
                throw new InvalidOperationException("O Supabase não devolveu uma sessão.");
        }
        catch (GotrueException e)
        {
            throw new InvalidOperationException($"Não foi possível entrar com esse e-mail e senha: {e.Reason}.", e);
        }
    }

    /// <summary>
    /// Abre o armazenamento com a sessão guardada. O InitializeAsync do cliente já restaura a sessão do
    /// <see cref="SessaoProtegida"/> e a renova; sem sessão válida, o backup não está configurado.
    /// </summary>
    public static async Task<ArmazenamentoSupabase> ConectarAsync(ConfiguracaoDoSupabase configuracao, SessaoProtegida sessao)
    {
        var cliente = await CriarClienteAsync(configuracao, sessao);
        if (cliente.Auth.CurrentUser?.Id is not { } id)
            throw new InvalidOperationException("O backup não está configurado. Use \"Configurar backup\" e entre com o usuário de backup.");
        return new ArmazenamentoSupabase(cliente, configuracao.Bucket, id);
    }

    private static async Task<Supabase.Client> CriarClienteAsync(ConfiguracaoDoSupabase configuracao, SessaoProtegida sessao)
    {
        var cliente = new Supabase.Client(configuracao.Url, configuracao.ChavePublicavel, new Supabase.SupabaseOptions
        {
            AutoConnectRealtime = false,
            AutoRefreshToken = true,
            SessionHandler = sessao,
        });
        await cliente.InitializeAsync();
        return cliente;
    }

    private Supabase.Storage.Interfaces.IStorageFileApi<Supabase.Storage.FileObject> Bucket => _cliente.Storage.From(_bucket);

    /// <summary>O caminho no bucket: a pasta do usuário de backup e o nome do arquivo.</summary>
    private string Caminho(string nome) => $"{_pasta}/{nome}";

    /// <inheritdoc/>
    public async Task EnviarAsync(string nome, byte[] conteudo, CancellationToken cancelamento = default) =>
        await Bucket.Upload(conteudo, Caminho(nome),
            new FileOptions { Upsert = false, ContentType = "application/vnd.sqlite3" }, cancellationToken: cancelamento);

    /// <inheritdoc/>
    public async Task<IReadOnlyList<string>> ListarAsync(CancellationToken cancelamento = default)
    {
        var arquivos = await Bucket.ListAsync(_pasta, cancellationToken: cancelamento);
        // Subpastas vêm com Id nulo: só os arquivos interessam.
        return (arquivos ?? []).Where(a => a.Id is not null && a.Name is not null).Select(a => a.Name!).ToList();
    }

    /// <inheritdoc/>
    public async Task<byte[]> BaixarAsync(string nome, CancellationToken cancelamento = default) =>
        await Bucket.DownloadAsync(Caminho(nome), cancellationToken: cancelamento);

    /// <inheritdoc/>
    public async Task ApagarAsync(string nome, CancellationToken cancelamento = default) =>
        await Bucket.RemoveAsync(Caminho(nome), cancelamento);
}
