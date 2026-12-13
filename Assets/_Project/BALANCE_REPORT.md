# Avian Bastion — 30 Bölüm Otomatik Oynanış Simülasyonu & Denge Raporu

> **Simülasyon Kapsamı:** Bölüm 1 – Bölüm 30 | Her bölümde her 2'li kadro için **12 bağımsız koşu** (Toplam **5436** maç + 5 tam kampanya ilerleme koşusu).

## 1. Güncel Temel Kuş İstatistikleri (Simülasyon Girdisi)

| Kuş | Element | Taban Hasar (Lv.1) | Saldırı Hızı | Ham Tekil DPS | Özel Mekanik |
|---|---|---:|---:|---:|---|
| Kızılgerdan | ATEŞ | 9,6 | 1,30/sn | 12,5 | Tekil yüksek ateş hasarı (Başlangıç Kuşu) |
| Kar Baykuşu | BUZ | 9,2 | 1,14/sn | 10,5 | Delici buz mızrağı + her 4. atışta %40 yavaşlatan Buz Alanı |
| Şimşek İspinozu | YILDIRIM | 7,8 | 1,85/sn | 14,4 | Hava Savunması (Uçanlara +%45 bonus) + 2 hedefe yıldırım sekmesi |
| Kaya Ağaçkakanı | TOPRAK | 13,6 | 0,92/sn | 12,5 | Zırh Kırma (Zırhlı kabukları parçalar) |
| Zehirli Sinekkuşu | ZEHİR | 7,4 | 2,40/sn | 17,8 | Çok hızlı atış + 4 kata kadar biriken gerçek zehir hasarı (DoT) |
| Güneş Turnası | IŞIK | 15,6 | 1,15/sn | 17,9 | Şerit boyunca delici ışık huzmesi + her 5 atışta Kritik Patlama |

## 2. Tüm 15 İkili Kuş Kombinasyonu (C(6,2)) Güç Karşılaştırması

| 2'li Kadro | Aktif Hibrit | Toplam Galibiyet | Genel Kazanma Oranı | B1-10 (Orman) | B11-20 (Bataklık) | B21-30 (Zirve) | Değerlendirme |
|---|---|---:|---:|---:|---:|---:|---|
| **Venom + Solar** | Tutulma Turnası | 209/360 | **%58,1** | %90,8 | %49,2 | %34,2 | Taktiksel / Durumsal (B-Tier) |
| **Frost + Terra** | Buzul Pelikanı | 201/360 | **%55,8** | %99,2 | %36,7 | %31,7 | Taktiksel / Durumsal (B-Tier) |
| **Pyro + Volt** | Plazma Şahini | 194/360 | **%53,9** | %91,7 | %26,7 | %43,3 | Taktiksel / Durumsal (B-Tier) |
| **Volt + Venom** | Zehirli Şahin | 188/360 | **%52,2** | %86,7 | %30,8 | %39,2 | Taktiksel / Durumsal (B-Tier) |
| **Pyro + Solar** | Güneş Anka | 186/360 | **%51,7** | %95,0 | %30,8 | %29,2 | Taktiksel / Durumsal (B-Tier) |
| **Volt + Terra** | Sismik Kuzgun | 178/360 | **%49,4** | %95,8 | %27,5 | %25,0 | Taktiksel / Durumsal (B-Tier) |
| **Pyro + Venom** | Asit Anka | 177/360 | **%49,2** | %92,5 | %32,5 | %22,5 | Taktiksel / Durumsal (B-Tier) |
| **Pyro + Terra** | Magma Akbabası | 173/360 | **%48,1** | %97,5 | %18,3 | %28,3 | Taktiksel / Durumsal (B-Tier) |
| **Terra + Venom** | Bataklık Akbabası | 172/360 | **%47,8** | %86,7 | %30,8 | %25,8 | Taktiksel / Durumsal (B-Tier) |
| **Terra + Solar** | Güneş Akbabası | 166/360 | **%46,1** | %92,5 | %25,0 | %20,8 | Taktiksel / Durumsal (B-Tier) |
| **Volt + Solar** | Yıldız Şahini | 153/360 | **%42,5** | %90,0 | %15,8 | %21,7 | Taktiksel / Durumsal (B-Tier) |
| **Frost + Volt** | Fırtına Kartalı | 148/360 | **%41,1** | %84,2 | %13,3 | %25,8 | Zayıf / Buff Adayı (C-Tier) |
| **Pyro + Frost** | Buhar Anka | 147/360 | **%40,8** | %90,0 | %14,2 | %18,3 | Zayıf / Buff Adayı (C-Tier) |
| **Frost + Venom** | Buzul Engerek | 115/360 | **%31,9** | %76,7 | %10,8 | %8,3 | Zayıf / Buff Adayı (C-Tier) |
| **Frost + Solar** | Kutup Turnası | 97/360 | **%26,9** | %70,8 | %1,7 | %8,3 | Zayıf / Buff Adayı (C-Tier) |

