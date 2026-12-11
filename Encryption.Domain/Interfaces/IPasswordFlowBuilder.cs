namespace Encryption.Domain.Interfaces;

/// <summary>
/// Parola ile çalışan yöntemlerin ara değerleri (alt anahtarlar, tur anahtarları,
/// sayaç blokları…). Yalnızca arayüzün akışı çizmesi içindir, dışarı paylaşılmaz.
/// </summary>
public interface IPasswordFlowBuilder
{
    object Build(IPasswordCipher cipher, string password, byte[] envelope, byte[] plaintext);
}
