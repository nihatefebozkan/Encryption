namespace Encryption.Domain.Dtos;

/// <summary>Çözme sonucu: düz metin ve arayüzün çizeceği ara değerler.</summary>
public sealed record DecryptResponseDto(string Text, object Flow);
