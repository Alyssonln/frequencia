namespace Frequencia.Nucleo.Testes;

/// <summary>Hoje, nestes testes, é segunda-feira, 07/12/2026. Dezembro de 2026 começa numa terça; os domingos são 6, 13, 20 e 27.</summary>
public sealed class GradeDoMesTestes : IDisposable
{
    private readonly BancoTemporario _banco = new();

    public void Dispose() => _banco.Dispose();

    private static DateOnly Dez(int dia) => new(2026, 12, dia);

    private static Funcionario Cadastrar(Ata ata, string nome, DateOnly admissao, DateOnly? desligamento = null) =>
        ata.Funcionarios.Cadastrar(new DadosDoFuncionario(nome, null, admissao, desligamento));

    [Fact]
    public void Grade_tem_os_dias_do_mes_e_so_os_funcionarios_ativos_em_algum_dia_dele()
    {
        using var ata = _banco.Abrir();
        Cadastrar(ata, "Fábio Nunes", new DateOnly(2021, 2, 1));
        Cadastrar(ata, "Elisa Rocha", new DateOnly(2022, 5, 2), desligamento: Dez(4));
        Cadastrar(ata, "Gil Prado", new DateOnly(2022, 5, 2), desligamento: new DateOnly(2026, 11, 30));
        Cadastrar(ata, "Bruno Lima", new DateOnly(2027, 1, 4));

        var grade = ata.Grade.DoMes(2026, 12);

        Assert.Equal(31, grade.Dias.Count);
        Assert.Equal(Dez(1), grade.Dias[0]);
        Assert.Equal(Dez(31), grade.Dias[^1]);
        Assert.Equal(["Elisa Rocha", "Fábio Nunes"], grade.Linhas.Select(l => l.Funcionario.Nome));
        Assert.All(grade.Linhas, l => Assert.Equal(31, l.Celulas.Count));
    }

    [Fact]
    public void Celulas_mostram_registro_em_aberto_domingo_futuro_e_inativo()
    {
        using var ata = _banco.Abrir();
        var carla = Cadastrar(ata, "Carla Dias", Dez(3), desligamento: Dez(20));
        ata.Registros.Definir(carla.Id, Dez(4), new DadosDoRegistro(TipoDeDia.Trabalhado, Extra: true, Observacao: "Inventário"));
        ata.Registros.Definir(carla.Id, Dez(9), new DadosDoRegistro(TipoDeDia.Ferias));

        var celulas = Assert.Single(ata.Grade.DoMes(2026, 12).Linhas).Celulas;
        CelulaDaGrade Em(int dia) => celulas[dia - 1];

        Assert.Equal(new CelulaDaGrade(Dez(2), null, false, null, EmAberto: false, Inativo: true), Em(2));
        Assert.Equal(new CelulaDaGrade(Dez(3), null, false, null, EmAberto: true, Inativo: false), Em(3));
        Assert.Equal(new CelulaDaGrade(Dez(4), TipoDeDia.Trabalhado, true, "Inventário", EmAberto: false, Inativo: false), Em(4));
        Assert.True(Em(4).TemObservacao);
        Assert.Equal(new CelulaDaGrade(Dez(6), null, false, null, EmAberto: false, Inativo: false), Em(6));  // domingo
        Assert.True(Em(7).EmAberto);                                                                        // hoje
        Assert.Equal(new CelulaDaGrade(Dez(8), null, false, null, EmAberto: false, Inativo: false), Em(8));  // futuro
        Assert.Equal(TipoDeDia.Ferias, Em(9).Tipo);                                                         // futuro com registro
        Assert.False(Em(20).Inativo);                                                                       // dia do Desligamento
        Assert.True(Em(21).Inativo);
    }

    [Fact]
    public void Resumo_do_mes_conta_cada_tipo_extras_dentro_dos_trabalhados_e_os_dias_em_aberto()
    {
        using var ata = _banco.Abrir();
        var carla = Cadastrar(ata, "Carla Dias", Dez(3));                                 // admitida no meio do mês
        Cadastrar(ata, "Elisa Rocha", new DateOnly(2022, 5, 2), desligamento: Dez(4));    // desligada no meio do mês
        void Marcar(int dia, TipoDeDia tipo, bool extra = false) =>
            ata.Registros.Definir(carla.Id, Dez(dia), new DadosDoRegistro(tipo, extra));
        Marcar(3, TipoDeDia.Trabalhado);
        Marcar(4, TipoDeDia.Trabalhado, extra: true);
        Marcar(5, TipoDeDia.Folga);
        Marcar(6, TipoDeDia.Trabalhado, extra: true);  // domingo
        Marcar(8, TipoDeDia.Falta);
        Marcar(9, TipoDeDia.Ferias);
        Marcar(10, TipoDeDia.Atestado);
        Marcar(11, TipoDeDia.Feriado);

        var linhas = ata.Grade.DoMes(2026, 12).Linhas;

        Assert.Equal(
            new ResumoDoMes(Trabalhados: 3, Extras: 2, Folgas: 1, Faltas: 1, Atestados: 1, Ferias: 1, Feriados: 1, EmAberto: 1),
            linhas.Single(l => l.Funcionario.Nome == "Carla Dias").Resumo);
        Assert.Equal(
            new ResumoDoMes(Trabalhados: 0, Extras: 0, Folgas: 0, Faltas: 0, Atestados: 0, Ferias: 0, Feriados: 0, EmAberto: 4),
            linhas.Single(l => l.Funcionario.Nome == "Elisa Rocha").Resumo);
    }
}
