namespace Frequencia.Nucleo.Testes;

/// <summary>
/// A restauração de um backup: a lista do que há no armazenamento e a troca do banco local, guardando antes
/// uma cópia do banco atual. Armazenamento falso em memória e Relógio controlado pelo teste.
/// </summary>
public sealed class RestauracaoTestes : IDisposable
{
    private readonly BancoTemporario _banco = new();
    private readonly ArmazenamentoEmMemoria _armazenamento = new();

    public void Dispose() => _banco.Dispose();

    [Fact]
    public async Task Lista_os_backups_do_mais_recente_para_o_mais_antigo_ignorando_o_que_nao_e_backup()
    {
        await _armazenamento.EnviarAsync("frequencia-2026-12-05_18-00-00.db", []);
        await _armazenamento.EnviarAsync("frequencia-2026-12-07_09-15-30.db", []);
        await _armazenamento.EnviarAsync("anotacoes.txt", []);
        await _armazenamento.EnviarAsync("frequencia-2026-11-30_18-00-00.db", []);

        var backups = await Restauracao.ListarAsync(_armazenamento);

        Assert.Equal(
            [
                new BackupDisponivel("frequencia-2026-12-07_09-15-30.db", new DateTime(2026, 12, 7, 9, 15, 30)),
                new BackupDisponivel("frequencia-2026-12-05_18-00-00.db", new DateTime(2026, 12, 5, 18, 0, 0)),
                new BackupDisponivel("frequencia-2026-11-30_18-00-00.db", new DateTime(2026, 11, 30, 18, 0, 0)),
            ],
            backups);
    }

    private static List<string> Nomes(Ata ata) => ata.Funcionarios.Listar().Select(f => f.Nome).ToList();

    [Fact]
    public async Task Restaurar_deixa_o_banco_com_o_backup_escolhido_e_guarda_antes_uma_copia_do_banco_atual()
    {
        using (var ata = _banco.Abrir())
        {
            ata.Funcionarios.Cadastrar(new DadosDoFuncionario("Ana Souza", "Vendedora", new DateOnly(2026, 12, 1)));
            _banco.Relogio.Agora = new DateTime(2026, 12, 5, 18, 0, 0);
            await ata.Backups.FazerAsync(_armazenamento);
            ata.Funcionarios.Cadastrar(new DadosDoFuncionario("Bruno Lima", null, new DateOnly(2026, 12, 1)));
            _banco.Relogio.Agora = new DateTime(2026, 12, 7, 18, 0, 0);
            await ata.Backups.FazerAsync(_armazenamento);
            ata.Funcionarios.Cadastrar(new DadosDoFuncionario("Carla Dias", "Caixa", new DateOnly(2026, 12, 3)));
        }
        _banco.Relogio.Agora = new DateTime(2026, 12, 8, 10, 0, 0);
        var doDia5 = (await Restauracao.ListarAsync(_armazenamento))[^1];

        var baixado = await Restauracao.BaixarAsync(_armazenamento, doDia5, _banco.Caminho);
        var copiaLocal = baixado.Substituir(_banco.Relogio);

        using (var restaurada = _banco.Abrir())
            Assert.Equal(["Ana Souza"], Nomes(restaurada));
        Assert.Equal(
            Path.Combine(Path.GetDirectoryName(_banco.Caminho)!, "copias-locais", "frequencia-antes-da-restauracao-2026-12-08_10-00-00.db"),
            copiaLocal);
        using var copia = Ata.Abrir(copiaLocal!, _banco.Relogio);
        Assert.Equal(["Ana Souza", "Bruno Lima", "Carla Dias"], Nomes(copia));
    }

    /// <summary>
    /// Deixa o banco como um travamento deixaria: uma gravação (o Funcionário dado) só no -wal, ainda não levada
    /// para o arquivo do banco.
    /// </summary>
    private static void SimularTravamentoComGravacaoSoNoWal(string caminhoDoBanco, string nome)
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        var semAGravacao = caminhoDoBanco + ".antes";
        File.Copy(caminhoDoBanco, semAGravacao);
        using (var conexao = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={caminhoDoBanco};Pooling=False"))
        {
            conexao.Open();
            var comando = conexao.CreateCommand();
            comando.CommandText = "PRAGMA journal_mode = WAL; PRAGMA wal_autocheckpoint = 0; " +
                                  "INSERT INTO Funcionarios (Nome, Admissao) VALUES ($nome, '2026-12-01');";
            comando.Parameters.AddWithValue("$nome", nome);
            comando.ExecuteNonQuery();
            File.Copy(caminhoDoBanco + "-wal", caminhoDoBanco + "-wal.pendente");
        }
        File.Copy(semAGravacao, caminhoDoBanco, overwrite: true);
        File.Move(caminhoDoBanco + "-wal.pendente", caminhoDoBanco + "-wal", overwrite: true);
        File.Delete(caminhoDoBanco + "-shm");
        File.Delete(semAGravacao);
    }

