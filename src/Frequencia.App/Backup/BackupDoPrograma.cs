using Frequencia.Nucleo;

namespace Frequencia.App.Backup;

/// <summary>
/// O backup visto pelas telas: lê o supabase.json uma vez, sabe se o backup está configurado e roda um backup
/// por vez (manual, ao fechar ou na abertura), sempre pelo núcleo. Quem chama trata as falhas.
/// </summary>
public sealed class BackupDoPrograma
{
    private readonly Ata _ata;
    private readonly SessaoProtegida _sessao;
    private readonly SemaphoreSlim _umPorVez = new(1, 1);

    /// <summary>Lê o supabase.json do caminho dado; um problema nele não impede o programa de abrir.</summary>
    public BackupDoPrograma(Ata ata, string caminhoDaConfiguracao, SessaoProtegida sessao)
    {
        _ata = ata;
        _sessao = sessao;
        try
        {
            Configuracao = ConfiguracaoDoSupabase.Carregar(caminhoDaConfiguracao);
            if (Configuracao is null)
                ProblemaNaConfiguracao = $"Backup indisponível: falta o arquivo {caminhoDaConfiguracao} (ver docs/configurar-supabase.md).";
        }
        catch (Exception ex)
        {
            ProblemaNaConfiguracao = $"Backup indisponível: {ex.Message}";
        }
    }

    /// <summary>O supabase.json lido; nulo se faltar ou estiver errado (o motivo fica em <see cref="ProblemaNaConfiguracao"/>).</summary>
    public ConfiguracaoDoSupabase? Configuracao { get; }

    /// <summary>Por que o backup está indisponível (falta o supabase.json ou ele está errado), para mostrar ao Empregador.</summary>
    public string? ProblemaNaConfiguracao { get; }

    /// <summary>Onde fica a sessão do usuário de backup (a tela "Configurar backup" grava nela).</summary>
    public SessaoProtegida Sessao => _sessao;

    /// <summary>Há supabase.json e o Empregador já entrou com o usuário de backup: o backup automático pode rodar.</summary>
    public bool Configurado => Configuracao is not null && _sessao.Existe;

    /// <summary>Faz um backup agora, esperando o que estiver em andamento terminar.</summary>
    public Task FazerAsync(TimeSpan? tempoMaximo = null) =>
        UmPorVezAsync(tempoMaximo, (armazenamento, cancelamento) => _ata.Backups.FazerAsync(armazenamento, cancelamento));

    /// <summary>Na abertura: tenta de novo o backup que falhou. Devolve se tentou.</summary>
    public async Task<bool> FazerSePendenteAsync(TimeSpan? tempoMaximo = null)
    {
        var tentou = false;
        await UmPorVezAsync(tempoMaximo, async (armazenamento, cancelamento) =>
            tentou = await _ata.Backups.FazerSePendenteAsync(armazenamento, cancelamento));
        return tentou;
    }

    /// <summary>
    /// Roda a operação com um armazenamento novo e, se pedido, com tempo máximo. Passado o tempo, devolve o controle
    /// mesmo que o cliente do Supabase não atenda ao cancelamento (ao fechar, o programa não pode ficar preso);
    /// o núcleo já deixou o backup pendente.
    /// </summary>
    private async Task UmPorVezAsync(TimeSpan? tempoMaximo, Func<IArmazenamentoDeBackup, CancellationToken, Task> operacao)
    {
        if (Configuracao is null) throw new InvalidOperationException(ProblemaNaConfiguracao);
        using var cancelamento = tempoMaximo is { } tempo ? new CancellationTokenSource(tempo) : new CancellationTokenSource();
        await _umPorVez.WaitAsync(cancelamento.Token);
        try
        {
            var trabalho = operacao(new ArmazenamentoSupabase(Configuracao, _sessao), cancelamento.Token);
            var limite = Task.Delay(Timeout.Infinite, cancelamento.Token);
            if (await Task.WhenAny(trabalho, limite) != trabalho)
                throw new TimeoutException("O backup demorou demais e ficou para a próxima abertura.");
            await trabalho;
        }
        finally
        {
            _umPorVez.Release();
        }
    }
}
