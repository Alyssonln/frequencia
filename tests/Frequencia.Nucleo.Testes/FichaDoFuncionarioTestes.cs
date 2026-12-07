using System.Text.RegularExpressions;
using static Frequencia.Nucleo.Testes.LeitorDeHtml;

namespace Frequencia.Nucleo.Testes;

/// <summary>
/// O HTML da Ficha do funcionário, que o WPF imprime em PDF. Hoje, nestes testes, é segunda-feira, 07/12/2026, 09:00.
/// </summary>
public sealed class FichaDoFuncionarioTestes : IDisposable
{
    private readonly BancoTemporario _banco = new();

    public void Dispose() => _banco.Dispose();

    private static DateOnly Dez(int dia) => new(2026, 12, dia);

    private static Funcionario Cadastrar(Ata ata, string nome, string? cargo, DateOnly admissao, DateOnly? desligamento = null) =>
        ata.Funcionarios.Cadastrar(new DadosDoFuncionario(nome, cargo, admissao, desligamento));

    [Fact]
    public void Ficha_e_a4_retrato_com_cabecalho_do_funcionario_data_de_geracao_e_rodape_de_controle_interno()
    {
        using var ata = _banco.Abrir();
        var elisa = Cadastrar(ata, "Elisa Rocha", "Vendedora", new DateOnly(2022, 5, 2), desligamento: Dez(4));

        var ficha = ata.Relatorios.Fichas(2026, 12, elisa.Id);

        Assert.False(ficha.Paisagem);
        Assert.Equal("Ficha-Elisa Rocha-2026-12.pdf", ficha.NomeSugerido);
        Assert.Contains("size: A4 portrait", ficha.Html);
        Assert.Contains("print-color-adjust: exact", ficha.Html);
        Assert.Equal(
            "Ata de frequência — dezembro de 2026 Elisa Rocha — Vendedora " +
            "Admissão: 02/05/2022 · Desligamento: 04/12/2026 Gerado em 07/12/2026 09:00",
            Texto(ficha.Html, $"cabecalho-{elisa.Id}"));
        Assert.Contains("Controle interno de frequência — não é registro de ponto.", ficha.Html);
        Assert.Contains("\"Página \" counter(page) \" de \" counter(pages)", ficha.Html);
    }

    [Fact]
    public void Lista_so_as_datas_em_que_o_funcionario_estava_ativo_com_situacao_observacao_e_dias_em_aberto()
    {
        using var ata = _banco.Abrir();
        var carla = Cadastrar(ata, "Carla Dias", "Caixa", Dez(3));
        ata.Registros.Definir(carla.Id, Dez(3), new DadosDoRegistro(TipoDeDia.Trabalhado, Observacao: "Atraso: chegou 08:10"));
        ata.Registros.Definir(carla.Id, Dez(4), new DadosDoRegistro(TipoDeDia.Trabalhado, Extra: true));
        ata.Registros.Definir(carla.Id, Dez(5), new DadosDoRegistro(TipoDeDia.Folga, Observacao: "Troca <sábado> & domingo"));

        var ficha = ata.Relatorios.Fichas(2026, 12, carla.Id);
        var dias = LinhasDaTabela(ficha.Html, $"dias-{carla.Id}");

        Assert.Equal(29, dias.Count); // 03/12 a 31/12
        Assert.Equal(
            [
                ["03/12", "Qui", "Trabalhado", "Atraso: chegou 08:10"],
                ["04/12", "Sex", "Trabalhado (extra)", ""],
                ["05/12", "Sáb", "Folga", "Troca &lt;sábado&gt; &amp; domingo"],
                ["06/12", "Dom", "", ""],
                ["07/12", "Seg", "em aberto", ""],
                ["08/12", "Ter", "", ""],
            ],
            dias.Take(6));
        Assert.Equal(["31/12", "Qui", "", ""], dias[^1]);
        Assert.Equal(1, Regex.Count(ficha.Html, @"<td class=""em-aberto"">"));
        Assert.Equal(1, ficha.DiasEmAberto);
    }

