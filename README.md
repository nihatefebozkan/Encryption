# Encryption
 
Bir blok şifrenin içinde gerçekte ne olduğunu göstermek için hazırlanmış bir kriptografi projesi. Proje, sıfırdan tasarlanmış bir Feistel şifresiyle başlıyor. Bu şifreye saldırılarak açıkları bulunuyor ve kapatılıyor; ardından aynı altyapıya standart algoritmalar ve NIST'in kuantum sonrası standartları ekleniyor.
 
Arka uç .NET 10 (ASP.NET Core Web API), arayüz React + TypeScript ile yazıldı. Arayüz her işlemin ara adımlarını gösteriyor: anahtarın nasıl türetildiği, zarftaki her baytın ne işe yaradığı, mührün neden tuttuğu ya da tutmadığı.
 
> Projedeki Feistel şifresi eğitim amaçlıdır ve bağımsız bir incelemeden geçmemiştir. Gerçek veriler için AES-GCM ya da ChaCha20-Poly1305 kullanılmalıdır.
 
## Arayüzdeki sayfalar
 
| Sayfa | İçerik |
|---|---|
| Parola ile | Feistel şifresi, AES-256-GCM veya ChaCha20-Poly1305 ile parolayla şifreleme; Feistel turları ve CTR blokları tek tek gösterilir |
| Anahtar çifti | RSA-3072 ve ML-KEM-768 ile hibrit şifreleme (metni AES-256-GCM şifreler) |
| Tarihî şifreler | Sezar ve Vigenère; frekans analizi ve Sezar için kaba kuvvet saldırısı |
| NIST Standartları | ML-KEM, ML-DSA, SLH-DSA, AES-GCM ve HMAC'in canlı çalıştırılması; bir parça bozulduğunda sonucun gösterilmesi |
| Kendi Şifreni Kur | Anahtar kaynağı, şifre ve imza seçilerek şifreleme tarifi oluşturma; 48 tarifin hız ve boyut karşılaştırması |
 
## Feistel şifresi
 
| | |
|---|---|
| Yapı | Feistel, 16 tur |
| Blok / anahtar | 64 bit / 128 bit |
| Tur fonksiyonu | `x = R ⊕ K` → S-kutusu (bayt bayt) → `x ⊕ (x ⋘ 5) ⊕ (x ⋘ 17)` |
| S-kutusu | 0–255'in karıştırılmış bir permütasyonu (tohum: 2026) |
| Uzun metin | CTR modu |
| Bütünlük | HMAC-SHA256 (önce şifreleme, sonra mühür) |
| Paroladan anahtar | Argon2id (19 MiB bellek, 2 tekrar, 1 iş parçacığı), ardından HKDF ile ayrı şifreleme ve mühür anahtarları |
 
Doğruluk, bilinen bir test değeriyle kontrol edilir: anahtar `00 01 … 0F` ve blok `0123456789ABCDEF` için çıktı `9FD7DDEEEB91EAAD` olmalıdır.
 
### Saldırı sonuçları
 
- **Bütünlük eksikliği.** İlk sürümde yalnızca CTR vardı. CTR'de şifreli metindeki bir bit çevrildiğinde açık metindeki aynı bit de çevrilir; bu yüzden anahtar bilinmeden mesaj değiştirilebiliyordu. Açık, çalışan bir saldırıyla doğrulandıktan sonra HMAC eklendi. Çözmeden önce mühür kontrol edilir; tek bir bayt değişse bile hiçbir şey çözülmez.
- **S-kutusunun zayıflığı.** En kötü diferansiyel olasılık 12/256, en büyük doğrusal sapma 40/256. AES'in S-kutusunda bu değerler 4/256 ve 16/256'dır. Rastgele karıştırılmış bir tablo, özel olarak tasarlanmış bir tablonun yerini tutmaz.
- **Kısa blok ve nonce.** 64 bitlik blok ve 32 bitlik nonce, aynı anahtarla çok veri şifrelendiğinde tekrar riskini artırır. Bu nedenle her mesaj yeni bir tuzla yeni bir anahtar alır.
- **"Kırılamadı" ile "güvenli" aynı şey değildir.** Parola kırma denemesinde `123456` gibi çok zayıf bir parola bile 150 saniyede bulunamadı. Bu sonuç şifrenin güvenliğini değil, paroladan anahtar türetmenin denemeleri yavaşlattığını gösterir.
 
