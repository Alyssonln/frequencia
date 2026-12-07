namespace Frequencia.Nucleo.Testes;

/// <summary>
/// O backup manual: cópia consistente do banco enviada ao armazenamento remoto. Hoje, nestes testes, é 07/12/2026, 09:00.
/// </summary>
public sealed class BackupTestes : IDisposable
{
    private readonly BancoTemporario _banco = new();
    private readonly ArmazenamentoEmMemoria _armazenamento = new();

    public void Dispose() => _banco.Dispose();

    [Fact]
    public async Task Backup_e_enviado_com_a_data_e_a_hora_no_nome()
    {
        using var ata = _banco.Abrir();
        _banco.Relogio.Agora = new DateTime(2026, 12, 7, 18, 30, 5);

        await ata.Backups.FazerAsync(_armazenamento);

        Assert.Equal(["frequencia-2026-12-07_18-30-05.db"], _armazenamento.Arquivos.Keys);
    }

    [Fact]
    public async Task Arquivo_enviado_abre_como_uma_ata_com_os_dados_do_banco()
    {
        using (var ata = _banco.Abrir())
        {
            var ana = ata.Funcionarios.Cadastrar(new DadosDoFuncionario("Ana Souza", "Vendedora", new DateOnly(2026, 12, 1)));
            ata.Registros.Definir(ana.Id, new DateOnly(2026, 12, 7), new DadosDoRegistro(TipoDeDia.Trabalhado, Observacao: "Atraso: chegou 08:10"));

            await ata.Backups.FazerAsync(_armazenamento);
        }

        using var copia = new BancoTemporario();
        File.WriteAllBytes(copia.Caminho, _armazenamento.Arquivos.Values.Single());
        using var restaurada = copia.Abrir();
        var funcionario = Assert.Single(restaurada.Funcionarios.Listar());
        Assert.Equal("Ana Souza", funcionario.Nome);
        Assert.Equal("Atraso: chegou 08:10", restaurada.Registros.Obter(funcionario.Id, new DateOnly(2026, 12, 7))?.Observacao);
    }

    [Fact]
    public async Task Data_do_ultimo_backup_e_registrada_quando_o_envio_da_certo_e_continua_ao_reabrir()
    {
        using (var ata = _banco.Abrir())
        {
            Assert.Null(ata.Backups.UltimoSucesso);
            _banco.Relogio.Agora = new DateTime(2026, 12, 7, 18, 30, 5);

            await ata.Backups.FazerAsync(_armazenamento);

            Assert.Equal(new DateTime(2026, 12, 7, 18, 30, 5), ata.Backups.UltimoSucesso);
        }

        using var reaberta = _banco.Abrir();
        Assert.Equal(new DateTime(2026, 12, 7, 18, 30, 5), reaberta.Backups.UltimoSucesso);
    }

    [Fact]
    public async Task Envio_que_falha_nao_muda_a_data_do_ultimo_backup()
    {
        using var ata = _banco.Abrir();
        _banco.Relogio.Agora = new DateTime(2026, 12, 5, 18, 0, 0);
        await ata.Backups.FazerAsync(_armazenamento);

        _banco.Relogio.Agora = new DateTime(2026, 12, 7, 18, 30, 5);
        _armazenamento.Falhar = true;
        await Assert.ThrowsAsync<IOException>(() => ata.Backups.FazerAsync(_armazenamento));

        Assert.Equal(new DateTime(2026, 12, 5, 18, 0, 0), ata.Backups.UltimoSucesso);
    }
}
