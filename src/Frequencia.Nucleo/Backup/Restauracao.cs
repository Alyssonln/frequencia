using System.Globalization;
using Microsoft.Data.Sqlite;

namespace Frequencia.Nucleo;

/// <summary>Um backup guardado no armazenamento remoto: o nome do arquivo e a data e hora em que foi feito.</summary>
public sealed record BackupDisponivel(string Nome, DateTime FeitoEm);

/// <summary>
/// A restauração de um backup. Funciona sem uma Ata aberta: na primeira abertura ainda não há banco, e para trocar
/// o banco a Ata precisa estar fechada.
/// </summary>
public static class Restauracao
{
    /// <summary>A pasta, ao lado do banco, onde fica a cópia local do banco atual antes de cada restauração.</summary>
    public const string PastaDasCopiasLocais = "copias-locais";

    /// <summary>Os backups guardados, do mais recente para o mais antigo. Arquivos que não são backups ficam de fora.</summary>
    public static async Task<IReadOnlyList<BackupDisponivel>> ListarAsync(
        IArmazenamentoDeBackup armazenamento, CancellationToken cancelamento = default) =>
        (await armazenamento.ListarAsync(cancelamento))
            .Select(nome => Backups.DataDoNome(nome) is { } feitoEm ? new BackupDisponivel(nome, feitoEm) : null)
            .OfType<BackupDisponivel>()
            .OrderByDescending(b => b.FeitoEm)
            .ToList();

    /// <summary>
    /// Baixa o backup escolhido para um arquivo temporário ao lado do banco e confere que é uma Ata de frequência
    /// válida (abrindo-a, o que também aplica as migrations de um backup antigo). O banco atual ainda não muda:
    /// a troca é feita por <see cref="BackupBaixado.Substituir"/>, com a Ata fechada.
    /// </summary>
    /// <exception cref="InvalidDataException">O arquivo baixado não é uma Ata de frequência.</exception>
    public static async Task<BackupBaixado> BaixarAsync(
        IArmazenamentoDeBackup armazenamento, BackupDisponivel backup, string caminhoDoBanco, CancellationToken cancelamento = default)
    {
        var conteudo = await armazenamento.BaixarAsync(backup.Nome, cancelamento);
        var temporario = caminhoDoBanco + ".restaurando";
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(caminhoDoBanco))!);
        // Sobras de uma tentativa interrompida seriam aplicadas ao arquivo novo.
        foreach (var sobra in BackupBaixado.ArquivosAuxiliares(temporario))
            File.Delete(sobra);
        await File.WriteAllBytesAsync(temporario, conteudo, cancelamento);
        try
        {
            if (!ComecaComoSqlite(conteudo)) throw new InvalidDataException("O arquivo baixado não é um banco de dados.");
            // O relógio não importa aqui: só se abre o banco para conferir e acertar o estado do backup.
            using var ata = Ata.Abrir(temporario, new RelogioDoSistema());
            // O banco restaurado passa a ter este backup como o último bem-sucedido, sem pendência.
            ata.Backups.RegistrarRestauracao(backup.FeitoEm);
        }
        catch (Exception e)
        {
            SqliteConnection.ClearAllPools();
            File.Delete(temporario);
            throw e as InvalidDataException ?? new InvalidDataException($"O backup {backup.Nome} não é uma Ata de frequência válida.", e);
        }
        return new BackupBaixado(temporario, caminhoDoBanco, backup.FeitoEm);
    }

    private static bool ComecaComoSqlite(byte[] conteudo) =>
        conteudo.AsSpan().StartsWith("SQLite format 3\0"u8);
}

/// <summary>Um backup já baixado e conferido, pronto para substituir o banco.</summary>
public sealed class BackupBaixado
{
    private readonly string _temporario;
    private readonly string _caminhoDoBanco;

    internal BackupBaixado(string temporario, string caminhoDoBanco, DateTime feitoEm)
    {
        _temporario = temporario;
        _caminhoDoBanco = caminhoDoBanco;
        FeitoEm = feitoEm;
    }

    /// <summary>Quando o backup foi feito.</summary>
    public DateTime FeitoEm { get; }

    /// <summary>
    /// Troca o banco pelo backup. Antes, copia o banco atual (se houver) para a pasta das cópias locais, ao lado dele,
    /// e devolve o caminho dessa cópia (nulo se não havia banco). A Ata do banco precisa estar fechada.
    /// </summary>
    public string? Substituir(IRelogio relogio)
    {
        // Conexões guardadas no pool seguram os arquivos abertos.
        SqliteConnection.ClearAllPools();
        string? copia = null;
        if (File.Exists(_caminhoDoBanco))
        {
            LevarGravacoesPendentesParaOArquivo(_caminhoDoBanco);
            var pasta = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(_caminhoDoBanco))!, Restauracao.PastaDasCopiasLocais);
            Directory.CreateDirectory(pasta);
            copia = Path.Combine(pasta,
                $"frequencia-antes-da-restauracao-{relogio.Agora.ToString("yyyy-MM-dd_HH-mm-ss", CultureInfo.InvariantCulture)}.db");
            File.Copy(_caminhoDoBanco, copia, overwrite: true);
        }
        // Sobras de WAL ou journal do banco antigo seriam aplicadas ao banco restaurado e o desfariam.
        foreach (var sobra in ArquivosAuxiliares(_caminhoDoBanco))
            File.Delete(sobra);
        File.Move(_temporario, _caminhoDoBanco, overwrite: true);
        return copia;
    }

    /// <summary>Os arquivos que o SQLite cria ao lado do banco: WAL, índice do WAL e journal.</summary>
    internal static string[] ArquivosAuxiliares(string caminhoDoBanco) =>
        [caminhoDoBanco + "-wal", caminhoDoBanco + "-shm", caminhoDoBanco + "-journal"];

    /// <summary>
    /// Abre o banco uma vez para o SQLite aplicar o que ficou no -wal (ou desfazer um journal de um travamento), de modo
    /// que o arquivo sozinho tenha tudo antes de virar cópia local.
    /// </summary>
    private static void LevarGravacoesPendentesParaOArquivo(string caminhoDoBanco)
    {
        if (!ArquivosAuxiliares(caminhoDoBanco).Any(File.Exists)) return;
        using (var conexao = new SqliteConnection($"Data Source={caminhoDoBanco};Pooling=False"))
        {
            conexao.Open();
            using var comando = conexao.CreateCommand();
            comando.CommandText = "PRAGMA wal_checkpoint(TRUNCATE);";
            comando.ExecuteNonQuery();
        }
    }
}
