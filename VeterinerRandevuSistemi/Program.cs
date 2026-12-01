using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerRandevuSistemi.Data;

var builder = WebApplication.CreateBuilder(args);

var yapilandirmaBaglantisi = builder.Configuration.GetConnectionString("VarsayilanBaglanti");
var baglantiDizesi = string.IsNullOrWhiteSpace(yapilandirmaBaglantisi)
    ? "Data Source=VeterinerRandevu.db"
    : yapilandirmaBaglantisi.Trim();

builder.Services.AddDbContext<VeritabaniBaglami>(secenekler =>
    secenekler.UseSqlite(baglantiDizesi));

builder.Services.AddIdentity<IdentityUser, IdentityRole>()
    .AddEntityFrameworkStores<VeritabaniBaglami>()
    .AddDefaultTokenProviders();

// Add services to the container.
builder.Services.AddControllersWithViews();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
