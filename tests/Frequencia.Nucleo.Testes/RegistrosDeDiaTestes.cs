namespace Frequencia.Nucleo.Testes;

public sealed class RegistrosDeDiaTestes : IDisposable
{
    private static readonly DateOnly Segunda = new(2026, 12, 7);

    private readonly BancoTemporario _banco = new();

    public void Dispose() => _banco.Dispose();

    private static Funcionario CadastrarAna(Ata ata, DateOnly? desligamento = null) =>
        ata.Funcionarios.Cadastrar(new DadosDoFuncionario("Ana Souza", null, new DateOnly(2026, 12, 1), desligamento));

    [Fact]
    public void Registro_definido_continua_la_ao_reabrir_a_ata()
    {
        int anaId;
        using (var ata = _banco.Abrir())
        {
            anaId = CadastrarAna(ata).Id;
            ata.Registros.Definir(anaId, Segunda, new DadosDoRegistro(TipoDeDia.Trabalhado, Extra: true, Observacao: "Atraso: chegou 08:10"));
        }

        using var reaberta = _banco.Abrir();
        Assert.Equal(
            new RegistroDeDia(anaId, Segunda, TipoDeDia.Trabalhado, true, "Atraso: chegou 08:10"),
            reaberta.Registros.Obter(anaId, Segunda));
    }

    [Fact]
    public void Definir_de_novo_substitui_o_registro_da_data()
    {
        using var ata = _banco.Abrir();
        var ana = CadastrarAna(ata);
        ata.Registros.Definir(ana.Id, Segunda, new DadosDoRegistro(TipoDeDia.Trabalhado, Observacao: "Atraso"));

        ata.Registros.Definir(ana.Id, Segunda, new DadosDoRegistro(TipoDeDia.Falta));

        Assert.Equal(new RegistroDeDia(ana.Id, Segunda, TipoDeDia.Falta, false, null), ata.Registros.Obter(ana.Id, Segunda));
    }

    [Fact]
    public void Limpar_apaga_o_registro_da_data_e_pode_ser_definido_de_novo()
    {
        using var ata = _banco.Abrir();
        var ana = CadastrarAna(ata);
        ata.Registros.Definir(ana.Id, Segunda, new DadosDoRegistro(TipoDeDia.Folga));
        ata.Registros.Definir(ana.Id, Segunda.AddDays(1), new DadosDoRegistro(TipoDeDia.Trabalhado));

        ata.Registros.Limpar(ana.Id, Segunda);

        Assert.Null(ata.Registros.Obter(ana.Id, Segunda));
        Assert.NotNull(ata.Registros.Obter(ana.Id, Segunda.AddDays(1)));
        ata.Registros.Definir(ana.Id, Segunda, new DadosDoRegistro(TipoDeDia.Falta));
        Assert.Equal(TipoDeDia.Falta, ata.Registros.Obter(ana.Id, Segunda)?.Tipo);
    }

    [Theory]
    [InlineData(TipoDeDia.Folga)]
    [InlineData(TipoDeDia.Falta)]
    [InlineData(TipoDeDia.Atestado)]
    [InlineData(TipoDeDia.Ferias)]
    [InlineData(TipoDeDia.Feriado)]
    public void Extra_so_vale_para_dia_trabalhado(TipoDeDia tipo)
    {
        using var ata = _banco.Abrir();
        var ana = CadastrarAna(ata);

        Assert.Throws<DadosInvalidosException>(() =>
            ata.Registros.Definir(ana.Id, Segunda, new DadosDoRegistro(tipo, Extra: true)));
        Assert.Null(ata.Registros.Obter(ana.Id, Segunda));
    }

    [Fact]
    public void Trocar_o_tipo_desmarca_o_extra_e_mantem_a_observacao()
    {
        using var ata = _banco.Abrir();
        var ana = CadastrarAna(ata);
        ata.Registros.Definir(ana.Id, Segunda, new DadosDoRegistro(TipoDeDia.Trabalhado, Extra: true, Observacao: "Inventário"));

        ata.Registros.DefinirTipo(ana.Id, Segunda, TipoDeDia.Folga);
        Assert.Equal(new RegistroDeDia(ana.Id, Segunda, TipoDeDia.Folga, false, "Inventário"), ata.Registros.Obter(ana.Id, Segunda));

        ata.Registros.DefinirTipo(ana.Id, Segunda, TipoDeDia.Trabalhado);
        Assert.Equal(new RegistroDeDia(ana.Id, Segunda, TipoDeDia.Trabalhado, false, "Inventário"), ata.Registros.Obter(ana.Id, Segunda));
    }

    [Fact]
    public void Escolher_de_novo_o_mesmo_tipo_mantem_o_extra()
    {
        using var ata = _banco.Abrir();
        var ana = CadastrarAna(ata);
        ata.Registros.Definir(ana.Id, Segunda, new DadosDoRegistro(TipoDeDia.Trabalhado, Extra: true));

        ata.Registros.DefinirTipo(ana.Id, Segunda, TipoDeDia.Trabalhado);

        Assert.True(ata.Registros.Obter(ana.Id, Segunda)?.Extra);
    }

