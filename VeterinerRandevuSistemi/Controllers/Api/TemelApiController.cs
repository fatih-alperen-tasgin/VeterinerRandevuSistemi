using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using VeterinerRandevuSistemi.Data;
using VeterinerRandevuSistemi.DTO;

namespace VeterinerRandevuSistemi.Controllers.Api;

[ApiController]
[Produces("application/json")]
public abstract class TemelApiController : ControllerBase
{
    protected string? AktifKullaniciId()
    {
        string? kullaniciId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return string.IsNullOrWhiteSpace(kullaniciId) ? null : kullaniciId.Trim();
    }

    protected bool AdminMi()
    {
        return User.IsInRole(VeriBaslatici.RolAdmin);
    }

    protected bool VeterinerMi()
    {
        return !AdminMi() && User.IsInRole(VeriBaslatici.RolVeteriner);
    }

    protected ActionResult<ApiYanitDto<T>> BasariliYanit<T>(
        T veri,
        string mesaj = "Islem basariyla tamamlandi.")
    {
        return Ok(ApiYanitDto<T>.Basarili(veri, mesaj));
    }

    protected ActionResult<ApiYanitDto<T>> OlusturulduYanit<T>(
        string aksiyonAdi,
        object rotaDegerleri,
        T veri,
        string mesaj = "Kayit basariyla olusturuldu.")
    {
        return CreatedAtAction(
            aksiyonAdi,
            rotaDegerleri,
            ApiYanitDto<T>.Basarili(veri, mesaj));
    }

    protected ActionResult<ApiYanitDto<T>> GecersizIstekYanit<T>(
        string mesaj,
        List<string>? hatalar = null)
    {
        return BadRequest(ApiYanitDto<T>.Hatali(mesaj, hatalar));
    }

    protected ActionResult<ApiYanitDto<T>> KimlikDogrulamaGerekliYanit<T>(
        string mesaj = "Bu islem icin kimlik dogrulamasi gereklidir.")
    {
        return Unauthorized(ApiYanitDto<T>.Hatali(mesaj));
    }

    protected ActionResult<ApiYanitDto<T>> YetkisizErisimYanit<T>(
        string mesaj = "Bu kaynaga erisim yetkiniz bulunmamaktadir.")
    {
        return StatusCode(StatusCodes.Status403Forbidden, ApiYanitDto<T>.Hatali(mesaj));
    }

    protected ActionResult<ApiYanitDto<T>> BulunamadiYanit<T>(
        string mesaj = "Istenen kayit bulunamadi.")
    {
        return NotFound(ApiYanitDto<T>.Hatali(mesaj));
    }
}
