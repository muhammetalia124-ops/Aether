# E-Ticaret API ve Mağaza

Ürünlerin listelendiği, müşterilerin sepet oluşturup sipariş verebildiği, yöneticinin ürün, sipariş, kupon, banner ve kategorileri yönettiği bir e-ticaret sitesidir. Arka uç **ASP.NET Core (.NET 8) Web API**, veritabanı **PostgreSQL**, arayüz ise aynı sunucudan yayınlanan tek sayfalık bir **JavaScript** uygulamasıdır (derleme aracı gerekmez).

Sitede online ödeme (kredi kartı) adımı yoktur. Sipariş doğrudan "Hazırlanıyor" durumunda oluşturulur.

---

## İçindekiler

1. [Neler yapabiliyor](#neler-yapabiliyor)
2. [Teknoloji ve mimari](#teknoloji-ve-mimari)
3. [Kurulum ve çalıştırma](#kurulum-ve-çalıştırma)
4. [Ortam değişkenleri (.env)](#ortam-değişkenleri-env)
5. [Veritabanı](#veritabanı)
6. [Güvenlik](#güvenlik)
7. [API uç noktaları](#api-uç-noktaları)
8. [İş kuralları](#iş-kuralları)
9. [Bilinen sınırlamalar](#bilinen-sınırlamalar)
10. [Klasör yapısı](#klasör-yapısı)

---

## Neler yapabiliyor

### Müşteri tarafı
- **Üyeliksiz gezinme:** Ürünler, kategoriler, fiyatlar, açıklamalar, görseller, stok adedi ve yorumlar giriş yapmadan görülebilir.
- **Arama ve filtreleme:** Ürün adı/açıklamasında arama, kategori, fiyat aralığı, "sadece stokta olanlar", sıralama (fiyat artan/azalan, en yeni, öne çıkanlar) ve sayfalama.
- **Sepet:** Sepet tarayıcıda (`localStorage`) tutulur, giriş gerektirmez. Ürün ekleme/çıkarma/adet değiştirme ve kupon uygulama yapılabilir.
- **Üyelik:** Kayıt, giriş, çıkış, profil (ad soyad, adres, telefon) ve şifre değiştirme.
- **Sipariş:** Giriş yapmış kullanıcı sepetini sipariş eder. Teslimat adresi siparişte girilir ya da profildeki adres kullanılır.
- **Siparişlerim:** Sipariş geçmişi, durum ve kargo takip bilgisi. "Hazırlanıyor" aşamasındaki sipariş iptal edilebilir (stok geri eklenir), "Kargoda" aşamasındaki sipariş için iade talebi açılabilir.
- **Yorum:** Yalnızca ürünü satın alıp teslim alan kullanıcı, ürün başına bir kez 1-5 yıldız ve yorum yazabilir.

### Yönetici paneli
Yönetici (`admin` rolü) giriş yaptığında aynı sayfa içinde yönetim ekranı açılır:
- **Özet:** Aktif ürün sayısı, düşük stoklu ürünler (stok < 5), toplam sipariş, bekleyen (hazırlanıyor) sipariş, kullanıcı sayısı ve ciro.
- **Ürünler:** Ekleme, düzenleme, silme, fiyat/stok hızlı güncelleme, öne çıkarma, aktif/pasif yapma, çoklu görsel (URL) ve kapak görseli seçimi.
- **Siparişler:** Tüm siparişlerin listesi, duruma göre filtre ve durum değiştirme. "Kargoda" yaparken kargo firması ve takip kodu zorunludur.
- **Kuponlar:** Yüzde veya sabit tutarlı indirim, minimum sepet tutarı, son kullanma tarihi, aktif/pasif.
- **Bannerlar:** Ana sayfa banner'ları (başlık, alt başlık, görsel, bağlantı, sıra, aktif/pasif).
- **Kategoriler:** Ekleme ve silme (içinde ürün olan kategori silinemez).

---

## Teknoloji ve mimari

| Katman | Teknoloji |
|---|---|
| Arka uç | ASP.NET Core Web API, .NET 8 |
| Veritabanı | PostgreSQL (Npgsql + EF Core 8, snake_case isimlendirme) |
| Kimlik | JWT access token + refresh token |
| Arayüz | HTML + vanilla JavaScript (tek sayfa), Tailwind CSS ve Inter fontu CDN'den |

Çözüm dört projeden oluşur ve bağımlılıklar tek yönlüdür:

```
Api  ->  Infrastructure  ->  Application  ->  Domain
```

- **Domain:** Varlıklar (`User`, `Product`, `Order`...) ve sabitler (`OrderStatus`, `DiscountTypes`).
- **Application:** İş kuralları (servisler), DTO'lar, arayüzler ve özel hata türleri. Veritabanını bilmez.
- **Infrastructure:** EF Core `DbContext`, migration'lar, repository'ler, JWT ve şifre hash'leme, hatalı deneme sayacı.
- **Api:** Controller'lar, kimlik doğrulama ayarı, istek sınırları, hata yakalama ve `wwwroot` içindeki arayüz.

Arayüz ayrı bir proje değildir. `src/ECommerce.Api/wwwroot` içindeki dosyalar aynı sunucudan yayınlanır, bilinmeyen adresler `index.html`'e yönlenir. Arayüz yalnızca `/api/...` JSON uç noktalarını kullanır; API çağrılarının tamamı `wwwroot/js/api.js` dosyasındadır.

---

## Kurulum ve çalıştırma

Gereksinimler: **.NET 8 SDK** ve boş bir **PostgreSQL** veritabanı.

1. Panelden **sıfır, boş** bir PostgreSQL veritabanı oluşturun (Neon, Render, hosting paneli vb.). İçine tablo eklemeniz gerekmez.
2. Örnek dosyayı kopyalayıp doldurun:
   ```bash
   cp .env.example .env
   ```
3. `.env` içindeki `DB_*`, `JWT_KEY`, `ADMIN_EMAIL`, `ADMIN_PASSWORD` alanlarını doldurun (aşağıdaki tabloya bakın).
4. Çalıştırın:
   ```bash
   dotnet run --project src/ECommerce.Api
   ```
5. Konsolda yazan adresi tarayıcıda açın. Swagger arayüzü `/swagger` adresindedir.

### İlk çalıştırmada ne olur?
Uygulama açılışta her seferinde şunları yapar:
1. Veritabanına bağlanır ve bekleyen EF migration'larını uygular. **Veritabanı boşsa tüm tabloları ve indeksleri sıfırdan oluşturur.** Doluysa yalnızca eksik migration'ları ekler.
2. Süresi dolmuş veya iptal edilmiş eski refresh token kayıtlarını siler.
3. Hiç admin yoksa `.env`'deki bilgilerle yönetici hesabını oluşturur.

Bağlantı kurulamazsa uygulama nedenini loglayıp kapanır.

`.env` dosyası kök klasörden, `src/ECommerce.Api` içinden veya yayın (publish) klasöründen (dll'in yanından) bulunur. Sunucu panelinde tanımlı gerçek ortam değişkenleri `.env` dosyasının önüne geçer. `.env` dosyası `.gitignore` içindedir, repoya gönderilmez.

### Render'a yayınlama
Repo kökündeki `Dockerfile` ile çalışır (Render .NET'i Docker ile çalıştırır).
1. Render'da **New > Web Service** ile GitHub reposunu seçin, **Language: Docker** olsun.
2. **Environment** sekmesine yukarıdaki tablodaki değişkenleri girin (`.env` dosyası repoda yoktur, Render'a elle girilir).
3. Deploy edin. Port ayarı gerekmez, uygulama Render'ın verdiği `PORT` değişkenini dinler (varsayılan 10000).

---

## Ortam değişkenleri (.env)

| Değişken | Zorunlu | Açıklama |
|---|---|---|
| `DB_HOST` | Evet | Veritabanı sunucu adresi |
| `DB_PORT` | Hayır | Varsayılan `5432` |
| `DB_NAME` | Evet | Veritabanı adı |
| `DB_USER` | Evet | Veritabanı kullanıcısı (tablo oluşturma yetkisi olmalı) |
| `DB_PASSWORD` | Evet | Veritabanı şifresi |
| `DB_SSL_MODE` | Hayır | `Disable`, `Prefer`, `Require`, `VerifyCA`, `VerifyFull`. Boşsa `Prefer`. Neon için `Require` |
| `DB_TRUST_SERVER_CERTIFICATE` | Hayır | Self-signed sertifikada `true` |
| `JWT_KEY` | Evet | Token imzalama anahtarı, en az 32 karakter. Üretmek için: `openssl rand -base64 48` |
| `ADMIN_EMAIL` | Hayır | İlk yöneticinin e-postası. Boşsa `admin@shop.com` |
| `ADMIN_PASSWORD` | Önerilir | İlk yöneticinin şifresi. Boşsa varsayılan şifre kullanılır ve uyarı loglanır, mutlaka belirleyin |

Bağlantı dizesi `DB_*` alanlarından kodla üretilir, bu yüzden şifrede `;`, `@`, `#` gibi karakterler sorun çıkarmaz. `.env` içinde değerde boşluk veya `#` varsa tırnak kullanın. Yorumlar ayrı satırda olmalıdır.

### Neon notları
- Panelde **Connect** bölümünden **pooler olmayan** (host'ta `-pooler` geçmeyen) bağlantıyı kullanın. Adres `postgresql://KULLANICI:SIFRE@HOST/VERITABANI?sslmode=require` biçimindedir, parçaları `DB_*` alanlarına dağıtın.
- `DB_SSL_MODE=Require` yapın.
- Neon boşta kalan veritabanını uyutur, uzun süre trafik yoksa ilk bağlantı birkaç saniye sürebilir. Açılışta bağlanamazsa servisi yeniden başlatın.

---

## Veritabanı

Şema EF Core migration'larıyla yönetilir (`src/ECommerce.Infrastructure/Persistence/Migrations`). Tek şema kaynağı budur, elle SQL çalıştırmaya gerek yoktur.

Tablolar: `users`, `categories`, `products`, `product_images`, `orders`, `order_items`, `reviews`, `coupons`, `banners`, `refresh_tokens`. `users.is_active` kurye hesabını etkinleştirir; `orders` üzerinde kurye ataması ve sipariş anı teslimat bilgileri saklanır; `reviews.updated_at` yorum düzenleme zamanıdır. `orders` yeni kolonları: `courier_id`, `delivery_note`, `shipped_at`, `delivered_at`, `shipping_name`, `shipping_phone` (eski siparişler için teslimat adı/telefonu nullable). `users` yeni kolonu: `is_active` (varsayılan `true`).

`AddCouriersAndReviewEdit` migration dosyası projeye eklenmiştir. Uygulama bir sonraki açılışta `DbInitializer` üzerinden otomatik uygular; bu migration için komutu yeniden çalıştırmayın. Sonraki şema değişikliklerinde yeni migration üretmek için (`.env` dolu olmalı):

```bash
dotnet tool install --global dotnet-ef      # bir kez
dotnet ef migrations add YeniMigrationAdi \
  --project src/ECommerce.Infrastructure \
  --startup-project src/ECommerce.Api
```

---

## Güvenlik

### Oturum (JWT)
- **Access token: 15 dakika.** Tarayıcıda saklanır, her istekte `Authorization: Bearer ...` ile gönderilir.
- **Refresh token: 30 gün.** Access token dolunca arayüz otomatik olarak yeni token alır.
- **Refresh token tek kullanımlıktır:** Her yenilemede kullanılan eski token veritabanından **silinir** ve yenisi üretilir. Eski token ikinci kez kullanılamaz.
- **Çıkışta silinir:** Çıkış yapıldığında refresh token sunucudan da silinir (`POST /api/auth/logout`).
- **Otomatik temizlik:** Süresi dolmuş token'lar her girişte ve uygulama açılışında silinir.
- Aynı anda birden fazla istek token süresini aşarsa arayüz tek bir yenileme yapar, iki sekme açıkken de en güncel token kullanılır.
- Kullanılmış bir JWT access token'ı geri çağırmak mümkün değildir, en geç 15 dakika içinde kendiliğinden geçersiz olur.

### Hatalı deneme kilidi
| İşlem | Kural |
|---|---|
| Giriş | Bir e-posta için **3 yanlış şifre → 15 dakika blok**. Blok sırasında doğru şifre de kabul edilmez. Başarılı girişte sayaç sıfırlanır |
| Şifre değiştirme | "Mevcut şifre" alanında **3 yanlış → 15 dakika blok** (kullanıcı bazlı) |

Mesaj: "Çok fazla hatalı deneme. Lütfen X dakika sonra tekrar deneyin." (HTTP 429)

### İstek sınırları
Aşılırsa HTTP 429 ve `Retry-After` başlığı döner. Limitler `src/ECommerce.Api/Configuration/RateLimiting.cs` içinde değiştirilebilir.

| Uç nokta | Sınır | Anahtar |
|---|---|---|
| Giriş | 30 istek / 15 dk | IP |
| Kayıt | 10 istek / 1 saat | IP |
| Token yenileme ve çıkış | 60 istek / 1 dk | IP |
| Kupon doğrulama | 20 istek / 1 dk | IP |
| Sipariş verme, iptal, iade talebi, yorum, profil güncelleme, şifre değiştirme | 20 istek / 1 dk | Kullanıcı |

### Diğer
- Şifreler tuzlu **PBKDF2-SHA256** ile saklanır, karşılaştırma sabit zamanlıdır.
- Yönetici uç noktaları `AdminOnly` politikasıyla korunur, rol imzalı token'dan okunur. Kayıt olan herkes `customer` rolü alır.
- Giriş hatası, e-postanın kayıtlı olup olmadığını belli etmez.
- Veritabanı bilgileri, JWT anahtarı ve admin şifresi kodda değil `.env` içindedir.

---

## API uç noktaları

Tüm yollar `/api` ile başlar. "Giriş" = geçerli access token, "Admin" = `admin` rolü gerekir.

### Kimlik
| Yöntem | Yol | Yetki | Açıklama |
|---|---|---|---|
| POST | `/auth/register` | Herkes | Kayıt, token döner |
| POST | `/auth/login` | Herkes | Müşteri / admin girişi, token döner (kurye reddedilir) |
| POST | `/auth/courier-login` | Herkes | Aktif kurye girişi |
| POST | `/auth/refresh` | Herkes | Refresh token ile yeni token çifti |
| POST | `/auth/logout` | Herkes | Refresh token'ı siler |

### Ürün, kategori, banner, kupon
| Yöntem | Yol | Yetki | Açıklama |
|---|---|---|---|
| GET | `/products` | Herkes | Liste. Parametreler: `categoryId`, `minPrice`, `maxPrice`, `inStockOnly`, `search`, `sort` (`price-asc`, `price-desc`, `newest`), `page`, `pageSize` (1-100, varsayılan 12) |
| GET | `/products/{id}` | Herkes | Detay, görseller ve yorumlar |
| POST / PUT / DELETE | `/products`, `/products/{id}` | Admin | Ekle, güncelle, sil |
| PATCH | `/products/{id}/quick-update` | Admin | Yalnızca fiyat ve stok |
| GET | `/categories` | Herkes | Kategoriler |
| POST / DELETE | `/categories`, `/categories/{id}` | Admin | Ekle, sil |
| GET | `/banners/active` | Herkes | Aktif banner'lar |
| GET / POST / PUT / DELETE | `/banners/admin/...` | Admin | Banner yönetimi |
| POST | `/coupons/validate` | Herkes | Kupon kodunu ve indirimi sepet tutarına göre doğrular |
| GET / POST / PUT / DELETE | `/coupons/admin/...` | Admin | Kupon yönetimi |

### Sipariş, profil, yorum
| Yöntem | Yol | Yetki | Açıklama |
|---|---|---|---|
| POST | `/orders/checkout` | Giriş | Sipariş oluşturur |
| GET | `/orders/my` | Giriş | Kendi siparişleri |
| GET | `/orders/{id}` | Giriş | Sipariş detayı (kendi siparişi veya admin) |
| POST | `/orders/{id}/cancel` | Giriş | Siparişi iptal eder |
| POST | `/orders/{id}/return-request` | Giriş | İade talebi açar |
| GET | `/orders/admin/all` | Admin | Tüm siparişler (`?status=` filtresi) |
| PATCH | `/orders/admin/{id}/status` | Admin | Hazırlanıyor / teslim edildi / iptal durumunu değiştirir |
| PATCH | `/orders/admin/{id}/ship` | Admin | Kurye, kargo firması, takip numarası ve teslimat notu kaydeder |
| DELETE | `/orders/admin/{id}` | Admin | Yalnızca teslim edilmiş veya iptal edilmiş siparişi ve bağlı sipariş kalemlerini kalıcı siler |
| GET / PUT | `/profile` | Giriş | Profil görüntüle / güncelle |
| POST | `/profile/change-password` | Giriş | Şifre değiştir |
| POST | `/reviews/products/{productId}` | Müşteri / admin | Teslim edilmiş sipariş için yorum ekle |
| PUT | `/reviews/{id}` | Yorum sahibi | Yorum ve puanı düzenle |
| DELETE | `/reviews/{id}` | Yorum sahibi / Admin | Yorumu sil (admin moderasyonu dahil) |
| GET | `/couriers/admin/all` | Admin | Kurye listesi |
| POST / PUT / DELETE | `/couriers`, `/couriers/{id}` | Admin | Kurye oluştur / güncelle / sil |
| GET | `/courier/orders` | Aktif kurye | Yalnızca kendisine atanmış kargodaki siparişler (sınırlı DTO) |
| PATCH | `/courier/orders/{id}/deliver` | Aktif kurye | Kendisine atanmış siparişi teslim edildi yap |
| GET | `/admin/stats` | Admin | Yönetici özeti |

Tam istek/yanıt şemaları için çalışan uygulamada `/swagger` adresine bakın.

---

## İş kuralları

### Stok
- Sipariş verildiğinde stok **veritabanında tek atomik sorguyla** düşülür (`stock >= adet` koşuluyla). İki kişi aynı anda son ürünü almaya çalışırsa yalnızca biri başarılı olur, stok eksiye düşmez.
- Stok yetersizse sipariş reddedilir ve kalan adet mesajda belirtilir.
- Sipariş iptal edilirse ürünler stoğa geri eklenir.

### Sipariş durumları
`Hazırlanıyor (preparing)` → `Kargoda (shipped)` → `Teslim Edildi (delivered)`; ayrıca `İptal (cancelled)` ve `İade Talebi (return_requested)`.

- Yeni sipariş her zaman **Hazırlanıyor** başlar.
- Müşteri yalnızca **Hazırlanıyor** aşamasında iptal edebilir.
- Müşteri yalnızca **Kargoda** aşamasında iade talebi açabilir.
- Yönetici **Kargoda** yaparken kargo firması ve takip kodu girmek zorundadır.
- İptal edilmiş veya iade talebi açılmış siparişin durumu yönetici tarafından değiştirilemez.
- Sipariş kaleminde ürün adı, görseli ve birim fiyat kopyalanır; ürün sonradan değişse de sipariş doğru görünür.

### Ürünler
- Fiyat ve stok ürün üzerinde tutulur. Görseller URL olarak girilir (dosya yükleme yoktur), biri kapak olarak işaretlenir, işaretlenmezse ilk görsel kapak olur.
- Daha önce siparişi olan ürün silinmek istenirse **silinmez, pasif yapılır**; siparişi olmayan ürün tamamen silinir.
- Pasif ürün sipariş edilemez.

### Kuponlar
- Kod büyük harfe çevrilerek aranır. İndirim türü `percentage` (yüzde) veya `fixed` (sabit tutar, sepet tutarını geçemez).
- Kupon aktif olmalı, süresi geçmemiş olmalı ve sepet tutarı minimum tutarı karşılamalıdır.
- Sipariş sırasında kupon tekrar doğrulanır ve indirim siparişe yazılır.

### Yorumlar
- Yalnızca ilgili ürünü içeren **teslim edilmiş** siparişi olan kullanıcı yorum yazabilir.
- Ürün başına kullanıcı başına bir yorum, puan 1-5.

---

## Bilinen sınırlamalar

- **Kilit sayaçları bellekte tutulur.** Uygulama yeniden başlarsa sıfırlanır; birden fazla sunucu örneği çalışıyorsa örnekler arasında paylaşılmaz. Kilit e-posta bazlı olduğundan, başkası bir hesabı (yönetici dahil) 3 yanlış denemeyle 15 dakika kilitleyebilir.
- **IP tespiti** Render'ın önündeki Cloudflare'in `CF-Connecting-IP` başlığına dayanır; bu başlık Render tarafından resmi olarak belgelenmemiştir. IP bazlı limitler bu yüzden yalnızca ek önlem olarak düşünülmelidir.
- **Ana sayfadaki "öne çıkanlar" listesi** (`/products?featured=true`) pasif ürünleri de getirir ve yalnızca öne çıkanlarla sınırlı değildir. Pasif yapılmış (gizlenmiş) bir ürün ana sayfada görünebilir, ancak sipariş verilemez.
- **Arama** ad ve açıklamada küçük harfe çevirerek `Contains` ile yapılır; Türkçe `İ/ı` büyük-küçük harf farkları veritabanı ayarına göre tutarsız sonuç verebilir.
- **Swagger** her ortamda açıktır ve CORS her kaynağa izin verir.
- Tarayıcıda saklanan token'lar (`localStorage`) bir XSS açığı halinde çalınabilir; kullanıcı girdileri arayüzde `esc()` ile temizlenerek basılır, yeni ekranlarda da aynı şekilde kullanılmalıdır.
- Online ödeme, e-posta bildirimi, şifre sıfırlama ve e-posta doğrulama yoktur.
- Otomatik test projesi yoktur.

---

## Klasör yapısı

```
.
├── .env.example                 Ortam değişkenleri örneği
├── Dockerfile                   Render/Docker yayını için
├── ECommerce.sln
├── Directory.Build.props
└── src
    ├── ECommerce.Domain         Varlıklar ve sabitler
    ├── ECommerce.Application    Servisler, DTO'lar, arayüzler, hata türleri
    ├── ECommerce.Infrastructure DbContext, migration'lar, repository'ler, JWT, şifre hash, deneme sayacı
    └── ECommerce.Api
        ├── Configuration        .env yükleyici, istek sınırları
        ├── Controllers          API uç noktaları
        ├── Middlewares          Hata yakalama
        ├── Program.cs           Uygulama başlangıcı
        └── wwwroot              Arayüz (index.html, js/api.js, js/app.js)
```
