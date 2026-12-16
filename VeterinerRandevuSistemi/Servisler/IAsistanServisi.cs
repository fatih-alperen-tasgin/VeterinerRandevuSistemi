using VeterinerRandevuSistemi.ViewModels;

namespace VeterinerRandevuSistemi.Servisler;

public interface IAsistanServisi
{
    Task<AsistanSayfaViewModel> SayfaHazirlaAsync(
        string? varsayilanKomut = null,
        CancellationToken iptalBelirteci = default);

    Task<AsistanSayfaViewModel> SorgulaAsync(
        string? soru,
        string? hizliKomut,
        CancellationToken iptalBelirteci = default);

    Task<AsistanSayfaViewModel> RandevuOnizleAsync(
        AsistanRandevuOnayViewModel form,
        CancellationToken iptalBelirteci = default);

    Task<AsistanSayfaViewModel> RandevuOnaylaVeOlusturAsync(
        AsistanRandevuOnayViewModel form,
        CancellationToken iptalBelirteci = default);

    Task<AsistanSayfaViewModel> RandevuDurumOnizleAsync(
        AsistanRandevuDurumOnayViewModel form,
        CancellationToken iptalBelirteci = default);

    Task<AsistanSayfaViewModel> RandevuDurumOnaylaAsync(
        AsistanRandevuDurumOnayViewModel form,
        CancellationToken iptalBelirteci = default);
}
