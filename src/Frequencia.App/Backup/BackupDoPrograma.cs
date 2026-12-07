using Frequencia.Nucleo;

namespace Frequencia.App.Backup;

/// <summary>
/// O backup visto pelas telas: roda um backup por vez (manual, ao fechar ou na abertura), sempre pelo núcleo,
/// com tempo máximo quando pedido. Quem chama trata as falhas.
/// </summary>
public sealed class BackupDoPrograma(Ata ata, AcessoAoBackup acesso)
{
    private readonly SemaphoreSlim _umPorVez = new(1, 1);

    /// <summary>O supabase.json e a sessão do usuário de backup.</summary>
    public AcessoAoBackup Acesso => acesso;

    /// <summary>Faz um backup agora, esperando o que estiver em andamento terminar.</summary>
    public Task FazerAsync(TimeSpan? tempoMaximo = null) =>
        UmPorVezAsync(tempoMaximo, (armazenamento, cancelamento) => ata.Backups.FazerAsync(armazenamento, cancelamento));

    /// <summary>Na abertura: tenta de novo o backup que falhou. Devolve se tentou.</summary>
    public async Task<bool> FazerSePendenteAsync(TimeSpan? tempoMaximo = null)
    {
        var tentou = false;
        await UmPorVezAsync(tempoMaximo, async (armazenamento, cancelamento) =>
            tentou = await ata.Backups.FazerSePendenteAsync(armazenamento, cancelamento));
        return tentou;
    }

    /// <summary>
    /// Roda a operação com um armazenamento novo e, se pedido, com tempo máximo. Passado o tempo, devolve o controle
    /// mesmo que o cliente do Supabase não atenda ao cancelamento (ao fechar, o programa não pode ficar preso);
    /// o núcleo já deixou o backup pendente.
    /// </summary>
    private async Task UmPorVezAsync(TimeSpan? tempoMaximo, Func<IArmazenamentoDeBackup, CancellationToken, Task> operacao)
    {
        using var cancelamento = tempoMaximo is { } tempo ? new CancellationTokenSource(tempo) : new CancellationTokenSource();
        await _umPorVez.WaitAsync(cancelamento.Token);
        try
        {
            var trabalho = operacao(acesso.NovoArmazenamento(), cancelamento.Token);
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
