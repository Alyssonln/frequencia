namespace Frequencia.Nucleo.Testes;

/// <summary>
/// O backup automático: retenção dos arquivos guardados, nova tentativa depois de uma falha e o aviso de
/// mais de 3 dias sem backup. Armazenamento falso em memória e Relógio controlado pelo teste.
/// </summary>
public sealed class BackupAutomaticoTestes : IDisposable
{
    private readonly BancoTemporario _banco = new();
    private readonly ArmazenamentoEmMemoria _armazenamento = new();

    public void Dispose() => _banco.Dispose();

    /// <summary>Um backup de um dia passado, às 18:00, já guardado no armazenamento.</summary>
    private Task JaGuardado(DateOnly dia) =>
        _armazenamento.EnviarAsync($"frequencia-{dia:yyyy-MM-dd}_18-00-00.db", []);

    [Fact]
    public async Task Retencao_guarda_os_30_mais_recentes_e_o_ultimo_de_cada_um_dos_12_meses()
    {
        using var ata = _banco.Abrir();
        // Um backup por dia, de 01/10/2025 a 06/12/2026, e um arquivo que não é backup.
        for (var dia = new DateOnly(2025, 10, 1); dia <= new DateOnly(2026, 12, 6); dia = dia.AddDays(1))
            await JaGuardado(dia);
        await _armazenamento.EnviarAsync("anotacoes.txt", []);
        _banco.Relogio.Agora = new DateTime(2026, 12, 7, 18, 0, 0);

        await ata.Backups.FazerAsync(_armazenamento);

        var guardados = _armazenamento.Arquivos.Keys.Order().ToList();
        Assert.Equal(
            [
                // O último de cada mês, de janeiro a outubro de 2026 (novembro e dezembro já estão entre os 30).
                "frequencia-2026-01-31_18-00-00.db", "frequencia-2026-02-28_18-00-00.db", "frequencia-2026-03-31_18-00-00.db",
                "frequencia-2026-04-30_18-00-00.db", "frequencia-2026-05-31_18-00-00.db", "frequencia-2026-06-30_18-00-00.db",
                "frequencia-2026-07-31_18-00-00.db", "frequencia-2026-08-31_18-00-00.db", "frequencia-2026-09-30_18-00-00.db",
                "frequencia-2026-10-31_18-00-00.db",
            ],
            guardados.Where(n => n.StartsWith("frequencia-") && string.CompareOrdinal(n, "frequencia-2026-11") < 0));
        // Os 30 mais recentes: de 08/11 a 07/12 (o de hoje).
        var recentes = guardados.Where(n => string.CompareOrdinal(n, "frequencia-2026-11") >= 0 && n.EndsWith(".db")).ToList();
        Assert.Equal(30, recentes.Count);
        Assert.Equal("frequencia-2026-11-08_18-00-00.db", recentes[0]);
        Assert.Equal("frequencia-2026-12-07_18-00-00.db", recentes[^1]);
        Assert.Contains("anotacoes.txt", guardados); // o que não é backup nunca é apagado
    }

    [Fact]
    public async Task Falha_na_retencao_nao_desfaz_o_backup_enviado()
    {
        using var ata = _banco.Abrir();
        _banco.Relogio.Agora = new DateTime(2026, 12, 7, 18, 0, 0);
        _armazenamento.FalharAoListar = true;

        await ata.Backups.FazerAsync(_armazenamento);

        Assert.Equal(new DateTime(2026, 12, 7, 18, 0, 0), ata.Backups.UltimoSucesso);
        Assert.False(ata.Backups.Pendente);
    }

    [Fact]
    public async Task Backup_que_falhou_ao_fechar_e_tentado_de_novo_na_proxima_abertura()
    {
        using (var ata = _banco.Abrir())
        {
            Assert.False(ata.Backups.Pendente);
            _banco.Relogio.Agora = new DateTime(2026, 12, 7, 18, 0, 0);
            _armazenamento.Falhar = true;

            await Assert.ThrowsAsync<IOException>(() => ata.Backups.FazerAsync(_armazenamento));

            Assert.True(ata.Backups.Pendente);
        }

        _armazenamento.Falhar = false;
        _banco.Relogio.Agora = new DateTime(2026, 12, 8, 8, 0, 0);
        using var reaberta = _banco.Abrir();
        Assert.True(reaberta.Backups.Pendente);

        Assert.True(await reaberta.Backups.FazerSePendenteAsync(_armazenamento));

        Assert.False(reaberta.Backups.Pendente);
        Assert.Equal(["frequencia-2026-12-08_08-00-00.db"], _armazenamento.Arquivos.Keys);
        Assert.Equal(new DateTime(2026, 12, 8, 8, 0, 0), reaberta.Backups.UltimoSucesso);
    }

    [Fact]
    public async Task Sem_backup_pendente_a_abertura_nao_envia_nada()
    {
        using var ata = _banco.Abrir();
        _banco.Relogio.Agora = new DateTime(2026, 12, 7, 18, 0, 0);
        await ata.Backups.FazerAsync(_armazenamento);
        _banco.Relogio.Agora = new DateTime(2026, 12, 8, 8, 0, 0);

        Assert.False(await ata.Backups.FazerSePendenteAsync(_armazenamento));

        Assert.Equal(["frequencia-2026-12-07_18-00-00.db"], _armazenamento.Arquivos.Keys);
    }

