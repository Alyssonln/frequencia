namespace Frequencia.Nucleo;

/// <summary>Fonte de "hoje" para o núcleo. Os testes injetam uma data fixa.</summary>
public interface IRelogio
{
    DateOnly Hoje { get; }
}

public sealed class RelogioDoSistema : IRelogio
{
    public DateOnly Hoje => DateOnly.FromDateTime(DateTime.Now);
}
