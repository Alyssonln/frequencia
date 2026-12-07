using Frequencia.Nucleo.Persistencia;

namespace Frequencia.Nucleo;

/// <summary>Os Registros de dia da Ata de frequência: obter, definir e limpar um por (Funcionário, data).</summary>
public sealed class RegistrosDeDia
{
    private readonly FrequenciaDbContext _db;
    private readonly CadastroDeFuncionarios _funcionarios;
    private readonly IRelogio _relogio;

    internal RegistrosDeDia(FrequenciaDbContext db, CadastroDeFuncionarios funcionarios, IRelogio relogio)
    {
        _db = db;
        _funcionarios = funcionarios;
        _relogio = relogio;
    }

    /// <summary>
    /// Todos os Dias em aberto até hoje, por data e depois por nome: de segunda a sábado,
    /// entre a Admissão e o Desligamento (se houver), sem Registro de dia.
    /// </summary>
    public IReadOnlyList<DiaEmAberto> ListarDiasEmAberto()
    {
        var hoje = _relogio.Hoje;
        var registrados = _db.RegistrosDeDia
            .Where(r => r.Data <= hoje)
            .Select(r => new { r.FuncionarioId, r.Data })
            .AsEnumerable()
            .Select(r => (r.FuncionarioId, r.Data))
            .ToHashSet();

        return _funcionarios.Listar()
            .SelectMany(f => DatasQuePodemFicarEmAberto(f, hoje)
                .Where(d => !registrados.Contains((f.Id, d)))
                .Select(d => new DiaEmAberto(d, f)))
            .OrderBy(d => d.Data) // estável: mantém a ordem alfabética dentro de cada data
            .ToList();
    }

    private static IEnumerable<DateOnly> DatasQuePodemFicarEmAberto(Funcionario funcionario, DateOnly hoje)
    {
        for (var data = funcionario.Admissao; data <= hoje; data = data.AddDays(1))
            if (funcionario.AtivoEm(data) && PodeFicarEmAberto(data, hoje))
                yield return data;
    }

    /// <summary>Domingo e datas futuras nunca ficam em aberto.</summary>
    internal static bool PodeFicarEmAberto(DateOnly data, DateOnly hoje) =>
        data.DayOfWeek != DayOfWeek.Sunday && data <= hoje;

    /// <summary>Uma linha por Funcionário ativo na data, em ordem alfabética, com o Registro de dia, se houver.</summary>
    public IReadOnlyList<LinhaDoDia> ListarDia(DateOnly data)
    {
        var registros = _db.RegistrosDeDia.Where(r => r.Data == data).ToDictionary(r => r.FuncionarioId, r => r.ParaRegistro());
        var podeFicarEmAberto = PodeFicarEmAberto(data, _relogio.Hoje);
        return _funcionarios.ListarAtivosEm(data)
            .Select(f => registros.GetValueOrDefault(f.Id) is { } registro
                ? new LinhaDoDia(f, registro, EmAberto: false)
                : new LinhaDoDia(f, null, podeFicarEmAberto))
            .ToList();
    }

    public RegistroDeDia? Obter(int funcionarioId, DateOnly data) => Buscar(funcionarioId, data)?.ParaRegistro();

    /// <summary>Cria ou substitui o Registro de dia. Extra só é aceito em Dia trabalhado.</summary>
    public RegistroDeDia Definir(int funcionarioId, DateOnly data, DadosDoRegistro dados)
    {
        var entidade = Preparar(_funcionarios.Obter(funcionarioId), data, dados);
        _db.SalvarOuDescartar();
        return entidade.ParaRegistro();
    }

    /// <summary>
    /// Valida e cria ou substitui o registro sem gravar, para os lotes gravarem tudo de uma vez.
    /// Recusa extra fora de Dia trabalhado e data fora do período do Funcionário.
    /// </summary>
    internal RegistroDeDiaEntidade Preparar(Funcionario funcionario, DateOnly data, DadosDoRegistro dados)
    {
        if (dados.Extra && dados.Tipo != TipoDeDia.Trabalhado)
            throw new DadosInvalidosException("Só um Dia trabalhado pode ser marcado como extra.");
        if (!funcionario.AtivoEm(data))
            throw new DadosInvalidosException(
                $"{funcionario.Nome} não estava na empresa em {data:dd/MM/yyyy}: o registro precisa ficar entre a Admissão e o Desligamento.");

        var entidade = Buscar(funcionario.Id, data);
        if (entidade is null)
        {
            entidade = new RegistroDeDiaEntidade { FuncionarioId = funcionario.Id, Data = data };
            _db.RegistrosDeDia.Add(entidade);
        }
        entidade.Tipo = dados.Tipo;
        entidade.Extra = dados.Extra;
        entidade.Observacao = string.IsNullOrWhiteSpace(dados.Observacao) ? null : dados.Observacao.Trim();
        return entidade;
    }

    /// <summary>
    /// Escolhe o Tipo de dia, mantendo a Observação. Se o tipo mudar, o extra é desmarcado.
    /// </summary>
    public RegistroDeDia DefinirTipo(int funcionarioId, DateOnly data, TipoDeDia tipo)
    {
        var atual = Obter(funcionarioId, data);
        var extra = atual is not null && atual.Tipo == tipo && atual.Extra;
        return Definir(funcionarioId, data, new DadosDoRegistro(tipo, extra, atual?.Observacao));
    }

    /// <summary>Apaga o Registro de dia, se houver. A data volta a não ter registro.</summary>
    public void Limpar(int funcionarioId, DateOnly data)
    {
        if (PrepararLimpeza(funcionarioId, data))
            _db.SalvarOuDescartar();
    }

    /// <summary>Marca o registro para apagar, sem gravar. Devolve falso se a data não tinha registro.</summary>
    internal bool PrepararLimpeza(int funcionarioId, DateOnly data)
    {
        if (Buscar(funcionarioId, data) is not { } entidade) return false;
        _db.RegistrosDeDia.Remove(entidade);
        return true;
    }

    private RegistroDeDiaEntidade? Buscar(int funcionarioId, DateOnly data) =>
        _db.RegistrosDeDia.SingleOrDefault(r => r.FuncionarioId == funcionarioId && r.Data == data);
}
