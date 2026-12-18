namespace ECommerce.Application.Interfaces;

/// <summary>Hatali deneme sayaci: 3 hatali denemede anahtar 15 dakika kilitlenir.</summary>
public interface IAttemptTracker
{
    /// <summary>Kilitliyse kalan sureyi, degilse null dondurur.</summary>
    TimeSpan? GetRemainingLock(string key);

    /// <summary>Hatali denemeyi kaydeder. Bu deneme sonucunda anahtar kilitliyse true dondurur.</summary>
    bool RegisterFailure(string key);

    /// <summary>Basarili islemden sonra sayaci sifirlar.</summary>
    void Reset(string key);
}
