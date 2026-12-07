namespace Frequencia.Nucleo.Testes;

/// <summary>Um arquivo SQLite de verdade, numa pasta temporária, apagado ao fim do teste.</summary>
internal sealed class BancoTemporario : IDisposable
{
    private readonly string _pasta = Directory.CreateTempSubdirectory("frequencia-testes-").FullName;

    public string Caminho => Path.Combine(_pasta, "frequencia.db");

    public RelogioFixo Relogio { get; } = new(new DateOnly(2026, 12, 7));

    public Ata Abrir() => Ata.Abrir(Caminho, Relogio);

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(_pasta, recursive: true);
    }
}

internal sealed class RelogioFixo(DateOnly hoje) : IRelogio
{
    public DateOnly Hoje { get; set; } = hoje;
}
