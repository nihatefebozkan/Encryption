using System.Diagnostics;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Encryption.Core.Helpers;
using Encryption.Core.Rules.Business;
using Encryption.Domain.Dtos;
using Encryption.Domain.Interfaces;

namespace Encryption.Service.Services;

// Açık / gizli anahtar çifti. Açık anahtar paylaşılabilir; herkes onunla
// şifreleyebilir, yalnızca gizli anahtarın sahibi çözebilir.
// Gizli anahtar sunucuda saklanmaz, yalnızca üretim cevabında döner.
public class KeyPairService(
    ICipherRegistry cipherRegistry,
    IKeyPairFlowBuilder keyPairFlowBuilder,
    ILogger<KeyPairService> logger,
    IHttpContextAccessor httpContextAccessor) : IKeyPairService
{
    public Task<KeyPairResponseDto> Generate(KeyPairRequestDto dto)
    {
        return MethodExecutor.ExecuteAsync<KeyPairResponseDto>(
            () =>
            {
                var algorithm = KeyPairRules.EnsureAlgorithmDefined(dto.Algorithm);
                var cipher = cipherRegistry.Get<IKeyPairCipher>(algorithm);

                var stopwatch = Stopwatch.StartNew();
                var pair = cipher.GenerateKeyPair();
                double elapsedMs = stopwatch.Elapsed.TotalMilliseconds;

                var (label, fingerprint) = keyPairFlowBuilder.Describe(cipher, pair.PublicKey);

                return Task.FromResult(new KeyPairResponseDto(
                    pair.PublicKey, pair.PrivateKey, label, fingerprint, Math.Round(elapsedMs)));

            }, logger, httpContextAccessor, nameof(Generate));
    }

    public Task<EncryptResponseDto> Encrypt(PublicKeyEncryptRequestDto dto)
    {
        return MethodExecutor.ExecuteAsync<EncryptResponseDto>(
            () =>
            {
                EncryptionRules.EnsureTextNotEmpty(dto.Text);
                var algorithm = KeyPairRules.EnsureAlgorithmDefined(dto.Algorithm);
                string publicKey = KeyPairRules.EnsurePublicKeyProvided(dto.PublicKey);

                var cipher = cipherRegistry.Get<IKeyPairCipher>(algorithm);
                byte[] plaintext = Encoding.UTF8.GetBytes(dto.Text);
                byte[] envelope = cipher.Encrypt(publicKey, plaintext);

                return Task.FromResult(new EncryptResponseDto(
                    HexHelper.ToHex(envelope),
                    keyPairFlowBuilder.Build(cipher, publicKey, envelope, plaintext, decrypt: false)));

            }, logger, httpContextAccessor, nameof(Encrypt));
    }
}
