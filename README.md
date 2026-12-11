# Encryption

Bu projeye bir blok şifrenin içinde gerçekte ne olduğunu anlamak için başladım. Kitapta okumak yerine kendi şifremi baştan yazdım, sonra onu kırmaya çalıştım. Bulduğum açıkları kapattıktan sonra aynı altyapıya standart algoritmaları da ekledim ki kendi tasarımımı onlarla yan yana koyabileyim. Son olarak NIST'in kuantum sonrası standartlarını da projeye dahil ettim.

Arka uç .NET 10 (ASP.NET Core Web API), arayüz React + TypeScript. Arayüzde her işlemin ara adımları gösteriliyor: anahtar nasıl türetildi, zarfın hangi baytı ne işe yarıyor, mühür neden tuttu ya da tutmadı.

> Kendi şifrem öğrenmek için yazıldı. Kimse tarafından incelenmedi; gerçek bir sırrı onunla saklamayın. Gerçek kullanım için AES-GCM ya da ChaCha20-Poly1305 seçin.

## Arayüzdeki sayfalar

| Sayfa | Ne yapılıyor |
|---|---|
| Parola ile | Kendi şifrem, AES-256-GCM veya ChaCha20-Poly1305 ile parolayla şifreleme; Feistel turları ve CTR blokları tek tek gösteriliyor |
| Anahtar çifti | RSA-3072 ve ML-KEM-768 ile hibrit şifreleme (asıl metni AES-256-GCM şifreliyor) |
| Tarihî şifreler | Sezar ve Vigenère; frekans analizi ve Sezar için kaba kuvvet saldırısıyla birlikte |
| NIST Standartları | ML-KEM, ML-DSA, SLH-DSA, AES-GCM ve HMAC'i canlı çalıştırma; yolda bir parçayı bozup sonucu görme |
| Kendi Şifreni Kur | Anahtar kaynağı, şifre ve imza seçerek kendi şifreleme tarifini oluşturma; 48 tarifin hız ve boyut karşılaştırması |

## Kendi şifrem

| | |
|---|---|
| Yapı | Feistel, 16 tur |
| Blok / anahtar | 64 bit / 128 bit |
| Tur fonksiyonu | `x = R ⊕ K` → S-kutusu (bayt bayt) → `x ⊕ (x ⋘ 5) ⊕ (x ⋘ 17)` |
| S-kutusu | 0–255'in karıştırılmış bir permütasyonu (tohum: 2026) |
| Uzun metin | CTR modu |
| Bütünlük | HMAC-SHA256 (önce şifrele, sonra mühürle) |
| Paroladan anahtar | Argon2id (19 MiB bellek, 2 tekrar, 1 iş parçacığı), ardından HKDF ile ayrı şifreleme ve mühür anahtarları |

Şifrenin doğru çalıştığını bilinen bir değerle kontrol ediyorum: anahtar `00 01 … 0F` ve blok `0123456789ABCDEF` için çıktı `9FD7DDEEEB91EAAD` olmalı.

### Kendi şifreme saldırınca bulduklarım

- **Bütünlük yoktu.** İlk sürümde sadece CTR vardı. CTR'de şifreli metindeki bir biti çevirince açık metindeki aynı bit de çevriliyor; yani anahtarı bilmeden mesaj değiştirilebiliyordu. Bunu gerçek bir saldırıyla gösterdikten sonra HMAC ekledim. Artık çözmeden önce mühür kontrol ediliyor ve tek bir bayt bile değişse hiçbir şey çözülmüyor.
- **S-kutusu zayıf.** En kötü diferansiyel olasılık 12/256, en büyük doğrusal sapma 40/256. AES'in S-kutusunda bu değerler 4/256 ve 16/256. Rastgele karıştırılmış bir tablo, özel olarak tasarlanmış bir tablonun yerini tutmuyor.
- **64 bitlik blok ve 32 bitlik nonce kısa.** Aynı anahtarla çok veri şifrelenince tekrar riski büyüyor. Bu yüzden her mesaj yeni bir tuzla yeni bir anahtar alıyor.
- Parola kırma denememde `123456` gibi çok zayıf bir parola bile 150 saniyede bulunamadı. Ama bu, şifrenin güvenli olduğunu göstermiyor; sadece paroladan anahtar türetmenin denemeleri yavaşlattığını gösteriyor. Projeden çıkardığım en önemli ders bu oldu: "kıramadım" ile "güvenli" aynı şey değil.

## Zarf biçimi

Her şifreli çıktı kendini tanıtıyor:

```
[ sürüm (1 bayt) | yöntem no (1 bayt) | yönteme özel içerik ]
```

