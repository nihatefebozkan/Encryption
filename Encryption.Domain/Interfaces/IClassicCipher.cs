namespace Encryption.Domain.Interfaces;

/// <summary>
/// Eğitim amaçlı tarihî şifreler (Sezar, Vigenère). Yazı girer, yazı çıkar;
/// zarf ve mühür yoktur. GÜVENLİ DEĞİLDİR, sadece karşılaştırma içindir.
/// </summary>
public interface IClassicCipher : ICipher
{
    string Encrypt(string key, string text);
    string Decrypt(string key, string text);
}
