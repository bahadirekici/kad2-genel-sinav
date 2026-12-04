# Genel Sınav (web)

Kitapların **bölüm sonu sorularıyla** (300 soru) deneme sınavı. Sunucusuz: Blazor WebAssembly
ile tarayıcıda çalışır, bütün istatistikler ve sınav geçmişi **localStorage**'da durur.
Giriş/üyelik yok.

| Proje | İçerik |
| --- | --- |
| `Kad2.Core` | Saf mantık: JSON okuma, `**vurgu**` ayrıştırma, olumsuz yüklem bulma, Türkçe harf dönüşümü, soru seçimi, şık karıştırma, puanlama, geçme kuralı. Arayüz bağımlılığı yok. |
| `Kad2.Web` | Ekranlar (Blazor WebAssembly), localStorage kaydı, yedekleme. |

```powershell
dotnet run --project Kad2.Web/Kad2.Web.csproj    # http://localhost:5241
dotnet publish Kad2.Web/Kad2.Web.csproj -c Release -o publish
```

## Sınav kuralları

- Verisi olan **her kitaptan 20 soru**; eksik kitabın payı başka kitaptan tamamlanmaz.
- Soru seçimi önceliği: (1) hiç görülmemiş, (2) son cevabı yanlış, (3) en uzun süredir görülmemiş.
  Eşit öncelikli sorular **bölümlere dengeli** dağıtılır, eşitlikte rastgele seçilir.
- Her kitabın soruları kendi içinde karışır; kitaplar katalog sırasıyla gelir
  (HAB2, SPA2, SSB2, SPY2, SOO2).
- Şıklar karıştırılır ve harfler yeniden verilir. İki durumda karıştırılmaz: `roman_numeral`
  sorular ve bütün şıkları `0-9 % < > —` ile başlayan sorular.
- **Geçme kuralı:** her dersten en az %60 (20 soruda 12 doğru; 20'den az soruda `ceil(soru × 0,6)`).
  Bir derste baraj tutmazsa toplam yüzde ne olursa olsun **KALDI**.
- Zorunlu tekrar yok: her iki sınav moduna istenilen zaman girilebilir. Yanlışlar sonuç
  ekranının **İnceleme** sekmelerinden ve **İstatistik → Yanlışlarım** listesinden görülür.

Sınav tarihi ve localStorage anahtarları tek yerde: `Kad2.Core/ExamSettings.cs`
(`ExamDate = 22.12.2026`, `stats_questions_v1`, `stats_exams_v1`, `exam_in_progress_v1`).

## Ekranlar

| Yol | Ekran |
| --- | --- |
| `/` | Giriş: dersler, ilerleme (300 sorudan kaçı çözüldü), son deneme, sınava kalan gün, yarım sınava "Devam et" |
| `/sinav` | Sınav: doğru/yanlış gizli, cevap değiştirilebilir/kaldırılabilir, soru haritası, süre |
| `/sinav/cevapli` | Sınav (Cevaplı): şık işaretlenince kilitlenir, cevap hemen görünür |
| `/sonuc` | Sonuç: GEÇTİN/GEÇEMEDİN, ders ve bölüm bazında, Yanlışlar/Boşlar/Tümü incelemesi |
| `/gecmis` | Sınav geçmişi (GEÇTİ/KALDI rozetli; satıra dokununca ders bazında özet açılır) |
| `/istatistik` | Kitap/bölüm başarı yüzdesi, "Yanlışlarım", JSON yedek al/yükle, sıfırlama |

## Veri

Soru dosyaları `Kad2.Web/wwwroot/data/` klasöründe durur ve çalışma anında
`data/manifest.json` üzerinden okunur.

```powershell
pwsh tools/sync-data.ps1                  # %USERPROFILE%\info_reel_app\assets\data -> wwwroot\data + manifest
pwsh tools/sync-data.ps1 -Source D:\yedek\data
pwsh tools/sync-data.ps1 -ManifestOnly    # dosyaları elle kopyaladıysan sadece manifest
```

- Dosya adı `<KITAP>_bolum<N>.json` (ör. `HAB2_bolum1.json`). Yeni dosya eklemek için koda
  dokunmak gerekmez; script'i çalıştırıp manifesti tazelemek yeterli.
- Şema sürümleri **2.1 / 2.2 / 2.3** birlikte desteklenir, yeni alanlar opsiyonel okunur.
- Yalnızca `origin == "book_review"` sorular yüklenir; diğerleri atılır. `learning_cards`,
  `coverage`, `source_notes`, `schema_notes` ve `priority` kullanılmaz.
- Sessizce atlananlar: kökünde `terms` ya da `kas_agonist_antagonist` olan sözlükler,
  `book.id` / `chapter` alanı olmayan eski dosyalar, bozuk JSON.
- Şu anki havuz: HAB2 80, SPA2 60, SSB2 50, SPY2 50, SOO2 60 = **300 soru**. Sayılar koda
  sabit yazılmadı, dosyalardan okunur.

## Yayın

### GitHub Pages (hazır)

1. `git init && git add . && git commit -m "ilk" && git branch -M main`
2. GitHub'da boş bir depo açıp `git remote add origin ... && git push -u origin main`
3. Depo → **Settings → Pages → Source: GitHub Actions**

`.github/workflows/deploy.yml` her `main` push'unda yayınlar: publish eder,
`<base href>` değerini depo adına çevirir, SPA yönlendirmesi için `index.html`'i
`404.html` olarak kopyalar ve `.nojekyll` bırakır.

### Netlify / IIS / kök dizin

`dotnet publish -c Release -o publish` çıktısındaki `publish/wwwroot` klasörünü yayınla.
Kök dizinde `<base href="/" />` olduğu gibi kalır. Alt dizinde yayınlıyorsan `index.html`
içindeki `<base href>` değerini o dizine çevir ve `index.html`'in bir kopyasını `404.html`
olarak koy.

### Telefonda kullanım

Yayınlanan adresi telefon tarayıcısında aç, "Ana ekrana ekle" de. İstatistikler o cihazın
localStorage'ında durur; cihazlar arasında taşımak için İstatistik ekranındaki
**JSON olarak indir** / yükle düğmelerini kullan (çakışan soru kaydında daha yeni olan kalır).

## Notlar

- Sonuç ekranı sayfa yenilenirse boşalır (sonuç bellekte tutulur); sınav özeti geçmişte,
  yanlış sorular İstatistik → Yanlışlarım listesinde durur.
- Veriden çıkmış sorular incelemede ve yarım sınavda sessizce atlanır.
- Testler bu sürümde yok; mantığın tamamı `Kad2.Core` içinde saf fonksiyonlar olduğu için
  sonradan bir `Kad2.Core.Tests` (xUnit) projesi eklenebilir.