Çözerken yöntem seçmek gerekmiyor; ikinci bayt hangi yöntemin kullanıldığını söylüyor. Başlık mühre dahil olduğu için yöntem numarası değiştirilirse çözme reddediliyor.

| No | Yöntem |
|---|---|
| 1 | Kendi şifrem (Feistel + CTR + HMAC) |
| 2 | AES-256-GCM |
| 3 | ChaCha20-Poly1305 |
| 4 | Sezar |
| 5 | Vigenère |
| 6 | RSA-OAEP-3072 + AES-256-GCM |
| 7 | ML-KEM-768 + AES-256-GCM |
| 9 | Kendi Şifreni Kur (tarif zarfın içinde yazılı) |

8 numarayı bilerek boş bıraktım. Bir numara bir kez kullanıldıktan sonra değişmiyor, yoksa eski zarflar yanlış yöntemle açılmaya çalışılırdı.

## Kendi Şifreni Kur

Parçalar istenildiği gibi üst üste eklenmiyor, üç sabit yuvaya yerleşiyor. Böylece mühürsüz ya da anlamsız bir kombinasyon kurmak mümkün olmuyor.

| Yuva | Seçenekler |
|---|---|
| 1. Anahtar nereden | Argon2id, PBKDF2-SHA256, ML-KEM-768, RSA-3072 |
| 2. Şifre + mühür | AES-256-GCM, ChaCha20-Poly1305, kendi Feistel şifrem + HMAC |
| 3. İmza | yok, ML-DSA-65, SLH-DSA-SHA2-128s, SLH-DSA-SHA2-128f |

Bu tasarımda verdiğim birkaç karar:

- Seçilen tarif zarfa yazılıyor ve anahtar türetmeye de katılıyor. Biri zarftaki "AES" baytını "ChaCha" yaparsa, doğru parola girilse bile çözme reddediliyor.
- İmza şifreli kısmın içinde duruyor. Zarfı ele geçiren biri mesajın kimden geldiğini göremiyor.
- İmza, zarfın kapsülünü ya da tuzunu da kapsıyor. Alıcı mesajı açıp aynı imzayla başka birine yeniden şifreleyemiyor; yeni zarfta imza tutmuyor.

## Proje yapısı

```
Encryption.API          Controller'lar, hata yönetimi, Program.cs
Encryption.Service      Algoritmalar ve iş mantığı
  └─ Services/Recipes   Kendi Şifreni Kur: yuvalar ve tarif motoru
Encryption.Domain       DTO'lar, enum'lar, arayüzler, zarf modeli
Encryption.Core         Hata kodları, iş kuralları, yardımcılar
Encryption.DataAccess   (şimdilik boş; veritabanı kullanılmıyor)
encryption-web          React + TypeScript + Ant Design arayüzü
```

## Çalıştırma

Gerekenler:

- .NET 10 SDK
- Node.js 20.19+ veya 22.12+
- ML-KEM, ML-DSA ve SLH-DSA için: Windows 11 24H2 / 25H2 ya da Linux'ta OpenSSL 3.5+. Bu algoritmaları desteklemeyen sistemlerde ilgili seçenekler arayüzde "bu sistemde yok" olarak görünüyor; diğer her şey çalışıyor. macOS'ta .NET 10 bu algoritmaları desteklemiyor.

API:

```bash
cd Encryption.API
dotnet run
```

API `http://localhost:5080` adresinde açılıyor. Visual Studio kullanıyorsanız `Encryption.API/Encryption.API.slnx` dosyasını açıp F5'e basmanız da yeterli. Uçları arayüz olmadan denemek için `Encryption.API.http` dosyasında hazır istekler var.

Arayüz:

```bash
cd encryption-web
npm install
npm run dev
```

Arayüz `http://localhost:5173` adresinde açılıyor. API adresi `encryption-web/.env.development` dosyasında yazılı.

## Güvenlikle ilgili notlar

- Hiçbir anahtar sunucuda saklanmıyor. Anahtar çiftleri istek üzerine üretiliyor ve yalnızca o cevapta dönüyor.
- Kodda ya da ayar dosyalarında gerçek bir anahtar veya parola yok.
- RSA, kuantum bilgisayara karşı dayanıklı değil. Arayüzde bu yüzden uyarıyla birlikte görünüyor.

## Kaynaklar

- FIPS 203 (ML-KEM), FIPS 204 (ML-DSA), FIPS 205 (SLH-DSA)
- FIPS 197 (AES), NIST SP 800-38D (GCM)
- FIPS 198-1 (HMAC), RFC 5869 (HKDF)
- RFC 9106 (Argon2), NIST SP 800-132 (PBKDF2)
- RFC 8439 (ChaCha20-Poly1305), RFC 8017 (RSA-OAEP)
