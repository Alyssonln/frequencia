using Frequencia.Nucleo.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace Frequencia.Nucleo;

/// <summary>
/// A Ata de frequência aberta sobre um arquivo SQLite. É a porta de entrada do núcleo:
/// a interface WPF e os testes só falam com ela.
/// </summary>
public sealed class Ata : IDisposable
{
    private readonly FrequenciaDbContext _db;

    private Ata(FrequenciaDbContext db, IRelogio relogio)
    {
        _db = db;
        Relogio = relogio;
        Funcionarios = new CadastroDeFuncionarios(db, relogio);
        Registros = new RegistrosDeDia(db, Funcionarios, relogio);
        Lotes = new Lotes(db, Registros, Funcionarios);
        Grade = new Grade(db, Funcionarios, relogio);
        Relatorios = new Relatorios(Grade, relogio);
        Backups = new Backups(db, relogio);
    }

    public IRelogio Relogio { get; }

    public CadastroDeFuncionarios Funcionarios { get; }

    public RegistrosDeDia Registros { get; }

    public Lotes Lotes { get; }

    public Grade Grade { get; }

    public Relatorios Relatorios { get; }

    public Backups Backups { get; }

    /// <summary>Abre (criando e migrando, se preciso) a Ata no arquivo indicado.</summary>
    public static Ata Abrir(string caminhoDoBanco, IRelogio relogio)
    {
        var pasta = Path.GetDirectoryName(Path.GetFullPath(caminhoDoBanco));
        if (pasta is not null) Directory.CreateDirectory(pasta);

        var db = FrequenciaDbContext.Criar(caminhoDoBanco);
        try
        {
            db.Database.Migrate();
        }
        catch
        {
            db.Dispose();
            throw;
        }
        return new Ata(db, relogio);
    }

    public void Dispose() => _db.Dispose();
}