    [Fact]
    public void Tem_o_resumo_do_mes_e_as_linhas_de_assinatura_do_empregador_e_do_funcionario()
    {
        using var ata = _banco.Abrir();
        var ana = Cadastrar(ata, "Ana Souza", "Vendedora", new DateOnly(2026, 11, 2));
        ata.Registros.Definir(ana.Id, Dez(1), new DadosDoRegistro(TipoDeDia.Trabalhado));
        ata.Registros.Definir(ana.Id, Dez(2), new DadosDoRegistro(TipoDeDia.Trabalhado, Extra: true));
        ata.Registros.Definir(ana.Id, Dez(3), new DadosDoRegistro(TipoDeDia.Falta));
        ata.Registros.Definir(ana.Id, Dez(4), new DadosDoRegistro(TipoDeDia.Atestado));
        ata.Registros.Definir(ana.Id, Dez(8), new DadosDoRegistro(TipoDeDia.Feriado));
        ata.Registros.Definir(ana.Id, Dez(21), new DadosDoRegistro(TipoDeDia.Ferias));
        ata.Registros.Definir(ana.Id, Dez(22), new DadosDoRegistro(TipoDeDia.Ferias));
        ata.Registros.Definir(ana.Id, new DateOnly(2026, 11, 30), new DadosDoRegistro(TipoDeDia.Folga)); // novembro: fora

        var html = ata.Relatorios.Fichas(2026, 12, ana.Id).Html;

        Assert.Equal(
            "Resumo do mês Trabalhados 2 Extras 1 Folgas 0 Faltas 1 Atestados 1 Férias 2 Feriados 1 Em aberto 2", // 5 e 7
            Texto(html, $"resumo-{ana.Id}"));
        Assert.Equal("Empregador Ana Souza", Texto(html, $"assinaturas-{ana.Id}"));
    }

    /// <summary>Os Funcionários com folha no documento, na ordem das folhas.</summary>
    private static List<string> Folhas(string html) =>
        Regex.Matches(html, @"<section class=""folha"" id=""ficha-\d+"" data-funcionario=""([^""]+)"">")
            .Select(m => m.Groups[1].Value)
            .ToList();

    [Fact]
    public void Todos_traz_uma_folha_por_funcionario_ativo_no_mes_inclusive_quem_foi_desligado_nele()
    {
        using var ata = _banco.Abrir();
        Cadastrar(ata, "Carla Dias", "Caixa", Dez(3));
        var elisa = Cadastrar(ata, "Elisa Rocha", "Vendedora", new DateOnly(2022, 5, 2), desligamento: Dez(4));
        Cadastrar(ata, "Gil Prado", null, new DateOnly(2022, 5, 2), desligamento: new DateOnly(2026, 11, 30));
        Cadastrar(ata, "Hugo Reis", null, new DateOnly(2027, 1, 4));

        var fichas = ata.Relatorios.Fichas(2026, 12);

        Assert.False(fichas.Paisagem);
        Assert.Equal("Fichas-2026-12.pdf", fichas.NomeSugerido);
        Assert.Equal(["Carla Dias", "Elisa Rocha"], Folhas(fichas.Html));
        Assert.Contains(".folha { break-after: page; }", fichas.Html);
        Assert.Equal(["01/12", "02/12", "03/12", "04/12"], LinhasDaTabela(fichas.Html, $"dias-{elisa.Id}").Select(l => l[0]));
        Assert.Equal(8, fichas.DiasEmAberto); // Carla: 3, 4, 5 e 7; Elisa: 1 a 4
    }

    [Fact]
    public void Com_um_funcionario_escolhido_traz_so_a_folha_dele()
    {
        using var ata = _banco.Abrir();
        Cadastrar(ata, "Ana Souza", "Vendedora", Dez(1));
        var bruno = Cadastrar(ata, "Bruno Lima", null, Dez(1));

        var ficha = ata.Relatorios.Fichas(2026, 12, bruno.Id);

        Assert.Equal(["Bruno Lima"], Folhas(ficha.Html));
        Assert.Equal("Ficha-Bruno Lima-2026-12.pdf", ficha.NomeSugerido);
        Assert.Equal(6, ficha.DiasEmAberto); // 1 a 5 e 7
    }

    [Fact]
    public void Funcionario_que_nao_estava_ativo_no_mes_nao_tem_ficha()
    {
        using var ata = _banco.Abrir();
        var gil = Cadastrar(ata, "Gil Prado", null, new DateOnly(2022, 5, 2), desligamento: new DateOnly(2026, 11, 30));

        var erro = Assert.Throws<DadosInvalidosException>(() => ata.Relatorios.Fichas(2026, 12, gil.Id));

        Assert.Equal("O Funcionário não estava ativo em dezembro de 2026.", erro.Message);
    }
}
