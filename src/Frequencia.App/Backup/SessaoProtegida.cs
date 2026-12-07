using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Supabase.Gotrue;
using Supabase.Gotrue.Interfaces;

namespace Frequencia.App.Backup;

/// <summary>
/// Guarda a sessão do usuário de backup num arquivo protegido pelo Windows (DPAPI, só este usuário do Windows
/// consegue abrir), fora do banco: restaurar um backup nunca traz credenciais. A senha nunca é guardada.
/// </summary>
public sealed class SessaoProtegida(string caminho) : IGotrueSessionPersistence<Session>
{
    /// <summary>Junto do banco, na pasta de dados do usuário.</summary>
    public static SessaoProtegida Padrao { get; } = new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Frequencia", "sessao-backup.bin"));

    /// <summary>Distingue estes dados de outros protegidos pelo mesmo usuário do Windows.</summary>
    private static readonly byte[] Entropia = Encoding.UTF8.GetBytes("Frequencia.SessaoDoBackup");

    public bool Existe => File.Exists(caminho);

    public void SaveSession(Session session)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(caminho)!);
        var json = JsonSerializer.SerializeToUtf8Bytes(session);
        File.WriteAllBytes(caminho, ProtectedData.Protect(json, Entropia, DataProtectionScope.CurrentUser));
    }

    public void DestroySession()
    {
        if (File.Exists(caminho)) File.Delete(caminho);
    }

    public Session? LoadSession()
    {
        if (!File.Exists(caminho)) return null;
        try
        {
            var json = ProtectedData.Unprotect(File.ReadAllBytes(caminho), Entropia, DataProtectionScope.CurrentUser);
            return JsonSerializer.Deserialize<Session>(json);
        }
        catch (Exception e) when (e is CryptographicException or JsonException)
        {
            // Arquivo de outro usuário do Windows ou corrompido: é como não ter sessão; o Empregador entra de novo.
            return null;
        }
    }
}