### Başlangıç (Sadece Kızılgerdan — 1 Kuş) İlk 3 Bölüm Testi

| Bölüm | Kazanma / Kaybetme | Kazanma Oranı | Ort. Kalan Ağaç Canı | Ort. Ulaşılan Dalga |
|---|---:|---:|---:|---:|
| Bölüm 1 | 12G / 0M | %100 | %100 | 6,0/6 |
| Bölüm 2 | 12G / 0M | %100 | %97 | 6,0/6 |
| Bölüm 3 | 6G / 6M | %50 | %79 | 5,0/6 |

## 3. Bölüm 1 – 30 Taktiksel Denge Tablosu (15 Kadro × 12 Koşu)

| Bölüm | Bölge & Boss | Üs Sv. | En İyi Kadro | En Zayıf Kadro | Taktik Fark | 15 Kadro Ort. |
|---|---|---:|---|---|---:|---:|
| **B1** | Kadim Orman (Orman Golemi) | 0 | **Pyro + Frost** (%100) | Pyro + Frost (%100) | %0 | %100,0 |
| **B2** | Kadim Orman (Kraliçe Eşekarısı) | 0 | **Pyro + Frost** (%100) | Pyro + Frost (%100) | %0 | %100,0 |
| **B3** | Kadim Orman (Orman Golemi) | 0 | **Pyro + Frost** (%100) | Pyro + Frost (%100) | %0 | %100,0 |
| **B4** | Kadim Orman (Kraliçe Eşekarısı) | 1 | **Pyro + Frost** (%100) | Volt + Solar (%83) | %17 | %97,8 |
| **B5** | Kadim Orman (Orman Golemi) | 3 | **Pyro + Frost** (%100) | Frost + Volt (%83) | %17 | %97,8 |
| **B6** | Kadim Orman (Kraliçe Eşekarısı) | 4 | **Pyro + Frost** (%100) | Frost + Solar (%67) | %33 | %93,9 |
| **B7** | Kadim Orman (Orman Golemi) | 4 | **Pyro + Frost** (%100) | Frost + Solar (%75) | %25 | %92,2 |
| **B8** | Kadim Orman (Kraliçe Eşekarısı) | 4 | **Pyro + Terra** (%100) | Frost + Venom (%33) | %67 | %82,2 |
| **B9** | Kadim Orman (Orman Golemi) | 4 | **Frost + Terra** (%100) | Frost + Solar (%8) | %92 | %62,8 |
| **B10** | Kadim Orman (Kraliçe Eşekarısı) | 6 | **Pyro + Terra** (%92) | Frost + Solar (%25) | %67 | %66,7 |
| **B11** | Sisli Bataklık (Orman Golemi) | 6 | **Venom + Solar** (%75) | Pyro + Frost (%8) | %67 | %41,7 |
| **B12** | Sisli Bataklık (Kraliçe Eşekarısı) | 6 | **Frost + Terra** (%75) | Pyro + Terra (%0) | %75 | %34,4 |
| **B13** | Sisli Bataklık (Orman Golemi) | 6 | **Venom + Solar** (%50) | Pyro + Frost (%0) | %50 | %20,6 |
| **B14** | Sisli Bataklık (Kraliçe Eşekarısı) | 8 | **Venom + Solar** (%50) | Pyro + Frost (%0) | %50 | %15,6 |
| **B15** | Sisli Bataklık (Buzul Ejderhası) | 8 | **Venom + Solar** (%58) | Pyro + Frost (%0) | %58 | %15,0 |
| **B16** | Sisli Bataklık (Kraliçe Eşekarısı) | 15 | **Terra + Solar** (%67) | Pyro + Frost (%0) | %67 | %32,2 |
| **B17** | Sisli Bataklık (Orman Golemi) | 15 | **Volt + Terra** (%58) | Frost + Solar (%0) | %58 | %29,4 |
| **B18** | Sisli Bataklık (Kraliçe Eşekarısı) | 16 | **Frost + Terra** (%25) | Frost + Venom (%0) | %25 | %10,6 |
| **B19** | Sisli Bataklık (Orman Golemi) | 20 | **Pyro + Frost** (%67) | Frost + Volt (%0) | %67 | %21,1 |
| **B20** | Sisli Bataklık (Spor Lordu) | 22 | **Pyro + Terra** (%42) | Pyro + Volt (%0) | %42 | %22,2 |
| **B21** | Kristal Zirve (Orman Golemi) | 29 | **Pyro + Volt** (%83) | Frost + Venom (%0) | %83 | %36,7 |
| **B22** | Kristal Zirve (Kraliçe Eşekarısı) | 31 | **Pyro + Frost** (%67) | Frost + Venom (%8) | %58 | %42,8 |
| **B23** | Kristal Zirve (Orman Golemi) | 32 | **Pyro + Venom** (%75) | Frost + Solar (%0) | %75 | %33,3 |
| **B24** | Kristal Zirve (Kraliçe Eşekarısı) | 35 | **Pyro + Volt** (%42) | Pyro + Frost (%0) | %42 | %15,6 |
| **B25** | Kristal Zirve (Buzul Ejderhası) | 38 | **Volt + Terra** (%42) | Pyro + Frost (%0) | %42 | %15,6 |
| **B26** | Kristal Zirve (Kraliçe Eşekarısı) | 39 | **Terra + Venom** (%42) | Pyro + Frost (%0) | %42 | %13,9 |
| **B27** | Kristal Zirve (Orman Golemi) | 42 | **Volt + Venom** (%58) | Pyro + Frost (%0) | %58 | %16,7 |
| **B28** | Kristal Zirve (Kraliçe Eşekarısı) | 44 | **Pyro + Volt** (%58) | Pyro + Frost (%0) | %58 | %22,8 |
| **B29** | Kristal Zirve (Orman Golemi) | 46 | **Volt + Venom** (%75) | Pyro + Frost (%0) | %75 | %21,7 |
| **B30** | Kristal Zirve (Spor Lordu) | 49 | **Pyro + Terra** (%67) | Frost + Solar (%8) | %58 | %36,1 |

