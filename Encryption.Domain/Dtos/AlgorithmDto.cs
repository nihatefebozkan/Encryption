namespace Encryption.Domain.Dtos;

/// <summary>Menüde gösterilecek yöntem satırı.</summary>
/// <param name="Id">Zarftaki yöntem numarası.</param>
/// <param name="Key">Enum adı (CipherAlgorithm).</param>
/// <param name="Name">Ekranda görünen ad.</param>
/// <param name="Family">"password" | "classic" | "keypair".</param>
/// <param name="Available">İşletim sistemi bu yöntemi destekliyor mu?</param>
public sealed record AlgorithmDto(byte Id, string Key, string Name, string Family, bool Available);
