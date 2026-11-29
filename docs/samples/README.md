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

Yalnızca `error-header-missing-column.csv` ve `error-delimiter-semicolon.csv`, başlık/ayırıcı hatası senaryosu için bu kuralı bilerek bozar.

Hızlı deneme:

```bash
curl -F "file=@docs/samples/valid-10-records-quick-test.csv" \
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
| `valid-10000-records.csv` | 10.000 farklı, tamamı validasyonlardan geçen kayıt. Customer ID, T.C. kimlik, e-posta ve telefon benzersiz. | `202 Accepted`, iş `Completed`, 10.000 başarılı kayıt, hata yok. |
| `valid-10-records-quick-test.csv` | Aynı şemanın 10 satırlık küçük versiyonu. | `202 Accepted`, iş `Completed`, 10 başarılı kayıt. |
| `valid-date-and-empty-phone.csv` | Türkçe karakterli adlar, boş telefon (opsiyonel) ve desteklenen 4 doğum tarihi biçimi. | `202 Accepted`, iş `Completed`. Telefon `null` olarak saklanır. |
| `error-header-missing-column.csv` | `Birth Date` ve `Created Date` başlıkları eksik. | Upload reddedilir: `400`. İş oluşturulmaz. |
| `error-delimiter-semicolon.csv` | Virgül yerine `;` ayırıcı kullanılmış. | Upload reddedilir: `400`. Header tanınmaz. |
| `error-empty-file.csv` | 0 byte dosya. | Upload reddedilir: `400`. |
| `error-wrong-extension.txt` | İçerik CSV ama uzantı `.txt`. | UI/backend uzantı kontrolünde reddedilir. |
| `error-empty-required-fields.csv` | 2. satırda Customer ID, First Name, Last Name, National ID, Email ve Created Date boş. | `202 Accepted`, iş `PartiallyCompleted`, çoklu `REQUIRED_FIELD`. |
| `error-invalid-customer-id.csv` | Customer ID geçersiz karakter içeriyor (`/`, `@`). | `PartiallyCompleted`, `INVALID_CUSTOMER_ID`. |
| `error-field-lengths.csv` | 65 karakterli Customer ID, 101 karakterli ad, 257 karakterli e-posta. | `PartiallyCompleted`; `INVALID_CUSTOMER_ID`, `REQUIRED_FIELD`, `INVALID_EMAIL`. |
| `error-invalid-national-id.csv` | 11 haneli ama checksum'ı yanlış T.C. kimlik. | `PartiallyCompleted`, `INVALID_NATIONAL_ID`. |
| `error-invalid-email.csv` | E-posta formatı geçersiz (`not-an-email`). | `PartiallyCompleted`, `INVALID_EMAIL`. |
| `error-invalid-phone.csv` | Çok kısa/alfabetik telefon ve 21 haneli telefon. | `PartiallyCompleted`, `INVALID_PHONE`. |
| `error-invalid-birth-date.csv` | `1990-13-45` ve `31.02.1990`. | `PartiallyCompleted`, `INVALID_BIRTH_DATE`. |
| `error-invalid-created-date.csv` | `yesterday` ve geçersiz ay olan ISO tarih. | `PartiallyCompleted`, `INVALID_CREATED_DATE`. |
| `error-empty-birth-date.csv` | Doğum tarihi boş. Satır validasyonu geçer, processor tarihi ayrıştıramaz. | `PartiallyCompleted`, `PARSE_ERROR`. |
| `error-duplicate-customer-id-in-file.csv` | 3. satır 2. satırla aynı Customer ID. | `PartiallyCompleted`, `DUPLICATE_IN_FILE` (CustomerId). |
| `error-duplicate-national-id-in-file.csv` | 3. satır 2. satırla aynı T.C. kimlik, farklı ID/e-posta. | `PartiallyCompleted`, `DUPLICATE_IN_FILE` (NationalId). |
| `error-duplicate-email-in-file.csv` | 3. satır 2. satırla aynı e-posta, farklı büyük/küçük harf. | `PartiallyCompleted`, `DUPLICATE_IN_FILE` (Email). |
| `error-duplicate-in-database-second-upload.csv` | 3 yeni kayıt. **Aynı dosyayı iki kez yükle.** | 1. yükleme `Completed`; 2. yükleme `PartiallyCompleted` + `DUPLICATE_IN_DATABASE`. |
| `error-malformed-row.csv` | 2. satırda kaçırılmamış çift tırnak (`De"mir`). Diğer satırlar geçerli. | `PartiallyCompleted`, `PARSE_ERROR`; 1. ve 3. satırlar eklenir. |

> Satır numaraları dosyadaki fiziksel satır numarasıdır; başlık 1. satırdır.
> Hata kodu/mesaj/details için `/api/imports/{id}/errors` veya hata raporu CSV'sini kullanabilirsin.
> 512 MB üstü dosya senaryosu, dosya boyutu nedeniyle bu klasöre eklenmedi; sınır `ImportProcessing:MaxFileSizeBytes` ile değiştirilebilir.
