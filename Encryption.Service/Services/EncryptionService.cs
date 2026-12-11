using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Encryption.Core.Exceptions;
using Encryption.Core.Helpers;
using Encryption.Core.Rules.Business;
using Encryption.Domain.Dtos;
using Encryption.Domain.Interfaces;
using Encryption.Domain.Models;

namespace Encryption.Service.Services;

// Parola ile şifreleme ve zarf çözme.
//
//   paylaşılacak çıktı = zarf = [ sürüm | yöntem no | yönteme özel içerik ]
//
// Şifrele: kullanıcı yöntemi seçer.
// Çöz    : yöntem seçilmez; zarfın 2. baytından okunur, bu yüzden açık
//          anahtarla kilitlenmiş zarflar da buraya gelir.
public class EncryptionService(
    ICipherRegistry cipherRegistry,
    IPasswordFlowBuilder passwordFlowBuilder,
    IKeyPairFlowBuilder keyPairFlowBuilder,
    ILogger<EncryptionService> logger,
    IHttpContextAccessor httpContextAccessor) : IEncryptionService
{
    public Task<EncryptResponseDto> Encrypt(EncryptRequestDto dto)
    {
        return MethodExecutor.ExecuteAsync<EncryptResponseDto>(
            () =>
            {
                EncryptionRules.EnsureTextNotEmpty(dto.Text);
                var algorithm = EncryptionRules.EnsureAlgorithmDefined(dto.Algorithm);

                var cipher = cipherRegistry.Get<IPasswordCipher>(algorithm);
                byte[] plaintext = Encoding.UTF8.GetBytes(dto.Text);
                byte[] envelope = cipher.Encrypt(dto.Password, plaintext);

                return Task.FromResult(new EncryptResponseDto(
                    HexHelper.ToHex(envelope),
                    passwordFlowBuilder.Build(cipher, dto.Password, envelope, plaintext)));

            }, logger, httpContextAccessor, nameof(Encrypt));
    }

    public Task<DecryptResponseDto> Decrypt(DecryptRequestDto dto)
    {
        return MethodExecutor.ExecuteAsync<DecryptResponseDto>(
            () =>
            {
                string cipherHex = EncryptionRules.EnsureCipherTextNotEmpty(dto.CipherHex);
                byte[] envelope = HexHelper.FromHex(cipherHex);

                // Tarif zarfları kendi sayfasında çözülür (yuvalar ve imza orada gösterilir).
                var algorithm = CipherEnvelope.Peek(envelope);
                if (algorithm == Domain.Enums.CipherAlgorithm.Recipe)
                    throw new EncryptionException(ErrorCodes.RecipeEnvelope, "This envelope was made with a recipe; decrypt it on the recipe page.", 400);

                // Yöntemi başlıktan bul; parola mı gizli anahtar mı gerektiğini yöntem belirler.
                switch (cipherRegistry.Get<ICipher>(algorithm))
                {
                    case IPasswordCipher cipher:
                    {
                        string password = EncryptionRules.EnsurePasswordProvided(dto.Password);
                        byte[] plaintext = cipher.Decrypt(password, envelope);   // mühür tutmazsa fırlatır

                        return Task.FromResult(new DecryptResponseDto(
                            Encoding.UTF8.GetString(plaintext),
                            passwordFlowBuilder.Build(cipher, password, envelope, plaintext)));
                    }
                    case IKeyPairCipher cipher:
                    {
                        string privateKey = KeyPairRules.EnsurePrivateKeyProvided(dto.PrivateKey);
                        byte[] plaintext = cipher.Decrypt(privateKey, envelope);

                        return Task.FromResult(new DecryptResponseDto(
                            Encoding.UTF8.GetString(plaintext),
                            keyPairFlowBuilder.Build(cipher, privateKey, envelope, plaintext, decrypt: true)));
                    }
                    default:
                        throw new EncryptionException(ErrorCodes.AlgorithmNotSupported, "This algorithm cannot be decrypted here.", 400);
                }

            }, logger, httpContextAccessor, nameof(Decrypt));
    }
}
