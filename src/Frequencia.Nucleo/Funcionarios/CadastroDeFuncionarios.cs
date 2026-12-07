using Frequencia.Nucleo.Persistencia;

namespace Frequencia.Nucleo;

/// <summary>Cadastro de Funcionários da Ata de frequência.</summary>
public sealed class CadastroDeFuncionarios
{
    private readonly FrequenciaDbContext _db;
    private readonly IRelogio _relogio;

    internal CadastroDeFuncionarios(FrequenciaDbContext db, IRelogio relogio)
    {
        _db = db;
        _relogio = relogio;
    }

    public Funcionario Cadastrar(DadosDoFuncionario dados)
    {
        var registro = new FuncionarioRegistro();
        Aplicar(registro, dados);
        _db.Funcionarios.Add(registro);
        _db.SaveChanges();
        return registro.ParaFuncionario();
    }

    public Funcionario Editar(int id, DadosDoFuncionario dados)
    {
        var registro = Buscar(id);
        Aplicar(registro, dados);
        _db.SaveChanges();
        return registro.ParaFuncionario();
    }

    public Funcionario Obter(int id) => Buscar(id).ParaFuncionario();

    public IReadOnlyList<Funcionario> Listar() =>
        _db.Funcionarios.OrderBy(f => f.Nome).AsEnumerable().Select(f => f.ParaFuncionario()).ToList();

    /// <summary>Funcionários ativos na data: Admissão ≤ data ≤ Desligamento (se houver).</summary>
    public IReadOnlyList<Funcionario> ListarAtivosEm(DateOnly data) =>
        _db.Funcionarios
            .Where(f => f.Admissao <= data && (f.Desligamento == null || f.Desligamento >= data))
            .OrderBy(f => f.Nome).AsEnumerable().Select(f => f.ParaFuncionario()).ToList();

    public IReadOnlyList<Funcionario> ListarAtivosHoje() => ListarAtivosEm(_relogio.Hoje);

    private FuncionarioRegistro Buscar(int id) =>
        _db.Funcionarios.Find(id) ?? throw new FuncionarioNaoEncontradoException(id);

    private static void Aplicar(FuncionarioRegistro registro, DadosDoFuncionario dados)
    {
        var nome = dados.Nome.Trim();
        if (nome.Length == 0)
            throw new DadosInvalidosException("Informe o nome do Funcionário.");
        if (dados.Desligamento < dados.Admissao)
            throw new DadosInvalidosException("A data de Desligamento não pode ser anterior à Admissão.");

        registro.Nome = nome;
        registro.Cargo = string.IsNullOrWhiteSpace(dados.Cargo) ? null : dados.Cargo.Trim();
        registro.Admissao = dados.Admissao;
        registro.Desligamento = dados.Desligamento;
    }
}
