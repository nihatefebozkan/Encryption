using Microsoft.AspNetCore.Mvc;
using Encryption.Core.Exceptions;
using Encryption.Domain.Interfaces;
using Encryption.Domain.Models;
using Encryption.Service.Services;

namespace Encryption.API
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddDependencies(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            // Model bağlama hataları (bozuk JSON, eksik alan) da standart hata zarfıyla döner.
            services.AddControllers().ConfigureApiBehaviorOptions(options =>
            {
                options.InvalidModelStateResponseFactory = context =>
                {
                    var messages = context.ModelState.Values
                        .SelectMany(entry => entry.Errors)
                        .Select(error => error.ErrorMessage)
                        .ToList();

                    var error = new ErrorModel(
                        ErrorCodes.BadRequest,
                        messages.FirstOrDefault(message => message.Length > 0) ?? "The request is invalid.",
                        StatusCodes.Status400BadRequest)
                    {
                        CorrelationId = context.HttpContext.TraceIdentifier
                    };

                    return new ObjectResult(new ResponseModel<object> { Success = false, Result = null, Error = error })
                    {
                        StatusCode = StatusCodes.Status400BadRequest
                    };
                };
            });

            services.AddOpenApi();

            // Yöntem kayıt defteri ve akış çizimleri durumsuzdur; tek örnek yeter.
            services.AddSingleton<ICipherRegistry, CipherRegistry>();
            services.AddSingleton<IPasswordFlowBuilder, PasswordFlowBuilder>();
            services.AddSingleton<IKeyPairFlowBuilder, KeyPairFlowBuilder>();
            services.AddSingleton<IClassicFlowBuilder, ClassicFlowBuilder>();

            services.AddScoped<IAlgorithmService, AlgorithmService>();
            services.AddScoped<IEncryptionService, EncryptionService>();
            services.AddScoped<IKeyPairService, KeyPairService>();
            services.AddScoped<IClassicCipherService, ClassicCipherService>();
            services.AddScoped<INistService, NistService>();
            services.AddScoped<IRecipeService, RecipeService>();

            services.AddHttpContextAccessor();

            services.AddCors(options =>
            {
                options.AddPolicy("ReactDevelopment", policy =>
                {
                    // İzinli adresler Cors:Origins'ten okunur; yoksa Vite'ın geliştirme adresi.
                    var origins = configuration.GetSection("Cors:Origins").Get<string[]>();
                    policy.WithOrigins(origins is { Length: > 0 } ? origins : ["http://localhost:5173"])
                        .WithMethods("GET", "POST")
                        .WithHeaders("Content-Type");
                });
            });

            return services;
        }
    }
}
