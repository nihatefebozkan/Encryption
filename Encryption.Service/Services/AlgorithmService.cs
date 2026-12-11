using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Encryption.Core.Helpers;
using Encryption.Domain.Dtos;
using Encryption.Domain.Enums;
using Encryption.Domain.Interfaces;

namespace Encryption.Service.Services;

// Menüde gösterilecek yöntemler: numarası, adı, ailesi ve bu makinede çalışıp çalışmadığı.
public class AlgorithmService(
    ICipherRegistry cipherRegistry,
    ILogger<AlgorithmService> logger,
    IHttpContextAccessor httpContextAccessor) : IAlgorithmService
{
    public Task<List<AlgorithmDto>> GetAll()
    {
        return MethodExecutor.ExecuteAsync<List<AlgorithmDto>>(
            () =>
            {
                var algorithms = cipherRegistry.All
                    .Select(cipher => new AlgorithmDto(
                        Id: (byte)cipher.Algorithm,
                        Key: cipher.Algorithm.ToString(),
                        Name: cipher.DisplayName,
                        Family: FamilyOf(cipher).ToWireValue(),
                        Available: IsAvailable(cipher)))
                    .ToList();

                return Task.FromResult(algorithms);

            }, logger, httpContextAccessor, nameof(GetAll));
    }

    private static CipherFamily FamilyOf(ICipher cipher) => cipher switch
    {
        IPasswordCipher => CipherFamily.Password,
        IClassicCipher => CipherFamily.Classic,
        IKeyPairCipher => CipherFamily.KeyPair,
        _ => CipherFamily.Unknown
    };

    // ChaCha20 ve ML-KEM işletim sistemi desteğine bağlı; menüde soluk görünsünler.
    private static bool IsAvailable(ICipher cipher) => cipher switch
    {
        ChaChaCipher => ChaChaCipher.IsSupported,
        MlKemHybridCipher => MlKemHybridCipher.IsSupported,
        _ => true
    };
}
