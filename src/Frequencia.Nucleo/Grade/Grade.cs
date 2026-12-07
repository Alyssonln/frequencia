using Frequencia.Nucleo.Persistencia;

namespace Frequencia.Nucleo;

/// <summary>A grade de um mês: Funcionários nas linhas, dias nas colunas.</summary>
public sealed record GradeDoMes(int Ano, int Mes, IReadOnlyList<DateOnly> Dias, IReadOnlyList<LinhaDaGrade> Linhas);

/// <summary>Um Funcionário ativo em algum dia do mês, com uma célula por dia e o resumo do mês.</summary>
public sealed record LinhaDaGrade(Funcionario Funcionario, IReadOnlyList<CelulaDaGrade> Celulas)
{
    public ResumoDoMes Resumo { get; } = ResumoDoMes.De(Celulas);
}

/// <summary>Totais do mês de um Funcionário. Trabalhados inclui os Dias extra; Extras conta só eles.</summary>
public sealed record ResumoDoMes(int Trabalhados, int Extras, int Folgas, int Faltas, int Atestados, int Ferias, int Feriados, int EmAberto)
{
    internal static ResumoDoMes De(IReadOnlyList<CelulaDaGrade> celulas)
    {
        int Contar(TipoDeDia tipo) => celulas.Count(c => c.Tipo == tipo);
        return new ResumoDoMes(
            Trabalhados: Contar(TipoDeDia.Trabalhado),
            Extras: celulas.Count(c => c.Extra),
            Folgas: Contar(TipoDeDia.Folga),
            Faltas: Contar(TipoDeDia.Falta),
            Atestados: Contar(TipoDeDia.Atestado),
            Ferias: Contar(TipoDeDia.Ferias),
            Feriados: Contar(TipoDeDia.Feriado),
            EmAberto: celulas.Count(c => c.EmAberto));
    }
}

/// <summary>
/// Um dia de um Funcionário na grade. <see cref="Tipo"/> é nulo quando não há Registro de dia.
/// <see cref="Inativo"/>: data fora da Admissão/Desligamento, que não pode ser editada.
/// </summary>
public sealed record CelulaDaGrade(DateOnly Data, TipoDeDia? Tipo, bool Extra, string? Observacao, bool EmAberto, bool Inativo)
{
    public bool TemObservacao => Observacao is not null;
}

/// <summary>Monta a grade do mês a partir dos Funcionários e dos Registros de dia.</summary>
public sealed class Grade
{
    private readonly FrequenciaDbContext _db;
    private readonly CadastroDeFuncionarios _funcionarios;
    private readonly IRelogio _relogio;

    internal Grade(FrequenciaDbContext db, CadastroDeFuncionarios funcionarios, IRelogio relogio)
    {
        _db = db;
        _funcionarios = funcionarios;
        _relogio = relogio;
    }

    public GradeDoMes DoMes(int ano, int mes)
    {
        var inicio = new DateOnly(ano, mes, 1);
        var fim = inicio.AddMonths(1).AddDays(-1);
        var dias = Enumerable.Range(0, fim.Day).Select(inicio.AddDays).ToList();
        var hoje = _relogio.Hoje;

        var registros = _db.RegistrosDeDia
            .Where(r => r.Data >= inicio && r.Data <= fim)
            .AsEnumerable()
            .ToDictionary(r => (r.FuncionarioId, r.Data));

        var linhas = _funcionarios.Listar()
            .Where(f => dias.Any(f.AtivoEm))
            .Select(f => new LinhaDaGrade(f, dias.Select(d => Celula(f, d, registros.GetValueOrDefault((f.Id, d)), hoje)).ToList()))
            .ToList();

        return new GradeDoMes(ano, mes, dias, linhas);
    }

    private static CelulaDaGrade Celula(Funcionario funcionario, DateOnly data, RegistroDeDiaEntidade? registro, DateOnly hoje)
    {
        if (!funcionario.AtivoEm(data))
            return new CelulaDaGrade(data, null, false, null, EmAberto: false, Inativo: true);
        if (registro is null)
            return new CelulaDaGrade(data, null, false, null, RegistrosDeDia.PodeFicarEmAberto(data, hoje), Inativo: false);
        return new CelulaDaGrade(data, registro.Tipo, registro.Extra, registro.Observacao, EmAberto: false, Inativo: false);
    }
}
