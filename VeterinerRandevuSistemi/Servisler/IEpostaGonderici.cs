namespace VeterinerRandevuSistemi.Servisler;

public sealed record EpostaGonderimSonucu(
    bool Basarili,
    bool GelistiriciModuMu,
    string? GelistiriciBaglantisi = null);

public interface IEpostaGonderici
{
    Task<EpostaGonderimSonucu> SifreSifirlamaBaglantisiGonderAsync(
        string aliciEposta,
        string sifirlamaBaglantisi,
        CancellationToken iptalBelirteci = default);
}
