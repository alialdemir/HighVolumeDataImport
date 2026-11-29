# CSV test örnekleri

Backend'in beklediği biçim: **UTF-8 (BOMsuz)**, **virgülle ayrılmış**. Geçerli örnek dosyaların tamamı aşağıdaki 8 alanı **bu sırayla ve bu adlarla** kullanır:

| Alan | Açıklama |
| --- | --- |
| Customer ID | Müşteri numarası |
| First Name | Ad |
| Last Name | Soyad |
| National ID | T.C. kimlik numarası |
| Email | E-posta adresi |
| Phone | Telefon numarası |
| Birth Date | Doğum tarihi |
| Created Date | Kayıt tarihi |

Başlık satırı:

```text
Customer ID,First Name,Last Name,National ID,Email,Phone,Birth Date,Created Date
```

Yalnızca `hata-baslik-eksik-kolon.csv` ve `hata-ayirici-noktali-virgul.csv`, başlık/ayırıcı hatası senaryosu için bu kuralı bilerek bozar.

Hızlı deneme:

```bash
curl -F "file=@docs/samples/gecerli-10-kayit-hizli-test.csv" \
  http://localhost:64430/api/imports/
```

Dönen `importId` ile iş durumuna ve hata kayıtlarına bakabilirsin:

```bash
curl http://localhost:64430/api/imports/<importId>
curl http://localhost:64430/api/imports/<importId>/errors
```

## Dosyalar ve beklenen sonuçlar

| Dosya | Senaryo | Beklenen sonuç |
| --- | --- | --- |
| `gecerli-10000-kayit.csv` | 10.000 farklı, tamamı validasyonlardan geçen kayıt. Customer ID, T.C. kimlik, e-posta ve telefon benzersiz. | `202 Accepted`, iş `Completed`, 10.000 başarılı kayıt, hata yok. |
| `gecerli-10-kayit-hizli-test.csv` | Aynı şemanın 10 satırlık küçük versiyonu. | `202 Accepted`, iş `Completed`, 10 başarılı kayıt. |
| `gecerli-tarih-ve-bos-telefon.csv` | Türkçe karakterli adlar, boş telefon (opsiyonel) ve desteklenen 4 doğum tarihi biçimi. | `202 Accepted`, iş `Completed`. Telefon `null` olarak saklanır. |
| `hata-baslik-eksik-kolon.csv` | `Birth Date` ve `Created Date` başlıkları eksik. | Upload reddedilir: `400`. İş oluşturulmaz. |
| `hata-ayirici-noktali-virgul.csv` | Virgül yerine `;` ayırıcı kullanılmış. | Upload reddedilir: `400`. Header tanınmaz. |
| `hata-bos-dosya.csv` | 0 byte dosya. | Upload reddedilir: `400`. |
| `hata-yanlis-uzanti.txt` | İçerik CSV ama uzantı `.txt`. | UI/backend uzantı kontrolünde reddedilir. |
| `hata-zorunlu-alanlar-bos.csv` | 2. satırda Customer ID, First Name, Last Name, National ID, Email ve Created Date boş. | `202 Accepted`, iş `PartiallyCompleted`, çoklu `REQUIRED_FIELD`. |
| `hata-musteri-id-gecersiz.csv` | Customer ID geçersiz karakter içeriyor (`/`, `@`). | `PartiallyCompleted`, `INVALID_CUSTOMER_ID`. |
| `hata-alan-uzunluklari.csv` | 65 karakterli Customer ID, 101 karakterli ad, 257 karakterli e-posta. | `PartiallyCompleted`; `INVALID_CUSTOMER_ID`, `REQUIRED_FIELD`, `INVALID_EMAIL`. |
| `hata-tc-kimlik-gecersiz.csv` | 11 haneli ama checksum'ı yanlış T.C. kimlik. | `PartiallyCompleted`, `INVALID_NATIONAL_ID`. |
| `hata-eposta-gecersiz.csv` | E-posta formatı geçersiz (`not-an-email`). | `PartiallyCompleted`, `INVALID_EMAIL`. |
| `hata-telefon-gecersiz.csv` | Çok kısa/alfabetik telefon ve 21 haneli telefon. | `PartiallyCompleted`, `INVALID_PHONE`. |
| `hata-dogum-tarihi-gecersiz.csv` | `1990-13-45` ve `31.02.1990`. | `PartiallyCompleted`, `INVALID_BIRTH_DATE`. |
| `hata-olusturma-tarihi-gecersiz.csv` | `yesterday` ve geçersiz ay olan ISO tarih. | `PartiallyCompleted`, `INVALID_CREATED_DATE`. |
| `hata-dogum-tarihi-bos.csv` | Doğum tarihi boş. Satır validasyonu geçer, processor tarihi ayrıştıramaz. | `PartiallyCompleted`, `PARSE_ERROR`. |
| `hata-dosya-ici-musteri-id-tekrari.csv` | 3. satır 2. satırla aynı Customer ID. | `PartiallyCompleted`, `DUPLICATE_IN_FILE` (CustomerId). |
| `hata-dosya-ici-tc-kimlik-tekrari.csv` | 3. satır 2. satırla aynı T.C. kimlik, farklı ID/e-posta. | `PartiallyCompleted`, `DUPLICATE_IN_FILE` (NationalId). |
| `hata-dosya-ici-eposta-tekrari.csv` | 3. satır 2. satırla aynı e-posta, farklı büyük/küçük harf. | `PartiallyCompleted`, `DUPLICATE_IN_FILE` (Email). |
| `hata-veritabani-tekrari-ikinci-yukleme.csv` | 3 yeni kayıt. **Aynı dosyayı iki kez yükle.** | 1. yükleme `Completed`; 2. yükleme `PartiallyCompleted` + `DUPLICATE_IN_DATABASE`. |
| `hata-bozuk-satir.csv` | 2. satırda kaçırılmamış çift tırnak (`De"mir`). Diğer satırlar geçerli. | `PartiallyCompleted`, `PARSE_ERROR`; 1. ve 3. satırlar eklenir. |

> Satır numaraları dosyadaki fiziksel satır numarasıdır; başlık 1. satırdır.
> Hata kodu/mesaj/details için `/api/imports/{id}/errors` veya hata raporu CSV'sini kullanabilirsin.
> 512 MB üstü dosya senaryosu, dosya boyutu nedeniyle bu klasöre eklenmedi; sınır `ImportProcessing:MaxFileSizeBytes` ile değiştirilebilir.
