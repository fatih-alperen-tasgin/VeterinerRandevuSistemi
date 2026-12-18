using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerRandevuSistemi.Data;
using VeterinerRandevuSistemi.DTO;
using VeterinerRandevuSistemi.Mcp;
using VeterinerRandevuSistemi.Models;
using VeterinerRandevuSistemi.Servisler;

WebApplicationBuilder olusturucu = WebApplication.CreateBuilder(args);

string? baglantiDizesi = olusturucu.Configuration.GetConnectionString("VarsayilanBaglanti");
if (string.IsNullOrWhiteSpace(baglantiDizesi))
{
    throw new InvalidOperationException("appsettings.json icinde 'VarsayilanBaglanti' baglanti dizesi tanimli degil.");
}

olusturucu.Services.AddDbContext<VeritabaniBaglami>(secenekler =>
    secenekler.UseSqlite(baglantiDizesi.Trim()));

olusturucu.Services
    .AddIdentity<UygulamaKullanicisi, IdentityRole>(secenekler =>
    {
        secenekler.Password.RequireDigit = false;
        secenekler.Password.RequireLowercase = false;
        secenekler.Password.RequireUppercase = false;
        secenekler.Password.RequireNonAlphanumeric = false;
        secenekler.Password.RequiredLength = 3;

        secenekler.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<VeritabaniBaglami>()
    .AddDefaultTokenProviders();

olusturucu.Services.ConfigureApplicationCookie(secenekler =>
{
    secenekler.LoginPath = "/Hesap/Giris";
    secenekler.AccessDeniedPath = "/Hesap/YetkisizErisim";
    secenekler.SlidingExpiration = true;

    secenekler.Events ??= new CookieAuthenticationEvents();

    secenekler.Events.OnRedirectToLogin = async baglam =>
    {
        if (baglam.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase))
        {
            baglam.Response.StatusCode = StatusCodes.Status401Unauthorized;
            baglam.Response.ContentType = "application/json; charset=utf-8";
            ApiYanitDto<object> yanit = ApiYanitDto<object>.Hatali("Bu islem icin kimlik dogrulamasi gereklidir.");
            await baglam.Response.WriteAsJsonAsync(yanit);
            return;
        }

        if (baglam.Request.Path.StartsWithSegments("/mcp", StringComparison.OrdinalIgnoreCase))
        {
            baglam.Response.StatusCode = StatusCodes.Status401Unauthorized;
            baglam.Response.ContentType = "application/json; charset=utf-8";
            McpYanitDto<object> yanit = McpYanitDto<object>.Hata(
                McpHataKodu.KimlikEksik,
                "Bu MCP ucuna erismek icin kimlik dogrulamasi gereklidir.");
            await baglam.Response.WriteAsJsonAsync(yanit);
            return;
        }

        baglam.Response.Redirect(baglam.RedirectUri);
    };

    secenekler.Events.OnRedirectToAccessDenied = async baglam =>
    {
        if (baglam.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase))
        {
            baglam.Response.StatusCode = StatusCodes.Status403Forbidden;
            baglam.Response.ContentType = "application/json; charset=utf-8";
            ApiYanitDto<object> yanit = ApiYanitDto<object>.Hatali("Bu kaynaga erisim yetkiniz bulunmamaktadir.");
            await baglam.Response.WriteAsJsonAsync(yanit);
            return;
        }

        if (baglam.Request.Path.StartsWithSegments("/mcp", StringComparison.OrdinalIgnoreCase))
        {
            baglam.Response.StatusCode = StatusCodes.Status403Forbidden;
            baglam.Response.ContentType = "application/json; charset=utf-8";
            McpYanitDto<object> yanit = McpYanitDto<object>.Hata(
                McpHataKodu.YetkisizErisim,
                "Bu MCP ucuna erisim yetkiniz bulunmamaktadir.");
            await baglam.Response.WriteAsJsonAsync(yanit);
            return;
        }

        baglam.Response.Redirect(baglam.RedirectUri);
    };
});

olusturucu.Services.AddHttpContextAccessor();

olusturucu.Services.AddScoped<IKlinikServisi, KlinikServisi>();
olusturucu.Services.AddScoped<IHizmetServisi, HizmetServisi>();
olusturucu.Services.AddScoped<IVeterinerHekimServisi, VeterinerHekimServisi>();
olusturucu.Services.AddScoped<IEvcilHayvanServisi, EvcilHayvanServisi>();
olusturucu.Services.AddScoped<IAsiKaydiServisi, AsiKaydiServisi>();
olusturucu.Services.AddScoped<IRandevuServisi, RandevuServisi>();
olusturucu.Services.AddScoped<IRaporApiServisi, RaporApiServisi>();
olusturucu.Services.AddScoped<IMcpKimlikBaglami, McpKimlikBaglami>();
olusturucu.Services.AddScoped<IMcpSorguServisi, McpSorguServisi>();
olusturucu.Services.AddScoped<IMcpIslemServisi, McpIslemServisi>();
olusturucu.Services.AddScoped<IAsistanServisi, AsistanServisi>();
olusturucu.Services.AddScoped<IKullaniciGorunenAdServisi, KullaniciGorunenAdServisi>();
olusturucu.Services.AddScoped<IEpostaGonderici, EpostaGondericiServisi>();
olusturucu.Services.AddScoped<McpOkumaAraclari>();
olusturucu.Services.AddScoped<McpYazmaAraclari>();

olusturucu.Services.AddAuthorization(secenekler =>
{
    secenekler.AddPolicy("McpYetkiPolitikasi", politika =>
    {
        politika.RequireAuthenticatedUser();
        politika.RequireRole(
            VeriBaslatici.RolUye,
            VeriBaslatici.RolVeteriner,
            VeriBaslatici.RolAdmin);
    });
});

olusturucu.Services
    .AddMcpServer(secenekler =>
    {
        secenekler.ServerInfo = new()
        {
            Name = "VeterinerRandevuSistemi.Mcp",
            Version = "1.0.0"
        };
    })
    .WithHttpTransport()
    .WithTools<McpOkumaAraclari>()
    .WithTools<McpYazmaAraclari>();

olusturucu.Services.AddControllersWithViews()
    .ConfigureApiBehaviorOptions(secenekler =>
    {
        secenekler.InvalidModelStateResponseFactory = baglam =>
        {
            List<string> hatalar = baglam.ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(h => string.IsNullOrWhiteSpace(h.ErrorMessage)
                    ? "Gecersiz istek parametresi."
                    : h.ErrorMessage)
                .ToList();

            ApiYanitDto<object> yanit = ApiYanitDto<object>.Hatali(
                "Gonderilen veriler dogrulamadan gecemedi.",
                hatalar);

            return new BadRequestObjectResult(yanit);
        };
    });

WebApplication uygulama = olusturucu.Build();

ILogger baslangicGunlukleyici = uygulama.Services
    .GetRequiredService<ILoggerFactory>()
    .CreateLogger("Baslangic");

await VeriBaslatici.BaslatAsync(uygulama.Services, uygulama.Configuration, baslangicGunlukleyici);

if (!uygulama.Environment.IsDevelopment())
{
    uygulama.UseExceptionHandler("/Home/Error");
    uygulama.UseHsts();
}

uygulama.UseHttpsRedirection();
uygulama.UseStaticFiles();

uygulama.UseRouting();

uygulama.UseAuthentication();
uygulama.UseAuthorization();

uygulama.MapStaticAssets();

uygulama.MapControllers();
uygulama.MapMcp("/mcp").RequireAuthorization("McpYetkiPolitikasi");

uygulama.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

uygulama.Run();
