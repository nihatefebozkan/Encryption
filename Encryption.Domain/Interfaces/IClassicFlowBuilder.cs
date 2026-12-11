namespace Encryption.Domain.Interfaces;

/// <summary>Tarihî şifrelerin akış verisi: harf tablosu, sıklıklar, kaba kuvvet denemeleri.</summary>
public interface IClassicFlowBuilder
{
    object Build(IClassicCipher cipher, string key, string input, string output, bool decrypt);
}
