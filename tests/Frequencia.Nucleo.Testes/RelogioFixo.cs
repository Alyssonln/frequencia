namespace Frequencia.Nucleo.Testes;

internal sealed class RelogioFixo(DateOnly hoje) : IRelogio
{
    public DateTime Agora { get; set; } = hoje.ToDateTime(new TimeOnly(9, 0));

    public DateOnly Hoje
    {
        get => DateOnly.FromDateTime(Agora);
        set => Agora = value.ToDateTime(new TimeOnly(9, 0));
    }
}