    [Fact]
    public async Task Aviso_aparece_so_depois_de_passados_3_dias_do_ultimo_backup_e_some_com_um_novo()
    {
        using var ata = _banco.Abrir();
        Assert.Null(ata.Backups.Aviso); // sem backup nenhum, o rodapé já diz "nenhum ainda"
        _banco.Relogio.Agora = new DateTime(2026, 12, 4, 18, 0, 0);
        await ata.Backups.FazerAsync(_armazenamento);

        _banco.Relogio.Agora = new DateTime(2026, 12, 7, 18, 0, 0); // exatamente 3 dias
        Assert.Null(ata.Backups.Aviso);

        _banco.Relogio.Agora = new DateTime(2026, 12, 7, 18, 0, 1); // 3 dias e 1 segundo
        Assert.Equal(new DateTime(2026, 12, 4, 18, 0, 0), ata.Backups.Aviso?.UltimoSucesso);

        await ata.Backups.FazerAsync(_armazenamento);
        Assert.Null(ata.Backups.Aviso);
    }

    [Fact]
    public async Task Sem_nenhum_backup_bem_sucedido_o_aviso_conta_3_dias_desde_a_primeira_falha()
    {
        using var ata = _banco.Abrir();
        _armazenamento.Falhar = true;
        _armazenamento.FalharCom = new FalhaNoArmazenamentoException(MotivoDaFalhaDoBackup.ArmazenamentoIndisponivel, "Pausado.");
        _banco.Relogio.Agora = new DateTime(2026, 12, 1, 18, 0, 0);
        await Assert.ThrowsAsync<FalhaNoArmazenamentoException>(() => ata.Backups.FazerAsync(_armazenamento));
        _banco.Relogio.Agora = new DateTime(2026, 12, 3, 8, 0, 0); // outra falha não reinicia a contagem
        await Assert.ThrowsAsync<FalhaNoArmazenamentoException>(() => ata.Backups.FazerAsync(_armazenamento));

        _banco.Relogio.Agora = new DateTime(2026, 12, 4, 18, 0, 0); // exatamente 3 dias da primeira falha
        Assert.Null(ata.Backups.Aviso);

        _banco.Relogio.Agora = new DateTime(2026, 12, 4, 18, 0, 1);
        Assert.Equal(new AvisoDeBackup(null, MotivoDaFalhaDoBackup.ArmazenamentoIndisponivel), ata.Backups.Aviso);
    }

    [Fact]
    public async Task Retencao_ao_longo_de_meses_de_backups_diarios_deixa_30_recentes_e_um_por_mes()
    {
        using var ata = _banco.Abrir();
        // Um backup por dia, às 18:00, de 01/11/2025 a 07/12/2026: a retenção roda depois de cada um.
        for (var dia = new DateOnly(2025, 11, 1); dia <= new DateOnly(2026, 12, 7); dia = dia.AddDays(1))
        {
            _banco.Relogio.Agora = dia.ToDateTime(new TimeOnly(18, 0));
            await ata.Backups.FazerAsync(_armazenamento);
        }

        var guardados = _armazenamento.Arquivos.Keys.Order().ToList();
        Assert.Equal(40, guardados.Count); // 30 recentes (08/11 a 07/12) + o último de janeiro a outubro de 2026
        Assert.Equal("frequencia-2026-01-31_18-00-00.db", guardados[0]); // dezembro de 2025 já saiu dos 12 meses
        Assert.Equal("frequencia-2026-10-31_18-00-00.db", guardados[9]);
        Assert.Equal("frequencia-2026-11-08_18-00-00.db", guardados[10]);
    }

    [Theory]
    [InlineData(MotivoDaFalhaDoBackup.SemConexao)]
    [InlineData(MotivoDaFalhaDoBackup.ArmazenamentoIndisponivel)]
    public async Task Aviso_traz_o_motivo_provavel_da_ultima_falha(MotivoDaFalhaDoBackup motivo)
    {
        using var ata = _banco.Abrir();
        _banco.Relogio.Agora = new DateTime(2026, 12, 1, 18, 0, 0);
        await ata.Backups.FazerAsync(_armazenamento);
        _banco.Relogio.Agora = new DateTime(2026, 12, 7, 18, 0, 0);
        _armazenamento.Falhar = true;
        _armazenamento.FalharCom = new FalhaNoArmazenamentoException(motivo, "Falhou.");

        await Assert.ThrowsAsync<FalhaNoArmazenamentoException>(() => ata.Backups.FazerAsync(_armazenamento));

        Assert.Equal(motivo, ata.Backups.Aviso?.MotivoProvavel);
    }

    [Fact]
    public async Task Falha_que_o_armazenamento_nao_classificou_fica_sem_motivo_provavel()
    {
        using var ata = _banco.Abrir();
        _banco.Relogio.Agora = new DateTime(2026, 12, 1, 18, 0, 0);
        await ata.Backups.FazerAsync(_armazenamento);
        _banco.Relogio.Agora = new DateTime(2026, 12, 7, 18, 0, 0);
        _armazenamento.Falhar = true;

        await Assert.ThrowsAsync<IOException>(() => ata.Backups.FazerAsync(_armazenamento));

        Assert.NotNull(ata.Backups.Aviso);
        Assert.Null(ata.Backups.Aviso!.MotivoProvavel);
    }
}
