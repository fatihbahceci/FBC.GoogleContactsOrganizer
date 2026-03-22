# FBC.GoogleContactsOrganizer

> **Google'un yapmasi gereken rehber yoneticisi.**
> 17+ akilli filtre, 8 toplu islem, Bul & Degistir, numara temizleme, tur standardizasyonu, onek ekleme, kisi parcalama — contacts.google.com'da olmayan tum araclar.

---

**Neden?** Google Rehber'de toplu numara turu degistirme, kirli numaralari temizleme, coklu numarali kisileri parcalama veya hane sayisina gore filtreleme yok. Bu arac bunlarin hepsini ve daha fazlasini yapar.

**Nasil?** Google People API ile konusan hafif bir .NET web uygulamasi. Verileriniz Google'da kalir — biz sadece guc araclarini sunuyoruz.

---

## One Cikanlar

| Ozellik | Ne yapar |
|---------|----------|
| **Bul & Degistir** | Herhangi bir alanda (isim, numara, e-posta, not...) arama ve degistirme, buyuk/kucuk harf ve tam alan secenekleri ile |
| **Kisi Parcalama** | 3 numarali bir kisi 3 ayri kisiye donusur — etiketler, e-postalar, adresler otomatik kopyalanir |
| **Numara Temizleme** | Tire, nokta, parantez gibi karakterleri tespit edip secici sekilde kaldir — veya sadece bosluklari |
| **Numara Turu Duzeltme** | `CellularVoice` / `Mobil` / `Cep Telefonu` gibi turleri standart `mobile`'a toplu donusturme |
| **Numara Oneki** | `+90` veya `0` gibi onekleri eksik olanlara ekle ya da zorla hepsine ekle |
| **Akilli Filtreler** | Hane sayisi, onek, sonek, numara turu, etiket, tekrar eden isimler, eksik alanlar... |
| **Cevrimdisi Onbellek** | SQLite'da onbelleklenen kisiler — uygulama aninda yuklenir, Google API sadece Yenile'ye basinca cagirilir |
| **Canli Ilerleme** | SSE tabanli gercek zamanli ilerleme: `23 / 75 — Ahmet KAYA` tum toplu islemlerde |

---

## Tum Ozellikler

### Filtreler (17+)

**Telefon & E-posta**
- Birden Fazla Numarasi Olanlar — 2+ numarali kisiler
- Telefonu Olmayanlar
- Temiz Olmayan Numaralar — `-`, `(`, `.` gibi standart disi karakterler iceren numaralar
- Numara Turune Gore — tespit edilen tum turler ve sayilari (orn: `CellularVoice (75)`, `mobile (231)`)
- Ile Baslayan / Ile Biten — `05`, `+90` ile baslayan veya `00` ile biten numaralar
- Hane Sayisi — tam hane sayisina gore (10, 11, 12, 13, 14 veya ozel)
- Birden Fazla E-postasi Olanlar
- E-postasi Olmayanlar

**Etiketler & Isimler**
- Etiketsiz Kisiler — hicbir grupta olmayan kisiler
- Etikete Gore — coklu etiket secimi
- Tekrarlayan Isimler — ayni gosterim adini paylasan kisiler
- Eksik Isim — ad veya soyadi eksik
- Kurulusuz Kisiler

**Diger**
- Adresi Olan/Olmayan
- Dogum Gunu Olan/Olmayan
- Notu Olanlar

### Toplu Islemler (8)

| Islem | Aciklama |
|-------|----------|
| **Etiket Yonetimi** | Secili kisilere toplu etiket ekle veya kaldir. Satir ici "Yeni Etiket Olustur" dahil |
| **Kisi Parcalama** | Coklu numarali kisileri ayir. Secenekler: alanlari kopyala, etiketleri koru, ek etiket ekle, soyadina `(n)` eki |
| **Bul & Degistir** | Ad, soyad, telefon, e-posta, kurulus, unvan, not, takma adda arama/degistirme. Buyuk/kucuk harf duyarli ve tam alan secenekleri |
| **Numara Temizleme** | Standart disi karakterleri tara, hangilerini kaldiracagini sec (tire, nokta, parantez, bosluk...) |
| **Numara Turu Degistir** | Bir turu digerine donustur (orn: `CellularVoice` → `mobile`). Ozel tur girisi desteklenir |
| **Numara Oneki Ekle** | `+90`, `0` veya herhangi bir metin ekle. "Sadece eksikse" veya "Her zaman" modu |
| **Kisi Sil** | Secili kisileri kaldir |
| **Disa Aktar** | CSV veya sabit genislikli metin, secilebilir alanlar, basliklar ve bosluk ayari ile |

Tum toplu islemlerde:
- 3 deneme ile yeniden deneme (429/502/503 hatalarinda)
- API cagrilari arasinda 200ms bekleme
- Gercek zamanli SSE ilerlemesi: `x / toplam — Kisi Adi`

### Kisi Duzenleme (Sag Panel)

Herhangi bir kisiye tiklayarak duzenleme panelini acin:

- Ad, Soyad, Takma Ad
- Telefon Numaralari (coklu, turlu: mobil/ev/is/ana/diger)
- E-posta Adresleri (coklu, turlu)
- Adresler (coklu, tam ayrintili: sokak, sehir, bolge, posta kodu, ulke)
- Kurulus, Unvan
- Dogum Gunu (YYYY-AA-GG)
- Web Siteleri (coklu, turlu: ana sayfa/is/blog/profil)
- Iliskiler (coklu: es, cocuk, ebeveyn, kardes, arkadas...)
- Notlar (serbest metin)
- Etiketler (onay kutusu listesi + satir ici "Yeni Etiket Olustur")

Kaydettikten sonra sadece duzenlenen kisi Google'dan yenilenir (tum liste degil).

### Disa Aktarma

- **CSV** — duzgun tirnaklama, secilebilir alanlar
- **Sabit Genislikli Metin** — sutunlu format, ayarlanabilir bosluk
- Kapsam: tum kisiler veya filtrelenmis liste
- Baslik satiri dahil/haric
- Yerel onbellekten aktarir (Google API cagrisi yok)

### Kimlik Dogrulama

Iki OAuth2 modu:

| Mod | Kullanim | Kurulum |
|-----|----------|---------|
| **Masaustu** | Yerel kullanim, sunucu gerekmez | "Desktop app" kimlik bilgileri olustur. Tarayici giris icin acilir |
| **Web** | Sunucu dagitimi | "Web application" kimlik bilgileri olustur. Yonlendirme URI'si ayarla |

Bagli Google hesabi e-postasi gezinme cubugunda ve baglanti kesme dugmesinde gosterilir.

### Onbellekleme & Performans

- Kisiler ilk cekimde SQLite'a JSON olarak onbelleklenir
- Uygulama baslatiginda onbellekten yuklenir (aninda, API cagrisi yok)
- "Google'dan Cek" dugmesi ile manuel yenileme
- Duzenleme sonrasi tek kisi yenileme (tam yukleme degil)

---

## Hizli Baslangic

```bash
cd FBC.GoogleContactsOrganizer
dotnet run
# http://localhost:5062 adresini acin
```

## Teknoloji Yigini

- .NET 10 Minimal API + FBC.Mediator
- SQLite + EF Core + FBC.DBRepository
- Alpine.js 3.x + Bootstrap 5.3 + Tabulator 6.x
- Google People API v1
- Server-Sent Events (gercek zamanli ilerleme)