## 4. Kehribar Ekonomisi & Üs Geliştirme İlerlemesi (Bölüm 1 → 30 Kampanya Akışı)

| Bölüm | Deneme | Kazanılan Kehribar | Kalan Kehribar | Çağ | Açık Kuş | Gövde / Kuluçka / Kovan / Diken / Kristal / Totem |
|---|---:|---:|---:|---:|---:|---|
| **Bölüm 1** | 1 | +35 (Top. 35) | 35 | Çağ 1 | 1/6 | 0 / 0 / 0 / 0 / 0 / 0 |
| **Bölüm 3** | 1 | +80 (Top. 160) | 40 | Çağ 1 | 2/6 | 1 / 0 / 0 / 0 / 0 / 0 |
| **Bölüm 5** | 1 | +65 (Top. 280) | 10 | Çağ 1 | 2/6 | 1 / 1 / 1 / 1 / 0 / 0 |
| **Bölüm 8** | 1 | +95 (Top. 535) | 5 | Çağ 2 | 3/6 | 1 / 1 / 1 / 1 / 0 / 0 |
| **Bölüm 10** | 1 | +180 (Top. 880) | 55 | Çağ 3 | 3/6 | 1 / 1 / 1 / 1 / 1 / 1 |
| **Bölüm 15** | 7 | +942 (Top. 2603) | 98 | Çağ 3 | 5/6 | 4 / 3 / 2 / 2 / 2 / 2 |
| **Bölüm 20** | 8 | +1492 (Top. 5846) | 116 | Çağ 3 | 6/6 | 7 / 6 / 5 / 4 / 3 / 4 |
| **Bölüm 25** | 1 | +385 (Top. 8698) | 283 | Çağ 3 | 6/6 | 10 / 8 / 6 / 5 / 5 / 5 |
| **Bölüm 30** | 1 | +460 (Top. 12680) | 190 | Çağ 3 | 6/6 | 10 / 10 / 10 / 5 / 7 / 8 |

## 5. Tespit Edilen Denge Bulguları & Öneriler

- **Bölüm 4 (Çok Kolay / Taktik Gerektirmiyor):** 15 kadronun ortalaması %97,8.
- **Bölüm 5 (Çok Kolay / Taktik Gerektirmiyor):** 15 kadronun ortalaması %97,8.
- **Bölüm 6 (Çok Kolay / Taktik Gerektirmiyor):** 15 kadronun ortalaması %93,9.
- **Bölüm 7 (Çok Kolay / Taktik Gerektirmiyor):** 15 kadronun ortalaması %92,2.
- **Hava Direnci, Biriken Zehir & Solar Hibrit Sinerjisi:** Uçan düşmanlar %58 Hava Direnci (non-AntiAir %42 hasar) taşırken `Volt` uçanlara +%45 bonus + 2 hedefe %60 sekme uygular; `Venom` 4 kata kadar biriken gerçek DoT ile tankları eritir; Solar hibritleri (`Güneş Anka`, `Yıldız Şahini`, `Kutup Turnası`) artık ikincil element etkilerini (AoE / Zincir / Buz Alanı) ışın anında tetikler.
