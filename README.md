# ShippingPallet System

Sistem manajemen logistik berbasis web yang dirancang untuk menggantikan proses pencatatan manual berbasis kertas (**Fully Paperless System**). Sistem ini berfungsi untuk memantau, memproses, dan memvalidasi aktivitas pemuatan barang ke dalam palet pengiriman (*shipping pallet*) secara real-time.

## ⚙️ Cara Kerja Operasional (Handheld Scanner Integration)

Aplikasi ini dirancang untuk bekerja secara *seamless* dengan perangkat **Handheld Scanner fisik (PDA / Handheld Barcode Scanner)**. Operator tidak perlu mengetik manual; cukup menembakkan laser *scanner* ke barcode untuk mengisi formulir secara otomatis (*auto-fill*).

Alur pengisian data di lapangan:
1. **Pilih Unit (TU)**: Operator memilih atau memindai kode *Transportation Unit* (truk/kontainer) tujuan yang sedang aktif.
2. **Scan Badge Karyawan**: Operator mengarahkan laser *handheld scanner* ke barcode pada ID Card/Badge mereka untuk memvalidasi identitas dan akuntabilitas kerja.
3. **Scan Barcode Palet**: Operator memindai kode barcode yang menempel pada *packaging* atau fisik palet untuk mendaftarkan atau membuka data palet tersebut ke dalam sistem.
4. **Scan Destinasi & Lot**: Operator menembak barcode destinasi dan nomor lot pada kemasan barang agar data otomatis terinput ke dalam form.
5. **Input Qty & Submit**: Operator memasukkan jumlah box, lalu menekan tombol submit (atau tombol enter pada perangkat scanner) untuk menyimpan data ke database secara real-time.

## 🌟 Fitur Utama Modul

Sistem ini memiliki modul-modul utama yang terintegrasi penuh untuk kebutuhan operasional gudang dan pengiriman:

### 1. Operasional Pengiriman (Core Features)
* **All Pallets (Dashboard Utama)**: Memantau daftar semua palet operasional dengan status `OPEN` (masih bisa diisi) atau `CLOSED` (siap berangkat). Menampilkan informasi manifes seperti kode TU, nomor palet, destinasi, total lots, total boxes, serta nama operator yang menutup palet.
* **Pallet Detail (Informasi Manifes Spesifik)**: Modul kontrol untuk melihat ringkasan manifes per palet. Admin/operator dapat mengelola entri lot secara rinci (waktu input, nama operator, nomor lot, jumlah box) serta melakukan aksi penutupan palet (*Close Pallet*).
* **Quick Scan Loading**: Halaman antarmuka khusus yang dioptimalkan untuk input cepat via hardware scanner guna mempercepat proses pemuatan barang di area loading dock.

### 2. Pelaporan (Reporting)
* **Loading Reports**: Laporan berkala pemuatan yang dikelompokkan berdasarkan unit transportasi (TU). Menampilkan akumulasi total palet, total lots, dan total boxes secara otomatis serta mendukung fitur **Export Excel** untuk kebutuhan arsip data eksternal.

### 3. Kontrol Administrasi (Setting / Master Data)
* **Master Data Staff**: Manajemen akun karyawan berbasis hak akses (*Mode Admin*). Mengelola nama, username, nomor badge, status keaktifan, serta pembagian peran (*Role: Admin / Operator*), lengkap dengan fitur tambah, edit, dan hapus karyawan.
* **Master Data TU (Transportation Unit)**: Panel khusus admin untuk mengelola kode unit transportasi, memantau status operasional kontainer (`Open` / `Closed`), serta melacak ringkasan akumulasi palet, lot, dan box yang terpakai pada TU tersebut.

## 📂 Struktur Proyek
* `ShipingPalletSystem/`: Source code utama aplikasi web (Antarmuka UI & Logika Bisnis).
* `ShipingPalletSystem.sln`: File solusi Visual Studio untuk pengembangan, kompilasi, dan publikasi proyek.