    [Fact]
    public void Definir_tipo_numa_data_sem_registro_cria_o_registro()
    {
        using var ata = _banco.Abrir();
        var ana = CadastrarAna(ata);

        ata.Registros.DefinirTipo(ana.Id, Segunda, TipoDeDia.Atestado);

        Assert.Equal(new RegistroDeDia(ana.Id, Segunda, TipoDeDia.Atestado, false, null), ata.Registros.Obter(ana.Id, Segunda));
    }

    [Fact]
    public void Observacao_e_gravada_sem_espacos_nas_pontas_e_vazia_vira_sem_observacao()
    {
        using var ata = _banco.Abrir();
        var ana = CadastrarAna(ata);

        Assert.Equal("Atraso: chegou 08:10", ata.Registros.Definir(ana.Id, Segunda, new DadosDoRegistro(TipoDeDia.Trabalhado, Observacao: "  Atraso: chegou 08:10 ")).Observacao);
        Assert.Null(ata.Registros.Definir(ana.Id, Segunda, new DadosDoRegistro(TipoDeDia.Trabalhado, Observacao: "   ")).Observacao);
    }

    [Fact]
    public void Registro_e_recusado_antes_da_admissao_e_depois_do_desligamento()
    {
        using var ata = _banco.Abrir();
        var ana = CadastrarAna(ata, desligamento: new DateOnly(2026, 12, 10));

        Assert.Throws<DadosInvalidosException>(() =>
            ata.Registros.Definir(ana.Id, new DateOnly(2026, 11, 30), new DadosDoRegistro(TipoDeDia.Trabalhado)));
        Assert.Throws<DadosInvalidosException>(() =>
            ata.Registros.DefinirTipo(ana.Id, new DateOnly(2026, 12, 11), TipoDeDia.Trabalhado));
        Assert.Null(ata.Registros.Obter(ana.Id, new DateOnly(2026, 11, 30)));
        Assert.Null(ata.Registros.Obter(ana.Id, new DateOnly(2026, 12, 11)));
    }

    [Fact]
    public void Registro_e_aceito_no_dia_da_admissao_e_no_dia_do_desligamento()
    {
        using var ata = _banco.Abrir();
        var ana = CadastrarAna(ata, desligamento: new DateOnly(2026, 12, 10));

        ata.Registros.Definir(ana.Id, new DateOnly(2026, 12, 1), new DadosDoRegistro(TipoDeDia.Trabalhado));
        ata.Registros.Definir(ana.Id, new DateOnly(2026, 12, 10), new DadosDoRegistro(TipoDeDia.Trabalhado));

        Assert.NotNull(ata.Registros.Obter(ana.Id, new DateOnly(2026, 12, 1)));
        Assert.NotNull(ata.Registros.Obter(ana.Id, new DateOnly(2026, 12, 10)));
    }

    [Fact]
    public void Domingo_aceita_registro()
    {
        using var ata = _banco.Abrir();
        var ana = CadastrarAna(ata);
        var domingo = new DateOnly(2026, 12, 6);

        ata.Registros.Definir(ana.Id, domingo, new DadosDoRegistro(TipoDeDia.Trabalhado, Extra: true));

        Assert.Equal(new RegistroDeDia(ana.Id, domingo, TipoDeDia.Trabalhado, true, null), ata.Registros.Obter(ana.Id, domingo));
    }

    [Fact]
    public void Registro_de_funcionario_inexistente_e_recusado()
    {
        using var ata = _banco.Abrir();

        Assert.Throws<FuncionarioNaoEncontradoException>(() =>
            ata.Registros.Definir(999, Segunda, new DadosDoRegistro(TipoDeDia.Trabalhado)));
    }

    [Fact]
    public void Dia_lista_os_funcionarios_ativos_na_data_com_seus_registros()
    {
        using var ata = _banco.Abrir();
        var fabio = ata.Funcionarios.Cadastrar(new DadosDoFuncionario("Fábio Nunes", "Gerente", new DateOnly(2021, 2, 1)));
        var carla = ata.Funcionarios.Cadastrar(new DadosDoFuncionario("Carla Dias", "Caixa", new DateOnly(2026, 12, 3)));
        ata.Funcionarios.Cadastrar(new DadosDoFuncionario("Elisa Rocha", null, new DateOnly(2022, 5, 2), new DateOnly(2026, 12, 4)));
        ata.Funcionarios.Cadastrar(new DadosDoFuncionario("Bruno Lima", null, new DateOnly(2026, 12, 8)));
        ata.Registros.Definir(fabio.Id, Segunda, new DadosDoRegistro(TipoDeDia.Folga, Observacao: "Folga pelo sábado"));
        ata.Registros.Definir(fabio.Id, Segunda.AddDays(-1), new DadosDoRegistro(TipoDeDia.Trabalhado));

        var dia = ata.Registros.ListarDia(Segunda);

        Assert.Equal(
            [
                new LinhaDoDia(carla, null, EmAberto: true),
                new LinhaDoDia(fabio, new RegistroDeDia(fabio.Id, Segunda, TipoDeDia.Folga, false, "Folga pelo sábado"), EmAberto: false),
            ],
            dia);
    }

    [Fact]
    public void Limpar_data_sem_registro_nao_faz_nada()
    {
        using var ata = _banco.Abrir();
        var ana = CadastrarAna(ata);

        ata.Registros.Limpar(ana.Id, Segunda);

        Assert.Null(ata.Registros.Obter(ana.Id, Segunda));
    }
}
