using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Frequencia.Nucleo.Persistencia;

internal sealed class FrequenciaDbContext(DbContextOptions<FrequenciaDbContext> options) : DbContext(options)
{
    public DbSet<FuncionarioEntidade> Funcionarios => Set<FuncionarioEntidade>();
    public DbSet<RegistroDeDiaEntidade> RegistrosDeDia => Set<RegistroDeDiaEntidade>();
    public DbSet<ConfiguracaoEntidade> Configuracoes => Set<ConfiguracaoEntidade>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<FuncionarioEntidade>(f =>
        {
            f.ToTable("Funcionarios");
            f.Property(x => x.Nome).IsRequired();
        });

        modelBuilder.Entity<RegistroDeDiaEntidade>(r =>
        {
            r.ToTable("RegistrosDeDia");
            r.Property(x => x.Tipo).HasConversion<string>();
            r.HasIndex(x => new { x.FuncionarioId, x.Data }).IsUnique();
            r.HasOne<FuncionarioEntidade>().WithMany().HasForeignKey(x => x.FuncionarioId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ConfiguracaoEntidade>(c =>
        {
            c.ToTable("Configuracoes");
            c.HasKey(x => x.Chave);
        });
    }

    /// <summary>Grava; se falhar, descarta as mudanças pendentes para não contaminar as próximas.</summary>
    public void SalvarOuDescartar()
    {
        try
        {
            SaveChanges();
        }
        catch
        {
            ChangeTracker.Clear();
            throw;
        }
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
