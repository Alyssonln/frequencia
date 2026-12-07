namespace Frequencia.Nucleo.Persistencia;

/// <summary>Uma preferência local, como chave/valor (ex.: a data do último backup bem-sucedido).</summary>
internal sealed class ConfiguracaoEntidade
{
    public required string Chave { get; set; }
    public required string Valor { get; set; }
}
