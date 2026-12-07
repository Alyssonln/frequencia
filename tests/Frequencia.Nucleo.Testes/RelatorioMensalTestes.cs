using System.Text.RegularExpressions;

namespace Frequencia.Nucleo.Testes;

/// <summary>
/// O HTML do Relatório mensal, que o WPF imprime em PDF. Hoje, nestes testes, é segunda-feira, 07/12/2026, 09:00.
/// </summary>
public sealed class RelatorioMensalTestes : IDisposable
{
    private readonly BancoTemporario _banco = new();

    public void Dispose() => _banco.Dispose();

    private static DateOnly Dez(int dia) => new(2026, 12, dia);

    private static Funcionario Cadastrar(Ata ata, string nome, string? cargo, DateOnly admissao, DateOnly? desligamento = null) =>
        ata.Funcionarios.Cadastrar(new DadosDoFuncionario(nome, cargo, admissao, desligamento));

    /// <summary>O conteúdo de texto do primeiro elemento com o id dado, sem as tags.</summary>
    private static string Texto(string html, string id)
    {
        var inicio = html.IndexOf($"id=\"{id}\"", StringComparison.Ordinal);
        Assert.True(inicio >= 0, $"Elemento #{id} não encontrado.");
        var abre = html.LastIndexOf('<', inicio);
        var tag = Regex.Match(html[abre..], @"^<(\w+)").Groups[1].Value;
        var fecha = html.IndexOf($"</{tag}>", inicio, StringComparison.Ordinal);
        return Regex.Replace(Regex.Replace(html[abre..fecha], "<[^>]+>", " "), @"\s+", " ").Trim();
    }

    [Fact]
    public void Relatorio_e_a4_paisagem_com_cabecalho_sem_empresa_data_de_geracao_e_rodape_de_controle_interno()
    {
        using var ata = _banco.Abrir();
        Cadastrar(ata, "Ana Souza", "Vendedora", Dez(1));

        var relatorio = ata.Relatorios.Mensal(2026, 12);

        Assert.True(relatorio.Paisagem);
        Assert.Equal("Frequencia-2026-12.pdf", relatorio.NomeSugerido);
        Assert.Contains("size: A4 landscape", relatorio.Html);
        Assert.Contains("print-color-adjust: exact", relatorio.Html);
        Assert.Equal("Ata de frequência — dezembro de 2026 Gerado em 07/12/2026 09:00", Texto(relatorio.Html, "cabecalho-1"));
        Assert.Equal("Ata de frequência — dezembro de 2026 Gerado em 07/12/2026 09:00", Texto(relatorio.Html, "cabecalho-2"));
        Assert.Contains("Controle interno de frequência — não é registro de ponto.", relatorio.Html);
        Assert.Contains("\"Página \" counter(page) \" de \" counter(pages)", relatorio.Html);
    }

