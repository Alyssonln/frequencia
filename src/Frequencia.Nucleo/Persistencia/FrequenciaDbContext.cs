using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Frequencia.Nucleo.Persistencia;

internal sealed class FrequenciaDbContext(DbContextOptions<FrequenciaDbContext> options) : DbContext(options)
{
    public DbSet<FuncionarioRegistro> Funcionarios => Set<FuncionarioRegistro>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<FuncionarioRegistro>(f =>
        {
            f.ToTable("Funcionarios");
            f.Property(x => x.Nome).IsRequired();
        });
    }

    public static FrequenciaDbContext Criar(string caminhoDoBanco) =>
        new(new DbContextOptionsBuilder<FrequenciaDbContext>()
            .UseSqlite($"Data Source={caminhoDoBanco}")
            .Options);
}

/// <summary>Usado só pelo dotnet-ef para gerar migrations.</summary>
internal sealed class FabricaParaMigrations : IDesignTimeDbContextFactory<FrequenciaDbContext>
{
    public FrequenciaDbContext CreateDbContext(string[] args) => FrequenciaDbContext.Criar("design-time.db");
}
