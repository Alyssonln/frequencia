using System.Linq.Expressions;

namespace Frequencia.Nucleo.Persistencia;

internal sealed class FuncionarioEntidade
{
    public int Id { get; set; }
    public string Nome { get; set; } = "";
    public string? Cargo { get; set; }
    public DateOnly Admissao { get; set; }
    public DateOnly? Desligamento { get; set; }

    /// <summary>Funcionário ativo na data: Admissão ≤ data ≤ Desligamento (se houver), inclusive. Traduzível para SQL.</summary>
    public static Expression<Func<FuncionarioEntidade, bool>> AtivoEm(DateOnly data) =>
        f => f.Admissao <= data && (f.Desligamento == null || f.Desligamento >= data);

    public Funcionario ParaFuncionario() => new(Id, Nome, Cargo, Admissao, Desligamento);
}
