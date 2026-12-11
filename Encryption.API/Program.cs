using Encryption.API;
using Encryption.Core.Middleware;
using Scalar.AspNetCore;

// ── Encryption ────────────────────────────────────────────────────────
//
//   paylaşılacak çıktı = zarf = [ sürüm | yöntem no | yönteme özel içerik ]
//
//   Şifrele: kullanıcı yöntemi seçer.
//   Çöz    : yöntem seçilmez; zarfın 2. baytından otomatik anlaşılır.
//
// Cevaptaki "flow" alanı, arayüzün akışı adım adım çizebilmesi için ara
// değerleri (alt anahtarlar, tur anahtarları…) taşır. Bu alan yalnızca
// arayüz içindir; dışarıya paylaşılacak tek değer "share".

public partial class Program
{
    private static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.Services.AddDependencies(builder.Configuration);

        var app = builder.Build();

        app.UseMiddleware<ErrorHandler>();

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
            app.MapScalarApiReference();
        }

        app.UseRouting();

        // Geliştirmede arayüz Vite'tan (5173) ayrı adresten çağırır.
        if (app.Environment.IsDevelopment() || app.Configuration.GetSection("Cors:Origins").Exists())
        {
            app.UseCors("ReactDevelopment");
        }

        app.MapControllers();

        app.Run();
    }
}
