namespace Frequencia.Nucleo;

/// <summary>
/// O armazenamento remoto dos backups, visto pelo núcleo: uma pasta de arquivos só do Empregador.
/// O adaptador do Supabase implementa esta interface; os testes usam um falso em memória.
/// </summary>
public interface IArmazenamentoDeBackup
{
    /// <summary>Envia um arquivo novo. Nunca sobrescreve: falha se o nome já existir.</summary>
    Task EnviarAsync(string nome, byte[] conteudo, CancellationToken cancelamento = default);

    /// <summary>Os nomes dos arquivos guardados.</summary>
    Task<IReadOnlyList<string>> ListarAsync(CancellationToken cancelamento = default);

    /// <summary>O conteúdo de um arquivo guardado (para a restauração).</summary>
    Task<byte[]> BaixarAsync(string nome, CancellationToken cancelamento = default);

    /// <summary>Apaga um arquivo guardado (para a retenção).</summary>
    Task ApagarAsync(string nome, CancellationToken cancelamento = default);
}