## Zarf biçimi
 
Her şifreli çıktı kendini tanıtır:
 
```
[ sürüm (1 bayt) | yöntem no (1 bayt) | yönteme özel içerik ]
```
 
Çözerken yöntem seçilmez; ikinci bayt hangi yöntemin kullanıldığını belirtir. Başlık mühre dahil olduğundan yöntem numarası değiştirilirse çözme reddedilir.
 
| No | Yöntem |
|---|---|
| 1 | Feistel + CTR + HMAC |
| 2 | AES-256-GCM |
| 3 | ChaCha20-Poly1305 |
| 4 | Sezar |
| 5 | Vigenère |
| 6 | RSA-OAEP-3072 + AES-256-GCM |
| 7 | ML-KEM-768 + AES-256-GCM |
| 9 | Kendi Şifreni Kur (tarif zarfın içinde yazılı) |
 
8 numara boştur. Bir numara bir kez kullanıldıktan sonra değiştirilmez; aksi hâlde eski zarflar yanlış yöntemle açılmaya çalışılırdı.
 
## Kendi Şifreni Kur
 
Parçalar serbestçe üst üste eklenmez, üç sabit yuvaya yerleşir. Böylece mühürsüz ya da anlamsız bir kombinasyon kurulamaz.
 
| Yuva | Seçenekler |
|---|---|
| 1. Anahtar kaynağı | Argon2id, PBKDF2-SHA256, ML-KEM-768, RSA-3072 |
| 2. Şifre + mühür | AES-256-GCM, ChaCha20-Poly1305, Feistel + HMAC |
| 3. İmza | yok, ML-DSA-65, SLH-DSA-SHA2-128s, SLH-DSA-SHA2-128f |
 
Tasarım kararları:
 
- Seçilen tarif zarfa yazılır ve anahtar türetmeye de katılır. Zarftaki "AES" baytı "ChaCha" yapılırsa, doğru parola girilse bile çözme reddedilir.
- İmza şifreli kısmın içinde durur. Zarfı ele geçiren biri mesajın kimden geldiğini göremez.
- İmza, zarfın kapsülünü ya da tuzunu da kapsar. Alıcı mesajı açıp aynı imzayla başka birine yeniden şifreleyemez; yeni zarfta imza tutmaz.
 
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
 
Gereksinimler:
 
- .NET 10 SDK
- Node.js 20.19+ veya 22.12+
- ML-KEM, ML-DSA ve SLH-DSA için Windows 11 24H2 / 25H2 ya da Linux'ta OpenSSL 3.5+. Bu algoritmaları desteklemeyen sistemlerde ilgili seçenekler arayüzde "bu sistemde yok" olarak görünür; diğer bölümler çalışmaya devam eder. .NET 10, macOS'ta bu algoritmaları desteklemez.
 
API:
 
```bash
cd Encryption.API
dotnet run
```
 
API `http://localhost:5080` adresinde açılır. Visual Studio'da `Encryption.API/Encryption.API.slnx` açılıp F5 ile de çalıştırılabilir. Uçları arayüz olmadan denemek için `Encryption.API.http` dosyasında hazır istekler bulunur.
 
Arayüz:
 
```bash
cd encryption-web
npm install
npm run dev
```
 
Arayüz `http://localhost:5173` adresinde açılır. API adresi `encryption-web/.env.development` dosyasında tanımlıdır.
 
## Güvenlik notları
 
- Hiçbir anahtar sunucuda saklanmaz. Anahtar çiftleri istek üzerine üretilir ve yalnızca o cevapta döner.
- Kodda ve ayar dosyalarında gerçek bir anahtar veya parola bulunmaz.
- RSA kuantum bilgisayara karşı dayanıklı değildir; arayüzde uyarıyla birlikte gösterilir.
 
## Kaynaklar
 
- FIPS 203 (ML-KEM), FIPS 204 (ML-DSA), FIPS 205 (SLH-DSA)
- FIPS 197 (AES), NIST SP 800-38D (GCM)
- FIPS 198-1 (HMAC), RFC 5869 (HKDF)
- RFC 9106 (Argon2), NIST SP 800-132 (PBKDF2)
- RFC 8439 (ChaCha20-Poly1305), RFC 8017 (RSA-OAEP)
 
