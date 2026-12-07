using System.Globalization;
using Frequencia.Nucleo.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace Frequencia.Nucleo;

/// <summary>O núcleo de backup: gera a cópia do banco e a envia ao armazenamento remoto.</summary>
public sealed class Backups
{
    private readonly FrequenciaDbContext _db;
    private readonly IRelogio _relogio;

    internal Backups(FrequenciaDbContext db, IRelogio relogio)
    {
        _db = db;
        _relogio = relogio;
    }

    private const string ChaveDoUltimoSucesso = "UltimoBackup";
    private const string ChaveDaPendencia = "BackupPendente";
    private const string ChaveDoMotivo = "MotivoDaUltimaFalhaDoBackup";
    private const string FormatoDaData = "yyyy-MM-dd'T'HH:mm:ss";

    /// <summary>Dias sem backup bem-sucedido tolerados antes do aviso em destaque.</summary>
    public const int DiasSemBackupParaAvisar = 3;

    /// <summary>Data e hora do último backup enviado com sucesso, ou nulo se nunca houve.</summary>
    public DateTime? UltimoSucesso => LerData(ChaveDoUltimoSucesso);

    /// <summary>
    /// O último backup falhou (ou foi interrompido) e ainda não houve um com sucesso: tentar de novo na próxima abertura.
    /// </summary>
    public bool Pendente => PendenteDesde is not null;

    /// <summary>A primeira tentativa que falhou desde o último sucesso; outras falhas não reiniciam a contagem.</summary>
    private DateTime? PendenteDesde => LerData(ChaveDaPendencia);

    /// <summary>
    /// O aviso em destaque quando há mais de 3 dias (exatamente 3 ainda não) sem backup bem-sucedido: desde o último
    /// sucesso ou, se nunca houve um, desde a primeira tentativa que falhou. Nulo se está em dia ou se nunca se tentou.
    /// </summary>
    public AvisoDeBackup? Aviso
    {
        get
        {
            var ultimo = UltimoSucesso;
            if ((ultimo ?? PendenteDesde) is not { } desde || _relogio.Agora - desde <= TimeSpan.FromDays(DiasSemBackupParaAvisar))
                return null;
            var motivo = Enum.TryParse<MotivoDaFalhaDoBackup>(LerConfiguracao(ChaveDoMotivo), out var lido) ? lido : (MotivoDaFalhaDoBackup?)null;
            return new AvisoDeBackup(ultimo, motivo);
        }
    }

    /// <summary>
    /// Faz um backup agora: envia a cópia do banco como arquivo novo, com a data e a hora no nome, registra
    /// a data do último sucesso e aplica a retenção. Se falhar, o backup fica pendente e a exceção sobe;
    /// a data do último sucesso não muda. A pendência é marcada já no início, então um envio interrompido
    /// (o programa fechou no meio) também é tentado de novo na próxima abertura.
    /// </summary>
    public async Task FazerAsync(IArmazenamentoDeBackup armazenamento, CancellationToken cancelamento = default)
    {
        var agora = _relogio.Agora;
        var quando = agora.ToString(FormatoDaData, CultureInfo.InvariantCulture);
        if (!Pendente) GravarConfiguracao(ChaveDaPendencia, quando);
        try
        {
            var nome = Prefixo + agora.ToString(FormatoDoNome, CultureInfo.InvariantCulture) + Extensao;
            var copia = CopiaConsistente();
            await armazenamento.EnviarAsync(nome, copia, cancelamento);
        }
        catch (Exception falha)
        {
            GravarConfiguracao(ChaveDoMotivo, (falha as FalhaNoArmazenamentoException)?.Motivo.ToString());
            throw;
        }
        GravarConfiguracao(ChaveDoUltimoSucesso, quando);
        GravarConfiguracao(ChaveDaPendencia, null);
        GravarConfiguracao(ChaveDoMotivo, null);
        try
        {
            await AplicarRetencaoAsync(armazenamento, cancelamento);
        }
        catch (Exception)
        {
            // O backup já está guardado; a retenção roda de novo no próximo envio.
        }
    }

    /// <summary>
    /// Num banco recém-restaurado: o backup de onde ele veio passa a ser o último bem-sucedido, sem pendência
    /// (a cópia guardada trazia o estado do backup de quando foi feita).
    /// </summary>
    internal void RegistrarRestauracao(DateTime feitoEm)
    {
        GravarConfiguracao(ChaveDoUltimoSucesso, feitoEm.ToString(FormatoDaData, CultureInfo.InvariantCulture));
        GravarConfiguracao(ChaveDaPendencia, null);
        GravarConfiguracao(ChaveDoMotivo, null);
    }

