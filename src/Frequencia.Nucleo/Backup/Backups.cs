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
    private const string FormatoDaData = "yyyy-MM-dd'T'HH:mm:ss";

    /// <summary>Data e hora do último backup enviado com sucesso, ou nulo se nunca houve.</summary>
    public DateTime? UltimoSucesso =>
        _db.Configuracoes.AsNoTracking().FirstOrDefault(c => c.Chave == ChaveDoUltimoSucesso) is { } configuracao
            ? DateTime.ParseExact(configuracao.Valor, FormatoDaData, CultureInfo.InvariantCulture)
            : null;

    /// <summary>
    /// Faz um backup agora: envia a cópia do banco como arquivo novo, com a data e a hora no nome, e registra
    /// a data do último sucesso. Se o envio falhar, a exceção sobe e a data não muda.
    /// </summary>
    public async Task FazerAsync(IArmazenamentoDeBackup armazenamento, CancellationToken cancelamento = default)
    {
        var agora = _relogio.Agora;
        var nome = $"frequencia-{agora.ToString("yyyy-MM-dd_HH-mm-ss", CultureInfo.InvariantCulture)}.db";
        var copia = CopiaConsistente();
        await armazenamento.EnviarAsync(nome, copia, cancelamento);
        RegistrarSucesso(agora);
    }

    private void RegistrarSucesso(DateTime quando)
    {
        var valor = quando.ToString(FormatoDaData, CultureInfo.InvariantCulture);
        var configuracao = _db.Configuracoes.Find(ChaveDoUltimoSucesso);
        if (configuracao is null)
            _db.Configuracoes.Add(new ConfiguracaoEntidade { Chave = ChaveDoUltimoSucesso, Valor = valor });
        else
            configuracao.Valor = valor;
        _db.SalvarOuDescartar();
    }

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
