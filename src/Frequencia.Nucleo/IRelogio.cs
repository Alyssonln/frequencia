namespace Frequencia.Nucleo;

/// <summary>Fonte de "agora" e "hoje" para o núcleo. Os testes injetam um valor fixo.</summary>
public interface IRelogio
{
    DateTime Agora { get; }

    DateOnly Hoje => DateOnly.FromDateTime(Agora);
}

public sealed class RelogioDoSistema : IRelogio
{
    public DateTime Agora => DateTime.Now;
}
