namespace Frequencia.Nucleo.Persistencia;

internal sealed class RegistroDeDiaEntidade
{
    public int Id { get; set; }
    public int FuncionarioId { get; set; }
    public DateOnly Data { get; set; }
    public TipoDeDia Tipo { get; set; }
    public bool Extra { get; set; }
    public string? Observacao { get; set; }

    public RegistroDeDia ParaRegistro() => new(FuncionarioId, Data, Tipo, Extra, Observacao);
}
