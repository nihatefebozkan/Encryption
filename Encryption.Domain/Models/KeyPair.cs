namespace Encryption.Domain.Models;

/// <summary>Açık anahtar paylaşılabilir; gizli anahtar sadece sahibinde kalır.</summary>
public sealed record KeyPair(string PublicKey, string PrivateKey);
