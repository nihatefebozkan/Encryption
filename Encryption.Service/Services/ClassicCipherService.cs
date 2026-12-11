using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Encryption.Core.Helpers;
using Encryption.Core.Rules.Business;
using Encryption.Domain.Dtos;
using Encryption.Domain.Interfaces;

namespace Encryption.Service.Services;

// Eğitim: Sezar / Vigenère. Zarf yoktur, yazı girer yazı çıkar.
// GÜVENLİ DEĞİLDİR; yalnızca modern yöntemlerle karşılaştırmak içindir.
public class ClassicCipherService(
    ICipherRegistry cipherRegistry,
    IClassicFlowBuilder classicFlowBuilder,
    ILogger<ClassicCipherService> logger,
    IHttpContextAccessor httpContextAccessor) : IClassicCipherService
{
    public Task<ClassicResponseDto> Run(ClassicRequestDto dto)
    {
        return MethodExecutor.ExecuteAsync<ClassicResponseDto>(
            () =>
            {
                ClassicCipherRules.EnsureTextNotEmpty(dto.Text, dto.Decrypt);
                var algorithm = ClassicCipherRules.EnsureAlgorithmDefined(dto.Algorithm);

                var cipher = cipherRegistry.Get<IClassicCipher>(algorithm);
                string output = dto.Decrypt
                    ? cipher.Decrypt(dto.Key, dto.Text)
                    : cipher.Encrypt(dto.Key, dto.Text);

                return Task.FromResult(new ClassicResponseDto(
                    output,
                    classicFlowBuilder.Build(cipher, dto.Key, dto.Text, output, dto.Decrypt)));

            }, logger, httpContextAccessor, nameof(Run));
    }
}
