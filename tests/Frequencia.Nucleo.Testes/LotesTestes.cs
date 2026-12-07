namespace Frequencia.Nucleo.Testes;

/// <summary>Hoje, nestes testes, é segunda-feira, 07/12/2026.</summary>
public sealed class LotesTestes : IDisposable
{
    private readonly BancoTemporario _banco = new();

    public void Dispose() => _banco.Dispose();

    private static DateOnly Dez(int dia) => new(2026, 12, dia);

    private static Funcionario Cadastrar(Ata ata, string nome, DateOnly admissao, DateOnly? desligamento = null) =>
        ata.Funcionarios.Cadastrar(new DadosDoFuncionario(nome, null, admissao, desligamento));

    [Fact]
    public void Todos_trabalharam_preenche_so_quem_esta_sem_registro()
    {
        using var ata = _banco.Abrir();
        var ana = Cadastrar(ata, "Ana Souza", Dez(1));
        var bruno = Cadastrar(ata, "Bruno Lima", Dez(1));
        var carla = Cadastrar(ata, "Carla Dias", Dez(1));
        var diego = Cadastrar(ata, "Diego Alves", Dez(1));
        Cadastrar(ata, "Elisa Rocha", Dez(1), desligamento: Dez(4));
        ata.Registros.Definir(bruno.Id, Dez(7), new DadosDoRegistro(TipoDeDia.Folga, Observacao: "Folga pelo sábado"));
        ata.Registros.Definir(carla.Id, Dez(7), new DadosDoRegistro(TipoDeDia.Falta));

        var marcados = ata.Lotes.MarcarTodosSemRegistroComoTrabalhado(Dez(7));

        Assert.Equal(2, marcados);
        Assert.Equal(
            [
                ("Ana Souza", (TipoDeDia?)TipoDeDia.Trabalhado, (string?)null),
                ("Bruno Lima", TipoDeDia.Folga, "Folga pelo sábado"),
                ("Carla Dias", TipoDeDia.Falta, null),
                ("Diego Alves", TipoDeDia.Trabalhado, null),
            ],
            ata.Registros.ListarDia(Dez(7)).Select(l => (l.Funcionario.Nome, l.Registro?.Tipo, l.Registro?.Observacao)));
        Assert.False(ata.Registros.Obter(ana.Id, Dez(7))!.Extra);
        Assert.Null(ata.Registros.Obter(diego.Id, Dez(6)));
    }

    [Fact]
    public void Feriado_para_todos_substitui_os_registros_dos_ativos_e_ignora_os_inativos()
    {
        using var ata = _banco.Abrir();
        var ana = Cadastrar(ata, "Ana Souza", Dez(1));
        var bruno = Cadastrar(ata, "Bruno Lima", Dez(1));
        var elisa = Cadastrar(ata, "Elisa Rocha", Dez(1), desligamento: Dez(7));
        var fabio = Cadastrar(ata, "Fábio Nunes", Dez(9));
        ata.Registros.Definir(ana.Id, Dez(8), new DadosDoRegistro(TipoDeDia.Trabalhado, Extra: true, Observacao: "Inventário"));

        var marcados = ata.Lotes.FeriadoParaTodos(Dez(8));

        Assert.Equal(2, marcados);
        Assert.Equal(new RegistroDeDia(ana.Id, Dez(8), TipoDeDia.Feriado, false, null), ata.Registros.Obter(ana.Id, Dez(8)));
        Assert.Equal(new RegistroDeDia(bruno.Id, Dez(8), TipoDeDia.Feriado, false, null), ata.Registros.Obter(bruno.Id, Dez(8)));
        Assert.Null(ata.Registros.Obter(elisa.Id, Dez(8)));
        Assert.Null(ata.Registros.Obter(fabio.Id, Dez(8)));
    }

    [Fact]
    public void Ferias_por_periodo_marca_cada_data_ativa_do_intervalo_com_domingo_e_futuro_substituindo()
    {
        using var ata = _banco.Abrir();
        // Admitida em 03/12 e desligada em 15/12; férias pedidas de 01/12 a 20/12. Hoje é 07/12.
        var carla = Cadastrar(ata, "Carla Dias", Dez(3), desligamento: Dez(15));
        var bruno = Cadastrar(ata, "Bruno Lima", Dez(1));
        ata.Registros.Definir(carla.Id, Dez(4), new DadosDoRegistro(TipoDeDia.Trabalhado, Extra: true, Observacao: "Atraso"));

        var marcados = ata.Lotes.FeriasPorPeriodo(carla.Id, Dez(1), Dez(20));

        Assert.Equal(13, marcados); // 03/12 a 15/12, domingos 06 e 13 incluídos
        for (var dia = 3; dia <= 15; dia++)
            Assert.Equal(new RegistroDeDia(carla.Id, Dez(dia), TipoDeDia.Ferias, false, null), ata.Registros.Obter(carla.Id, Dez(dia)));
        Assert.Null(ata.Registros.Obter(carla.Id, Dez(2)));
        Assert.Null(ata.Registros.Obter(carla.Id, Dez(16)));
        Assert.Null(ata.Registros.Obter(bruno.Id, Dez(4)));
    }

    [Fact]
    public void Ferias_por_periodo_com_fim_antes_do_inicio_e_recusado()
    {
        using var ata = _banco.Abrir();
        var carla = Cadastrar(ata, "Carla Dias", Dez(1));

        Assert.Throws<DadosInvalidosException>(() => ata.Lotes.FeriasPorPeriodo(carla.Id, Dez(10), Dez(9)));
        Assert.Null(ata.Registros.Obter(carla.Id, Dez(9)));
    }

    [Fact]
    public void Ferias_por_periodo_de_funcionario_inexistente_e_recusado()
    {
        using var ata = _banco.Abrir();

        Assert.Throws<FuncionarioNaoEncontradoException>(() => ata.Lotes.FeriasPorPeriodo(999, Dez(1), Dez(2)));
    }
}
