using Encryption.Domain.Dtos;

namespace Encryption.Domain.Interfaces;

/// <summary>Menüde gösterilecek yöntemlerin listesi.</summary>
public interface IAlgorithmService
{
    Task<List<AlgorithmDto>> GetAll();
}
