using System.Text.RegularExpressions;

namespace Frequencia.Nucleo.Testes;

/// <summary>Leitura do HTML dos relatórios nos testes: texto de um elemento e linhas de uma tabela.</summary>
internal static class LeitorDeHtml
{
    /// <summary>O conteúdo de texto do primeiro elemento com o id dado, sem as tags.</summary>
    public static string Texto(string html, string id)
    {
        var inicio = html.IndexOf($"id=\"{id}\"", StringComparison.Ordinal);
        Assert.True(inicio >= 0, $"Elemento #{id} não encontrado.");
        var abre = html.LastIndexOf('<', inicio);
        var tag = Regex.Match(html[abre..], @"^<(\w+)").Groups[1].Value;
        var fecha = FimDoElemento(html, abre, tag);
        return Regex.Replace(Regex.Replace(html[abre..fecha], "<[^>]+>", " "), @"\s+", " ").Trim();
    }

    /// <summary>Onde começa a tag que fecha o elemento aberto em <paramref name="abre"/>, contando os aninhados de mesmo nome.</summary>
    private static int FimDoElemento(string html, int abre, string tag)
    {
        var profundidade = 0;
        foreach (Match m in Regex.Matches(html[abre..], $@"<(/?){tag}\b"))
        {
            profundidade += m.Groups[1].Value == "/" ? -1 : 1;
            if (profundidade == 0) return abre + m.Index;
        }
        Assert.Fail($"Elemento <{tag}> sem fechamento.");
        return -1;
    }

    /// <summary>As linhas de uma tabela (pelo id), cada uma como a lista do texto de suas células &lt;td&gt;.</summary>
    public static List<List<string>> LinhasDaTabela(string html, string id)
    {
        var inicio = html.IndexOf($"<table id=\"{id}\"", StringComparison.Ordinal);
        Assert.True(inicio >= 0, $"Tabela #{id} não encontrada.");
        var tabela = html[inicio..html.IndexOf("</table>", inicio, StringComparison.Ordinal)];
        return Regex.Matches(tabela, @"<tr(?:\s[^>]*)?>(.*?)</tr>", RegexOptions.Singleline)
            .Select(tr => Regex.Matches(tr.Groups[1].Value, @"<td[^>]*>(.*?)</td>").Select(td => td.Groups[1].Value).ToList())
            .Where(celulas => celulas.Count > 0)
            .ToList();
    }
}
