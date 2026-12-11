using Encryption.Domain.Dtos;

namespace Encryption.Domain.Interfaces;

/// <summary>NIST standartlarını tanıtır ve her birini canlı çalıştırır.</summary>
public interface INistService
{
    Task<List<NistStandardDto>> GetAll();
    Task<NistRunResponseDto> Run(NistRunRequestDto dto);
}
