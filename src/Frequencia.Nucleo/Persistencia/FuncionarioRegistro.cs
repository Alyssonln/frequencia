namespace Frequencia.Nucleo.Persistencia;

internal sealed class FuncionarioRegistro
{
    public int Id { get; set; }
    public string Nome { get; set; } = "";
    public string? Cargo { get; set; }
    public DateOnly Admissao { get; set; }
    public DateOnly? Desligamento { get; set; }

    public Funcionario ParaFuncionario() => new(Id, Nome, Cargo, Admissao, Desligamento);
}
