namespace Frequencia.Nucleo.Testes;

public sealed class CadastroDeFuncionariosTestes : IDisposable
{
    private readonly BancoTemporario _banco = new();

    public void Dispose() => _banco.Dispose();

    [Fact]
    public void Funcionario_cadastrado_continua_la_ao_reabrir_a_ata()
    {
        using (var ata = _banco.Abrir())
        {
            ata.Funcionarios.Cadastrar(new DadosDoFuncionario("Ana Souza", "Vendedora", new DateOnly(2024, 3, 1)));
        }

        using var reaberta = _banco.Abrir();
        var ana = Assert.Single(reaberta.Funcionarios.Listar());
        Assert.Equal("Ana Souza", ana.Nome);
        Assert.Equal("Vendedora", ana.Cargo);
        Assert.Equal(new DateOnly(2024, 3, 1), ana.Admissao);
        Assert.Null(ana.Desligamento);
    }

    [Fact]
    public void Editar_altera_os_dados_e_registra_o_desligamento()
    {
        using var ata = _banco.Abrir();
        var elisa = ata.Funcionarios.Cadastrar(new DadosDoFuncionario("Elisa Rocha", null, new DateOnly(2022, 5, 2)));

        ata.Funcionarios.Editar(elisa.Id, new DadosDoFuncionario("Elisa R. Rocha", "Vendedora", new DateOnly(2022, 5, 2), new DateOnly(2026, 12, 4)));

        var editada = ata.Funcionarios.Obter(elisa.Id);
        Assert.Equal(new Funcionario(elisa.Id, "Elisa R. Rocha", "Vendedora", new DateOnly(2022, 5, 2), new DateOnly(2026, 12, 4)), editada);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Nome_e_obrigatorio(string nome)
    {
        using var ata = _banco.Abrir();

        Assert.Throws<DadosInvalidosException>(() =>
            ata.Funcionarios.Cadastrar(new DadosDoFuncionario(nome, null, new DateOnly(2026, 1, 1))));
        Assert.Empty(ata.Funcionarios.Listar());
    }

    [Fact]
    public void Nome_nulo_e_recusado_como_dado_invalido()
    {
        using var ata = _banco.Abrir();

        Assert.Throws<DadosInvalidosException>(() =>
            ata.Funcionarios.Cadastrar(new DadosDoFuncionario(null!, null, new DateOnly(2026, 1, 1))));
    }

    [Fact]
    public void Lista_vem_em_ordem_alfabetica_do_portugues()
    {
        using var ata = _banco.Abrir();
        foreach (var nome in new[] { "Zé Carlos", "álvaro Pires", "Ágata Lima", "bruno Lima", "Ana Souza" })
            ata.Funcionarios.Cadastrar(new DadosDoFuncionario(nome, null, new DateOnly(2026, 1, 1)));

        Assert.Equal(
            ["Ágata Lima", "álvaro Pires", "Ana Souza", "bruno Lima", "Zé Carlos"],
            ata.Funcionarios.Listar().Select(f => f.Nome));
        Assert.Equal(
            ["Ágata Lima", "álvaro Pires", "Ana Souza", "bruno Lima", "Zé Carlos"],
            ata.Funcionarios.ListarAtivosEm(new DateOnly(2026, 1, 1)).Select(f => f.Nome));
    }

    [Fact]
    public void Desligamento_nao_pode_ser_antes_da_admissao()
    {
        using var ata = _banco.Abrir();
        var bruno = ata.Funcionarios.Cadastrar(new DadosDoFuncionario("Bruno Lima", null, new DateOnly(2023, 8, 15)));

        Assert.Throws<DadosInvalidosException>(() =>
            ata.Funcionarios.Editar(bruno.Id, new DadosDoFuncionario("Bruno Lima", null, new DateOnly(2023, 8, 15), new DateOnly(2023, 8, 14))));
        Assert.Null(ata.Funcionarios.Obter(bruno.Id).Desligamento);
    }

    [Fact]
    public void Desligamento_no_dia_da_admissao_e_aceito()
    {
        using var ata = _banco.Abrir();

        var carla = ata.Funcionarios.Cadastrar(new DadosDoFuncionario("Carla Dias", null, new DateOnly(2026, 12, 3), new DateOnly(2026, 12, 3)));

        Assert.Equal(new DateOnly(2026, 12, 3), carla.Desligamento);
    }

    [Fact]
    public void Alterar_as_datas_e_impedido_quando_ha_registros_fora_do_novo_periodo()
    {
        using var ata = _banco.Abrir();
        var elisa = ata.Funcionarios.Cadastrar(new DadosDoFuncionario("Elisa Rocha", null, new DateOnly(2026, 12, 1)));
        foreach (var dia in new[] { 1, 2, 3, 9, 10 })
            ata.Registros.Definir(elisa.Id, new DateOnly(2026, 12, dia), new DadosDoRegistro(TipoDeDia.Trabalhado));

        var erro = Assert.Throws<RegistrosForaDoPeriodoException>(() =>
            ata.Funcionarios.Editar(elisa.Id, new DadosDoFuncionario("Elisa Rocha", null, new DateOnly(2026, 12, 3), new DateOnly(2026, 12, 8))));

        Assert.Equal([new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 2), new DateOnly(2026, 12, 9), new DateOnly(2026, 12, 10)], erro.Datas);
        Assert.Contains("01/12/2026", erro.Message);
        Assert.Contains("10/12/2026", erro.Message);
        Assert.Equal(new DateOnly(2026, 12, 1), ata.Funcionarios.Obter(elisa.Id).Admissao);
        Assert.Null(ata.Funcionarios.Obter(elisa.Id).Desligamento);
    }

    [Fact]
    public void Alterar_as_datas_e_permitido_quando_os_registros_continuam_dentro_do_periodo()
    {
        using var ata = _banco.Abrir();
        var elisa = ata.Funcionarios.Cadastrar(new DadosDoFuncionario("Elisa Rocha", null, new DateOnly(2026, 12, 1)));
        ata.Registros.Definir(elisa.Id, new DateOnly(2026, 12, 3), new DadosDoRegistro(TipoDeDia.Trabalhado));
        ata.Registros.Definir(elisa.Id, new DateOnly(2026, 12, 8), new DadosDoRegistro(TipoDeDia.Trabalhado));

        var editada = ata.Funcionarios.Editar(elisa.Id, new DadosDoFuncionario("Elisa Rocha", null, new DateOnly(2026, 12, 3), new DateOnly(2026, 12, 8)));

        Assert.Equal(new DateOnly(2026, 12, 3), editada.Admissao);
        Assert.Equal(new DateOnly(2026, 12, 8), editada.Desligamento);
    }

    [Fact]
    public void Nome_e_cargo_sao_gravados_sem_espacos_nas_pontas_e_cargo_vazio_vira_sem_cargo()
    {
        using var ata = _banco.Abrir();

        var diego = ata.Funcionarios.Cadastrar(new DadosDoFuncionario("  Diego Alves ", "  ", new DateOnly(2025, 1, 10)));

        Assert.Equal("Diego Alves", diego.Nome);
        Assert.Null(diego.Cargo);
    }
}
