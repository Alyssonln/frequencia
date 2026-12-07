using System.Globalization;
using Frequencia.Nucleo.Persistencia;

namespace Frequencia.Nucleo;

/// <summary>Cadastro de Funcionários da Ata de frequência.</summary>
public sealed class CadastroDeFuncionarios
{
    private static readonly StringComparer OrdemAlfabetica =
        StringComparer.Create(CultureInfo.GetCultureInfo("pt-BR"), CompareOptions.IgnoreCase);

    private readonly FrequenciaDbContext _db;
    private readonly IRelogio _relogio;

    internal CadastroDeFuncionarios(FrequenciaDbContext db, IRelogio relogio)
    {
        _db = db;
        _relogio = relogio;
    }

    public Funcionario Cadastrar(DadosDoFuncionario dados)
    {
        Validar(dados);
        var entidade = new FuncionarioEntidade();
        Aplicar(entidade, dados);
        _db.Funcionarios.Add(entidade);
        _db.SalvarOuDescartar();
        return entidade.ParaFuncionario();
    }

    /// <summary>
    /// Altera os dados do Funcionário, inclusive para informar ou retirar o Desligamento.
    /// Recusa novas datas que deixariam Registros de dia fora do período.
    /// </summary>
    public Funcionario Editar(int id, DadosDoFuncionario dados)
    {
        var entidade = Buscar(id);
        Validar(dados);
        var foraDoPeriodo = _db.RegistrosDeDia
            .Where(r => r.FuncionarioId == id && (r.Data < dados.Admissao || r.Data > dados.Desligamento))
            .Select(r => r.Data)
            .OrderBy(d => d)
            .ToList();
        if (foraDoPeriodo.Count > 0)
            throw new RegistrosForaDoPeriodoException(foraDoPeriodo);

        Aplicar(entidade, dados);
        _db.SalvarOuDescartar();
        return entidade.ParaFuncionario();
    }

    public Funcionario Obter(int id) => Buscar(id).ParaFuncionario();

    public IReadOnlyList<Funcionario> Listar() => EmOrdemAlfabetica(_db.Funcionarios);

    /// <summary>Funcionários ativos na data: Admissão ≤ data ≤ Desligamento (se houver), inclusive.</summary>
    public IReadOnlyList<Funcionario> ListarAtivosEm(DateOnly data) =>
        EmOrdemAlfabetica(_db.Funcionarios.Where(FuncionarioEntidade.AtivoEm(data)));

    public IReadOnlyList<Funcionario> ListarAtivosHoje() => ListarAtivosEm(_relogio.Hoje);

    private static IReadOnlyList<Funcionario> EmOrdemAlfabetica(IQueryable<FuncionarioEntidade> consulta) =>
        consulta.AsEnumerable().Select(f => f.ParaFuncionario()).OrderBy(f => f.Nome, OrdemAlfabetica).ToList();

    private FuncionarioEntidade Buscar(int id) =>
        _db.Funcionarios.Find(id) ?? throw new FuncionarioNaoEncontradoException(id);

    private static void Validar(DadosDoFuncionario dados)
    {
        if (string.IsNullOrWhiteSpace(dados.Nome))
            throw new DadosInvalidosException("Informe o nome do Funcionário.");
        if (dados.Desligamento < dados.Admissao)
            throw new DadosInvalidosException("A data de Desligamento não pode ser anterior à Admissão.");
    }

    /// <summary>Copia os dados já validados para a entidade.</summary>
    private static void Aplicar(FuncionarioEntidade entidade, DadosDoFuncionario dados)
    {
        entidade.Nome = dados.Nome.Trim();
        entidade.Cargo = string.IsNullOrWhiteSpace(dados.Cargo) ? null : dados.Cargo.Trim();
        entidade.Admissao = dados.Admissao;
        entidade.Desligamento = dados.Desligamento;
    }
}