    /// <summary>As linhas da grade (página 1), por Funcionário: o HTML de cada &lt;tr&gt;.</summary>
    private static Dictionary<string, string> LinhasDaGrade(string html) =>
        Regex.Matches(html, @"<tr class=""funcionario"" data-funcionario=""([^""]+)"">(.*?)</tr>", RegexOptions.Singleline)
            .ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value);

    /// <summary>As células de dia de uma linha da grade, na ordem dos dias: a classe e o conteúdo.</summary>
    private static List<(string Classe, string Conteudo)> Celulas(string linha) =>
        Regex.Matches(linha, @"<td class=""c( [^""]*)?""[^>]*>(.*?)</td>")
            .Select(m => (m.Groups[1].Value.Trim(), m.Groups[2].Value))
            .ToList();

    /// <summary>Os totais no fim de uma linha da grade.</summary>
    private static List<string> Totais(string linha) =>
        Regex.Matches(linha, @"<td class=""total""[^>]*>(.*?)</td>").Select(m => m.Groups[1].Value).ToList();

    [Fact]
    public void Grade_tem_uma_linha_por_funcionario_ativo_no_mes_com_dias_em_aberto_marcados_sinais_e_totais()
    {
        using var ata = _banco.Abrir();
        var carla = Cadastrar(ata, "Carla Dias", "Caixa", Dez(3));
        Cadastrar(ata, "Elisa Rocha", "Vendedora", new DateOnly(2022, 5, 2), desligamento: Dez(4));
        Cadastrar(ata, "Gil Prado", null, new DateOnly(2022, 5, 2), desligamento: new DateOnly(2026, 11, 30));
        ata.Registros.Definir(carla.Id, Dez(3), new DadosDoRegistro(TipoDeDia.Trabalhado, Observacao: "Atraso: chegou 08:10"));
        ata.Registros.Definir(carla.Id, Dez(4), new DadosDoRegistro(TipoDeDia.Trabalhado, Extra: true));
        ata.Registros.Definir(carla.Id, Dez(5), new DadosDoRegistro(TipoDeDia.Folga));

        var relatorio = ata.Relatorios.Mensal(2026, 12);
        var linhas = LinhasDaGrade(relatorio.Html);

        Assert.Equal(["Carla Dias", "Elisa Rocha"], linhas.Keys);
        Assert.Contains("(desl. 04/12)", linhas["Elisa Rocha"]);

        var carlaNaGrade = Celulas(linhas["Carla Dias"]);
        Assert.Equal(31, carlaNaGrade.Count);
        Assert.Equal(("inativo", ""), carlaNaGrade[0]);
        Assert.Equal(("t-trabalhado", "<sup>*</sup>"), carlaNaGrade[2]);
        Assert.Equal(("t-trabalhado", "<sup>¹</sup>"), carlaNaGrade[3]);
        Assert.Equal(("t-folga", ""), carlaNaGrade[4]);
        Assert.Equal(("domingo", ""), carlaNaGrade[5]);
        Assert.Equal(("em-aberto", ""), carlaNaGrade[6]);
        Assert.Equal(("", ""), carlaNaGrade[7]);
        //                Trab Ext Folg Falt Atest Fér Fer Aberto
        Assert.Equal(["2", "1", "1", "0", "0", "0", "0", "1"], Totais(linhas["Carla Dias"]));
        Assert.Equal(["0", "0", "0", "0", "0", "0", "0", "4"], Totais(linhas["Elisa Rocha"]));

        Assert.Equal(5, relatorio.DiasEmAberto);
        Assert.Equal(5, Regex.Count(relatorio.Html, @"<td class=""c em-aberto"""));
    }

    /// <summary>As linhas de uma tabela (pelo id), cada uma como a lista do texto de suas células &lt;td&gt;.</summary>
    private static List<List<string>> LinhasDaTabela(string html, string id)
    {
        var inicio = html.IndexOf($"<table id=\"{id}\"", StringComparison.Ordinal);
        Assert.True(inicio >= 0, $"Tabela #{id} não encontrada.");
        var tabela = html[inicio..html.IndexOf("</table>", inicio, StringComparison.Ordinal)];
        return Regex.Matches(tabela, @"<tr>(.*?)</tr>", RegexOptions.Singleline)
            .Select(tr => Regex.Matches(tr.Groups[1].Value, @"<td[^>]*>(.*?)</td>").Select(td => td.Groups[1].Value).ToList())
            .Where(celulas => celulas.Count > 0)
            .ToList();
    }

    [Fact]
    public void Pagina_2_tem_o_resumo_por_funcionario_e_as_observacoes_do_mes_em_ordem()
    {
        using var ata = _banco.Abrir();
        var ana = Cadastrar(ata, "Ana Souza", "Vendedora", new DateOnly(2026, 11, 2));
        var bruno = Cadastrar(ata, "Bruno Lima", null, Dez(1));
        ata.Registros.Definir(ana.Id, Dez(1), new DadosDoRegistro(TipoDeDia.Trabalhado));
        ata.Registros.Definir(ana.Id, Dez(2), new DadosDoRegistro(TipoDeDia.Trabalhado, Observacao: "Atraso: chegou 08:10"));
        ata.Registros.Definir(bruno.Id, Dez(6), new DadosDoRegistro(TipoDeDia.Trabalhado, Extra: true, Observacao: "Inventário <urgente> & contagem"));
        ata.Registros.Definir(ana.Id, Dez(4), new DadosDoRegistro(TipoDeDia.Folga, Observacao: "Folga pelo sábado"));
        ata.Registros.Definir(ana.Id, Dez(3), new DadosDoRegistro(TipoDeDia.Falta));
        ata.Registros.Definir(ana.Id, new DateOnly(2026, 11, 30), new DadosDoRegistro(TipoDeDia.Trabalhado, Observacao: "de novembro"));

        var html = ata.Relatorios.Mensal(2026, 12).Html;

        Assert.Equal(
            [
                //  Nome         Cargo         Trab Ext Folg Falt Atest Fér  Fer  Aberto
                ["Ana Souza", "Vendedora", "2", "0", "1", "1", "0", "0", "0", "2"],  // em aberto: 5 e 7
                ["Bruno Lima", "", "1", "1", "0", "0", "0", "0", "0", "6"],          // em aberto: 1 a 5 e 7
            ],
            LinhasDaTabela(html, "resumo"));
        Assert.Equal(
            [
                ["02/12", "Ana Souza", "Trabalhado", "Atraso: chegou 08:10"],
                ["04/12", "Ana Souza", "Folga", "Folga pelo sábado"],
                ["06/12", "Bruno Lima", "Trabalhado (extra)", "Inventário &lt;urgente&gt; &amp; contagem"],
            ],
            LinhasDaTabela(html, "observacoes"));
    }

    [Fact]
    public void Mes_sem_observacoes_diz_isso_na_pagina_2()
    {
        using var ata = _banco.Abrir();
        Cadastrar(ata, "Ana Souza", "Vendedora", Dez(1));

        var html = ata.Relatorios.Mensal(2026, 12).Html;

        Assert.Empty(LinhasDaTabela(html, "observacoes"));
        Assert.Contains("Nenhuma Observação neste mês.", html);
    }
}