    [Fact]
    public async Task Wal_esquecido_por_um_travamento_entra_na_copia_local_e_nao_se_mistura_ao_banco_restaurado()
    {
        using (var ata = _banco.Abrir())
        {
            ata.Funcionarios.Cadastrar(new DadosDoFuncionario("Ana Souza", "Vendedora", new DateOnly(2026, 12, 1)));
            await ata.Backups.FazerAsync(_armazenamento);
            ata.Funcionarios.Cadastrar(new DadosDoFuncionario("Bruno Lima", null, new DateOnly(2026, 12, 1)));
        }
        SimularTravamentoComGravacaoSoNoWal(_banco.Caminho, "Carla Dias");
        var backup = Assert.Single(await Restauracao.ListarAsync(_armazenamento));

        var copiaLocal = (await Restauracao.BaixarAsync(_armazenamento, backup, _banco.Caminho)).Substituir(_banco.Relogio);

        using (var restaurada = _banco.Abrir())
            Assert.Equal(["Ana Souza"], Nomes(restaurada));
        using var copia = Ata.Abrir(copiaLocal!, _banco.Relogio);
        Assert.Equal(["Ana Souza", "Bruno Lima", "Carla Dias"], Nomes(copia));
    }

    [Fact]
    public async Task Banco_restaurado_tem_o_backup_escolhido_como_ultimo_sucesso_e_nada_pendente()
    {
        using (var ata = _banco.Abrir())
        {
            _banco.Relogio.Agora = new DateTime(2026, 12, 5, 18, 0, 0);
            await ata.Backups.FazerAsync(_armazenamento);
            _banco.Relogio.Agora = new DateTime(2026, 12, 7, 18, 0, 0);
            _armazenamento.Falhar = true;
            await Assert.ThrowsAsync<IOException>(() => ata.Backups.FazerAsync(_armazenamento));
        }
        _armazenamento.Falhar = false;

        var backup = Assert.Single(await Restauracao.ListarAsync(_armazenamento));
        (await Restauracao.BaixarAsync(_armazenamento, backup, _banco.Caminho)).Substituir(_banco.Relogio);

        using var restaurada = _banco.Abrir();
        Assert.Equal(new DateTime(2026, 12, 5, 18, 0, 0), restaurada.Backups.UltimoSucesso);
        Assert.False(restaurada.Backups.Pendente);
    }

    [Fact]
    public async Task Arquivo_que_nao_e_uma_ata_nao_toca_no_banco_atual()
    {
        using (var ata = _banco.Abrir())
            ata.Funcionarios.Cadastrar(new DadosDoFuncionario("Ana Souza", "Vendedora", new DateOnly(2026, 12, 1)));
        await _armazenamento.EnviarAsync("frequencia-2026-12-05_18-00-00.db", "não é um banco"u8.ToArray());
        var backup = Assert.Single(await Restauracao.ListarAsync(_armazenamento));

        await Assert.ThrowsAsync<InvalidDataException>(() => Restauracao.BaixarAsync(_armazenamento, backup, _banco.Caminho));

        Assert.False(File.Exists(_banco.Caminho + ".restaurando"));
        using var atual = _banco.Abrir();
        Assert.Equal(["Ana Souza"], Nomes(atual));
    }

    [Fact]
    public async Task Na_primeira_abertura_sem_banco_restaura_sem_copia_local()
    {
        using (var outroPc = new BancoTemporario())
        using (var ata = outroPc.Abrir())
        {
            ata.Funcionarios.Cadastrar(new DadosDoFuncionario("Ana Souza", "Vendedora", new DateOnly(2026, 12, 1)));
            await ata.Backups.FazerAsync(_armazenamento);
        }
        Assert.False(File.Exists(_banco.Caminho));
        var backup = Assert.Single(await Restauracao.ListarAsync(_armazenamento));

        var copiaLocal = (await Restauracao.BaixarAsync(_armazenamento, backup, _banco.Caminho)).Substituir(_banco.Relogio);

        Assert.Null(copiaLocal);
        using var restaurada = _banco.Abrir();
        Assert.Equal(["Ana Souza"], Nomes(restaurada));
    }
}