    /// <summary>Na abertura: se o último backup falhou, faz um agora. Devolve se tentou.</summary>
    public async Task<bool> FazerSePendenteAsync(IArmazenamentoDeBackup armazenamento, CancellationToken cancelamento = default)
    {
        if (!Pendente) return false;
        await FazerAsync(armazenamento, cancelamento);
        return true;
    }

    private string? LerConfiguracao(string chave) =>
        _db.Configuracoes.AsNoTracking().FirstOrDefault(c => c.Chave == chave)?.Valor;

    private DateTime? LerData(string chave) => LerConfiguracao(chave) is { } valor
        ? DateTime.ParseExact(valor, FormatoDaData, CultureInfo.InvariantCulture)
        : null;

    /// <summary>Grava o valor da chave; nulo apaga a chave.</summary>
    private void GravarConfiguracao(string chave, string? valor)
    {
        var configuracao = _db.Configuracoes.Find(chave);
        if (valor is null)
        {
            if (configuracao is null) return;
            _db.Configuracoes.Remove(configuracao);
        }
        else if (configuracao is null)
            _db.Configuracoes.Add(new ConfiguracaoEntidade { Chave = chave, Valor = valor });
        else
            configuracao.Valor = valor;
        _db.SalvarOuDescartar();
    }

    private const string Prefixo = "frequencia-";
    private const string FormatoDoNome = "yyyy-MM-dd_HH-mm-ss";
    private const string Extensao = ".db";
    private const int RecentesGuardados = 30;
    private const int MesesGuardados = 12;

    /// <summary>
    /// Retenção: guarda os 30 backups mais recentes e, para cada um dos últimos 12 meses (o atual e os 11
    /// anteriores), o mais recente daquele mês; apaga os demais. Arquivos que não são backups nunca são apagados.
    /// </summary>
    private async Task AplicarRetencaoAsync(IArmazenamentoDeBackup armazenamento, CancellationToken cancelamento)
    {
        var backups = (await armazenamento.ListarAsync(cancelamento))
            .Select(nome => (Nome: nome, Data: DataDoNome(nome)))
            .Where(b => b.Data is not null)
            .Select(b => (b.Nome, Data: b.Data!.Value))
            .OrderByDescending(b => b.Data)
            .ToList();

        var hoje = _relogio.Hoje;
        var primeiroMesGuardado = new DateOnly(hoje.Year, hoje.Month, 1).AddMonths(-(MesesGuardados - 1));
        var ultimosDeCadaMes = backups
            .Where(b => DateOnly.FromDateTime(b.Data) >= primeiroMesGuardado)
            .GroupBy(b => (b.Data.Year, b.Data.Month))
            .Select(mes => mes.First().Nome); // já em ordem do mais recente
        var guardar = backups.Take(RecentesGuardados).Select(b => b.Nome).Concat(ultimosDeCadaMes).ToHashSet();

        foreach (var (nome, _) in backups.Where(b => !guardar.Contains(b.Nome)))
            await armazenamento.ApagarAsync(nome, cancelamento);
    }

    /// <summary>A data e a hora de um backup pelo nome do arquivo; nulo se o nome não for de um backup.</summary>
    internal static DateTime? DataDoNome(string nome) =>
        nome.StartsWith(Prefixo, StringComparison.Ordinal) && nome.EndsWith(Extensao, StringComparison.Ordinal)
        && DateTime.TryParseExact(nome[Prefixo.Length..^Extensao.Length], FormatoDoNome, CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var data)
            ? data
            : null;


    /// <summary>
    /// Cópia consistente do banco com VACUUM INTO, num arquivo temporário (nunca a cópia do arquivo aberto),
    /// devolvida em bytes. O temporário é apagado no fim. Síncrona de propósito: durante o envio (que espera a rede)
    /// nenhuma operação do banco fica pendente, então a tela pode continuar usando a Ata.
    /// </summary>
    private byte[] CopiaConsistente()
    {
        var pasta = Directory.CreateTempSubdirectory("frequencia-backup-").FullName;
        try
        {
            var caminho = Path.Combine(pasta, "frequencia.db");
            _db.Database.ExecuteSqlRaw("VACUUM INTO {0}", caminho);
            return File.ReadAllBytes(caminho);
        }
        finally
        {
            Directory.Delete(pasta, recursive: true);
        }
    }
}
