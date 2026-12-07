namespace Frequencia.Nucleo.Testes;

/// <summary>
/// Armazenamento remoto falso, em memória. Com <see cref="Falhar"/>, os envios dão erro (como sem internet);
/// <see cref="FalharCom"/> escolhe a exceção.
/// </summary>
internal sealed class ArmazenamentoEmMemoria : IArmazenamentoDeBackup
{
    private readonly Dictionary<string, byte[]> _arquivos = [];

    public bool Falhar { get; set; }

    public Exception FalharCom { get; set; } = new IOException("Sem conexão.");

    /// <summary>Só a listagem dá erro: o envio funciona, a retenção não.</summary>
    public bool FalharAoListar { get; set; }

    public IReadOnlyDictionary<string, byte[]> Arquivos => _arquivos;

    public Task EnviarAsync(string nome, byte[] conteudo, CancellationToken cancelamento = default)
    {
        if (Falhar) throw FalharCom;
        if (!_arquivos.TryAdd(nome, conteudo)) throw new IOException($"{nome} já existe.");
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<string>> ListarAsync(CancellationToken cancelamento = default) => FalharAoListar
        ? throw new IOException("Conexão caiu.")
        : Task.FromResult<IReadOnlyList<string>>(_arquivos.Keys.Order().ToList());

    public Task<byte[]> BaixarAsync(string nome, CancellationToken cancelamento = default) =>
        Task.FromResult(_arquivos[nome]);

    public Task ApagarAsync(string nome, CancellationToken cancelamento = default)
    {
        _arquivos.Remove(nome);
        return Task.CompletedTask;
    }
}
