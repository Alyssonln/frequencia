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
        var entidade = new FuncionarioEntidade();
        Aplicar(entidade, dados);
        _db.Funcionarios.Add(entidade);
        Salvar();
        return entidade.ParaFuncionario();
    }

    /// <summary>Altera os dados do Funcionário, inclusive para informar ou retirar o Desligamento.</summary>
    public Funcionario Editar(int id, DadosDoFuncionario dados)
    {
        var entidade = Buscar(id);
        Aplicar(entidade, dados);
        Salvar();
        return entidade.ParaFuncionario();
    }

    public Funcionario Obter(int id) => Buscar(id).ParaFuncionario();

    public IReadOnlyList<Funcionario> Listar() => EmOrdemAlfabetica(_db.Funcionarios);

    /// <summary>Funcionários ativos na data: Admissão ≤ data ≤ Desligamento (se houver), inclusive.</summary>
    public IReadOnlyList<Funcionario> ListarAtivosEm(DateOnly data) =>
        EmOrdemAlfabetica(_db.Funcionarios.Where(f => f.Admissao <= data && (f.Desligamento == null || f.Desligamento >= data)));

    public IReadOnlyList<Funcionario> ListarAtivosHoje() => ListarAtivosEm(_relogio.Hoje);

    private static IReadOnlyList<Funcionario> EmOrdemAlfabetica(IQueryable<FuncionarioEntidade> consulta) =>
        consulta.AsEnumerable().Select(f => f.ParaFuncionario()).OrderBy(f => f.Nome, OrdemAlfabetica).ToList();

    private FuncionarioEntidade Buscar(int id) =>
        _db.Funcionarios.Find(id) ?? throw new FuncionarioNaoEncontradoException(id);

    /// <summary>Se a gravação falhar, descarta as mudanças pendentes para não contaminar as próximas.</summary>
    private void Salvar()
    {
        try
        {
            _db.SaveChanges();
        }
        catch
        {
            _db.ChangeTracker.Clear();
            throw;
        }
    }

    private static void Aplicar(FuncionarioEntidade entidade, DadosDoFuncionario dados)
    {
        var nome = dados.Nome?.Trim() ?? "";
        if (nome.Length == 0)
            throw new DadosInvalidosException("Informe o nome do Funcionário.");
        if (dados.Desligamento < dados.Admissao)
            throw new DadosInvalidosException("A data de Desligamento não pode ser anterior à Admissão.");

        entidade.Nome = nome;
        entidade.Cargo = string.IsNullOrWhiteSpace(dados.Cargo) ? null : dados.Cargo.Trim();
        entidade.Admissao = dados.Admissao;
        entidade.Desligamento = dados.Desligamento;
    }
}
