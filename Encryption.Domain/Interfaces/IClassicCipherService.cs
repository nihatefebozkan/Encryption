using Encryption.Domain.Dtos;

namespace Encryption.Domain.Interfaces;

/// <summary>Eğitim amaçlı tarihî şifreler (Sezar, Vigenère). GÜVENLİ DEĞİLDİR.</summary>
public interface IClassicCipherService
{
    Task<ClassicResponseDto> Run(ClassicRequestDto dto);
}
