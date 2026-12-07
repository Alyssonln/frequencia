namespace Frequencia.Nucleo.Testes;

/// <summary>Armazenamento remoto falso, em memória. <see cref="Falhar"/> faz o próximo envio dar erro, como sem internet.</summary>
internal sealed class ArmazenamentoEmMemoria : IArmazenamentoDeBackup
{
    private readonly Dictionary<string, byte[]> _arquivos = [];

    public bool Falhar { get; set; }

    public IReadOnlyDictionary<string, byte[]> Arquivos => _arquivos;

    public Task EnviarAsync(string nome, byte[] conteudo, CancellationToken cancelamento = default)
    {
        if (Falhar) throw new IOException("Sem conexão.");
        if (!_arquivos.TryAdd(nome, conteudo)) throw new IOException($"{nome} já existe.");
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<string>> ListarAsync(CancellationToken cancelamento = default) =>
        Task.FromResult<IReadOnlyList<string>>(_arquivos.Keys.Order().ToList());

    public Task<byte[]> BaixarAsync(string nome, CancellationToken cancelamento = default) =>
        Task.FromResult(_arquivos[nome]);

    public Task ApagarAsync(string nome, CancellationToken cancelamento = default)
    {
        _arquivos.Remove(nome);
        return Task.CompletedTask;
    }
}
