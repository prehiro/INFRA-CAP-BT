# INFRA-CAP — Ringkasan Project

> File ini adalah **backup** dari holographic memory. Kalau memory agent hilang/reset, baca file ini untuk melanjutkan.
> Terakhir diupdate: 2026-11-14

### Networks / Network Rack — details modal header + canvas size (2026-11-14)

HIRO: hapus section header "Rack details" + subtitle di modal, header langsung icon & nama rack; hapus deskripsi (`div.text-sm.text-highlighted`) dan `dl` Switches/Position dari body; besarkan canvas 3D. Fix: title/description props UModal dihapus, `#header="{ close }"` slot membawa icon + nama rack + floor + tombol X manual (close button UModal tidak ikut render saat header slot kustom, jadi digambar sendiri; baris di-guard v-if karena modal dibuka sebelum detail selesai fetch), canvas 300/340px jadi 400/480px. Sisa info posisi % tetap ada di modal edit rack. Verifikasi: nol leftover "Rack details"/description/dl di source maupun compiled module, 0 ERROR, route 200, 9/9 tes lulus.

### Networks / Network Rack — 3D rack preview modal (three.js) (2026-11-14)

HIRO: klik rack di floor plan → modal menampilkan 3D network rack 24U dengan 10 Cisco switch, pakai three.js, desain professional, + checkpoint. Checkpoint: tag `checkpoint-pre-rack3d-20261114` di 8ce6a74 (tree bersih) — rollback = `git reset --hard checkpoint-pre-rack3d-20261114`. IMPLEMENTASI: komponen baru `web/app/components/Rack3DView.vue` (three@0.180 + @types/three di dependencies/devDependencies; dynamic import di onMounted → SSR-safe + chunk terpisah, modal memakai `<LazyRack3DView>` jadi three tidak diunduh page lain). Scene: frame 24U (4 post + 25 rail + top/bottom cap), switch gaya enterprise dengan front-panel canvas texture (label hostname/IP asli, 24 port RJ45, 2 SFP, LED), activity LED emissive berkedip per unit, auto-rotate yang berhenti saat user drag, OrbitControls damping, key/rim/accent lime light, ground shadow + grid, ACES tone mapping, reduced-motion = statis, dispose lengkap (RAF/RO/geometry/material/texture/renderer) di watchEffect cleanup. DATA: switch asli memakai posisi U dari field `position` ("U6-U7" dsb) + label hostname/IP asli; bila rak < 10 switch, unit standby berlabel SW-0x mengisi sampai 10 (dev DB cuma punya 1 switch; kantor dengan 10 switch menampilkan 10 asli). MODAL: rack-details diperlebar max-w-md → max-w-3xl, viewer 300/340px di bawah header, tabel switch asli tetap di bawahnya. Verifikasi: harness standalone three.js (server :8899 + browser harness) membuktikan WebGL render — pixel census: frame+body slate 16k px, label putih 216, LED lime 25 + amber 7, framing depan penuh 24U, label 4× lebih terbaca setelah kamera front-on; app: 0 ERROR, 3 route 200, compiled module bawa kamera/exposure terbaru, 9/9 tes lulus (satu batch 9/9 FAIL tadi artefak transien saat npm install still running — ulang langsung hijau). THIRD-PARTY-NOTICES.md ditambah bagian three.js. Belum: klik modal asli menunggu browser HIRO (harness tidak bisa render login-gated).

### Networks / Network Rack — map rack marker glyph (2026-11-14)

HIRO: "ubah ikon rack nya yang keren pada map floor network map". Marker rack di peta sebelumnya gambar CSS tangan (box w-10 h-14 + 6 dot LED + base). Diganti isi marker dengan glyph `game-icons:server-rack` (ikon yang sudah disetujui HIRO pagi ini) di atas plate rounded-xl border-primary bg-elevated size-12, glyph size-7 text-primary. Interaksi tidak berubah: button marker, ring pilih/hover, drag pointer, hover-scale `.ap-rack-body` (pola hover-scale access-point) tetap jalan. Dead code dihapus: CSS `.ap-rack-strip` (transition) + referensinya di reduced-motion, elemen `ap-rack-base`. Access Point page tidak disentuh. Verifikasi: nol referensi strip/base, compiled module NR membawa 4 pemakaian game-icons:server-rack termasuk marker, 0 ERROR, kedua route 200, 9/9 tes lulus.

### Networks / Network Rack — floor card shows rack count, not AP count (2026-11-14)

HIRO: card lantai di page Network Rack ikut menampilkan jumlah AP ("3 AP"), harusnya hanya jumlah rack network. ROOT CAUSE: page itu di-clone dari access-point.vue sehingga card `ap-floor-tab` memakai `item.accessPointCount`, dan API list floor-maps hanya memproyeksikan `AccessPointCount`. FIX: (1) `NetworkFloorMapsController.List` tambah `RackCount = db.NetworkRacks.Count(r => r.FloorMapId == x.Id)` (correlated subquery; `NetworkFloorMap` tidak punya nav Racks dan FK sudah ada di NetworkRacks, jadi tidak perlu migration) + `RackCount = 0` di CreatedAtAction; (2) `FloorMapSummary` tambah `rackCount: number`, `FloorMapDetail` omit kedua count; (3) card NR jadi `{{ item.rackCount }} rack{{ item.rackCount === 1 ? '' : 's' }}`. Access Point page tidak berubah (tetap accessPointCount). Verifikasi: API list mengembalikan rackCount yang cocok dengan hitungan rak asli (BUILDING 1: 1, BUILDING 2: 0), compiled module NR menampilkan rackCount + plural, kedua route 200, 0 ERROR, 9/9 tes lulus.

### Networks / Network Rack — authHeaders is not defined + Add Rack disabled (2026-11-14)

HIRO: notifikasi "authHeaders is not defined" di page Network Rack dan tombol Add Rack disabled. ROOT CAUSE: `getFloorImage` lokal di `web/app/pages/networks/network-rack.vue` memanggil `authHeaders()` yang hanya privat di `useApi.ts` (tidak di-export, tidak ada di page) → `loadFloor`'s `Promise.all` throw → `floor.value` tetap null → `:disabled="busy || !floor"` membuat Add Rack selalu disabled + banner error menampilkan pesan tersebut. Fungsi itu juga kehilangan blob-cache wrapper milik access-point.vue (sisa clone cacat: flag `disposed` + cleanup ada, Maps-nya tidak). FIX: hapus helper rusak, ganti dengan wrapper cache persis pola access-point.vue (LRU 3 Blob + pending-dedup via `apiGetNetworkFloorImage` yang sudah di-export useApi), seed cache setelah upload floor, evict setelah delete floor, clear kedua Maps di onBeforeUnmount. Verifikasi: nol referensi authHeaders di app/pages, compiled module membawa apiGetNetworkFloorImage + floorImages + pendingFloorImages, 0 ERROR di log Nuxt, route 200, 9/9 tes frontend lulus. Verifikasi interaktif (login + tambah rack) menunggu HIRO di browser nyata.

### Networks / Access Point + Network Rack — smooth page load entrance (2026-11-14)

HIRO minta "smooth page load" untuk kedua page Networks. Ditambah page-level entrance sekali tiap mount di root body kedua page (class `ap-page-enter`): fade + naik 10px, 420ms, easing cubic-bezier(.2,.8,.2,1) standar app (`@keyframes ap-page-arrive`), fill `both`. reduced-motion: `animation: none` (konten langsung utuh). CSS murni page-local di scoped style masing-masing — tidak ada sentuhan global, tidak ada animasi lain yang diubah. Verifikasi: kedua compiled module membawa class `ap-page-enter`, kedua scoped style module menyajikan rule + keyframes + override reduced-motion (`.ap-page-enter[data-v-...] { animation: ap-page-arrive-... 420ms ... both }` dan `{ animation: none }`), 0 ERROR di log Nuxt, 9/9 tes frontend lulus. Verifikasi visual di browser nyata menunggu HIRO (harness tidak bisa render halaman login-gated).

### Networks / Network Rack — perbaikan 500 + icon game-icons:server-rack + animasi line rack (2026-11-14)

500 Internal Server Error di dev setelah sesi sebelumnya punya dua akar, keduanya di working tree yang belum di-commit: (1) `web/app/pages/networks/network-rack.vue` mendeklarasikan `function setImageUrl` dua kali (baris 81 dan 159) sehingga `[vue/compiler-sfc] Identifier 'setImageUrl' has already been declared` dan Vite membalik "Failed to fetch dynamically imported module" (tampil sebagai 500 di browser); (2) `web/app/layouts/default.vue` kehilangan kata `const` di depan `groups = computed(...)` sehingga `ReferenceError: groups is not defined` saat layout render. Perbaikan: hapus deklarasi ganda, kembalikan `const`, rapikan indentasi blok Networks. Icon sidebar/command palette/Add Rack/modal rack diganti dari `iconoven:server` ke `game-icons:server-rack` (koleksi `@iconify-json/game-icons` ditambahkan ke devDependencies; `'game-icons:server-rack'` ditambahkan ke clientBundle icons dan `'game-icons'` ke serverBundle collections karena UIcon `name` prop tidak ketahlu template scanner). Header page memakai geometry game-icons:server-rack ASLI (body path ikon dibelah jadi 3 unit band + tail statis, inlined di SVG header supaya persis sama dengan sidebar) dengan animasi band menyala berurutan 2.7s (`nr-rack-line-1/2/3`, pola opacity .12->1 seperti ap-wifi di access-point.vue), reduced-motion statis full. Verifikasi: dev server restart bersih, 0 ERROR, 15 route 200, `game-icons/server-rack` (512x512 fill currentColor) ada di `.nuxt/nuxt-icon-client-bundle.mjs`, modul page membawa class + keyframes, 9/9 tes frontend lulus, API endpoint racks/floor-maps/metrics/login semuanya 200/401 sesuai harapan. Verifikasi visual icon + animasi menunggu cek HIRO di browser nyata (harness tidak bisa render halaman login-gated).

### Networks / Access Point — loader map sama dengan PC Ledger (2026-11-11, published)

Source commit `157eb40`: loading daftar floor dan gambar denah sekarang memakai komponen `RegisterLoading` yang sama dengan tabel PC Ledger. Ruang loader gambar dibuat `flex min-h-0 flex-1 ... p-3` agar tetap terlihat pada viewport pendek tanpa mengubah pemuatan gambar, marker, atau endpoint. QA browser sebelumnya memeriksa perpindahan floor, tema terang/gelap dan reduced motion; 95 tes frontend, build Nuxt, dan validasi template SFC versi yang di-commit lulus. Edit teks judul/subtitle/upload milik HIRO dan Basil lockfile tetap lokal, tidak termasuk commit loader.

### Networks / Access Point — copy IP address per AP (2026-11-11, published)

Source commit `eaa3c7b`: di dialog detail setiap AP Primary maupun BCP, baris IP mempunyai tombol **ikon copy saja**, tanpa tulisan atau tooltip. Alamat yang disalin persis nilai tersimpan; sukses mengganti glyph sementara menjadi centang tanpa menggeser tombol dan mengumumkan hasil lewat status tersembunyi untuk screen reader. Browser secure memakai Clipboard API; server kantor HTTP memakai fallback textarea sementara + `execCommand('copy')`, dengan fokus/seleksi dipulihkan. Kegagalan tidak mengaku sukses dan menampilkan toast error. QA browser pada AP Primary/BCP membaca balik nilai clipboard, fallback HTTP dan kegagalan akses diuji; ukuran tombol 36px stabil, modal ponsel 390px tanpa overflow. 95 tes frontend dan build Nuxt lulus. Edit teks judul/subtitle/upload milik HIRO dan Basil lockfile tetap lokal, tidak ikut publikasi ini; loader map telah dipublikasikan terpisah pada `157eb40`.

### Networks / Access Point — tipe Primary dan BCP (2026-11-11, published)

Source commit `cf87973` menambah kolom `NetworkAccessPoints.ApType` dengan default `primary` lewat migrasi `20261111145325_AddAccessPointType`, sehingga AP lama tetap Primary tanpa mengganti ID/koordinat. API hanya menerima `primary` atau `bcp`, dan mengembalikan tipe pada detail, create/edit, serta update posisi. Add AP default Primary; Add/Edit menyediakan pilihan Primary/BCP. Marker BCP berlian amber dengan ikon Wi-Fi, orbit berputar dan glow pelan, tanpa rectangle saat hover; Primary tetap bundar hijau dengan animasi Wi-Fi asal. Detail AP tetap memperlihatkan tipenya; reduced motion mematikan animasi BCP. Klasifikasi ini **bukan** monitoring atau failover otomatis saat jaringan Primary down.

QA dev: AP lama tetap terbaca Primary; create tanpa tipe default Primary, tipe invalid ditolak 400, BCP Add/Edit dan pindah posisi bertahan setelah reload. Marker diuji pada denah hidup desktop/ponsel, tema terang/gelap, hover tanpa rectangle, detail klik, serta reduced motion. 95 tes frontend dan build web/API lulus. Floor dan AP uji dihapus; dua floor asli tetap ada. Loader `RegisterLoading` kemudian dipublikasikan terpisah pada `157eb40`; edit teks judul/subtitle/upload milik HIRO di `access-point.vue` dan edit Basil di `web/package-lock.json` **tetap lokal**. Produksi IIS/SQL belum diuji untuk migrasi/latency.

### Networks / Access Point — floor baru ke-3 dan seterusnya langsung tampil (2026-11-11, published)

Tes skala DB dev dengan menambah sementara tiga floor WebP 329.220 byte (QA floor ke-3/4/5) membuktikan list tetap ~0,007–0,010s dan hanya image floor terpilih yang dimuat. Namun sebelum perbaikan, masing-masing floor baru masih perlu SQL cold read 4,114s/6,345s/1,617s; cache setelahnya HIT ~0,004s. Perbaikan: setelah `POST /api/network/floor-maps` sukses menyimpan DB, API menyemai `FloorImageCache` dari byte upload yang sudah di memori dengan generation guard agar Delete serentak tidak mengembalikan gambar terhapus. Browser juga langsung menyimpan `File` yang diupload dalam cache Blob per-page (tetap maksimum tiga), sehingga pemuatan pertama setelah upload tidak memanggil endpoint image sama sekali, bahkan jika cache API penuh. Tidak ada perubahan penyimpanan gambar di DB atau akses auth.

QA API terpisah untuk floor baru ke-3/4/5 setelah patch: upload 0,207–2,180s (termasuk tulis DB), **request gambar pertama dan kedua semuanya HIT 0,003–0,004s**, hash dan ukuran byte sama dengan sumber. QA browser di dev `localhost:3000`: upload floor baru melalui modal, gambar tampil dalam 0,744s, tiga kartu terlihat dan interceptor fetch hanya mencatat GET gambar floor awal — **tidak ada GET image untuk floor baru**. Tes API cache, 95/95 tes frontend, build API dan Nuxt lulus. Semua QA floor dihapus dan dicek dengan GET 404; daftar floor asli kembali persis dua record, temp file sumber ikut dihapus. API dev `:5099` telah di-restart ke build baru; service QA sementara `:5104` dimatikan. **Batas jaminan:** sesudah reload/worker restart atau cache penuh, image lama tetap membaca DB (cache server 32 MiB, browser tiga gambar) dan waktunya bergantung jaringan/dev atau SQL prod; prod belum diukur. Edit teks pengguna dan Basil lockfile tetap lokal/tidak ikut commit.

### Networks / Access Point — BUILDING 2 cold load dipercepat (2026-11-11, published)

Keluhan HIRO: BUILDING 2 tetap terlalu lama karena cache sebelumnya hanya mempercepat permintaan berikutnya; pengambilan `ImageBytes` pertama masih `SingleOrDefaultAsync()` di EF/SqlClient. Eksperimen langsung pada gambar 329.220 byte: pembacaan async sebelumnya 34–47 detik/timeout, tetapi `SqlCommand.ExecuteScalar()` sinkron pada tiga pengulangan mengambil 1,864s/6,481s/5,460s (pembukaan koneksi terpisah ~4,9s). Jadi diagnosis sebelumnya "hanya jaringan" tidak lengkap: jalur pembacaan LOB async memperburuk latency pada dev. API kini memakai query EF sinkron **hanya** saat cache gambar miss; 64 semaphore stripe bounded menggabungkan miss serentak per floor agar request tidak ramai-ramai memblokir thread dan membaca SQL. Semua endpoint lain tetap async, autentikasi gambar dan cache no-store tetap sama, tidak ada perubahan data.

QA build/API terpisah `:5103`: BUILDING 2 MISS 2,699s → HIT 0,005s; tiga request cold bersamaan untuk BUILDING 1 menghasilkan tepat satu MISS, dua HIT, dan SHA-256 byte sama. Tes service cache (hit, delete invalidation, generation guard, batas 32 MiB) serta build API lulus. API dev `:5099` diganti build baru; browser nyata `localhost:3000/networks/access-point` membuka gambar BUILDING 2 dan satu markernya dalam 2,505s saat cold, lalu pindah balik ke BUILDING 2 dalam 0,112s; anonymous GET image tetap 401. Dialog Delete yang sempat terbuka saat QA **dibatalkan**, floor list tetap dua dan tidak ada penghapusan. QA API sementara `:5103` dimatikan, dev `:5099` tetap hidup. Edit teks HIRO di Vue dan Basil lockfile tetap lokal, tidak ikut push. Prod IIS/SQL lokal belum diuji langsung; ukur cold/warm sesudah deploy.

### Networks / Access Point — cache gambar, dev refresh, dan batas cold load (2026-11-10, published)

Gambar denah tersimpan di SQL Server `varbinary(max)`. Pada DB dev `192.168.4.3:1433`, daftar dan `DATALENGTH(ImageBytes)` cepat (~45–60ms) tetapi transfer blob tidak stabil: BUILDING 1 38.649 byte bisa 5–13 detik; BUILDING 2 329.220 byte 34–47 detik atau timeout. Saat query berlangsung `sys.dm_exec_requests` menunjukkan `ASYNC_NETWORK_IO` tanpa blocker (`blocking_session_id=0`): bottleneck pembacaan/transfer DB→klien, bukan terbukti query CPU/lock. Menaikkan ukuran paket SQL menjadi 32767 dan percobaan streaming sekuensial tidak menyelesaikan keterlambatan; jangan masukkan workaround itu ke aplikasi.

Kode `13c730d` menambah cache khusus proses API yang dibatasi 32 MiB/15 menit sliding/1 jam absolut, tetap `[Authorize]` dan `Cache-Control: private, no-store`, menghapus entri setelah Delete serta menjaga hasil query yang telat tidak memulihkan entri terhapus. Halaman menyimpan maksimum tiga Blob selama komponen hidup, menggabungkan request yang bersamaan, dan membersihkan cache saat unmount/hapus. Tidak ada cache disk/browser lintas sesi. QA API terpisah: BUILDING 1 MISS 12,622s → HIT 0,003s; API dev hidup `:5099` setelah restart: MISS 5,692s → HIT 0,005s/0,003s. Tes service cache (hit, invalidasi, generation guard, batas 32 MiB) dan 95/95 tes frontend lulus; build API dan Nuxt berhasil, browser tidak membuat request image kedua saat floor yang sama dibuka lagi. Tidak ada data floor dihapus.

Saat HIRO melaporkan refresh `localhost:3000` masih lambat, ditemukan Api.exe lama pada `:5099` dibuat 2026-11-09 dan belum memuat kode baru. Proses itu dihentikan dan API baru dijalankan pada `:5099` dari build terisolasi karena instance QA `:5101` mengunci `api/bin/Debug/net10.0/Api.exe`; QA `:5101` tidak diganggu. Sesudahnya proxy Nuxt `/api/auth/me` mengembalikan 401 anonim (proxy benar), image API autentikasi HIT, dan browser dev reload menunjukkan gambar siap ~732ms dari navigasi (image API HIT 10ms, daftar/detail ~52/49ms). Pengukuran lain dengan browser harness termasuk overhead navigasi ~3,7s; jangan samakan waktu tool dengan waktu gambar muncul. **Cold load** tetap bergantung pada DB/jaringan; server produksi memakai SQL lokal tetapi kecepatan produksi/IIS belum diuji dan harus diukur sesudah deploy. Perubahan teks pengguna di halaman Access Point dan Basil pada `web/package-lock.json` masih lokal, tidak ikut commit ini.

### Networks / Access Point — kartu tepat di sumbu tengah gambar denah (2026-11-10, published)

HIRO mengklarifikasi bahwa pusat kartu floor harus sejajar dengan **pusat canvas gambar denah**, bukan hanya pusat strip yang berada di antara judul dan aksi. Header satu baris pada layar >=1280px kini memakai grid dengan kolom samping sama lebar dan strip tengah maksimum 405px; tombol kanan dipaku ke kolom 3 meski belum ada floor. Di bawah 1280px, judul/strip/tombol membungkus, dan strip selebar header tetap terpusat. `safe center` dan scroll horizontal tetap menjaga kartu pertama/terakhir bisa dijangkau saat jumlah floor banyak. QA browser build statis terautentikasi: pusat grup kartu = pusat gambar = x786,5 pada 1366px, x743,5 pada 1280px, x615,5 pada 1024px, dan x195 pada ponsel 390px; semua tanpa page/horizontal overflow. Simulasi 9 kartu tambahan menunjukkan scroll sampai akhir; setelah floor dimuat ulang, posisi kartu tetap x606,5 saat tombol Add AP disabled maupun enabled. Marker tetap membuka modal detail. 95/95 tes frontend, build Nuxt, dan diff-check lulus. Kode centering dan stabilisasi Add AP dipublikasikan di commit `8a1360e`; edit teks judul/subtitle/upload pengguna dan perubahan lock Basil tetap lokal, tidak ikut push kode ini.

### Networks / Access Point — kartu tidak bergeser saat Add AP memuat (2026-11-10, published)

HIRO menemukan kartu floor bergeser saat tombol Add AP belum muncul. Akar masalahnya: tombol memakai `v-if="floor"`, sedangkan `loadFloor()` mengosongkan `floor` sampai detail **dan gambar** selesai diambil; lebar area aksi berubah dua kali dan `safe center` menggeser grup kartu. Perbaikan: tampilkan Add AP selama `floors.length` (bersamaan dengan kartu floor), tetapi `:disabled="busy || !floor"` sampai peta siap. `openAdd()` tetap menjaga `!floor`; tidak ada request data mutasi. QA browser statis terautentikasi: setelah daftar floor tampil dan gambar belum siap, tombol sudah ada namun disabled, `cardLeft=653,28125px`; setelah gambar siap, enabled tanpa perubahan posisi; saat memuat ulang floor, posisi sama pada tahap awal/pending/siap. Ponsel 390px tanpa horizontal overflow dan body 780/780px. 95/95 tes frontend, build Nuxt, dan diff-check berhasil. Kode centering dan perbaikan Add AP dipublikasikan pada `8a1360e`; edit teks judul/subtitle oleh HIRO dan perubahan lock Basil tetap di working tree.

### Networks / Access Point — posisi tengah kartu floor (2026-11-10, published)

Permintaan awal HIRO "buat card di posisi center" menghasilkan preview kartu di tengah strip antara judul dan aksi. Pada `web/app/pages/networks/access-point.vue`, `.ap-floor-list` memakai `justify-content: safe center` agar kartu pertama tetap terjangkau saat strip overflow. QA preview awal: desktop 1366px pusat strip dan grup kartu sama-sama x=839,75; ponsel 390px keduanya x=195, tanpa horizontal overflow, body tetap 780/780px. Simulasi delapan kartu tambahan memastikan scroll sampai kartu terakhir; tidak ada data diubah. 95/95 tes frontend, build, dan diff-check lulus. Koreksi berikutnya memusatkan strip terhadap **gambar denah** (bagian atas) dan dipublikasikan bersama preview ini pada `8a1360e`. Perubahan teks judul `BTCAP Access Point` dari pengguna dan perubahan lama `web/package-lock.json` (Basil) tetap lokal, bukan bagian dari commit kode tersebut.

### Networks / Access Point — ikon toolbar dan animasi Wi-Fi judul (2026-11-10)

Ikon Add floor plan diganti ke Iconify `iconoven:floor-plan` dan Add AP ke `bi:router`. Koleksi Iconoven dipasang di devDependencies; kedua glyph dibundel eksplisit di `web/nuxt.config.ts` (client dan server, tanpa fallback jaringan). Animasi hover/focus bersifat lokal di halaman: denah terangkat sedikit dan router berpulsasi/berputar halus, tidak menggeser hitbox tombol. Pada ikon judul Access Point, garis Wi-Fi tengah dan luar bergerak mengikuti siklus sinyal marker sementara garis dalam tetap terlihat agar ikon tidak menghilang. `prefers-reduced-motion` mematikan animasi. QA browser build statis: kedua icon mempunyai mask SVG nyata, hover memicu `ap-floor-lift`/`ap-router-wake`, dimensi tombol tetap, garis Wi-Fi judul berganti opacity, dan animasi mati di reduced motion; desktop serta ponsel tanpa overflow. Tes frontend 95/95, build Nuxt, dan `git diff --check` lulus. Revisi ikon dipublikasikan bersama toolbar satu tingkat dan aksi hapus per-floor; perubahan lama `web/package-lock.json` terkait Basil tetap lokal, tidak ikut commit.

### Networks / Access Point — header satu tingkat dan aksi per-floor (2026-11-10)

HIRO meminta toolbar header sebelumnya (dua tingkat) dijadikan satu tingkat dan Delete plan berada di pojok kanan atas setiap card pemilihan floor. `web/app/pages/networks/access-point.vue` menempatkan judul/ikon, daftar card floor, Add AP, dan Add floor plan dalam satu baris desktop; viewport ponsel membungkus responsif menjadi beberapa baris. Setiap card floor berisi tombol pilih terpisah dari tombol hapus 24px di kanan atas (bukan nested button). `deleteFloor(item)` mengonfirmasi nama floor yang diklik, menghapus ID floor itu saja, dan mempertahankan pilihan aktif bila floor lain dihapus; API tetap menangani penghapusan berantai AP. Tombol hapus muted pada keadaan biasa, error pada hover/focus, serta dapat diakses dengan keyboard. Kartu denah tanpa header kedua dan padding 8–12px; rasio gambar dan marker fraksi tetap utuh. QA browser pada build statis terautentikasi: desktop 1366×768 header 94px, gambar fitted 679×518px, body panel 704/704px tanpa scroll; ponsel 390×844 dua card tampak penuh, body 780/780px tanpa overflow; klik marker membuka detail dan Add AP membuka modal. Klik hapus card BUILDING 2 dengan konfirmasi dibatalkan memunculkan nama BUILDING 2 tanpa berpindah dari BUILDING 1 atau menghapus data. Tema terang/gelap dan reduced motion diperiksa; 95/95 tes frontend, production build Nuxt, dan diff-check lulus. Sumber dipublikasikan bersama revisi ikon toolbar di atas; `web/package-lock.json` memuat perubahan Basil lokal terpisah yang tidak ikut commit. Pemuatan gambar BUILDING 2 melalui QA API belum tuntas dalam tes pindah floor; jangan mengklaim alur gambar kedua tervalidasi.

### Networks / Access Point — animasi Wi-Fi marker: titik → 1 → 2 → 3 bar (2026-11-09)

HIRO meminta animasi Wi-Fi marker berubah urutannya dari titik, 1 bar, 2 bar, 3 bar (sebelumnya bar 1 selalu menyala sehingga titik tidak pernah terlihat sendirian). Arc dalam kini mendapat kelas `ap-wifi-inner` dan ikut beranimasi: siklus 2,7 detik mulai dari titik saja, lalu bar dalam menyala (1 bar), bar tengah (2 bar), bar luar (3 bar), kemudian memudar kembali ke titik. Reduced-motion menampilkan ketiga bar sekaligus. Verifikasi browser dengan sampling opacity: terlihat fase titik saja (0,16/0,12/0,12), 1 bar (1/0,12/0,12), 2 bar (1/1/0,12), 3 bar (1/1/0,99), lalu kembali ke titik. Marker tetap design awal hasil revert.

### Networks / Access Point — marker revert ke design awal (2026-11-09)

HIRO menginstruksikan revert marker AP ke design awal setelah rangkaian redesign pin/sonar ditolak. Marker dikembalikan persis seperti semula (dari git history `79609b6^`): disc `bg-primary` dengan `border-2 border-white`, ikon Wi-Fi langsung di dalam disc, dan ring ping breathing dengan glow accent (`ap-marker-breathe`); seluruh markup/CSS pin, disc terpisah, ekor, dan sonar dihapus (grep nol referensi). Ikon judul sheet-header dan layout fit-to-screen tidak ikut revert karena itu permintaan terpisah yang sudah disetujui. Verifikasi browser: 2 marker render dengan border 2px putih, background accent, animasi `ap-marker-breathe`, dan nol elemen pin/disc. Compile OK.

### Networks / Access Point — marker pin flat + ping sonar (2026-11-09)

Setelah dua desain marker ditolak HIRO ("jelek"), empat konsep (putih bersih, dark charcoal, hexagon, pin flat + ping) ditampilkan dalam satu preview dan HIRO memilih D: pin flat + ping. Marker kini berbentuk pin solid accent tanpa gradasi (disc + ekor sama-sama `bg-primary`, mengikuti warna tema), ikon Wi-Fi putih dengan animasi sinyal, dan efek ping sonar: dua ring ellipse tipis menyebar dari ujung pin secara bergantian (2,6 detik) lalu memudar. Desain disc polos, pin gradasi, dan glow breathing sebelumnya dihapus beserta CSS-nya. Dev compile ulang tanpa error; konsep D sudah dipilih HIRO dari preview sebelum dipasang.

### Networks / Access Point — ikon judul + marker tanpa border putih (2026-11-09)

HIRO meminta border putih pada marker AP dihapus dan ikon beranimasi di sebelah kiri judul halaman, disamakan dengan halaman lain. Marker kini tanpa `border-white` (ring glow accent saat hover/terpilih dan ping tetap ada). Blok judul memakai chrome sheet-header yang sama dengan CCTV Access dan PC Ledger: kartu `rounded-lg border bg-elevated p-4`, plate 48px `bg-primary/10` dengan ring accent, `RecordAddIcon size="lg" random-halo`, dan glyph Wi-Fi SVG inline `pc-add-tilt size-7` (sway yang sama dengan `CctvIcon`/`HandoverIcon` di halaman lain, reduced-motion statis lewat komponen yang sama). Judul menjadi `text-lg font-bold tracking-wide` dan subtitle `text-xs` mengikuti halaman lain; wording judul/subtitle tidak berubah. Dev compile ulang tanpa error; verifikasi visual menunggu cek HIRO di browser nyata (harness tidak bisa membuka halaman login-gated).

### Networks / Access Point — denah pas satu layar, tanpa scroll halaman (2026-11-09)

Lanjutan permintaan fit-to-screen yang belum dikerjakan saat push `f070ea6`: halaman `/networks/access-point` sekarang memakai rantai tinggi `flex min-h-0 flex-col` pada body `UDashboardPanel`, pembungkus konten, dan `UCard` denah (pola yang sama dengan halaman Audit), sehingga sisa tinggi viewport dipakai kartu denah dan halaman tidak di-scroll lagi. Gambar denah di-scale pas ke stage lewat `fitMap()` + `ResizeObserver` + event load gambar (ukuran natural → `min(cw/nat.w, ch/nat.h)`), dipusatkan di stage, dan marker tetap memakai fraksi posisi terhadap rect gambar yang sudah di-fit, jadi klik tambah AP dan drag marker tetap akurat. Dev meng-compile ulang tanpa error (error "missing end tag" hanya dari edit perantara sebelum tag penutup ditambahkan); harness browser tidak bisa verifikasi visual halaman login-gated (hanya menampilkan halaman login), jadi verifikasi visual menunggu cek HIRO di browser nyata.

### Networks / Access Point — upload dan denah lebar penuh (2026-11-09)

HIRO menyetujui push `f070ea6`: modal Add floor plan kini punya ikon upload bergerak halus, pemilih file kustom dengan input native yang tetap bisa difokuskan keyboard, nama file terpilih, preview, dan satu gradient aksen di pojok kanan atas. Panel Devices di kanan dihapus; kartu dan gambar denah memakai lebar halaman yang tersedia, sedangkan detail AP tetap hanya terbuka dari marker. 95/95 tes frontend, build Nuxt, dan diff-check lulus; browser menguji file/preview, desktop/ponsel, tema terang/gelap, reduced motion, posisi marker, serta modal detail. Denah masih memakai tinggi alami gambar sehingga halaman dapat di-scroll; permintaan berikutnya untuk membuatnya pas satu layar belum dikerjakan saat HIRO beralih meminta push. `web/package-lock.json` tetap lokal dan tidak termasuk commit. Push kode bukan deployment IIS.

### Networks / Access Point — publikasi GitHub (2026-11-09)

HIRO menyetujui push sumber `c0ec71e` (11 file) untuk fitur `/networks/access-point` dan animasi tombol/ikon halaman itu. Sidebar **Networks → Access Point** dan pencarian navigasi membuka denah bergambar; Admin dapat mengunggah PNG/JPEG/WebP ≤8 MB, menambah/mengedit/menghapus AP, serta drag marker. API membatasi mutasi pada Admin, memvalidasi signature gambar/IP/koordinat, dan menyimpan gambar/AP di SQL Server lewat migrasi `AddNetworkFloorMaps`; pembacaan butuh login. Posisi marker berupa fraksi dimensi gambar agar responsif. Add floor plan dan Add AP/Edit AP memakai UModal dengan preview/validasi; detail AP hanya muncul ketika marker diklik, sedangkan daftar perangkat hanya ringkasan. Sinyal Wi-Fi marker berulang halus 1→2→3→2→1 bar, ring bernapas dengan glow accent, dan tombol aksi/ikon halaman mendapat animasi hover/focus opt-in (bukan CSS global), hitbox tetap, reduced motion statis. QA browser menguji upload/tambah AP memakai denah sementara yang kemudian dihapus (GET detail 404, daftar tinggal BUILDING 1 dengan 2 AP), modal, klik marker, dark/light/mobile, motion dan reduced motion. 95/95 tes frontend, production build Nuxt, build API, dan diff-check lulus; build API masih melaporkan dua advisory lama `System.Security.Cryptography.Pkcs` 9.0.4 (NU1902/NU1903), tanpa perubahan dependensi dalam fitur ini. Belum ada fitur mengganti gambar pada floor plan yang sama; menghapus floor plan saat ini juga menghapus seluruh AP terkait. Push GitHub bukan deployment IIS. Perubahan lokal tak terkait `web/package-lock.json` (`@iconify-json/basil`) sengaja tidak disertakan.

### NOA: default editable, kalender rentang, dan entrance — publikasi GitHub (2026-11-04)

HIRO menyetujui publikasi empat file sumber sebagai `9da770f`: `noa.vue`, `noaForm.ts`, `noaDateRange.ts`, dan `noaDateRange.test.mjs`. Semua default NOA tetap bisa diketik, termasuk When `23 Okt 2026 – 31 Des 2026`. Tombol kalender SVG inline offline membuka satu popover rentang dua bulan di desktop/satu bulan di ponsel; pemilihan Start/End bersifat draft, Apply menulis format Indonesia dengan en dash, Cancel membiarkan teks sebelumnya, dan Clear mengosongkannya. Ikon tombol Apply centang, Cancel X, Clear tempat sampah; hover/focus animasi hanya pada datepicker dan reduced-motion tetap statis. Tinggi popover mengikuti `--reka-popper-available-height` agar tidak terpotong pada viewport pendek, dengan footer aksi sticky. Tiga bagian halaman (judul, kartu, tombol Generate PDF) fade-up bertahap 520ms hanya saat route dimuat, mengikuti pola Issued Form tanpa mengubah layout atau data. Browser autentikasi memverifikasi kontrol, motion, tema dark/light, viewport 1264×569 dan 390×650, reduced-motion, serta Clear dan pemulihan teks; 95/95 tes frontend, production build, dan diff-check lulus. Perubahan terpisah `web/package-lock.json` untuk `@iconify-json/basil` tetap lokal dan tidak diterbitkan. Tidak ada perubahan backend/database/migrasi.

### Ikon Device Ledger — Standby, Dispose, dan ukuran header (2026-11-04)

HIRO menyetujui publikasi sebagai commit sumber `19f0b46`: ikon Standby PC memakai geometri monitor/tidur Streamline Flex yang sesuai di header dan sidebar; header PC Ledger dan Dispose menjadi 32px, Factory PC 28px, Standby tetap 28px, semuanya dalam plate 48px yang sama. Ikon Dispose diganti dari archive generik ke Lucide `monitor-x` (monitor bertanda X) pada kedua varian sidebar dan SVG inline header yang identik bentuknya, dengan animasi line-trace 6,4 detik serta tilt/ring semula; reduced-motion menyembunyikan trace. Koleksi Standby dibundel lokal untuk mode offline. Build Nuxt dan 88/88 tes frontend lulus; preview Chromium membuktikan offset garis Dispose bergerak dan reduced-motion statis. Halaman login-gated belum terverifikasi visual langsung. Hanya delapan file sumber ikon/ukuran/dependensi yang dipublikasi; `StandbyPcIcon.vue` adalah prototipe yang tidak pernah masuk Git dan kemudian dihapus dari working tree setelah verifikasi nol referensi, 88/88 tes, dan build lulus. Perubahan `@iconify-json/basil` pada working-tree package-lock tetap lokal dan tidak masuk commit.

### Ikon dan animasi klik Theme Studio dipulihkan (2026-11-01)

Revert `fde26e0` atas efek fireworks role picker juga menghapus SVG dan animasi klik tombol Undo, Redo, Randomize, Light, Dark, System, dan Restore Original di `ThemeStudioPanel.vue`. SVG inline dan animasi klik dari commit sebelum revert dipulihkan khusus pada tujuh tombol itu tanpa mengembalikan fireworks, mengubah nama Theme Studio/Nuxt UI Presets, atau menambahkan animasi hover. Ikon trigger Theme di kanan tidak pernah hilang (SVG 18x18 masih tampil); yang hilang adalah ikon tombol di dalam panel. Browser DEV memverifikasi semua tujuh SVG, Randomize/Restore menggerakkan ikon saat diklik, hover/idle tidak memulai animasi, reduced-motion tetap statis, dan Restore Original mengembalikan cookie/mode awal. 88/88 tes frontend dan production build lulus. Backup komponen sebelum perubahan: `C:/Users/HIRO/AppData/Local/hermes/cache/scratch/ThemeStudioPanel-before-icon-restore.vue` (sementara).

### Disposisi PC dan keunikan S/N lintas register — publikasi GitHub (2026-11-01)

HIRO meminta pengecekan S/N pada PC Ledger, Standby PC, Factory PC, dan Dispose, lalu meminta kontrol Active/Inactive Factory PC kembali ke desain segmented semula sebelum push. Dipublikasi sebagai `30d3463`: Standby PC dan Dispose adalah tampilan menurut `asset_status` pada satu entitas PC Ledger, bukan salinan record; status Edit dapat memindahkan PC antar tampilan. Factory PC Edit mempertahankan segmented Active/Inactive di bagian Hardware, sedangkan pilihan transfer Standby/Plan Dispose/Domain PC terpisah di footer. Transfer antar entitas membuat record tujuan, mengarsipkan asal, dan mencatat audit dalam transaksi; S/N baru/berubah ditolak jika sudah aktif di salah satu register, dinormalisasi trim/case, dengan lock SQL untuk request bersamaan. Peringatan duplikat menyebut register dan status; New PC Ledger menampilkannya tanpa perlu menggulir form. Tidak ada record QA yang ditulis ke DEV/PROD; uji konversi, rollback, dan konkurensi memakai database SQL terisolasi yang kemudian dihapus. Setelah listrik mati, 88/88 tes frontend, 26/26 regresi CRUD terisolasi, build frontend (17 route), dan verifikasi browser read-only atas segmented Active/Inactive serta pilihan transfer lulus. Peringatan audit dependency Pkcs yang sudah ada belum ditangani; paket migrasi/production tidak diubah. Publikasi dokumentasi ini menyusul pada commit tersendiri.

### Modal View, ikon judul, dan tombol X form — publikasi GitHub (2026-10-29)

HIRO menyetujui publikasi sebagai `faa807a` (8 file sumber). PC Ledger mendapat aksi View dengan modal baca-saja lengkap (tiga kolom desktop, dua tablet, satu ponsel), animasi mata melirik/berkedip, tombol tutup beraksen merah, dan ping dot section 2,4 detik. Ikon judul PC Ledger, CCTV Access, Handover, Issued Form, dan NOA dibesarkan ke 28px dalam plate lama yang tetap terpusat; garis ikon Issued Form/NOA ditipiskan ke stroke 1,5px. Modal New/Edit PC Ledger dan Factory PC mendapat X yang sama dengan View; X yang sudah ada pada New/Edit CCTV Access dan Handover disamakan bentuk/transisi hover merahnya. Keempat Add Record/Generate PDF yang sempat flicker pada tepi bawah memakai hitbox tetap tanpa menghapus sheen/motion ikon. Browser memeriksa semua delapan mode modal New/Edit tanpa menyimpan record; 74/74 tes frontend, build, dan diff-check lulus. Publikasi hanya memuat hunk-hunk ini: preview Theme Studio/Accent Picker, TimePicker CCTV, animasi masuk NOA, header/footer tabel, ukuran ikon tombol form, dan label Delete tetap lokal. Tidak ada perubahan backend, database, migrasi, atau paket deployment.

### Filter PC Ledger dan Factory PC — publikasi GitHub (2026-10-29)

HIRO menyetujui publikasi fitur filter pada dua halaman sebagai `7c284d7`. Di PC Ledger filter Chassis/Location/Columns dan di Factory PC Chassis/Status/Columns tetap click-to-open; ketiga menu saling menggantikan dalam satu klik, sementara hover memberi tint accent pada tombol dan opsi. Koreksi `73398f2` mengembalikan animasi trace dua garis ikon Columns di kedua halaman yang sempat terhapus saat port UX filter; hover tetap tidak membuka menu dan reduced motion tetap statis. Opsi All yang dipilih tetap tertandai saat daftar terbuka. Setelah memilih opsi dengan pointer, garis fokus hijau tidak tertinggal pada kotak filter; fokus keyboard tetap terlihat. Checkbox Columns menampilkan firework hanya saat menjadi tercentang, terpusat pada kotak, dan mati pada reduced motion. Header chooser Factory PC menjaga tinggi 24px ketika Show all muncul/hilang agar firework tidak bergeser. Verifikasi browser dark/light, keyboard, sentuhan, dan reset preferensi; 74/74 tes serta build frontend lulus. Commit hanya memuat hunk filter pada `web/app/pages/pcledger.vue` dan `web/app/pages/factorypc.vue`. Perubahan lokal lainnya (tema, TimePicker, NOA, ikon/form register, header/footer tabel) tetap belum diterbitkan; dokumentasi ini tidak menyetujui publikasinya.

### Theme Studio Randomize mengubah font (2026-10-27)

HIRO menyetujui publikasi sebagai `eeff29e`. Tombol Randomize sekarang juga memilih `font` dari pilihan offline yang sama dengan dropdown Font; font yang sedang aktif dikeluarkan agar setiap klik benar-benar mengganti font. Randomize tetap mengganti accent, neutral, radius, dan variant seperti sebelumnya. `useThemeStudio.change` masih menyimpan original sebelum perubahan, sehingga Undo, reload/persistensi, dan Restore Original tetap berfungsi. Browser menguji empat klik berurutan (serif → original → Lora → Roboto), computed font halaman, reload tetap Roboto, lalu Restore Original kembali ke Public Sans dan menghapus preview/snapshot. Tes baru memeriksa semua pilihan/font aktif, tiga sampel RNG, dan Undo; 74/74 tes serta production build lulus. Backup tiga file: `C:/Users/HIRO/AppData/Local/INFRA-CAP/backups/theme-studio-random-font-20261027/`. Hanya `ThemeStudioPanel.vue`, `themeStudio.ts`, dan `themeStudio.test.mjs` yang dipublikasi; preview NOA dan CCTV TimePicker tetap lokal.

### Light mode: permukaan abu-abu diringankan (2026-10-27)

HIRO menyetujui preview kedua dengan "push github". Hanya `web/app/assets/css/main.css` yang dipublikasi sebagai `b0f06e9`: pada halaman aplikasi dengan mode terang, `--ui-bg-elevated` kini 20% shade neutral-100 + putih, dan `--ui-bg-muted` 15% shade neutral-50 + putih. Ini mengurangi abu-abu pada panel/tabel tanpa mengubah teks, warna accent, batas, ukuran, mode gelap, atau halaman login; tetap mengikuti pilihan neutral Theme Studio. Browser memverifikasi PC Ledger (termasuk pinned dan zebra rows), CCTV Access, warna accent asli, dan mode gelap; 73/73 tes serta production build lulus. Backup sebelum iterasi terakhir: `C:/Users/HIRO/AppData/Local/INFRA-CAP/backups/light-grey-further-20261027/main.css`; backup sebelum seluruh light-grey preview: `C:/Users/HIRO/AppData/Local/INFRA-CAP/backups/light-grey-reduction-20261027/main.css`. Animasi NOA dan animasi TimePicker CCTV yang masih berubah lokal adalah preview terpisah dan TIDAK termasuk publikasi ini.

### Popup akun tanpa pemilih tema duplikat (2026-10-26)

`web/app/components/UserMenu.vue` kini hanya menampilkan identitas/role dan Sign Out. Submenu Accent Color, Neutral Color, Appearance beserta array warna, handler, state menu khusus tema, dan slot chip yang tidak lagi dipakai benar-benar dihapus; `useThemeChoice.ts`, plugin pemulihan cookie, dan Theme Studio di sisi kanan tetap utuh karena masih digunakan. QA browser: popup hanya memiliki item Sign Out, Sign Out tetap menuju `/login`, sedangkan Theme Studio masih membuka pilihan Appearance/Accent/Neutral. Nol referensi selector lama di UserMenu; 73/73 tes dan production build lulus. Backup: `C:/Users/HIRO/AppData/Local/INFRA-CAP/backups/user-menu-theme-removal-20261026/UserMenu.vue`.

### NOA: posisi judul dan jarak bawah mengikuti Issued Form (2026-10-26)

Hanya `web/app/pages/form/noa.vue` diubah: padding atas body menjadi 24px, judul/subjudul mengikuti `text-xl` dan `text-sm mt-1` Issued Form, serta jarak judul ke kartu pertama tepat 24px. QA browser membandingkan koordinat keduanya: pada 1366×768 dan 1024×569, judul x292/y88, ikon y90, subjudul y120, kartu y164 di kedua halaman. Pada layar pendek (tinggi ≤600px), hanya isi kartu kanan NOA yang sedikit diringkas agar 1024×569 tetap tanpa scroll, termasuk setelah validasi kosong; tepi kanan tetap selaras. Diuji pada 1024×569, 1264×569, 1366×768 dan 1600×900, dark/light, 73/73 tes dan production build lulus. Backup: `C:/Users/HIRO/AppData/Local/INFRA-CAP/backups/noa-title-parity-20261026/noa.vue`.

### Hover toolbar bersama dan Excel Factory PC (2026-10-26)

`ToolbarStrokeIcon.vue` memakai SVG inline Lucide dan CSS opt-in untuk animasi hanya pada garis internal ikon. PC Ledger memakai komponen bersama tanpa mengubah ukuran tombol aslinya; Factory PC memakai animasi Columns/Excel, CCTV Access dan Handover mengaktifkan ikon Filter pada `LogbookFilterPopover` hanya untuk kedua instansi tersebut serta Excel. Filter/Columns mengikuti accent, Excel hijau (`#4ade80` dark / `#15803d` light), hover tetap transparan, outline ikon/tombol tidak bergerak, dan reduced-motion menonaktifkan trace. Tombol Excel baru Factory PC mengekspor seluruh 9 kolom dan baris hasil pencarian/filter ke workbook mandiri `Factory_PC_YYYY-MM-DD[_filtered].xlsx`; kolom yang disembunyikan di browser tetap ikut. QA browser: ukuran PC Ledger tetap 147.06×32 / 82.23×32; Factory PC 138.39×32 / 82.23×32; stroke-dashoffset bergerak di empat halaman, reduced-motion statis, accent custom dan light/dark diuji. Ekspor Factory PC valid untuk 10 baris penuh dan 1 baris hasil pencarian; XLSX CCTV Access dan Handover valid. Tidak ada perubahan record. 73/73 tes lulus dan build production lulus. Backup: `C:/Users/HIRO/AppData/Local/INFRA-CAP/backups/toolbar-line-rollout-20261026/`.

### PC Ledger: hover garis SVG tanpa blok (2026-10-26)

Revisi dari efek tombol blok: hover Columns hanya mewarnai teks/garis sesuai accent, Excel hanya teks/garis hijau (lebih gelap pada light mode); tidak ada background, shadow, transform, flip, atau pop. Kedua glyph memakai path Lucide yang sama dalam SVG inline agar garis internalnya saja dapat di-trace singkat saat hover/focus, sementara outline dan label tetap diam. State loading Excel tetap mempunyai spinner. Browser QA menunjukkan ukuran tombol 147.06×32 dan 82.23×32 tidak berubah, background transparan, SVG utuh, dashoffset garis bergerak, reduced-motion statis, light/dark, dan ekspor XLSX 1 sheet valid tanpa mengubah record. Animasi flip/pop lama dihapus sampai nol referensi; 73/73 tes dan build lulus. Backup: `C:/Users/HIRO/AppData/Local/INFRA-CAP/backups/pc-ledger-line-hover-20261026`.

### PC Ledger: riwayat hover Columns/Excel sebelum revisi garis (2026-10-26)

Hanya tombol Columns dan Excel di PC Ledger yang berubah. Hover/focus Columns kini memenuhi tombol dengan accent aktif (`--ui-primary`), sedangkan Excel hijau tetap `#15803d` terlepas dari accent. Animasi lama berupa ring `::before` di tengah seluruh tombol dan selector `svg` yang tidak pernah menyentuh glyph Nuxt Icon (glyph sebenarnya berupa span mask) dihapus dari `main.css`, bersama kedua keyframe dead code. Animasi baru scoped pada halaman: ikon Columns melakukan flip singkat dan Excel pop/tilt, tanpa menggeser label/tombol; reduced-motion menonaktifkan animasinya. QA browser read-only: hijau dan violet, dark/light, frame tengah kedua animasi, tidak ada ring lama, serta reduced-motion tanpa animasi; tema/cookie asli dipulihkan. 73/73 tes dan build lulus. Backup: `C:/Users/HIRO/AppData/Local/INFRA-CAP/backups/pc-ledger-toolbar-hover-20261026`.

### NOA: batas horizontal selaras Issued Form (2026-10-26)

NOA memakai `max-w-6xl` seperti Issued Form. Padding panel NOA diatur hanya pada instansinya: gutter kiri 24px; di bawah breakpoint `xl`, gutter kanan 39px meniru 24px + 15px track scroll Issued Form tanpa membuat NOA ikut scroll; di `xl` ke atas gutter kanan kembali 24px. Pengukuran browser pada kedua halaman menunjukkan tepi form sama: 1264×569 kiri/kanan 232/1224px, 1366×768 232/1341px, 1600×900 327.5/1479.5px. Mode terang juga 232/1224px pada 1264×569 dan kembali ke mode gelap seusai QA. NOA tetap tidak scroll pada 1024×569, 1264×569, 1366×768, dan 1600×900. 73/73 tes dan build lulus. Backup: `C:/Users/HIRO/AppData/Local/INFRA-CAP/backups/noa-align-issued-20261026`.

### NOA: form dua kolom muat layar (2026-10-26)

Halaman `/form/noa` direlayout hanya pada instansinya sendiri: header tetap dengan ikon ring, detail perubahan di kiri, 5W dan ringkasan How tetap di kanan; label diletakkan sejajar input, padding/gap diringkas, dan area pesan kesalahan tetap di bawah. Pada viewport 1024×569, 1264×569, dan 1366×768, body panel memiliki `scrollHeight === clientHeight`, termasuk setelah validasi gagal pada ukuran terkecil; tombol Generate PDF terlihat tanpa scroll. QA dark/light menunjukkan keduanya tetap rapi, dan dark dikembalikan. Generator diuji lewat browser: PDF satu halaman berisi data baru dan nomor 6 tetap; 73/73 tes serta build lulus. Ini tidak mematikan overflow untuk viewport yang lebih kecil, agar akses field tetap aman. Backup: `C:/Users/HIRO/AppData/Local/INFRA-CAP/backups/noa-fit-screen-20261026`.

### Generator PDF NOA (2026-10-26)

Halaman `/form/noa` kini mengisi Please specify changes, Waste (default `Excess wire, pipe, plactic, and dust`, dapat diedit/dikosongkan), PO NO, dan uraian 1–5. Bulan/tahun dihitung ulang saat klik Generate PDF; uraian 6 tetap dari master. `noaForm.ts` mengisi teks secara lokal dengan pdf-lib ke atas template PDF satu halaman yang diturunkan dari master `.doc` tanpa mengubah dokumen asli; tidak ada penulisan record aplikasi atau ketergantungan Word di produksi. Input yang melebihi lebar sel atau tidak dapat di-encode ditolak alih-alih terpotong. `scripts/prepare-noa-template.ps1` mereproduksi template dari master lewat Word COM pada mesin pengembang saja; berhasil diuji dengan output scratch yang teks dan ukuran halamannya sama. Backup halaman sebelumnya: `C:/Users/HIRO/AppData/Local/INFRA-CAP/backups/noa-generator-20261026`. 73/73 tes frontend dan build lulus; browser login lokal menunjukkan input/default/validasi, mengunduh `NOA-2026-10.pdf` satu halaman, dan ekstraksi PDF membuktikan data baru serta nomor 6 tetap. Perbandingan render dengan master menunjukkan garis, tabel, checklist, dan posisi teks terjaga; teks dinamis tidak dijamin identik per glyph (contoh superscript 2nd dari Word menjadi teks biasa).

### Ring acak pada ikon NOA

Placeholder NOA di `/form/noa` kini memakai plate accent 48×48 dan `RecordAddIcon name="i-lucide-file-text" random-halo`, selaras dengan header form lain tanpa menambahkan fitur/form NOA yang belum dispesifikasikan. Browser membuktikan ikon file-text termask dari SVG yang dibundel offline, ring berganti target skala/durasi, dan reduced-motion membekukan ring. 69/69 tes serta build lulus. Backup: `C:/Users/HIRO/AppData/Local/INFRA-CAP/backups/noa-ring-20261026`.

### Ring acak diperluas ke CCTV Access, Handover, Issued Form

Tiga header tersebut sekarang ikut memakai `RecordAddIcon random-halo`, sama persis dengan PC Ledger dan Factory PC. Hanya tiga pemanggilan komponen yang berubah; SVG, animasi glyph, form, dan ring di modal lain tetap. Browser read-only menunjukkan skala/durasi yang berubah tiap siklus pada tiga halaman (plate 48×48 tetap), serta reduced-motion tanpa transform atau transisi. 69/69 tes dan production build lulus. Backup: `C:/Users/HIRO/AppData/Local/INFRA-CAP/backups/header-ring-others-20261026`.

### Ring header PC Ledger/Factory PC membesar-mengecil acak

Ring halo di dua header PC kini opt-in `random-halo` pada `RecordAddIcon`: setiap siklus bergantian membesar (skala acak 1.16–1.35) dan mengecil (0.83–0.98), dengan opacity serta durasi transisi 850–1550 ms yang juga diacak. Timer dibersihkan saat pindah halaman; prefers-reduced-motion menghentikan timer dan mengunci ring tanpa transisi. Issued Form, register lain, glyph tilt, dan motion scan/gear tidak diubah. Browser menunjukkan beberapa target skala/durasi berbeda pada kedua halaman, plate tetap 48×48, Issued Form tetap memakai halo lamanya, dan reduced-motion stabil setelah 3 detik. 69/69 tes serta build lulus. Backup: `C:/Users/HIRO/AppData/Local/INFRA-CAP/backups/header-ring-20261026`.

### Tilt ikon header PC Ledger dan Factory PC

Ikon header PC Ledger dan Factory PC sebelumnya sudah dibungkus `RecordAddIcon`, tetapi glyph keduanya berasal dari slot dan tidak menerima class `.pc-add-glyph` milik ikon Issued Form. Halo sudah bergerak; glyph tidak tilt. Kedua slot sekarang diberi class opt-in `pc-add-tilt`, ditangkap oleh selector scoped `:slotted()` di `RecordAddIcon.vue`, sehingga memakai keyframe sway yang sama persis (3.6 detik) dengan Issued Form tanpa mengubah SVG, animasi scan/gear internal, atau halaman lain. QA browser menunjukkan ketiganya memakai `pc-add-sway`, plate tetap 48×48, motion scan/gear tetap berjalan, dan reduced-motion menonaktifkan sway serta halo. 69/69 tes dan production build lulus. Backup: `C:/Users/HIRO/AppData/Local/INFRA-CAP/backups/header-tilt-20261026`.

### Sidebar Form: Issued Form dan NOA

Grup Form baru memakai accordion `type: 'trigger'` dengan anak Issued Form `/form/issuedform` dan NOA `/form/noa`; command palette diselaraskan. Halaman Issued Form dipindahkan ke route baru tanpa mengubah isinya, sementara `/issuedform` lama mengalihkan ke route baru untuk bookmark. Karena spesifikasi isi NOA belum diberikan, route NOA hanya menampilkan halaman informasi tanpa form atau aksi simpan; tidak ada fitur NOA yang dikarang. Posisi Device Ledger, Log Book, Data Import, Log Audit, dan User Management tetap. QA browser membuktikan kedua tautan, buka/tutup grup, redirect lama, dan halaman NOA; 69/69 tes frontend dan build lulus. Backup: `C:/Users/HIRO/AppData/Local/INFRA-CAP/backups/form-navigation-20261026`.

### Save changes: codicon:save di semua form edit (2026-10-25)

HIRO meminta seluruh tombol Save changes memakai iconify `codicon:save` dengan animasi yang selaras. Lima target: edit PC Ledger, Factory PC, CCTV Access, Handover, dan Users. `SaveIcon.vue` menyematkan path Codicon 16×16 langsung agar tetap tampil offline; atribusi CC BY 4.0 tercatat di THIRD-PARTY-NOTICES.md. Semua tombol edit memakai kelas `record-save-hover`; CSS mencakup SVG baru agar motion `record-save-confirm` 480ms dan sheen `record-add-sheen` 650ms bekerja sama pada hover/focus. Mode create tetap memakai ikon Add Record dan check sebelumnya; check logbook disematkan untuk menghindari UIcon kosong pada build offline. Reduced-motion menonaktifkan animasi. QA browser read-only membuktikan ikon dan kedua animasi pada kelima form edit serta check pada kedua logbook create; tidak ada record yang disimpan. 69/69 tes frontend dan production build lulus. Backup: `C:/Users/HIRO/AppData/Local/INFRA-CAP/backups/save-icon-20261025`.

### Cancel tombol PC Ledger form add: merah + basil:cancel-outline (2026-10-25)

HIRO: "pada form add pc ledger record, saya mau tombol cancel bewarna merah dengan iconify basil:cancel-outline". Tombol Cancel di footer form add (baris 1697) sebelumnya `color="neutral" variant="ghost"` tanpa icon. Diubah jadi `color="red" variant="ghost" icon="basil:cancel-outline" label="Cancel"` — merah dengan outline-cross icon.

Basil collection (1.2.4) diinstall ke devDependencies, `basil:cancel-outline` ditambahkan ke nuxt.config clientBundle icons array supaya di-build-time dibundled (app ini offline-first, tanpa API fallback). Icon terverifikasi ada di node_modules/@iconify-json/basil/icons.json (496 icons, path cancel-outline: X-mark 24x24 viewBox, stroke currentColor).

Hanya tombol form-add yang diubah; tombol Cancel di delete confirm (baris 1747) dan halaman lain dibiarkan.

Verified: build clean (13 routes prerendered, "Build complete"), icon muncul di .nuxt/nuxt-icon-client-bundle.mjs dan 3 file JS output, 69/69 tests pass.

### Glass sheen on the modal's Add record button

HIRO: "efek shine glass nya mana" - the previous commit deliberately gave the modal submit button the glyph motion only, without the toolbar's sheen. That was the wrong call: .channel-add-hover now shares the same glass treatment as .record-add-hover through grouped selectors (position/overflow/isolation, the 110deg white-gradient ::after parked at translateX(-140%), the hover record-add-sheen 650ms sweep, and the reduced-motion/print hide). The toolbar's translateY(-2px) lift and glow stay exclusive to the toolbar buttons.

Verified on the PC Ledger modal: the submit button carries channel-add-hover with overflow hidden and the gradient ::after; on hover the pseudo reports record-add-sheen 0.65s mid-sweep (translateX -24.8px) while the glyph runs record-add-forward and the button itself does not lift. 69/69 tests and the production build (13 routes) pass.

### Fluent glyph on the record modal's own Add record button

HIRO repeated "terapkan icon ini pada form modal add record pc ledger, factory pc" after the header plate was already switched in acd2bb5, so the remaining target was the modal's submit button: the footer <UButton> that reads "Add record" now carries ChannelAddIcon in its leading slot, shown only while creating (v-if="!editingId") so Edit keeps a clean "Save changes". It gets the same record-add-forward motion through a new .channel-add-hover hook - the glyph alone, without the toolbar button's sheen and lift.

Verified on both pages: the modal plate holds the 24x24 fluent path (no iconify span) and the submit button's svg is channel-add-icon, 14px, hover reports record-add-forward 0.65s mid-flight (4.5px). Edit mode confirmed clean: submit reads "Save changes" with no svg and the plate shows the pencil. 69/69 tests and the production build (13 routes) pass.

### Add Record: Sign In motion, fluent glyph in the record modals

HIRO: "kasi animasi icon seperti sign in button. terapkan icon ini pada form modal add record pc ledger, factory pc". The toolbar button's leading icon used to pop in place (record-add-pop, 500ms scale/translate). That keyframe is deleted and replaced with record-add-forward, the Sign In arrow's motion - out to the right, jump back 5px, fade in, 650ms ease-in-out - on hover and focus-visible. Because the fluent glyph is inlined in the #leading slot there is no [data-slot='leadingIcon'] wrapper any more, so the CSS now also targets .channel-add-icon directly; the old selector is kept for buttons that still pass an icon prop.

RecordAddIcon learned name="channel-add", rendering ChannelAddIcon instead of a UIcon, and both record modals (PC Ledger and Factory PC) now ask for it in the create state while keeping the pencil for Edit. Hovering the modal plate plays the same forward motion; the plate's own sway and halo are unchanged.

Verified: toolbar hover reports animation record-add-forward 0.65s with translateX mid-flight (2.6px); PC Ledger and Factory PC modals both show the 24x24 fluent path with no iconify span, and hovering the plate reports the same forward animation (4.5px). 69/69 tests and the production build (13 routes) pass.

### Add Record glyph: Fluent channel-add

HIRO: "tombol add record pakai icon fluent:channel-add-24-regular". Verified first: the fluent icon overrides the collection's 20px default with its own 24x24 grid, and its plus badge reaches x=23, so the inline component uses viewBox 0 0 24 24 (rendering it in a 20 box would have clipped the badge). New ChannelAddIcon.vue carries the MIT path, paints with currentColor and sizes at 1em, matching the icon prop it replaces on all four registers that share the control - PC Ledger, Factory PC, CCTV Access and Handover - switched from icon="i-lucide-plus" to a #leading slot. The record-add-hover sheen is button-level (::after), so it is unaffected.

Measured on all four pages: button 116.6x32 unchanged, glyph 14x14 (1em at the button's text size), viewBox 0 0 24 24, path starting M17.75 3a3.25 3.25, label gap 6px - identical metrics on each register. 69/69 tests and the production build (13 routes) pass.

### Sign In button glyph: Sargam "sign-in-line"

HIRO: "icon tombol sign in ganti dengan iconify si:sign-in-line". si is the Sargam Icons collection (MIT, Abhimanyu Rana) - verified against the Iconify API before use: 24x24, stroke 1.5, one path (door frame plus arrow). Inlined that path into the existing #trailing slot instead of adding @iconify-json/si: the build is offline-first, the slot already carried a hand-written SVG, and inlined geometry cannot fall through to an empty span the way an unbundled collection can. The svg keeps class sign-arrow so the hover/focus sign-forward 650ms animation still drives it, and stroke-width follows the icon (2 -> 1.5).

Verified: viewBox 0 0 24 24, one path, computed stroke 1.5px, rendered 16x16 at the button's size-4, and a real pointer hover starts sign-forward (0.65s, transform mid-flight). 69/69 tests and the production build (13 routes) pass. Attribution added to THIRD-PARTY-NOTICES.md.

### Theme Studio published

HIRO: "push github". Published as 663594e, 431 files: ThemeStudioPanel.vue with useThemeStudio.ts and utils/themeStudio.ts; the vendored Nuxt UI reference catalog (app/assets/theme/reference.json plus utils/themeReference.ts); the offline font catalog (public/fonts/studio: 386 WOFF2 faces, fonts.css, manifest with SHA-256, 26 licence texts); the version-2 theme cookie migration; palette CSS injected in the document head; the pinned @iconify-json collections; scripts/vendor-theme-fonts.py; WorkbookDropzone.vue with its data-import refactor; the contained-tip RegisterLoading refinement; and both new test files. THIRD-PARTY-NOTICES.md carries the Nuxt UI MIT adaptation and the per-family OFL notices.

Verified before pushing and unchanged since: 69/69 frontend tests, production build with all 13 routes prerendered, and the browser pass already recorded (17 preset options, 28 font options all loading offline, 20 accents, 13 neutrals, Cobalt surviving a reload, Restore Original returning #00DC82 + Public Sans + dark and removing the cookie when none existed). Nothing outside this set was included - the only other pending work at the time was the wordmark fix, already committed as f6f212c.

### Wordmark rebuilt as ONE text layer - the handoff no longer exists

HIRO reported the sidebar mark still dropping a pixel after the first animation, twice, and it would not reproduce here: measured identical at 100%, 125% and 150% device scale (same bbox, same rows, zero changed columns) on the two-layer version. That pointed at rasterisation rather than geometry, and forcing greyscale antialiasing DID reproduce it here (text 18-27 vs paths 19-28), which means the offset depends on the display's font smoothing - Windows ClearType can put text stems a pixel off the vector geometry even though both layers measure the same in a greyscale-AA browser.

So the difference was designed out instead of tuned: the wordmark is now a single text layer. The scramble element is never unmounted (v-if removed), it holds the real label whenever the intro is idle, the painted fill path and its CSS were deleted, and the SVG now carries only the accent contour. Phase 1 and phase 2 are the same element, so nothing can shift between them at any zoom or smoothing mode. introText resets to the label in stopIntro and at the end of the tick loop; reduced motion no longer hides the layer (it is the mark now) and still suppresses the sweep.

Cost, measured: the resting mark is the 500-weight text instead of the paths - ink 376 vs 352 at 14px and 1px higher (rows 18-27 vs 19-28), left/right/width unchanged; the accent contour still traces the letters, its bottom edge now sitting 1px below the final row. Login keeps the same weight (666 vs 668 ink at 20px, i.e. unchanged), and the scramble-weight prop survives as the wordmark's own weight rather than a per-phase knob.

Verified: reduced motion shows the mark with no sweep, login and sidebar both render 'INFRA-BTCAP' as one layer with the accent contour running after it settles, 69/69 tests and the production build (13 routes) pass.

### Scramble weight set per size so both phases carry the same stroke

HIRO confirmed the ambiguity himself - "stroke" meant letter thickness, phase 1 versus phase 2. The single weight 500 that fixed the sidebar was slightly light for the 20px login mark, so the weight is now a prop (scrambleWeight, default 500) exposed as a --scramble-weight custom property on the root; BrandMenu keeps 500 for its 14px mark and login.vue asks for 600 at 20px, which is also the weight HIRO had approved for that mark earlier. The canvas measurement that fits scramble characters into their slots reads the same prop.

Measured after the change, comparing the last scramble frame with the settled mark: sidebar (500) ink 357 vs 352 strict, 521 vs 560 soft, identical rows and zero changed columns; login (600) 759 vs 668 strict but 983 vs 993 soft - within 1% of total coverage - 9 changed columns and one row. The remaining strict-threshold gap is rasterisation: text lands crisp full-white pixels, the painted paths spread the same coverage over more antialiased edge pixels. A structural attempt to make the settled mark native text (so both phases would be one renderer) was measured and reverted: it moved the mark 2px and interacted with the accent sweep, so it was worse than the current pair.

69/69 tests and the production build (13 routes) pass.

### Sidebar wordmark no longer shrinks at the handoff

HIRO: "di fase 2 kenapa teks seperti mengecil pada sidebar". Measured: the sidebar mark's box and ink bbox were identical in both phases (98x10, same left/right), but the painted mark carried 60 fewer ink pixels (412 -> 352) and rasterised one row lower (top 18 -> 19, bottom 27 -> 28), which at 14px reads as the wordmark shrinking and dropping.

Cause: the scramble text renders at font-weight 600 while the paths were traced from a lighter outline, and at 14px that weight gap costs proportionally more than at 20px. Fixed from the transient side, not the mark: .brand-chitchat is now font-weight 500 (and the canvas glyph measurement that fits scramble characters into their slots measures at 500 too). At 500 the sidebar pair agrees exactly - 357 vs 352 ink, same rows, zero columns or rows whose ink presence changes - and the login pair closes to 675 vs 668 with an identical bbox and one changed column.

No stroke, no drop-shadow and no fade were reintroduced; the settled mark itself is untouched. 69/69 tests and the production build (13 routes) pass.

### Sidebar wordmark now runs the login treatment

HIRO: "samakan seluruh style teks dan animasi brand teks infra-btcap pada sidebar sama seperti yang ada di login page". BrandMenu now mounts AnimatedBrandText exactly like the login heading - intro (the 1.2s scramble), tracking 0.025, line-height 1.4 - and its span carries tracking-wide plus leading-[1.4] so the native text metrics match the props instead of fighting them. Colour is deliberately left as color: inherit with text-black dark:text-white: the login mark sits on a permanently dark card and forces #fff, which would erase the sidebar mark in light mode (that was an earlier bug), so the sidebar keeps following the theme.

Measured on the sidebar mark after the change: font 14px, line-height 19.6px (1.4), letter-spacing 0.35px (0.025em), weight 700, cap-height ratio 10.12/14 = 0.723 - the same ratio the login mark shows at 20px (14.46/20 = 0.723), box 99.9x19.6, sweep stroke rgb(0,220,130) matching the accent, svg filter none so it also lost the rim. The scramble was observed running on load (brand-entering + chitchat present, settling after ~1.2s), light mode renders the mark black (rgb(0,0,0)) with the accent sweep, dark renders white, and the collapsed 64px rail still hides the wordmark with no horizontal overflow.

69/69 tests and the production build (13 routes) pass.

### Wordmark sweep follows the accent, on the login mark and the sidebar

HIRO: "warna merahnya bisa buat mengikuti theme accent? aplikasikan juga ke teks infra-btcap sidebar". The contour stroke, the leading tip and that tip's glow were a fixed #ef4444. They now read the runtime accent: both strokes use stroke: var(--ui-primary), and the SVG filter's emitter lost its flood-color attribute and gets it from CSS instead (feFlood { flood-color: var(--ui-primary) } - flood-color is a presentation property). Because both marks mount the same component and the colour is not scoped to the login variant, the compact sidebar wordmark re-tints too.

Verified by switching the accent under the app's own theme cookie: default #00DC82 gave trace, tip and flood all rgb(0,220,130); with primary=violet the same three computed to oklch(0.702 0.183 293.541) matching --ui-primary. On the sidebar mark (96x18 box) the sweep renders 94 accent pixels against 299 white ink pixels, so it is visibly the accent rather than the old red. Accent restored to the default afterwards (cookie removed, --ui-primary back to #00DC82). 69/69 tests and the production build (13 routes) pass.

### Login wordmark: no rim on the letters, red sweep kept

HIRO: "bisa buat teks pada animasi fase 2 tanpa stroke? tapi tetap ada animasi sapuan merah". The last stroked element was not a stroke property at all: .brand-wordmark-svg carried filter: drop-shadow(0 0 .6px rgba(0,0,0,.65)), which paints a thin dark rim on every glyph edge. Phase 1 is native text with no shadow, so the rim appeared together with the mark and read as the letters being outlined. Removed for the login mark only (.brand-login-intro .brand-wordmark-svg { filter: none }); the compact sidebar mark keeps the shadow it always had, and the red contour/tip paths are untouched, so the sweep still runs.

Measured over the wordmark crop, in the luminance band that catches the rim (25-80): clean phase-2 frame went from 665 dark pixels to 439, against a 410 phase-1 baseline, while white ink stayed at 672 vs 671 and a mid-sweep frame still showed 154 red pixels. Computed on the login mark: filter none, base stroke none, base fill rgb(255,255,255), trace stroke rgb(239,68,68) with its animation running. 69/69 tests and the production build (13 routes) pass.

### Login wordmark: plain mark restored, cut left instant

HIRO: "hilangkan saja strokenya bro bisa?" - the hairline stroke from the previous entry is gone, so .brand-wordmark-base is back to a pure fill with no stroke of any kind (computed stroke: none). The handoff is still a single-frame cut: no crossfade, no opacity animation, transition-duration 0s, the scramble layer unmounted with v-if and the painted layer switched by visibility.

What that leaves, measured over two runs against the last scramble frame at 600 weight: the painted mark holds ~10% less ink (678-680 vs 759) and its cap top can sit 1px lower (206 vs 205), with 8 of 137 columns changing ink presence. The bounding box left/right/bottom still matches exactly. If the weight drop becomes visible to HIRO, the next lever is the SCRAMBLE text weight (font-weight 500 in .brand-chitchat, which only affects the 1.2s intro), not the resting mark - the mark is a design surface and must not be re-weighted to satisfy a transition.

69/69 tests and the production build (13 routes) pass.

### Login wordmark: instant handoff, no fade

HIRO rejected the crossfade that closed the previous entry: "antar fase animasi 1 & 2 saya tidak mau ada efek memudar. efek ini membuat teks seperti berkedip". A crossfade necessarily dims, because both layers sit at partial opacity, so the fade was removed entirely - the scramble layer unmounts on one frame again (v-if) and the SVG is switched with visibility, no transition and no opacity animation anywhere.

To keep that hard cut from re-introducing the jump, the two renderings were made to agree instead of being blended: the painted glyph carries a hairline stroke of its own colour only where the scramble runs (.brand-login-intro .brand-wordmark-base, stroke-width 34 user units = 0.34px at 20px). The paths previously held ~12% less ink than the 600-weight text they replace; at 34 units the gap is 1.1%.

Verified over TWO independent runs, comparing the last scramble frame (all letters resolved) with the settled mark: bounding box identical on all four edges (l 564, r 700, t 206, b 219), ink 741 vs 749, and exactly ONE column out of 137 whose ink presence changes with zero rows. Before the stroke the same comparison differed by 12% ink and 7 columns; at stroke 22 it was 41 ink short and 7 columns, at 44 it overshot by 28. Reduced motion still shows the mark immediately (chitchat absent, SVG visibility visible), the resting mark still runs its 10s contour sweep, 69/69 tests and the production build pass.

### Login wordmark: crossfaded handoff instead of a jump — published

HIRO: "ke animasi infra-btcap pada login page kenapa teks seperti bergeser ketika animasi pertama selesai?". Cause, measured: the scramble phase is NATIVE TEXT and the settled phase is the PAINTED SVG - two renderings of the same wordmark. Compared pixel-for-pixel against the native text at 20px, the SVG's ink was 2px narrower (137 vs 139), its cap top 1px lower (y 206 vs 205) and about 12% lighter (682 vs 872 white pixels at 700 weight, 669 vs 759 at 600), so the single-frame swap read as the wordmark shrinking and sinking by a pixel.

First attempt was wrong and was reverted: deriving the SVG viewBox from the measured slots, on the assumption that the authored advances were 1.65% too wide, made the mismatch WORSE - the last-frame-to-settled delta went from -1px to +2px and the number of columns whose ink changed went from 8 to 25. The original viewBox formula already lands within a pixel of the text it replaces.

Final fix: the scrambled text layer never unmounts; both layers crossfade over 140ms (chitchat opacity 1 to 0, SVG 0 to 1) so the residual rendering difference dissolves instead of snapping. Reduced motion still renders the mark immediately with no fade, nothing moves in layout, and the pinned width is untouched.

Verified: opacity ramp sampled every 20ms (chitchat 1, 0.88, 0.64, 0.52, 0.40, 0.29, 0.05, 0 / SVG 0, 0.12, 0.36, 0.48, 0.60, 0.71, 0.95, 1); reduced-motion emulation shows the chitchat display:none with SVG opacity 1; 69/69 frontend tests and the production build (13 routes) pass.

### Theme Studio: full Nuxt UI reference catalog, vendored offline — LOCAL preview

HIRO asked for the complete Nuxt UI theme-selector categories, not just the four local presets. Implemented: 12 upstream preset documents vendored verbatim (app/assets/theme/reference.json, 34 KB: Mono, Cobalt, Sky, Mint, Iris, Crimson, Coral, Sunset, Carbon, Bubblegum, Parchment, Default) with their palettes, token shades, font weights, sizes and generic control-icon mappings (app/utils/themeReference.ts); 24 curated font families vendored as local Latin/Latin-ext WOFF2 (public/fonts/studio, 7.5 MB, 414 files) with fonts.css, a manifest recording exact package versions, source archives, faces and SHA-256 checksums, and 26 license texts; three extra accents (black, cobalt, clay) and four extra neutrals (cobalt-gray, carbon, saturated-mauve, parchment) added to the theme whitelist; custom palette ramps injected into the document head as CSS variables; the theme cookie now carries version 2 so the legacy-default rewrite no longer clobbers a deliberate choice.

Seven @iconify-json collections (material-symbols, ph, bi, heroicons, iconoir, ri, tabler) plus the existing ones are pinned as devDependencies and bundled into the offline client/server icon bundle from the reference mappings - the office server has no internet, so nothing may be fetched at runtime. scripts/vendor-theme-fonts.py reproduces the font download from the pinned manifest. THIRD-PARTY-NOTICES.md records the Nuxt UI MIT adaptation and the per-family OFL notices.

Same working tree also carries two smaller previews: WorkbookDropzone.vue extracted from data-import.vue (both tabs now share the drag-and-drop panel, inputs reset through the component instead of exposed refs) and AnimatedBrandText receiving an intro prop so the sidebar wordmark plays its scramble once on load.

Verification: production build passed and prerendered all 13 routes; 69/69 frontend tests passed, including 11 new reference-preset round-trips (apply, reload, exact original rollback) and the offline Carbon icon check. Browser: the panel lists 17 preset options (12 Nuxt UI + 4 local + placeholder), 28 font options (24 vendored + 3 system + placeholder), 20 accents and 13 neutrals; every font option applies and loads with document.fonts.check true and no external font request (only the local fonts.css); Cobalt changed --ui-primary to oklch(57.8% 0.228 260.025), the palette var and the body font to Studio Roboto, survived a full reload with the cookie holding primary cobalt / neutral cobalt-gray / version 2, then Restore Original returned #00DC82 + Public Sans + dark and REMOVED the cookie because none existed before the first change, leaving the preview and original-snapshot storage empty. Mono and Parchment spot-checked (mono palette + Geist, warm clay accent + DM Sans). /data-import still renders its dropzone after the extraction.

PUBLISHED on HIRO's "push github" as 663594e (431 files: presets, fonts, panel, dropzone, tests, licenses). No dependency changes beyond the pinned dev-only icon collections, no backend, data, migration or deployment changes.



### Theme Studio right-side trial with original-settings rollback — LOCAL preview

Follow-up: HIRO requested the Theme trigger aligned with the top navbar instead of mid-page. Changed ONLY its top position to calc(var(--ui-header-height, 4rem) / 2) with translateY(-50%); right-edge styling, panel and preferences unchanged. Backed up ThemeStudioPanel.vue first. Browser verification on PC Ledger/Dashboard and desktop1264/mobile390: trigger center32px equals navbar center32px, top10/bottom54 within64px navbar; no horizontal overflow, open/Escape-close passed. Source remains local.


HIRO requested the full Nuxt theme-selector categories as a collapsible panel on the right, explicitly requiring rollback to existing settings. Implemented ThemeStudioPanel.vue, useThemeStudio.ts, themeStudio.ts and themeStudio.test.mjs. Layout adds only the panel; nuxt.config.ts explicitly bundles the existing Carbon collection's generic control icons. No dependency, backend, data, deployment or migration changes. Existing BrandMenu/RegisterLoading/Data Import previews remain untouched. Source NOT published; this checkpoint is docs-only pending visual approval.

Panel is a nonmodal right slideover (340px, mobile viewport constrained) with an edge trigger, native keyboard/Escape/focus return, independent scrolling, reduced-motion/print handling, no table-width displacement. Includes four local presets, 17 accents/9 neutrals, Light/Dark/System, offline font choices (Public Sans/system sans/serif/mono), Original/Lucide versus Carbon generic control icons, radius, default sizes, button/badge variants, live sample, Undo/Redo/Randomize and Restore Original. Intentionally preserves custom device/header icons and explicitly specified component size/variant props; it is an adaptation, not Nuxt's entire online font/icon catalog. Uses existing useThemeChoice setters and colorMode so profile controls remain connected.

Before FIRST change, saves actual current color/mode/extra settings plus original raw theme-cookie presence/value in localStorage infra-cap.theme-studio.v1.original. Snapshot is not replaced by subsequent changes/undo or reload; preview stored separately at infra-cap.theme-studio.v1. Storage refusal prevents first mutation. Restore Original reinstates that snapshot, original per-component overrides/unset fields and CSS variables, restores/removes the original theme cookie, and clears preview/history. Merely opening the panel does not change preferences. Browser backup is per browser and needs its site storage retained. Source backup BEFORE edits: C:/Users/HIRO/AppData/Local/INFRA-CAP/backups/theme-panel-20261024-225958 (default.vue and nuxt.config.ts). To REMOVE this feature later: first Restore Original, restore only those two backed-up files (merge if changed subsequently), remove only the four new theme-specific files, rebuild/restart; never reset unrelated previews.

Verification: final production build passed, 51 frontend tests passed (11 new actual composable/schema regressions covering exact custom-theme rollback, absent-cookie restoration, persistence/reload, immutable baseline, undo/redo, blocked/corrupt storage and installed offline icons). Browser on PC Ledger exercised all four presets, all 26 color controls, five sizes (sample24/28/32/36/40px), six radii (sample0/3/6/9/12/18px), all four variants, System mode, rendered Carbon SVG mask, keyboard open/Escape/focus, stable table geometry on collapse, mobile390px without horizontal overflow, reduced motion0s and print hidden. A full refresh retained Graphite preview and original backup; Restore Original afterward matched original cookie/font/accent/neutral/radius/button/icon/mode exactly. Browser preferences and probes restored; no record writes and no recorded interaction errors. Evidence scratch theme-qa/, theme-panel-build.log and theme-panel-tests.log. Original green/zinc/Dark is active after QA.


### Approved publication: device Edit validation and fast Save

HIRO approved GitHub publication of BOTH device Edit fixes: unchanged normalized hostname/SN may be retained during user/PIC changes, with server-enforced uniqueness for New/changed identities; successful Edit applies the canonical returned row without reloading the register. Includes PC Ledger/Factory pages, DynamicRecordService, deviceIdentity/recordSnapshot helpers, frontend tests and isolated backend test project/README. This supersedes the LOCAL status of those two functional changes below. Verified production web/API builds,40 frontend tests,21 isolated relational CRUD regressions and the documented browser validation/DOM fixture checks. Existing API dependency audit warnings remain as previously documented. No production migration or real record writes in QA. Loader-glow, sidebar brand and Data Import/WorkbookDropzone previews are explicitly excluded and remain LOCAL.

### Fast Edit save without register reload — implemented locally

HIRO reported the table loading after Edit+Save. Source cause on both PC Ledger and Factory PC: after PUT succeeded, save() called load(), fetching all entity metadata plus the entire register and unmounting the table behind loading. Changed ONLY Edit success: use the complete DTO returned by apiUpdateRecord and replace its matching row via immutable replaceSavedRecord; preserve other row object references/order/count, close modal after acknowledgment, let existing search/sort/FLIP react. No optimistic pre-success changes, forced remount, loader delay or global styles. Pending/failed updates keep the form/cache; Add/Delete retain prior reload behavior. Initial loading indicator remains intact. Backend unchanged in this task. Source LOCAL; no source publication requested.

Backup first; production build/restart and40 frontend tests passed. New tests execute the actual current SFC save-handler source with explicitly labeled persistence fixtures for both pages: canonical success with0 load calls, pending and failure cache/form preservation, New still create+reload, unknown-ID/non-mutating snapshot behavior. Browser client/DOM fixtures (NOT real API saves) execute the same handler source against real page state with a controlled returned-DTO fixture:44PC/42Factory frames, zero loading frames, same table DOM node, zero post-edit register-list GETs, updated text/search, unchanged other rows/count/scroll (PC tested at1000px). All real record writes blocked and temporary fixtures/hooks restored. Unrelated lazy GID reads excluded from register-list counters. This does not claim actual PUT latency or a successful DEV database save; API persistence coverage remains the separately verified isolated CRUD suite. Evidence scratch device-save-fast-*; unrelated identity-validation/loader/brand/import work preserved.

### Device identity validation on owner/PIC edits — implemented locally

HIRO approved implementing delta-only device identity validation on Edit for BOTH PC Ledger and Factory PC. PC snapshots JAPAN Hostname/computer S/N when opening Edit; Factory snapshots its existing S/N field (no hostname field invented). Trim/case-equivalent unchanged identities skip client duplicate checks, so editing only user/PIC is not blocked by legacy duplicate identities. New records and changed nonblank identities still check other record IDs. Shared deviceIdentity.ts performs exact normalized local matching plus complete500-row API pagination, replacing PC's limited5-result substring search. Async form-ID/identity guards stop stale validation submissions; API field errors are displayed. Factory receives the same S/N rule. No live keystroke validation or UI layout changes.

DynamicRecordService independently compares with persisted pre-update values. Exception is scoped ONLY to pc_ledger.japan_hostname/computer_sn and factory_pc.sn; unchanged legacy values may remain, while New/changed collisions with active other records are rejected even if old device metadata lacks IsUnique. Requiredness, existing No preservation, unrelated unique metadata/entities and production dependencies remain unchanged. No migration/schema/data rewrite. Updated DEV API restarted on localhost5099 and frontend restarted with environment-safe launcher; source remains LOCAL, not included in docs-only checkpoint.

Verification: API build passed;21 real DynamicRecordService CRUD regressions passed on disposable relational SQLite in-memory DB, including persisted owner-only updates with legacy collisions, normalized equivalence, New/changed rejection, unique replacements, deleted rows, No and unrelated entity policy. New test-only native SQLite package pinned3.53.3 to avoid the earlier provider-bundle audit warning; production API package references unchanged. Existing transitive System.Security.Cryptography.Pkcs9.0.4 audit warnings remain outside scope.31 frontend tests and production web build passed. Browser save-flow probes on actual PC453/Factory10 records used local duplicate fixtures and a verified API-client fetch guard that rejected/captured writes BEFORE transmission: owner-only/normalized-unchanged and fresh unique edits reached PUT; changed duplicate hostname/SN and New duplicates were blocked. This proves UI validation, not a simulated successful server save; actual persistence is covered by isolated CRUD tests. Both fresh server snapshots remained identical; no DEV record writes. All probes/fixtures restored. Backup device-edit-identity-* and scratch device-identity-* logs/evidence retained. Unrelated loader/brand/import previews preserved.

### Contained light point with unrestricted halo correction preview

HIRO explicitly rejected the previous offside emitter: the point/bar must stay inside the original track; ONLY glow may spill outside. Kept outer overflow:visible and separate rounded body clipping. Replaced tip translation with registered numeric --infra-register-tip-phase0->1 on the same1s ease loop; its3px core left is clamped0..trackWidth-3px, deriving the previous leading-edge position within those bounds. Opacity gates the core/halo while no running bar is visible, avoiding an outside light orbit. Existing accent80%/white20% core and5/12/22px layered shadows unchanged; line/caption dimensions and body path unchanged across4 shared callers. Backup/build/restart passed. Real Factory loading:41 frozen cycle samples, core minLeft0/maxRight141.219 within141.21875px track (rounding tolerance), ZERO offside samples, idle opacity0. Same-frame outer-clip A-B proved322left/2386right halo pixels outside track at2x while core remained inside. Screenshot/reduced-motion/actual-data loader removal passed; probes restored/no record writes. Source LOCAL pending visual approval, docs-only checkpoint. This supersedes the erroneous offside behavior described below.

### Unclipped loading-tip halo at both ends preview

HIRO requested the full glow radius at start/end. Removed outer register-loading-line clip-path entirely and made overflow:visible; retained the body-only capsule overflow:hidden/999px radius so bar ends stay round. Stronger glow,3px track, caption width,1s motion/path and all4 callers unchanged. Backup/build/restart passed. Actual Factory loading same-frame A-B with old inset(-30px 0) restored temporarily:120ms left-entry halo2642 pixels and440ms right-exit halo1680 pixels restored OUTSIDE track bounds at2x capture. Computed outer clip none/overflow visible; body999px/hidden,141.21875x3px geometry unchanged. Screenshot/reduced-motion/actual-data loader removal passed; all fetch/media/style probes restored, no record writes. Source LOCAL pending visual approval; docs-only checkpoint. Supersedes horizontal halo clipping in prior previews.

### Rounded entry/exit loading-line caps preview

HIRO reported insufficiently rounded ends. Cause: the body already had999px round clipping, but the outer horizontal glow paint clip cut the segment square as it entered/exited the track. Added only a full-size overflow:hidden/inherited-radius register-loading-body capsule around the segment; the glow remains a sibling outside this capsule. Track/emitter3px,141.21875px width,1s motion and stronger5/12/22px glow unchanged. Backup/build/restart passed. Actual Factory loading browser freeze200ms(left entry)/600ms(right exit), glow temporarily isolated: rounded vs previous clipping differed30 pixels at EACH cap at8x capture. Geometry/radius/overflow checked; actual screenshot and reduced-motion passed; real data removed loader and fetch/style/media probes restored. Applies to all4 shared callers. No data changes; source LOCAL pending visual approval, docs-only checkpoint.

### Stronger shared loading-tip glow preview

HIRO requested a more visible glow, not merely wider diffusion. RegisterLoading only: brighter accent80%/white20% core, dense currentColor5px/2px and12px/4px shadows plus22px/5px75%accent outer halo, vertical paint allowance30px. Preserved3px emitter/bar,141px caption-width track,1s cadence/path and all4 callers. Backup/build/restart passed. Same actual Factory loading DOM/frame300ms: visible glow pixels628->2722 and summed color difference54331->223593 against shadow-off at2x; actual-size screenshot reads as a clear leading-point light. Reduced motion hides glow; real data removed loader and browser fetch/style/media probes restored. No data changes. Supersedes softer16px preview below; source still LOCAL pending visual approval, docs-only checkpoint.

### Larger shared loading-tip glow preview

HIRO requested a larger glow radius on the loading line's leading tip. RegisterLoading.vue only: inner blur4->6px, outer blur9->16px/spread2->3px; vertical clip bleed10->20px avoids cutting off the enlarged halo. Shared by PC Ledger, Factory PC, CCTV Access and Handover. Accent, 3px line/core, caption-relative width, 1s timing, motion path and layout unchanged. Backup first/build passed. Real Factory API-loading browser state frozen at300ms: previous vs enlarged glow footprint842->1764 pixels and36->50px high at2x capture; caption track141.21875px unchanged, computed6px/16px shadows and20px clip confirmed. Actual screenshot checked; reduced motion hides glow, real data removes loader; browser-only fetch delay/style/media probes restored. No data changes. Source remains LOCAL pending visual approval; docs-only checkpoint.

### Approved register performance and loading-bar rollout

HIRO approved GitHub publication of the PC Ledger performance/loading work and its rollout to Factory PC, CCTV Access and Handover. This supersedes the LOCAL/pending status of the register performance and loader previews below. Shared RegisterLoading preserves the approved 3px accent line, rounded caps, leading-tip glow, 1s motion, accessible status and reduced-motion/print fallback. Factory PC reuses PC Ledger's shallow snapshots, cached search/sort, native row actions, batched column/row FLIP, memoization and viewport windowing (>80 results, 6-row overscan). CCTV/Handover cache text/date indexes and use useRegisterTable with measured variable-height rows, explicit 220ms WAAPI transitions and complete print rendering; wrapped text/signatures are not forced into fixed-height rows. Initial logbook loading starts onMounted so the loading state can render during real API requests. Full source models still drive filters/counts/exports/actions; no pagination or record truncation.

Verification: production build passed and all20 hostname/PDF/window-boundary tests passed. Browser-only 500-row fixtures on EACH target reached all500 IDs by scrolling; maximum mounted rows Factory21/CCTV20/Handover20. Actual varied heights included CCTV71/461px and Handover71/581px. Print mounted all500 and restored viewport rendering. Actual CCTV/Handover Excel files each contained all500 expected names. Live records10/13/5 respectively remained identical to pre-QA snapshots; Edit opened/cancelled without writes. Filters, Factory column motion, row entrance motion, reduced motion, 390px layout and signature sources/black print ink passed. Real API-loading probes on all4 routes confirmed the shared line/glow, caption-relative widths and actual violet accent through Appearance controls; browser-only delay/media overrides removed and green/dark preferences restored. No database/production/migration writes. Browser fixture/probe evidence and build/test logs are in Hermes scratch register-qa/register-rollout-*.

Publication scope only: four register pages, RegisterLoading.vue, useRegisterTable.ts, registerWindow.ts/tests, loader attribution and this summary. Unrelated BrandMenu sidebar intro and Data Import/WorkbookDropzone previews remain LOCAL and excluded.

### PC Ledger loader rounded caps and leading glow preview

Rounded both track/bar caps with999px radius and animated rounded inset clip (instead of scale-distorted cap), preserving original1s ease travel/shrink. Added separate3px front tip with two accent shadows; synchronized leading-edge positions from body translation+visible width (-20%->140%). Outer horizontal clip allows10px vertical glow bleed; no entire-bar glow/layout size changes. Reduced-motion/print hide tip and retain static rounded bar. Backup/build passed. Actual throttled loading state: frozen300ms tip/body front753.13043/753.13035px, rounded clip verified, glow-on/off crop1869changed pixels, screenshot visually checked. Network/media/probes restored and actual data removed loader. Only PC Ledger loader styling/markup changed; source local pending approval, docs-only checkpoint.

### PC Ledger accent line loader preview

Replaced only PC Ledger's spinner beside Loading the register... with a3px line ABOVE the unchanged caption. Adapted actual asgardOP/ancient-cow-78 source from Uiverse GitHub loaders archive:1s ease shrinking travelling segment; transform translate/scale instead of per-frame margin/width, no runtime network. Intrinsic inline-grid track matches caption width; currentColor/text-primary and15%primary track follow accent. Status accessible; static segment under reduced-motion/print. Source attribution added THIRD-PARTY-NOTICES. Backup first/build passed. Actual loading state tested with temporary2500ms browser latency: line/caption both141.21875px, above caption,3px height, segment matches green accent;92frames/82distinct transforms; reduced-motion none; throttling restored and loader removed when real records arrived. No API delay added to app or data/other-page changes. Source local pending approval; docs-only checkpoint.

### PC Ledger search/filter/column latency second-stage preview

User still reports search/filter/column delay while preserving animation. Full453-row DOM was still expensive: baseline same search578.5ms; column first frame407.2ms/only3 distinct sampled positions. Caching search index+sorted snapshot, row memoization, inherited pin-offset variable and shared fixed-layout column measurements helped but full-DOM paint still stalled. Added LOCAL viewport row windowing (>80 results, measured43px rows +6-row overscan), hidden spacers preserve19514px scroll extent; all453 records remain in search/filter/sort/export model. Logical row indices drive zebra/aria; FLIP excludes spacers; recycled scrolling rows don't fade, while page/filter/column animations remain. Print mounts all rows then restores windowing; scroll clamps when results shrink. Final DEV viewport mounted21 rows: search update58.7ms, column first frame41ms/22 distinct positions (same340ms animation). Full-scroll ID traversal matched all453 read-only API records, row height43/zebra correct/no recycled scroll animations; search399/1/79/0/all counts and mounted-index IDs matched oracle; sort/reverse/rapid query passed. Combined Notebook+QA Office zero-result case, first-column pin hide/show, recycled last-row Edit+Cancel, resize1366x768, reduced motion/print453 passed. REAL Excel downloaded and parsed: all453 rows/No/name/hostname matched API oracle, not just mounted viewport. Build+hostname/PDF tests passed, DEV restarted. No data writes/global/Factory changes. Backup first; source LOCAL pending approval, docs-only checkpoint. Evidence scratch pc-window-* and pc-interaction-oracle.json. Full cold production benchmark not claimed.

### PC Ledger page-entry render optimization preview

User explicitly retains animation/transitions but reports heavy page load. Warm SPA route-entry CPU profile on453 rows: first full table2411ms, dominant render long task1754ms; many Nuxt UButton/reactive getters and repeated date Intl formatting. Page-local optimization: rows shallowRef (all CRUD paths replace via load), reuse one Intl.DateTimeFormat, replace only per-row Edit/Delete UButton trees with equivalent native type=button elements retaining exact measured classes/24x24 geometry/colors, aria labels, data-slot icon hooks, PencilIcon/TrashBinIcon animation and original handlers. No pagination, row/data count, shared/global styles or motion reduction. Repeated warm route entry: first table1046ms, main render task398ms (API timing variable; separate sample records fetch1121ms, not claimed solved). Runtime: filters0/1/many/reset match453-row ID oracle; table entrance22 opacity states; Edit/Delete real hover3 animations each, keyboard Enter opens correct dialogs, Cancel without writes; dimensions/colors unchanged. Build+hostname/PDF commands passed, DEV restarted. Backup first, source local pending approval; docs-only checkpoint. Evidence scratch pc-load-before/after/profile/checks files; not a cold-start benchmark.

### PC Ledger filter performance preview

Investigated user-reported filter delay after dummy seeding. Live DEV browser currently showed453 records (not a new seed verification); did not write/delete records. Profile of All->DUMMY dominated by Vue runtime-dom getStyleProperties, ~8.5s blocking CSS TransitionGroup leave/style detection; removing54 rows arrived sequentially. Page-local fix: :css=false with explicit WAAPI entrance preserving220ms fade/340ms rise/easing, synchronous removal, cancellation cleanup/reduced-motion/print; removed superseded row-enter CSS. Batched FLIP offset reads before transform writes and reused cached displacement. Identical search now final399 rows in377ms instead of~7.9s; some subsecond main-thread work remains. Search0/1/many/reset results matched captured ID oracle; explicit entrance varied over frames/cleaned up; reduced motion zero row animations. Native Notebook filter166 matching rows and All reset453 passed. Build+hostname/PDF test commands passed and DEV restarted. Backup first, no global/Factory changes. Source local pending approval; docs-only checkpoint. CPU/profile and result logs in Hermes scratch pc-filter-*.

### DEV PC Ledger 400 dummy records seeded

User explicitly requested 400 dummy PC Ledger records. Added via localhost:5099 API to pc_ledger entity10, configured InternalApp_Dev at192.168.4.3; no production/migration changes. Baseline54 ->454; created IDs1863..2262, batch535720. Clearly synthetic DUMMY Staff0001..0400, DMY hostnames/GIDs/serials and infra.test emails; Desktop160/Notebook160/Tablet80. Read every API page back and verified all54 original records byte-equivalent as JSON objects, all400 inserted values (date-only requests canonically returned as midnight timestamps). Backup/metadata/planned values/exact-ID manifest/verification: C:/Users/HIRO/AppData/Local/INFRA-CAP/backups/pc-dummy-400-20261023-201615. First verifier flagged only date serialization, independent readback verified calendar dates; no duplicate write retry. No app source modifications for seeding. Existing UI previews remain outside docs-only commit.

### Sidebar brand matches login text animation preview

BrandMenu opts into the existing AnimatedBrandText intro loop; no duplicate animation or login source edits. Inline color inheritance preserves original black/light and white/dark sidebar semantics rather than login-specific white. Existing fixed-slot scramble -> red contour -> quiet interval repeats; brand icon/subtitle unchanged. Backup first. Foreground browser 830 frames: 21 scramble states, no red during scramble, visible red afterward, fixed wordmark geometry. Collapse/expand and reduced-motion static fallback passed. Source local pending approval; docs-only checkpoint.

### Data Import upload motion speed adjustment

Upload arrow/tray loop shortened from 3.6s to 2.8s only; easing, geometry, border and import behavior unchanged. Backup first; live browser confirms both parts computed 2.8s on PC/GID tabs. Source local pending approval; docs-only checkpoint. Supersedes duration below.

### Data Import dropzone icon motion and border refinement

WorkbookDropzone only: new upload glyph split into stationary tray plus 3px rising arrow, 3.6s loop with quiet interval and synchronized tray opacity. Busy, reduced-motion and print stop animation. Dashed border now 2px with 50% primary/accented mix at rest, full primary while dragging; footprint min height retained. Backup first, build passed; both PC/GID tabs each sampled 242 frames with moving arrow/tray and fixed zone, actual 2px dashed paint checked, reduced-motion zero animations. Import logic unchanged; source local pending approval, docs-only checkpoint.

### Data Import drag-and-drop preview

Both PC Ledger and GID List import tabs now use shared WorkbookDropzone: dashed accent-on-drag surface below the existing card header, upload glyph/instructions/selected filename and existing Choose Excel file action, horizontal desktop/stacked mobile. Single .xlsx/.xlsm validation, reject empty files/multiple files/folders, reserved error line, nested drag depth, disabled during parsing/import. Picker and drop feed the SAME existing parsers through File arguments; preview then explicit Import still required; no backend or mapping changes. Backup first, build passed. Browser-created ExcelJS QA fixture workbooks verified for BOTH tabs via DataTransfer drop and actual CDP file-input selection, preview contents, multi-file rejection preserving prior preview and Clear file. Invalid extension rejected; 390px dropzone within viewport. QA only parsed files, did not click Import or write records. Source remains local pending approval; docs-only checkpoint. User switched focus away from unfinished fixed-position/looping login wordmark: partial local loop edit remains unverified and is NOT part of this feature publication.

### Animasi tombol Edit (pensil "menulis" saat hover)

HIRO: "animasikan tombol edit". KHUSUS: ini bukan soal tombolnya bergerak (UDA/Nuxt UI sudah
memberi efek hover), tapi ICONS-nya yang harus beranimasi - paralel dengan trash bin.
KOMPONEN BARU `web/app/components/PencilIcon.vue`: geometry lucide:pencil dipecah jadi 2 grup
- body: path vendor M21.174 6.812a1 1 0 0 0-3.986-3.987L3.842 16.174a2 2 0 0 0-.5.83l-1.321
  4.352a.5.5 0 0 0 .623.622l4.353-1.32a2 2 0 0 0 .83-.497z, plus M15 5l4 4 (ferrule)
- stroke: garis pendek "M2.3 22H10.2" - satu-satunya stroke yang BUKAN bagian icon vendor,
  dan justru itu yang membuat gerakan terbaca sebagai "menulis" bukan "icon miring".
CARA KERJA: body berotasi pada UJUNG pensilnya (transform-origin 2.3px 21.4px = sudut ujung
path vendor), jadi ujungnya tetap planted di kertas sementara badannya berayun ke posisi menulis
- persis seperti tangan memutar pensil. Garis tergambar dengan stroke-dashoffset 8 -> 0.
CSS (main.css, kelas opt-in .pencil-hover): body rotate(-32deg) 260ms
cubic-bezier(.34,1.4,.5,1); stroke dashoffset 8->0 320ms cubic-bezier(.4,0,.3,1) delay 90ms.
Hover hanya di @media (hover: hover) and (pointer: fine). Focus-visible hanya rotate(-20deg)
TANPA menggambar garis - focus ring tidak boleh terlihat seperti ada tulisan baru.
PASANG DI 5 HALAMAN: pcledger, factorypc, logbook/cctvacc, logbook/handover, users.
Semua pakai slot #leading (UButton tidak bisa menerima icon custom dari luar), class
pencil-hover. issuedform tidak punya tombol edit jadi tidak diubah.
UKURAN (browser, hover CDP asli): rest dash 8px -> hover dash 0px, rot 0 -> -32deg.
Sampling: t0 rot -33.5 dash 6.57, t50 rot -32.4 dash 3.85, t100 dash 1.71, t150 dash 0.385,
t200 dash 0.040, t250 dash 0 (selesai). Jumlah tombol: PC Ledger 28, Factory PC 10, CCTV 13,
Handover 5, Users 3. Semua identik (rest dash 8px, hover rot -32 dash 0).
Cek clipping: svg overflow visible, tombol overflow visible; saat hover body box
1186.5..1204.9 x 294.3..312.7 (keluar dari kotak svg 1192..1208 - tidak terpotong),
stroke tergambar 1193.5..1198.8. Screenshot pencil-rest.png & pencil-hover.png.
Build lulus.

### Perbaikan v4: jatuhnya 2x lebih lambat (HIRO: "perlambat jatuhnya sedikit")

main.css: animation trash-content-in 460ms -> 700ms, shorthand jadi `linear` dan SETIAP SEGMENT
keyframe punya timing function sendiri (0% ease-out untuk lift, 22% cubic-bezier(.55,0,.8,.55)
untuk fall). Keyframe naik 14%->30% jadi 10%->22%, jadi lift cuma ~150ms sementara fall
memakai sisa ~546ms dengan easing yang makin cepat ke bawah (efek gravitasi).
Kenapa per-segment: easing tunggal di shorthand ikutHt Alaskan lift, dan HIRO minta jatuhnya
yang pelan - lift harus tetap cepat.
UKURAN (browser, timeline dari trigger hover): muncul di celah +383ms op .477, +460ms op .999
(penuh di celah), jatuh mulai +502ms (ty -4.89) -> +820ms ty -0.57 -> +980ms ty +4.73 ->
+1020ms ty +5.00 op .450 (dasar tong) dan diam. Total jatuh ~520ms (sebelumnya ~270ms).
Keyframe utuh di CSS browser: 0% translate3d(0px,0px,0px) op 1 ease-out, 10% translate3d(0px,-5px,0px)
op 0, 22% translate3d(0px,-5px,0px) op 1 cubic-bezier(.55,0,.8,.55), 100% translate3d(0px,5px,0px) op .45.
Build lulus.

### Perbaikan v3: 2 garis masuk LEWAT CELAH tutup yang terbuka

HIRO (koreksi): "bukan bro garisnya masuk dari celah terbuka ke dalam tong sampahnya". Jadi
HIRO mau GARISNYA TERLIHAT MELEWATI CELAHTUTUP, bukan cuma meluncur di dalam tong. Versi v2
cuma menggeser garis yang sudah melayang di tengah tong ke bawah, jadi yang terbaca "memudar",
bukan "masuk lewat celah".
SOLUSI: badan tong adalah path TERBUKA (tidak ada tepi atas), jadi rim di y=6 ITU ADALAH celahnya.
Perjalanan garis (main.css, keyframes trash-content-in, 460ms + delay 90ms):
0% ty 0 op 1 -> 14% ty -5 op 0 (garis naik ke rim y=6 dan menghilang agar lompatan tidak
terlihat) -> 30% ty -5 op 1 (muncul DI CELAH) -> 100% ty +5 op .45 (jatuh 10 unit ke dasar
tong, y=16..22).
TRAP PENTING (ini yang bikin versi pertama tidak bergerak sama sekali): Tailwind v4 / Lightning
CSS MEMBUANG `transform` dari dalam keyframe kalau isinya cuma `translate`. Keyframe hasil build
hanya berisi `opacity`, transform hilang. tested: `translate(0,-5)` DAN `translate3d(0,-5px,0)`
keduanya dibuang. Yang LOLOS hanya `transform: translate(0px, 0px)` di keyframe 0% (nilai
default yang gaired). Karena itu transform harus ditulis sebagai `transform: translate3d(0, -5px, 0)`
DALAM keyframe, tapi pada keyframe 14%/30%/100% Tailwind tetap membuangnya kalau nilainya cuma
translate. SOLUSI FINAL: tulis keyframe manual (bukan @theme) - TIDAK, hasil test terakhir
menunjukkan `translate3d` dengan px LANGSUNG di keyframe manual UTUH di stylesheet browser
(`@keyframes trash-content-in { 0% { transform: translate3d(0px, 0px, 0px); opacity: 1; } 14%
{ transform: translate3d(0px, -5px, 0px); opacity: 0; } 30% { transform: translate3d(0px, -5px,
0px); opacity: 1; } 100% { transform: translate3d(0px, 5px, 0px); opacity: 0.45; } }`).
Jadi aturan main.css: di dalam keyframe WAJIB pakai `translate3d()` (bukan `translate()` /
`translateY()`), dan nilai HARUS dalam px.
UKURAN (browser, timeline dari trigger hover, getBoundingClientRect):
+217ms ty 0.00 isi 305.33-309.33 op 1.000 | +285ms ty -4.44 isi 302.38-306.38 op 0.113
(DI CELAH, celah = lidBot 302.00) | +353ms ty -5.00 isi 302.00-306.00 op 0.838 (muncul di
celah) | +420ms mulai turun | +556ms ty +2.31 isi 306.88-310.88 | +725ms ty +5.00 isi
308.67-312.67 op 0.450 (DASAR TONG, bodyBot 312.67) dan seterusnya diam.
Tutup terangkat: lidTop 294.92 -> 294.75 (sudah terangkat sebelum garis mulai jatuh).
Animasi tercatat: getAnimations() -> trash-content-in, playState running, delay 90ms.
Juga: @media prefers-reduced-motion sekarang mematikan animation juga (bukan cuma transition).
Build lulus.

### Perbaikan: 2 garis benar-benar MASUK ke dalam tong saat tutup terbuka

HIRO: "ketika tingginya terbuka 2 garis masuk kedalam". Jadi HIRO melihat 2 garis itu CUMA memudar
(tidak terlihat masuk), padahal maksudnya garis itu turun ke dalam tong.
MASALAHNYA: versi pertama hanya translateY 2.6px + opacity .18 -translation sekecil itu tidak
cukup untuk terbaca sebagai "masuk", dan opacity .18 bikin garis nyaris hilang.
PERBAIKAN (main.css): translateY 2.6px -> 4.6px, opacity .18 -> .45 (garis tetap terlihat
diatas dasar tong), tutup rotate -19deg -> -21deg, transisi tutup 200ms, transisi isi 300ms
dengan DELAY 110ms supaya jatuhnya menyusul tutup yang terangkat (bukan jalan bersamaan).
UKURAN (browser, getBoundingClientRect, rest vs hover): garis isi turun 3.07px di layar
(4.6 unit viewBox), jarak isi bawah ke dasar tong -3.34px -> -0.27px (berada pas di lantai
tong), tutup terangkat lidTop 307.33 -> 302.75 dan lidBottom 310 -> 309.54, isi tetap di bawah
tutup dan di dalam badan tong. Opacity isi 1 -> .45.
Transisi di-sample: t~80ms y 1.16px op .755, t~160 y 3.71 op .580, t~250 y 4.53 op .469,
t~400 y 4.60 op .45 (selesai). Build lulus.

### Icon tong sampah: tutup membuka + isi masuk saat hover

HIRO: "pada icon tong sampah jika user hover ke icon, ada animasi seperti tutup tong sampah terbuka
dan sampah dimasukkan kedalam".
KOMPONEN BARU `web/app/components/TrashBinIcon.vue` - geometry lucide:trash-2 (alias dari
lucide:trash) dipecah jadi 3 grup supaya tiap bagian bisa bergerak sendiri, dan TIDAK ada stroke
tambahan (pelajaran dari garis vertikal di CctvIcon):
- body: M19 6v14a2 2 0 0 1-2 2H7a2 2 0 0 1-2-2V6
- content: M10 11v6 dan M14 11v6
- lid: M3 6h18 dan handle M8 6V4a2 2 0 0 1 2-2h4a2 2 0 0 1 2 2v2
CSS (main.css, kelas opt-in `.trash-bin-hover`): lid hinge di transform-origin 3px 6px (viewBox
ikon) -> rotate(-19deg) translate(-.4px,-.9px) dengan transition 220ms cubic-bezier(.34,1.56,.64,1);
content -> translateY(2.6px) + opacity .18 dengan transition 260ms cubic-bezier(.5,0,.75,0).
Hover HANYA di `@media (hover: hover) and (pointer: fine)` supaya perangkat sentuh tidak
memainkannya. Focus-visible hanya lifting tutup (rotate -14deg), TANPA menjatuhkan isi - isi
adalah bagian yang hilang, dan focus ring tidak boleh terlihat seperti barang sedang diambil.
PASANG DI 6 HALAMAN (2 tempat masing-masing: tombol delete di baris tabel + tombol delete di
footer modal): pcledger, factorypc, logbook/cctvacc, logbook/handover, users, issuedform.
UButton tidak bisa menerima slot leading Icon dari luar, jadi `icon="i-lucide-trash-2"` diganti
dengan `<template #leading><TrashBinIcon class="size-4" data-slot="leadingIcon" /></template>`.
Icon `i-lucide-trash-2` yang tersisa hanya di toast dan badge dekoratif header modal (bukan hover).
UKURAN (browser, hover sungguhan via CDP Input.dispatchMouseEvent): semua 6 halaman identik -
rest lid=none opacity=1, hover lid=matrix(0.945519,-0.325568,...) op=0.18 content
translateY 2.6px. PC Ledger 1 tombol, Factory PC 1, CCTV 13, Handover 5, Users 2, Issued Form 3.
Transisi di-sample: t0 op .68 content 0.017px, t60 op .43 content 0.19px, t120 op .25
content 0.90px, t200 op .18 content 2.6px, t300 sama (selesai). Reduced motion: transition 0s,
transform none. Tombol "Delete record" di footer modal juga terverifikasi hover: true.
Build lulus.

### Ikon title Handover Log Book (clipboard) dengan style PC Ledger

HIRO: "page handover juga buat icon nya" - mengikuti permintaan yang sama untuk CCTV Access.
YANG DIPAKAI: icon sidebar Handover = lucide:clipboard-list. Geometry diambil PERSIS dari
@iconify-json/lucide dan dipecah jadi bagian-bagian supaya tiap bagian bisa punya geraknya
sendiri: rect clip (x8 y2 w8 h4 rx1), path board (M16 4h2a2 2 0 0 1 2 2v14a2 2 0 0 1-2 2H6a2 2 0 0
1-2-2V6a2 2 0 0 1 2-2h2), dua baris list (M12 11h4, M12 16h4), dua titik bullet (M8 11h.01,
M8 16h.01). TIDAK ada stroke tambahan - pelajaran dari bug garis vertikal di CctvIcon.
KOMPONEN BARU `web/app/components/HandoverIcon.vue`, 4 animasi (6.4s, timing sama PC Ledger):
trace board travels, trace head + drop-shadow (delay .35s), clip echo (padanan lens echo CCTV),
scan line turun di board (translateY 0->8.4px, opacity .85), dua baris list terisi satu per satu
(padanan vent load PC, delay .22s untuk baris kedua).
CATATAN PENTING - CLIP ECHO HARUS DI-SCALE: rect clip echo identik dengan rect clip outline, jadi
fade opacity saja tidak terlihat - hanya menebalkan garis yang sudah ada. Diperbaiki dengan
scale 1 -> 1.06 -> 1.12 sambil translateY 0 -> -2.6px. Terukur: t=3100 opacity .79 scale 1.059,
t=3300 opacity .48 scale 1.088, t=3500 opacity .14 scale 1.110. Tanpa scale, opacity-nya 0.79
terbaca sebagai 0.
CHROME + SUBTITLE: plate 48x48 rounded-xl bg-primary/10 text-primary ring-primary/20 dibungkus
RecordAddIcon size md, plus subtitle "IT parts handover to users" (subtitle inilah yang
menengahkan judul terhadap plate, seperti PC Ledger dan CCTV).
UKURAN (browser, 3 halaman dibandingkan langsung): plate 48x48, bg oklab(...)/0.1, color
rgb(0,220,130), radius 12px, titleFont 18px 700, titleTopVsPlateTop 2px, gapIconToTitle 12px,
haloAnim aktif - SEMUA SAMA di PC Ledger, CCTV Access dan Handover. Animasi: trace opacity
0.026->1, dashoffset -18->98.5, scan 8 transform berbeda opacity 0->0.85, row opacity 0->1, halo
0.082->0.393. Reduced motion: 0 animasi, motion display none, outline opacity 1. Light mode:
bg oklab(...)/0.1, color rgb(0,193,106). Build lulus.
CATATAN OPERASIONAL: dev server perlu RESTART (restart-dev.ps1) untuk auto-import komponen baru;
token login untuk harness diambil dari POST /api/auth/login (admin + Seed.AdminPassword) lalu
disimpan ke localStorage 'infra-cap.token'.

### Garis vertikal di body icon CCTV dihapus

HIRO: "ada garis vertikal di body icon cctv nya, tolong hilangkan garis tsb".
PENYEBABNYA SAYA: waktu membuat CctvIcon.vue saya menambahkan `<path d="M5 6v12" />` sebagai
"garis bodi" - itu TAMBAHAN SENDIRI, bukan bagian dari lucide:video aslinya. Icon sidebar
lucide:video hanya punya 2 outline: rect body (x2 y6 w14 h12 rx2) + wedge lens
(m16 13 5.223 3.482...). Jadi garis itu memang tidak ada di sumber.
PERBAIKAN: path `M5 6v12` dihapus dari `.cctv-outline`. Verified in browser: outlineCount 2
(rect + wedge path), hasVerticalBodyLine false, total elemen SVG 9 -> 8. Layer motion tidak
berubah, jadi semua animasi tetap jalan. Build lulus.

### Ikon title CCTV Access (kamera) dengan style PC Ledger

HIRO: "sekarang pada page cctv access buat icon (seperti icon sidebar cctvacc) di samping kiri judul
cctv access request log. style dan animasi samakan seperti halaman pc ledger".
YANG DIPAKAI: icon sidebar CCTV Access = lucide:video (bukan lucide:cctv) - geometry-nya diambil
persis dari @iconify-json/lucide, jadi siluetnya identik dengan yang di sidebar.
KOMPONEN BARU `web/app/components/CctvIcon.vue` - viewBox 0 0 24 24, follow currentColor, 3
elemen outline (body rect + lens wedge + garis bodi) opacity .72, lalu layer motion dengan 4
animasi yang meniru PcLedgerIcon: garis outline travels (6.4s cubic-bezier .4,0,.2,1, dasharray
18 82, stroke-width 1.5), trace head (dasharray 3 97, width 1.9, drop-shadow, delay .35s), scan
line turun di badan (6.4s cubic-bezier .45,0,.25,1, translateY 0->7.4px, opacity .85), lens dot
echo (scale .6->1.65, opacity .7), plus beam wedge (dasharray 100).
CHROME: plate 48x48 rounded-xl bg-primary/10 text-primary ring-1 ring-inset ring-primary/20,
dibungkus RecordAddIcon size="md" (halo pc-add-halo + sway) - komponen yang sama dengan PC Ledger.
SUBTITLE: PC Ledger punya `<p class="text-xs text-muted">` di bawah judul, dan itu yang
menengahkan judul terhadap plate. CCTV Access tidak punya subtitle, jadi judulnya duduk 10px dari
atas plate (PC Ledger 2px). Subtitle "CCTV footage access request & approval" ditambahkan agar
selaras - judul rata 2px di kedua halaman.
UKURAN (browser, kedua halaman dibandingkan langsung): plate 48x48, bg oklab(...)/0.1, color
rgb(0,220,130), radius 12px, haloBorder oklab(...)/0.45, haloAnim pc-add-halo, titleFont 18px 700,
gapIconToTitle 12px, titleTopVsPlateTop 2px - SEMUA SAMA. Animasi CCTV: trace opacity 0->1,
dashoffset -18->54.7, scan 8 transform berbeda, scan opacity 0->0.85, lens opacity 0->0.679, halo
opacity 0.08->0.4. Reduced motion: 0 animasi, motion display none, outline opacity 1. Light mode:
bg oklab(...)/0.1, color rgb(0,193,106), glyph tetap ada. Glyph benar-benar SVG (9 elemen, 6
dengan geometry, 3 outline path) - bukan span kosong. Build lulus, 13 route terprerender.
CATATAN: dev server perlu RESTART (restart-dev.ps1) supaya auto-import CctvIcon terdaftar.
Untuk login ulang di browser harness: token dari POST http://localhost:5099/api/auth/login
(admin + Seed.AdminPassword dari api/appsettings.json) disimpan ke localStorage 'infra-cap.token'.

### Jarak visual artwork vs teks (v6) - ini yang sebenarnya dimaksud HIRO

HIRO: "bro maksud saya mau ada jarak antar bawah container brand icon dengan teks infra-btcap,
juga ada jarak di atas". Jadi yang dimaksud JARAK VISUAL antara artwork circuit dan teks, dan
antara artwork dan tepi card - BUKAN jarak box badge ke wordmark.
KESALAHAN SAYA DI EMPAT PUTARAN SEBELUMNYA: semua padding dihitung dari BADGE (44px), padahal
yang terlihat dan dibaca mata adalah ARTWORK circuit. Dan artwork itu menjulur 36px dari badge
di semua sisi (halo 112px -> outer artwork 57.1px dari pusat, badge edge 22px). Akibatnya:
halo cuma berjarak 2px dari tepi card dan 18px MENYERANG ke area wordmark - persis yang HIRO
keluhkan, dan itu tidak terlihat dari pengukuran box badge.
PERBAIKAN: padding dihitung dari ARTWORK. Overhang artwork 36px + gap visual 16px = 52px:
- `.login-header` padding atas 36 -> 51px
- `.logo-wrap` margin-bottom 18 -> 49px
- halo tetap 112px (dipakai untuk mengukur overhang 36px)
UKURAN (browser, /login, 10 frame animasi di-scan, piksel hijau dihitung dari artwork):
jarak visual ATAS 17.0px, BAWAH 16.0px (selisih 1px), artwork tidak overlap teks.
Jarak badge ke wordmark 49px.
PELAJARAN PENTANG - CARD DI-CENTER VERTIKAL: satu pixel tambahan padding atas menggerakkan
tepi card ke atas 1px DAN artwork ke bawah 1px, jadi gap atas tumbuh 2px per pixel padding.
Akibatnya angka padding atas dan margin bawah TIDAK simetris meski jaraknya simetris
(51px vs 49px untuk gap 17/16). Kalau cuma menaikkan padding atas, card ikut naik.
Cek layar: card 459px, muat penuh di 1920x1080, 1366x768, 1280x720. Animasi hidup
(stroke-width 0.516->2.399px), reduced motion 0 animasi garis solid 1.4px. Build lulus.
CARA MENGUKUR JARAK VISUAL (penting untuk iterasi berikutnya): screenshot 1x area halo, lalu
hitung baris pertama/terakhir yang punya piksel hijau (G > R+18 dan G > B+18 dan G > 40) -
batas itu adalah artwork NYATA, bukan kotak SVG. Bandingkan dengan cardRoot.top dan
brand-wordmark-svg.getBoundingClientRect().top.

### Jarak atas/bawah brand icon: tambah lagi (v5)

HIRO: "tambah dikit lagi ruang atas bawah". Pola yang sama seperti v4: header padding
(32px 0 14px) + halo 104px (overhang 30px) + logo-wrap margin-bottom 14px menjadi header
36px 0 18px, halo 112px (overhang 34px), logo-wrap margin-bottom 18px.
ANGKA: ruang atas (card-root ke badge) 32 -> 36px, jarak badge ke wordmark 14 -> 18px, tinggi
card 401 -> 413px, header 156 -> 168px, clippedTop tetap -2 (halo 2px di dalam card).
Artwork: band 31.3 -> 57.1px (lebar 25.7px, sebelumnya 21.5px), 0 terclip di batas card,
0 piksel di dalam badge. Animasi hidup: stroke-width 0.009->2.387px, dashoffset 30.3->165.7,
dot opacity 0.21->0.76. Reduced motion: 0 animasi, garis solid 1.4px. Build lulus.
CEK LAYAR: card muat penuh di 1920x1080, 1600x900, 1366x768, 1280x720 (cardH 413px, top>0,
bottom<viewport di semua). Polanya sudah dipakai 3x berturut-turut, jadi kalau HIRO minta lagi
pola yang sama (+4px atas/bawah, halo +8px, header 2px di atas overhang) langsung dipakai lagi.

### Jarak atas/bawah brand icon: tambah lagi (v4, longgar)

HIRO: "tambah dikit lagi jarak atas bawah". Satu putaran lagi dari yang sama - padding header
(28px 0 10px) + halo 96px (overhang 26px) + logo-wrap margin-bottom 10px
menjadi: header 32px 0 14px, halo 104px (overhang 30px), logo-wrap margin-bottom 14px.
ANGKA: ruang atas (card-root ke badge) 28 -> 32px, jarak badge ke wordmark 10 -> 14px, tinggi card
389 -> 401px, header 144 -> 156px, clippedTop tetap -2 (halo 2px di dalam card, aman).
Artwork: band 31.4 -> 53.0px (lebar 21.5px, sebelumnya 17.6px), 0 terclip di batas card,
0 piksel di dalam badge, 783 piksel pada frame animasi tertentu (berbeda-beda karena garis
berjalan). Animasi hidup: stroke-width 0.06->2.33px, dot opacity 0.10->0.721. Reduced motion:
0 animasi, garis solid 1.4px. Build lulus.
POLA YANG KONSISTEN: setiap putaran += 4px ruang atas dan bawah, halo naik 8px (overhang +4px),
dan header selalu 2px LEBIH dari overhang - 2px itulah yang mencegah halo ter-crop oleh card
(overflow-hidden). Kalau padding header kurang dari overhang, artwork atas terpotong.

### Jarak atas/bawah brand icon: tambah lagi (longgar)

HIRO: "jarak atas dan bawahnya tambah sedikit, terlalu rapat".
MASALAH SEBELUMNYA: overhang halo (22px) = PERSIS padding header, jadi ruang yang dibutuhkan
circuit dan ruang yang dimiliki header sama persis - hasilnya badge menempel ke wordmark
(gap 0px) dan tidak ada "napas" di sekitar ikon. Padding bawah juga cuma 6px.
PERBAIKAN: halo 88 -> 96px (overhang 26px), header `.login-header` padding 22px 0 6px ->
28px 0 10px, dan `.logo-wrap` dapat margin-bottom 10px. Jadi: ruang atas 28px (2px lebih dari
overhang - sisa 2px itulah yang mencegah halo ter-crop), ruang bawah 10px (sebelumnya 0).
UKURAN (browser, /login): card-root ke badge 22 -> 28px, badge ke wordmark 0 -> 10px, tinggi
card 369 -> 389px, header 124 -> 144px, clippedTop -2 (halo 2px di DALAM card, aman).
Artwork: 2353 piksel (2x, sebelumnya 325 dengan halo 88px - naik 7x), 0 terclip di batas card,
0 piksel di dalam badge, band artwork 31.3 -> 48.9px (lebar 17.6px, sebelumnya 14.9px).
Animasi tetap hidup: stroke-width 0.082->2.34px, dot opacity 0.10->0.68. Reduced motion:
0 animasi, garis solid 1.4px. Build lulus.
CATATAN: card punya overflow-hidden, jadi jarak atas tidak bisa ditambah tanpa memperbesar
halo - dua-duanya harus naik bersamaan. Semua kombinasi diuji dulu di browser (5 variasi)
semuanya 0 artwork terclip.

### Perbaikan AI circuit "hilang" setelah jaraknya dirampingkan

HIRO: "terlalu mepet bro, ai circuit jadi hilang. tolong perbaiki jaraknya biar proporsional".
AKARNYA: sebelumnya viewBox SVG tetap "70 70 160 160" padahal artwork aslinya hanya menempati
x/y 80.34..219.66 (getBBox) - ada ~10 unit kosong di tiap sisi. Jadi artwork cuma memakai 78%
kotak. Ketika kotaknya diperkecil ke 72px untuk memangkas ruang kosong, artwork ikut mengecil
(SVG selalu meet viewBox), sementara mask 26,5px tetap absolut - hasilnya pita artwork yang
terlihat hanya 3px, praktis hilang.
PERBAIKAN: (1) viewBox dipotong ke "96 96 108 108" sesuai extent artwork, jadi gambar mengisi
kotak. (2) kotak halo dikembalikan ke 88px (overhang 22px per sisi ke badge 44px) dan header
`.login-header` padding jadi 22px 0 6px. Angka 22px = overhang halo, jadi ruang header tetap
PERSIS ruang yang dipakai halo.
UKURAN (browser, /login, 2x screenshot pixel): pita artwork yang terlihat 29.8 -> 44.7px dari
pusat, LEBAR PITA 14.9px (sebelumnya 3px) -这就是 yang hilang itu. 0 piksel artwork di dalam
badge (mask 26.5px tetap bekerja). Spasi card-root ke badge 22px, badge ke wordmark 0px,
tinggi card 369px, header 124px, clippedTop 0 (halo pas di batas card, tidak terpotong).
Animasi tetap hidup: stroke-width 0.005->2.387px, dashoffset 30.3->165.8, dot opacity
0.21->0.75. Reduced motion: 0 animasi, garis solid 1.4px. Build lulus.
JEJAK: Dont-yl-1920x1080.png tidak dipakai. Brightness stroke tetap (px per unit hampir sama:
108 unit di 88px = 0.815 vs 160 unit di 132px = 0.825).

### Catatan versi: entri "Jarak atas/bawah brand icon" di bawah berlaku untuk kondisi SEBELUM
perbaikan ini (halo 72px) dan sudah usang - liat entri di atas untuk angka finalnya.

### Jarak atas/bawah brand icon di login (ramping)

HIRO: "kurangi jarak atas dan bawah <selector .logo-wrap di header card>".
ELEMEN YANG DI-SELECT itu `.logo-wrap` - wrapper 132px yang memegang badge 44px + halo AI circuit.
Penyebab ruang kosong: wrapper 132px mewarisi ukuran halo, jadi 44px udara kosong di atas dan
bawah badge. Padding `text-center py-2` (8px) dan `mb-3` (12px) menambah lagi.
PERBAIKAN: (1) `.logo-wrap` jadi 44x44 (seukuran badge), halo `.logo-circuit` jadi kotak 72px
yang diposisikan `left/top 50%` + `translate: -50% -50%` sehingga TIDAK lagi memesan ruang
vertikal - ia meluap keluar badge. (2) `mb-3` dihapus dari logo-wrap. (3) header div jadi
`.login-header` dengan `padding: 14px 0 4px` - 14px adalah overhang halo (72-44)/2, jadi ruang
yang dipakai header ini PERSIS ruang yang dibutuhkan halo, bukan tambahan. (4) padding vertikal
bawaan UCard header dihapus: `header: 'border-b border-[#1e2a44] px-6 py-0'` (sebelumnya
`border-b border-[#1e2a44]` + py-2 = 8px). Padding vendor itu menumpuk dengan padding header
sendiri dan membuat icon tampak melayang - itu penyebab utama ruang kosong yang tersisa.
UKURAN (browser, /login, A/B dalam satu sesi): header 200px -> 114px, tinggi card 477 -> 359px
(-118px), ruang card-root ke badge 68 -> 14px, jarak badge ke wordmark 44 -> 0px.
CLIPPING: card root punya overflow-hidden. Circuit atas tepat di batas card (clippedTop 0, bukan
negatif) setelah padding disetel, dan 0 piksel artwork yang terpotong (dicek lewat screenshot
pixel: 0 piksel hijau di area ter-clip). Artwork halo tetap ada: 3495 piksel hijau pada 3x.
JEJAK PERCOBAAN YANG GAGAL: memberi `padding-top: 28px` ke `.login-root` - tidak berguna,
yang memotong adalah CARD, bukan root. Dan halo 96px + padding header 26px justru menambah
ruang kosong (42px di atas badge) - overshoot, bukan perbaikan.
Build lulus. Semua elemen utuh: wordmark, badge, icon, 32 garis circuit, 20 dot, 2 ring, subtitle.

### Login page mengikuti accent user (token semantik)

HIRO: "sekarang sesuaikan dengan default color theme user". Semua warna accent hardcoded di halaman
login diganti token semantik, jadi ikut apa pun yang user pilih di UserMenu (cookie
`infra-cap.theme` -> appConfig -> `--ui-primary`).
AI CIRCUIT (AiCircuit.vue): `.ai-line-bg` stroke = color-mix(in oklab, var(--ui-primary) 22%,
transparent); `.ai-line` stroke = var(--ui-primary), drop-shadow = color-mix 85%;
`.ai-dot` fill = var(--ui-primary); keyframe ai-dash memakai var(--ui-primary) dan
var(--ui-color-primary-300) untuk puncak.
LOGIN (login.vue): `.logo` color/bg/border/pulse, `.logo-ring` border, `.orb-1`, `.sign-btn` glow,
focus ring input, dan tombol Sign In (`bg-primary hover:bg-primary/90`) - semua token. Sisa hex
accent di login.vue = 0.
JEJAK PENTING - CANVAS TIDAK BISA PAKAI var(): ctx.fillStyle MENERIMA literal warna saja.
`ctx.fillStyle = 'var(--ui-primary)'` diam-diam ditolak dan tetap '#000000';
`color-mix(in oklab, var(--ui-primary) 75%, transparent)` juga ditolak. Yang bekerja: literal
oklch/rgb. Solusinya probe `<span>` dengan `color: var(--ui-primary)`, dibaca lewat
getComputedStyle, lalu token itu dipakai sebagai literal; untuk alpha, format oklch diparse lalu
dikembalikan sebagai `oklch(L C H / alpha)`. Probe dihapus di cleanup. Token dibaca ULANG tiap
frame, jadi ganti tema langsung ter-follow tanpa reload.
UKURAN (browser, /login): cookie violet -> --ui-primary oklch(70.2% .183 293.541), line stroke
oklab(...), dot fill oklch(.702 .183 293.541), logo color sama, sign-btn bg sama. Ganti
--ui-primary manual ke merah -> line, dot, logo, ring semua ikut (bukti token-driven, bukan
hardcoded). Partikel: area kiri-atas 16 piksel ungu vs 0 hijau saat accent violet. Default green:
primary #00DC82, semua kembali hijau. Light mode: primary primary-400 #16C977, logo
rgb(0,193,106). Reduced motion: 0 animasi, garis solid 1.4px, token tetap dipakai.
KONTRAST: teks Sign In gelap (rgb(4,19,12)) di atas bg primary, rasio terukur 10.47 (green),
13.63 (violet), 16.35 (yellow) - selalu terbaca di semua accent. Build lulus.

### Perbaikan tabrakan AI circuit dengan brand icon (mask)

HIRO: "tabrakan bdengan icon bro, ada solusi?".
AKARNYA: artwork asli mer radiate DARI TENGAH, jadi semua garisnya menembus tepat di pusat -
persis tempat badge dan ikon login berada. Garis itu terlihat di dalam badge karena background
badge cuma rgba(0,220,130,0.1) (transparan).
SOLUSI: CSS mask pada `.ai-circuit` - radial-gradient yang transparan di tengah lalu opaque
setelah radius tertentu, jadi garis berhenti sebelum badge dan menjadi halo di belakangnya.
JEJAK PERCOBAAN YANG GAGAL (jangan diulang): (1) `<mask>` SVG dengan radialGradient -
berfungsi, tapi offset-nya dalam SATUAN viewBox (160 unit), sedangkan badge diukur dalam px
layar, jadi lubangnya tidak pas dan tidak bisa dikalibrasi ke ukuran badge. (2) CSS mask dengan
PERSENTASE (`transparent 0, transparent 16.6%, #000 24%`) - SALAH: pada radial-gradient,
persentase diukur terhadap jarak ke SUDUT TERJAUH, bukan ke lebar elemen, sehingga 16.6% =
~18px (bukan 16.6% dari 44px) dan lubangnya meleset. Yang benar adalah radius ABSOLUT:
`radial-gradient(circle 26.5px at 50% 50%, transparent 0 26.5px, #000 33.5px)`.
ANGKA: 26.5px = setengah diagonal badge (44px + radius sudut 12px), jadi lubangnya membersihkan
badge sampai ke sudut; transisi 7px supaya garis memudar masuk, bukan terpotong tajam.
UKURAN (browser, /login, radial 72 arah): titik hijau pertama di radius 30.7px SEBELUMNYA
18.3px (masih di dalam badge) - sekarang 30.7px, badge radius 22px, icon radius 16px, dan
0/19 titik masih di dalam badge. Animasi tetap hidup: stroke-width 0.0005->2.398px, dashoffset
32.8->166, dot opacity 0.18->0.73, semua animasi alive. Hijau di luar badge 0.46%.
Reduced motion: 0 animasi, garis solid 1.4px, dot .35, mask tetap aktif. Build lulus.
TUNGGU DI BROWSER: dev server perlu restart (restart-dev.ps1) agar perubahan .vue ter-pick-up.

### AI circuit di belakang brand icon login (Uiverse giant-newt-48)

HIRO meminta cek animasi background dari https://uiverse.io/dexter-st/giant-newt-48. Temuan: link itu
komponen BUTTON ("Ask AI Button" oleh dexter-st, MIT), bukan background. Animasi yang wanted ada di
dalam SVG-nya: 32 garis radial (line + path), 32 garis dengan dash bergerak, dan 20 dot berdenyut.
KESALAHAN PERTAMA (sudah dikoreksi): sempat dipasang sebagai background halaman, padahal HIRO
hanya minta bagian garis + dots. Background particle network dipulihkan dari backup
(login-ai-bg-20261021-191129) dan canvas/partikel/orb tetap utuh.
PERBAIKAN: `web/app/components/AiCircuit.vue` - komponen baru berisi SVG circuit (viewBox asli
"70 70 160 160", 32 garis statis + 32 garis beranimasi + 20 dot). Tombol, state hover/focus, dan
text swap dari sumber TIDAK dipakai. `login.vue` membungkus badge `.logo` dengan `.logo-wrap`
132x132 dan menaruh `<AiCircuit />` di `.logo-circuit` (position absolute, inset 0) SEBAGAI LAPISAN
BELAKANG - badge, ring, dan pulse tidak tersentuh.
WARNA dipetakan ke accent aplikasi: garis statis rgb(0 220 130 / .22) stroke 1.1, garis bergerak
#00dc82 dengan drop-shadow, dash 3s ease-out (dasharray 16 56, dashoffset 10->88->166,
stroke-width 0->2.4->0), dot opacity .08->.8 dalam 1.5s linear dengan delay odd .15s / 3n .3s.
Circuit sendiri punya fade 6s (.5 -> .95). Stroke width dinaikkan dari 0.5 (asli) ke 1.1-2.4 karena
artwork asli dirender 300px untuk viewBox 160 unit, sedangkan halo ini kecil.
UKURAN (browser, /login): 32 garis animasi + 32 statis + 20 dot aktif, stroke-width bergerak
0.01->2.4px, dashoffset 100->160px, dot opacity 0.16->0.80, currentTime Maju (4750ms). Hijau
terukur 1.41% area luar badge saat animasi mati vs 2.89% saat hidup. Badge di tengah
elementFromPoint = rect.rack (ikon login), jadi circuit benar-benar di belakang. Reduced motion:
0 animasi, stroke-width 1.4px solid, dot opacity .35. Build lulus, 13 route terprerender. Dev server
harus RESTART (restart-dev.ps1) supaya auto-import komponen baru ter-akui.
PARTIKEL BACKGROUND: canvas .bg-canvas 1264px, 3 orb, .bg-grid - semua tetap seperti semula.

### Login brand: bobot sesuai wordmark asli + scramble serentak

HIRO: "saat animasi pertama berjalan teks nya seperti menebal/bold, saya mau tetap sama dengan teks original nya.
lalu untuk scramble nya buat serentak semua teks".
AKARNYA "TEBAL": teks scramble adalah TEKS NATIVE Public Sans weight 700, sedangkan wordmark yang
aslinya adalah PATH SVG. Diukur lewat screenshot pixel: teks native 700 punya rasio tinta 0.1911,
wordmark SVG 0.1798 - 6% lebih tebal, dan stem p25 4 px vs 3 px, jadi memang terbaca lebih tebal.
PERBAIKAN: slot scramble dirender dengan `font-weight: 600` dan `measureText` memakai weight 600
(bukan 700 yang diwarisi dari label). Hasil ukur: rasio tinta scramble 0.1672 vs wordmark SVG
0.1677, dan profil stem identik (p10/p25/p75/max 3/3/5/12 untuk keduanya). Tidak ada lagi
font-weight 700 di teks acak.
SCRAMBLE SERENTAK: `chatter` (yang mengubah satu posisi setiap frame) diganti `scramblePool` + 20
langkah. Tiap posisi sekarang menunjukkan simbol acak dari pool secara BERSAMAAN, dan tiap huruf
punya langkah settle sendiri (`resolveAt` dihitung merata dari 0 sampai langkah-1), sehingga kata
sotpong lebih dulu dan huruf terakhir paling akhir. Teks final persis INFRA-BTCAP.
PERGESERAN SISA: width brand di-pin ke lebar slot yang sudah terukur, dan intro baru mulai setelah
`document.fonts.ready` (dengan batas waktu 1500 ms) supaya font bundel tidak menukar di tengah
animasi. Deviasi posisi slot terhadap host setelah entrance halaman selesai: 0.002 px. Sisa
pergeseran yang terlihat berasal dari animasi `rise` milik kartu login (scale 0.98 -> 1), bukan
dari komponen ini.
UKURAN: 37 frame scramble, overflow glyph maksimum 0.22 px, 10 teks berbeda, timeline 25 detik
intro 0.56s -> merah 1.79s -> jeda -> intro 11.81s -> merah 13.03s -> jeda -> intro 23.04s -> merah
24.48s, 18 frame intro, 34 frame merah. Reduced motion: tanpa chitchat, 0 animasi, SVG terlihat.
Build lulus. Backup dulu; source lokal, menunggu approval.

### Login brand: anti-geser + siklus berulang

HIRO: "teks nya jadi bergeser-geser ya? bisa optimalkan biar tidak bergeser kiri-kanan. lalu buat looping kedua animasi tsb".
AKARNYA: `.brand-chitchat` menampilkan teks acak sebagai satu string di dalam `text-align:center`, sehingga panjang
string yang berubah-ubah membuat tiap karakter bergeser kiri-kanan.
PERBAIKAN: teks acak sekarang dirender sebagai satu slot per karakter. Lebar tiap slot diukur dari
advance width huruf final yang sebenarnya (Range di atas text node asli, letter-spacing ditambahkan
kembali), lalu setiap karakter scramble dipatok ke slotnya. Karakter yang lebih lebar dari slotnya
diganti fallback sempit ('#','.','-','+','=','4','2') yang diukur lewat canvas measureText, jadi
tidak ada glyph yang menabrak huruf sebelah. `.brand-chitchat` berubah dari text-align center ke
flex row dengan slot inline-block.
LOOPING: `beginCycle()` memasang ulang intro 10 detik setelah scramble selesai, jadi intro -> garis
merah -> jeda -> intro -> garis merah terus berjalan. `document.fonts.ready` memicu pengukuran ulang
bila font bundel belum siap, dan flag `unmounted` mencegah measure ulang setelah komponen dilepas.
UKURAN (browser, /login): deviasi kiri maksimum 0.18 px, overflow glyph maksimum 0.36 px (sebelumnya
overflow '@' 10.03 px), timeline 26 detik: intro 0.67s -> merah 1.90s -> jeda -> intro 11.89s ->
merah 13.12s -> jeda -> intro 23.11s -> merah 24.34s, 10 teks intro berbeda, 38 frame merah terlihat.
Reduced motion: tidak ada slot chitchat, 0 animasi, SVG terlihat. Build lulus, 13 route terprerender.
Sidebar (BrandMenu, tanpa prop intro) tidak berubah. Backup dulu; source lokal, menunggu approval.

### Login brand chitchat entrance preview

User supplied faxriddin20 quick-panda-13 Vue/CSS reference. Adapted its 1.2s symbol sequence into a mount-only login opt-in on AnimatedBrandText; existing Public Sans/size reserved, white #fff, static accessible label. Prefix scramble switches to suffix then resolves INFRA-BTCAP; red contour/tip animations are disabled until intro completion and then start their original 10s loops. Sidebar default intro=false unchanged. Timer and media listener cleanup; reduced motion skips scramble and red motion. Build passed; pre-navigation browser recorder measured ~1196ms intro with 11 sampled text states, no red animation during intro, red opacity afterward, white throughout. Existing login ancestor scale entrance explains early bounding-box changes (not reported as static geometry). No authentication logic changes. Backup first, source local pending approval; docs-only checkpoint.

### Factory PC rotating gear preview

Added actual gear-only clockwise rotation, 12s linear, to the ix header. Split original compound path at gear subpath with relative move resolved to M474.618 339.533; tower remains static. Gear clip rotates with painted gear so existing light sweep/wave stays within silhouette; breathing halo retained. Build passed; 752 browser frames proved rotation, fixed tower/plate, clip/base matrix difference below .0001; reduced-motion zero animations. Sidebar unchanged. Backup first; source local pending approval, docs-only checkpoint.

### Factory PC ix tower-settings preview

Replaced factory glyph with exact Iconify ix:pc-tower-settings in sidebar/command palette and FactoryPcIcon header (512 viewBox). Installed pinned local ix package and explicitly bundled navigation glyph. Header retains breathing halo, with a clipped light sweep over tower and radial light wave on gear; no tilt, original filled silhouette unchanged. Removed superseded factory-outline/window animation code. Build passed; browser 420 frames proved sweep/wave/halo motion and fixed plate, reduced motion zero animations, sidebar embedded SVG mask verified. Source local pending approval; docs-only checkpoint. Supersedes factory-glyph preview below.

### Factory PC icon identity correction preview

HIRO clarified Factory PC header must match its sidebar factory glyph, not the PC Ledger computer glyph. FactoryPcIcon.vue now uses exact installed lucide:factory outline/window geometry with 6.4s line tracing and sequential window accents; existing shared 3.6s breathing box/48px plate/24px size retained. Only Factory caller changed; PC Ledger untouched. Backup first, build passed; browser 422 frames proved halo plus five animated factory parts with fixed plate, reduced motion zero animations. Correction source local pending approval; docs-only checkpoint.

### Approved PC Ledger and Factory PC header icon publication

HIRO requested applying the PC Ledger header icon style/motion to Factory PC and pushing GitHub. Factory PC now reuses the SAME PcLedgerIcon plus RecordAddIcon md halo: 48px accent plate, 24px original PC glyph, 6.4s stroke/scan motion, 3.6s breathing box, no tilt. Title/subtitle, controls/data logic unchanged; Factory PC sidebar retains factory icon. Publishes prior PC Ledger header/navigation icon and shared animation scope together, including offline andrsrxn package/config. Build and hostname/PDF test commands passed. Factory runtime: 422 frames, all nine halo/stroke parts animated, stable plate; reduced motion zero animations. Backup first; no data or deployment changes. Supersedes LOCAL/pending statements below for these icon features.

### PC Ledger shared breathing box preview

Added the exact RecordAddIcon pc-add-halo around the existing animated PC header glyph via a default slot and optional md wrapper size. Existing callers retain size-5 and their original UIcon/sway by default; PC caller retains size-6, no sway, its independent 6.4s line animation and 48px plate. Reuses the SAME 3.6s ease-in-out accent border/scale-opacity keyframes as Data Import; no duplicated halo CSS. Backup made first, build passed. Browser compared exact halo animation name/duration/easing/border against Data Import; 242 frames confirmed breathing with fixed plate; reduced-motion halo animation none. Source local pending approval; docs-only checkpoint.

### PC Ledger refined line animation preview

Refined PcLedgerIcon.vue only: 6.4s eased outline travel, short brighter leading tips with localized soft glow, gradient scan trail, gentler power echo, and clearer static outline (opacity .72). Exact icon geometry, header size, sidebar and data behavior unchanged. Unique useId gradient; CSS-only offline. Build passed; 428 browser frames proved all eight animated parts change while plate stays fixed; reduced-motion check passed. Backup made first. Source still local pending approval; docs-only checkpoint. Supersedes initial 5.8s motion below.

### PC Ledger header line animation preview

Header now uses PcLedgerIcon.vue, preserving the requested andrsrxn:device-pc-cpu geometry as local inline SVG so individual strokes can animate. A 5.8s CSS-only cycle traces monitor/tower outlines, scans the display, sequentially lights vent lines and emits a small power-button echo, then rests. No tilt, no polling; decorative only. Existing 48px plate/24px glyph and title layout unchanged; sidebar remains the original static Iconify icon. Backed up caller first. Build passed; foreground browser sampled 391 frames, all six animated parts had multiple distinct states, plate rectangle stayed identical. Reduced motion: full-opacity static base, hidden decorations, zero animations. Source remains LOCAL pending visual approval; docs-only checkpoint.

### PC Ledger header and navigation icon preview

Requested Iconify andrsrxn:device-pc-cpu installed as an exact local dependency and explicitly included in Nuxt offline client bundle/server collection list. Header icon sits in a 48px accent plate with a 24px glyph LEFT of the combined title/subtitle, vertically centered. PC Ledger sidebar and its command-palette entry use the same icon; other page icons unchanged. Backups made first. Build passed; actual browser embedded SVG masks verified (24px header, 20px expanded sidebar, 16px collapsed sidebar), center delta 0, zero remote icon requests. Requested glyph body confirmed in production JS bundle. No data writes or migration/production changes. Source remains local pending approval; only documentation checkpoint pushed.

### PC Ledger copy tooltip color correction

HIRO clarified accent belongs ONLY on the tooltip, not table data; no hover underline. Removed exactly text-primary and hover:underline from pc-copy-cell; tooltip accent, clipboard handler and keyboard focus indicator unchanged. Browser hover verified cell color equals parent td, textDecorationLine none, tooltip 'Click to copy'. Local preview pending approval; docs-only publication. Supersedes the data-text-accent description below.

### PC Ledger click-to-copy preview

All PC Ledger table data text now uses native keyboard-accessible buttons with primary accent text and an accent-tinted 'Click to copy' tooltip. Copies the full displayed value (formatted date, not truncated DOM text); original ellipsis, column alignment, hide/pin behavior and Edit/Delete controls retained. Page-local copy handler uses Clipboard API on secure contexts and real textarea/execCommand user-gesture fallback for HTTP deployment, restores focus/selection, reports success only after copy succeeds and reports failure otherwise. Source: pcledger.vue only, backed up before editing; remains LOCAL pending approval. Build passed. Authenticated browser verified exact tooltip, 10 visible columns by actual clipboard readback, Enter activation and actual fallback with navigator.clipboard temporarily absent; 420 data buttons/28 Edit controls rendered. Original clipboard restored, no record changes. HTTP fallback branch exercised on localhost, not a deployed IIS test. Docs-only publication.

### Issued Form icon matched to Data Import

Replaced the custom 4.8s header glyph animation with the exact RecordAddIcon component used by Data Import's header: 3.6s ease-in-out sway and breathing accent halo. Kept the file-pen glyph, existing outer plate/title/subtitle and page-load entrance unchanged. Deleted obsolete issued-title-write keyframes/class. Runtime sampling confirmed moving glyph/halo and stationary plate; actual Data Import and Issued Form animation names/durations/easing match, reduced-motion passed. Source remains LOCAL pending approval.

### Issued Form header and page entrance motion preview

Added page-local 540ms staggered fade-up (12px, delays 0..250ms) on the six form sections and a 4.8s intermittent gentle tilt/lift on the existing header file-pen glyph only. Plate/title layout and form/PDF logic unchanged; no data-loading gate or new timer. Backwards fill releases transforms after entrance; reduced-motion/print disables both additions. Actual authenticated reload measured 779 frames, 34 opacity states, 236 glyph transform states and six entrance starts; plate stable after entrance. Reduced-motion visibility verified. Build and existing PDF/hostname test command passed. Changes remain local pending visual approval; docs-only publication.

### Issued Form title icon preview

Added a decorative file-pen-line icon in a 48px accent-tinted plate to the LEFT of the combined page title/subtitle in issuedform.vue. Original text, form logic and recent equipment-row edits preserved. Browser verified rendered icon, left placement and vertical centering in dark/light CSS branches at 1440px and 390px without horizontal overflow. Source remains local pending approval. Issued Form navigation is now a standalone item outside Log Book; master template remains web/app/assets/forms/it-equipment-issue-return-v2.pdf (bundled asset: rebuild/redeploy after replacing; preserve AcroForm field names/types).

### Issued Form interactive PDF generator preview (2026-10-17)

HIRO requested /issuedform under Log Book. LOCAL preview: web/app/pages/issuedform.vue, utils/issuedForm.ts, tests/issuedForm.test.mjs, original template assets/forms/it-equipment-issue-return-v2.pdf, navigation/command palette entries in layouts/default.vue, pinned pdf-lib 1.17.1 in package/lock. Backup before changes: C:/Users/HIRO/AppData/Local/INFRA-CAP/backups/issued-form-20261017-234031. Original D:/WORK/PANASONIC/Web/INFRA-CAP/reff/IT Form BT015 IT Equipment Issue-Return Form - V2.pdf remains unchanged; bundled copy SHA256 67b8e87977dee1bde3f3989616e1e5f84566d39b89cc9a997901d3b3354f9d6f matches it.

Only web-editable A (up to six equipment rows: Brand/Model, Serial, optional PO, optional FA/Remark) and B User/Employee No. Both identity inputs reuse SuggestInput with paginated real gid_list name/employee_no suggestions; an explicit mouse/Enter/Tab pick fills both, manual entry remains possible, failures show retry/manual fallback. Generation fills Text1..Text24 by row, Text25/User, Text26/employee number, and C Received By Text29/name plus Date2/local click-time dd-MMM-yy. Date2 remains editable. All other C values including its department and other dates, and ALL D values, retain the original template. Template currently includes prefilled C identities and 25-Sep-26 dates; retained per HIRO. No database persistence/CRUD, no schema/migration/production changes; download-only browser generator, asset URL bundled for base-path deployment. Never flatten, rasterize or recreate pages. Only touched appearances updated; long/unsupported Latin-font text gives explicit error rather than truncation. Unsigned template required.

Verification: build passes; 5 new PDF tests + 10 hostname tests = 15 passing. Browser tested validation, name Enter / employee-number mouse paired fill, six-row cap and removal, live generation and actual download (IT-Equipment-Issued-91000076.pdf, 86603 bytes), compact-menu icon, light CSS branch/dark screenshots, mobile 390px no horizontal overflow, no captured errors. Actual generated/downloaded PDF independently parsed by pypdf: all eight /Sig fields retained, B/C recipient values match, editable Date2. Untouched field values/flags/rectangles/AP streams/actions and static page-content bytes exactly match original; original SHA256 unchanged. Rendered output visually inspected. A QA COPY was signed in existing Signature2 with pyHanko using an ephemeral TEST ONLY certificate; cryptographic integrity/validity passed, QA trust context only. No user certificate used, temporary private key deleted; not a manual Acrobat/corporate-certificate verification. Artifacts under scratch: issued-tests.log, issued-preservation.log, issued-signature-test.log, issued-browser-result.png, issued-downloads, issued-TEST-ONLY-signed.pdf. All feature source/dependency/template changes remain LOCAL for approval; only checkpoint docs published, earlier pending previews preserved.

Menu placement (2026-10-17, HIRO: "page issued form buat diluar menu log book"): Issued Form is now its OWN top-level sidebar group in layouts/default.vue, immediately after Log Book and outside its accordion; the command-palette entry already listed it separately. Verified in the authenticated DEV browser at 1440x1000: the /issuedform row sits at y392 with its own LI/UL/NAV ancestry (NOT inside the Log Book list), stays visible and pointer-clickable with Log Book collapsed, navigates to the page, still works as a 31x32 icon in the 64px collapsed rail (y408), and appears in the 390px mobile drawer with zero horizontal overflow. User Management still occupies the last (mt-auto) group directly above the profile button, unchanged. 15/15 tests pass (node --test tests/issuedForm.test.mjs tests/pcHostnames.test.mjs; there is no npm test script).

Master template location: the file the app actually reads is web/app/assets/forms/it-equipment-issue-return-v2.pdf. Overwriting that single file (then a dev restart / production build) is how the form is updated; no other copy is read. SHA256 67b8e87977dee1bde3f3989616e1e5f84566d39b89cc9a997901d3b3354f9d6f is byte-identical to the external reference D:/WORK/PANASONIC/Web/INFRA-CAP/reff/IT Form BT015 IT Equipment Issue-Return Form - V2.pdf, which is only a working copy and is NOT read by the app. A replacement must keep the same AcroForm names (Text1-Text26, Text29, Date2) and exactly eight unsigned signature fields; the generator throws and tests/issuedForm.test.mjs fails loudly if a replacement renames fields or is already signed, rather than producing a silently broken PDF.

Section A row revision (2026-10-18, HIRO: "hapus tombol remove row, jadikan icon trashbin letakkan di pojok kanan atas. lalu rapatkan posisi form antar equipment"): the labelled "Remove row" footer is gone, replaced by an icon-only 24x24 trash UButton (square, ghost neutral, text-muted with hover:text-error, per-row aria-label and title) rendered only while more than one row exists. FIELD ORDER: wording unchanged, labels still Brand & Model / Serial No. / PO No. (If Any) / FA No. / Remark (If Any).

Section A final list layout (2026-10-18, HIRO: "penomoran bisa buat disamping kiri? hapus saja pemisahan section equipment. add equipment menambahkan tepat dibawahnya. jadi hanya ada 1 row title"): Section A is now ONE list, not a bordered box per equipment. A single shared column header (No. / Brand & Model* / Serial No. / PO No. (If Any) / FA No. / Remark (If Any) / action slot) is rendered once above all rows instead of repeating four labels per equipment. Each row is a six-track CSS grid (1.75rem number, four minmax(0,1fr) fields, 1.75rem action) with the numbered accent chip on the LEFT and the icon-only trash at the far right. Rows are 44px tall and 6px apart with NO borders, dividers or per-row backgrounds - only a subtle elevated wash on hover/focus-within - and the Add equipment button sits directly beneath the last row. The per-row fieldset+legend is gone; a single wrapping fieldset preserves the disabled-while-generating behaviour. Below sm the shared header is hidden and every field carries its own label, with the number and trash on the row's first line; the Section A counter badge gained whitespace-nowrap because it wrapped onto two lines at 390px.

Verification (authenticated DEV, 1440x1000): the shared header x positions match the input columns exactly (312/570/828/1086), number chips and all four inputs align across rows, 1/3/6-row states measured with uniform 6px gaps, deleting the middle row preserved the other rows' values and renumbered them, the trash is absent at a single row, Add equipment disables at 6/6, the REAL Appearance Light and Dark controls were used (not a manual class toggle) and both branches were screenshotted and inspected, Generate PDF produced IT-Equipment-Issued-91000076 (1).pdf (86638 bytes) from a six-row form, and 15/15 tests pass. Only this page's Section A markup changed; PDF field mapping, template, utils and tests untouched. Source stays LOCAL pending approval; docs-only published.

Section A chain control (2026-10-18, HIRO: "pada tiap kotak brand & model saya mau ada fungsi linked. tambahkan icon chain diantara kotak atas dan dibawahnya. jika user klik chain otomatis valuenya sama dengan kotak diatasnya"): every Brand & Model box from row 2 down carries a chain control. Desktop: an 18px round chip straddling the 20px whitespace between two stacked Brand & Model inputs, centred horizontally on the Brand column (measured chip centre 437 = input centre 437) and vertically in that gap (1px clearance above and below), with hover/focus accent states and a 700ms accent flash on click. Mobile (<sm) has no gap room, so the same action sits on the row's own label line beside the Brand & Model text. Clicking copies only brandModel from the row above as a ONE-SHOT action - rows stay independent afterwards.

Glyph decision: HIRO asked for codicon:debug-connected, then rejected its look ("jelek ternyata, ganti icon sebelumnya, tapi tetap animasikan"), so the plain 3-path chain glyph is used, drawn inline as SVG (viewBox 0 0 24 24, stroke currentColor 2.2). Two offline traps were found and must not be repeated: @iconify-json/codicon ships NO collection width/height, so Iconify renders it as an empty span even when installed, and Nuxt Icon's client bundle (clientBundle.icons) is built from the installed package, ignoring customCollections. With icon.provider 'none' an unbundled icon is silently blank. Inline SVG for this control avoids both, and the codicon package/config changes were fully reverted (no dead dependency).

Animation (revised twice after HIRO rejected the first two attempts as "jelek"): the whole-glyph squash was dropped because at 14px the link closed into a featureless oval. The svg is now split into its two half paths plus the centre bar, and the motion is a tug: the halves slide 1.3 units apart, the bar stretches scaleX 1.3 with a slight opacity drop, a 1.05 swell and a 90deg -> 97deg twist ride along, then everything holds from 45% to 62% before settling back. Cycle 2.8s cubic-bezier(.45, 0, .25, 1) infinite, disabled under prefers-reduced-motion - the 90deg base rotation lives in the class so the glyph still stands vertical with the animation off. Motion only samples while the tab is foregrounded: CDP Page.bringToFront was required, otherwise currentTime stays 0 and the icon looks static.

Verification (authenticated DEV): the six-row state shows exactly five chain controls (row 1 has none), each chip 18x18 with the chain glyph centred between rows; at the stretched frame the halves measured -1.3px/+1.3px, the bar matrix scaleX 1.3, the glyph rotate 97deg and scale 1.05; with prefers-reduced-motion emulated all four animation names report none and the glyph stays at 90deg; clicking row 2 copied the value from row 1 and the flash cleared after ~0.8s; editing row 2 afterwards left row 1 unchanged; mobile 390px shows the chain on the label line with zero horizontal overflow; real Appearance Light/Dark and a six-row PDF generation (IT-Equipment-Issued-91000076 (1).pdf) both still pass; 15/15 tests pass. Markup plus one small script function and one scoped style block only - no PDF mapping, template, utils or test change.

Linked columns, click splash and required marker (2026-10-18, HIRO: "animasi seperti splash fireworks ketika di klik. fungsi linked ini aplikasikan juga ke kolom PO dan remark. untuk bintang merah pindahkan ke label serial no"): LINKED_KEYS is now brandModel, poNo and remark, so each of those columns gets its own chain chip between rows (three chips per gap on a two-row form) and copies only its own column from the row above; Serial No. has no chain. Clicking a chip fires a firework splash - 14 sparks plus one expanding accent ring from the chip centre (620ms, 12ms stagger, 16-30px travel, --ui-primary), keyed per column+row and removed from the DOM after 800ms, skipped entirely under prefers-reduced-motion. The red required asterisk moved from Brand & Model to Serial No. in both the shared header and the mobile labels. NOTE: validateIssuedInput still requires Brand & Model, so the asterisk and the validation rule now disagree - flagged to HIRO instead of silently moving the validation to Serial No.

Verified: header reads "Serial No.*"; row 2 shows three chips (Brand & Model / PO No. / FA No. / Remark); clicking the PO chip copied PO-4500123456 and the FA chip copied FA-2026-014 while the other columns stayed untouched; the burst rendered 14 sparks + 1 ring and the DOM was empty again after 1.2s; 15/15 tests pass.

Add equipment button (2026-10-18, HIRO: "tombol add equipment posisikan ditengah, icon nya ganti iconify ix:table-add-row-below. animasikan icon nya sekreatif mungkin. efek hover merubah warna mengikuti accent color"): the button is centred under the list (flex justify-center) and carries the ix table-add-row-below glyph. The glyph is embedded inline (viewBox 0 0 512 512, fill currentColor) because the @iconify-json/ix collection does not resolve at runtime in this offline build: installed and listed in icon.clientBundle.icons it still rendered an EMPTY span even though the generated bundle contained the path and per-icon 512x512 - the entry has no collection-level width/height, the same failure mode as codicon. The package and config change were reverted, so no dependency is left behind. Animation: a 4.2s off-beat cycle lifts the row (-3px, scale 1.08), drops it with a squash (scale 0.95) and settles, while a 12x2px accent underline pops under the icon where the row lands; both stop when the button is disabled (6/6) and under prefers-reduced-motion. Hover turns icon, label, border and background to the accent (measured fill rgb(0,220,130), border primary/50, bg primary/5) instead of neutral grey.

Verified: button centre 824 = card content centre 824 at 1440px, and 195 = 195 at 390px with no horizontal overflow; icon renders 16x16; sampled animation transforms scale 1.082/translateY -3.08 then scale 0.943/translateY +1.19; at six rows the button is disabled with animationName none; hover readback matches --ui-primary (#00DC82).

Publication (2026-10-18, HIRO: "ok push github"): the Issued Form scope is now on GitHub in da72f68 - issuedform.vue, utils/issuedForm.ts, tests/issuedForm.test.mjs, the bundled template PDF, pdf-lib in package.json/package-lock.json, and ONLY the four-line Issued Form nav/palette entry in layouts/default.vue. An intermediate commit 1f60e70 was replaced by a forced update because `git commit -- <path>` committed default.vue's entire working tree and thereby carried the still-unapproved compact-sidebar work; the pending default.vue sidebar hunks, AnimatedBrandText wordmark, PageHeader, cctvacc, handover, login and pcledger edits remain uncommitted. Git lesson: commit without a pathspec after staging precisely, otherwise index-only partial staging is silently bypassed.

Pending previews published, plus the Issued Form title plate and entrance (2026-10-18): HIRO asked to check the changes left from a previous session and publish them. Two commits: 3432a8f published the older local previews (AnimatedBrandText red leading trace + soft tip halo, PageHeader split collapse-button glyph, compact sidebar nav in layouts/default.vue, CCTV/Handover "Smart Suggestion - Click or Enter" headers with shortened PC-ledger hints, login brand trace back on the component default, PC Ledger "JAPAN Hostname" -> "PC Hostname"), and 2482862 published the Issued Form title plate (48px accent plate with RecordAddIcon file-pen-line, 12px gap to the title) plus the page entrance (issued-page-enter 540ms, 60-250ms stagger, backwards fill, disabled under reduced motion and print). Production build passes and prerenders all 13 routes. Verified: plate 48x48 with a 12px gap, entrance animation applied to the form's blocks, no horizontal overflow at 1440px.

Harness caveat from this session: the automated browser rendered every iconify span WITHOUT its svg (sidebar links, title plates, RecordAddIcon) while HIRO confirmed all icons display in his own browser. The failure was in the harness browser after repeated dev restarts, not in the app - do not report missing icons from the harness alone; confirm in the user's browser or after a clean dev restart.

Section A + Section B side by side (2026-10-18, HIRO: "modify layout section issued form jadi bersebelahan"): the two sections now share a row at xl and up - grid 1.9fr / 1fr with top-aligned cards, Section C full width beneath them and the footer below that. Below xl they stack in the original order. Section B dropped its inner md:grid-cols-2 so User and Employee No stay readable in the narrower column, and the Brand & Model placeholder was shortened to "e.g. Toughbook FZ-55" for the tighter fields.

Verified: 1440 A 742px / B 390px with identical top edge; 1280 A 658 / B 346, still side by side; 1100 and 390 stack; zero horizontal overflow at every width; Section C spans the full 1152px under both cards; a filled form still generated a PDF from the new layout.


Section A header colour, default rows and the Generate button (2026-10-18, HIRO: "title table section A jadikan warna putih. default 3 row equipment tampil. animasikan tombol generate pdf seperti tombol add record"): the shared column header is now text-highlighted dark:text-white (pure white in dark mode, still readable in light), the form opens with THREE empty equipment rows (Array.from length 3) while the six-row cap and the delete/link behaviour stay unchanged, and the Generate PDF button carries the app's shared record-save-hover class so it lifts, glows and sweeps exactly like the Add record buttons on PC Ledger and Factory PC.

Verified: header cells compute rgb(255,255,255) in dark mode; three numbered rows with their trash buttons and chain chips render on load with the badge at 3/6; the button reports position relative, overflow hidden, isolation isolate and a ::after sheen element, so the shared animation is wired; PDF generation still works.

Smooth equipment row add/remove (2026-10-18, HIRO: "buat smooth transition ketika user add or delete equipment"): the asset rows now carry a stable key (EquipmentRow = IssuedAsset + key, generated by makeRow()) and live in a <TransitionGroup name="equip" tag="div">, so an insert fades and drops in (equip-enter-from opacity 0, scale 0.98, translateY -10px, 220/280ms) while the rows below glide down, and a removal fades the row out while it is taken out of the flow (equip-leave-active position absolute, 150ms) so the remaining rows slide up instead of the list snapping shut (equip-move 280ms cubic-bezier(.22,1,.36,1)). Transitions are skipped under reduced motion and print. The extra key never reaches the PDF because the mapper only reads ASSET_KEYS.

Verified live: adding produced equip-enter-from + equip-enter-active with opacity 0 and scale 0.98, then opacity 0.237 at 150ms and 1 with classes cleared; deleting row 2 left it absolute with equip-leave-active fading from 1 to 0.844 at 80ms while three siblings animated transform 52px -> 13px and settled, leaving 4 clean rows. Tests still 15/15.

Section A subtitle removed (2026-10-18, HIRO: "hapus subtitle ini bro"): the "Up to six equipment rows, matching the original form." line under the Section A title is gone; the card header is now just the title plus the 3 / 6 counter and measures 57px instead of ~75px. Nothing else in the section changed.

Chain chip loses its circle (2026-10-18, HIRO: "circle pada icon link tolong hilangkan"): the desktop chain button between stacked rows is now a bare glyph - rounded-full, border, background and shadow are gone (measured border 0px, background rgba(0,0,0,0), box-shadow none, radius 0px) and only the accent hover/focus colours remain; the 18px hit area is unchanged. The Brand & Model placeholder also reads "Brand & Model" in the working tree.

Brand wordmark follows the theme (2026-10-18, HIRO: "brand text pada mode light jadikan warna hitam"): AnimatedBrandText no longer hard-codes color #fff - it inherits - and the sidebar wordmark span carries text-black dark:text-white. Measured: fill rgb(255,255,255) in dark and rgb(0,0,0) in light. The login mark keeps its own text-slate-100 on the dark login background.

Generate: toast instead of inline text, then a full reset (2026-10-18, HIRO: "setelah generate pdf, saya mau teks PDF generated... dijadikan toast notif setelah itu semua field di reset"): the success line is now a Nuxt UI toast (title "PDF generated", description "Open it in Adobe Acrobat Reader to review and digitally sign.", color primary, icon circle-check) and the form resets itself - user and employee number cleared, the first three rows emptied, extra rows trimmed back to three and the inline status cleared. The inline paragraph now only carries validation/error text. The dropped `success` ref was removed rather than left as dead state.

Verified: with four rows filled and a user selected, generating showed the toast (text matched) and left three empty rows with empty user/employee and an empty inline status.

Caps everywhere on Issued Form, every PDF date = generation date (2026-10-18, HIRO: "saya mau semua filed di page issuedform auto capital. untuk pdf yang di generate pastikan semua date sesuai dengan date file generate"): every text box on the page upper-cases as you type - equipment cells via :model-value/@update:model-value, User and Employee No through the same pattern on SuggestInput, and GID picks are upper-cased in pickUser - with a second upper-case pass on the snapshot so the PDF is caps even for values that bypassed the handler. SuggestInput search is unaffected because it lower-cases both sides before comparing. In utils/issuedForm.ts every Date* field now receives issuedPdfDate(generatedAt) instead of only Date2, so all eight dated boxes match the file generation date; the test set was widened to Date1-Date8.

Verified at runtime: typing "panasonic toughbook fz-55" / "budi santoso" displayed and generated in caps, and the downloaded PDF reported Text1 "PANASONIC TOUGHBOOK FZ-55", Text25/29 "BUDI SANTOSO", Date1-Date8 all "18-Oct-26" on 18 Oct 2026. 15/15 tests pass.

Serial No. seeds the PO box (2026-10-18, HIRO: "ketika user mulai mengetik serial number, kolom PO otomatis terisi PTCAP__. dan jika kolom sn dihapus kembalikan value kolom po ke placeholder defaul. kolom ini tetap editable"): the first character typed into Serial No. fills that row's PO No. with PTCAP__ via onCellInput, and emptying Serial No. clears it back to the Optional placeholder. Two guards: the fill only happens on the empty-to-filled transition (so later keystrokes never re-seed a cleared box) and a PO the user has replaced with their own value is never overwritten or wiped - only the untouched PTCAP__ value is removed. PO stays fully editable.

Verified in the browser: first char -> PO "PTCAP__", further typing keeps it, clearing SN -> PO empty with the Optional placeholder, retyping -> PTCAP__ again, and a custom "PO-9001" survived clearing the SN.

PC Ledger: tooltip gone, pointer-anchored "Copied!" pill (2026-10-18, HIRO: "hilangkan tooltip nya, dan ketika user click muncul toast Copied! di area pointer. design sebagus mungkin animasi toastnya"): the UTooltip around every click-to-copy cell is removed (so nothing appears on hover) and copyCellText now receives the click event and spawns a fixed pill at the pointer coordinates instead of a toast in the page corner. The pill is an accent-outlined capsule with a check glyph: 1.15s cubic-bezier(0.22,1,0.36,1) life - pops in from scale 0.78, settles at 1.06, then drifts 18px up while fading - plus a separate expanding ring (::after, 700ms). Up to four pills coexist so rapid clicks each get their own, each removes itself after 1.2s, and reduced-motion keeps a static pill. Centring uses the standalone `translate` property so the transform animation composes with it, and an sr-only aria-live region still announces "Copied!". The error path keeps the toast.

PITFALL FOUND WHILE BUILDING IT: the overlay was first placed directly inside <UDashboardPanel> but outside its #header/#body <template> blocks, and the whole page rendered BLANK - no error, no console message, the panel simply produced nothing (body text was just the sidebar). Moving the markup inside the #body template fixed it. Never put children of UDashboardPanel outside its named slot templates.

Verified in the browser: hovering a cell yields no tooltip text and no [role=tooltip]; a real click puts the pill centred exactly on the pointer (568,335), animation samples opacity 0.97 -> 1 -> 0.79 with scale 1.05 -> 1 -> 0.99 and a -10px drift, gone by 1.4s; light-mode contrast 8.82:1.

PC Ledger copy pill applied to Factory PC (2026-10-18, HIRO: "apply juga di page factory pc"): /factorypc had no copy feature at all - its cells were plain <span>s with a native title tooltip - so the register now carries the same treatment as PC Ledger: the cell content is a copy button, the native title is gone (no hover tooltip anywhere), and a real click copies the full displayed value and spawns the pointer-anchored "Copied!" pill with the pop-drift-fade life plus expanding ring, max four at once, self-removing after 1.2s, sr-only announcement, reduced-motion static, and the error toast kept for clipboard refusals.

Gotcha while editing: replacing the cell content line-by-line also swallowed the `>` that closes the <td ...>, so the button landed inside the attribute list and the whole route 500ed with "Failed to fetch dynamically imported module"; the dev-server log pointed straight at the closing </button>. Re-added the `>` and the route compiled.

Verified in the browser: 10 rows x 9 columns = 90 copy cells, hovering produces no tooltip text and no [role=tooltip], a real click puts the pill centred on the pointer (521,335) with opacity 0.97 -> 1 and scale 1.05 -> 1, gone by 1.4s, aria-live reads "Copied!".

### Clickable collapsed navigation with inline groups (2026-10-17)

HIRO requested clickable page icons while collapsed, Device Ledger / Log Book click-to-open/close, and a downward accent guide for child page icons. Only web/app/layouts/default.vue changed; source remains LOCAL pending visual approval. Backup: C:/Users/HIRO/AppData/Local/INFRA-CAP/backups/sidebar-compact-nav-20261017-225337/default.vue.

Root cause: this installed Nuxt UI NavigationMenu skips vertical inline AccordionContent and replaces AccordionTrigger when collapsed=true; tooltip alone leaves group icons without a toggle action. Keep the SAME native menu/accordion mounted with :collapsed=false in both actual sidebar widths; compact-only per-instance UI hides labels accessibly, centers full 31x32px hit rows, retains a small chevron, and adds static 1px accent-following vertical/branch guides outside child hit areas. Full-row tooltips include focus/blur forwarding without moving real link/button focus. No custom routing, replacement buttons, duplicated navigation, new persisted state, polling or dependency changes. Real sidebar remains 64px; native group state survives collapse/expand. Expanded leading slots fall back to the untouched vendor renderer. Removing exactly the new script block, native-menu block replacement and prefixed CSS reconstructs the full backup exactly, proving unrelated layout/spring/auth/search/footer code unchanged.

Authenticated DEV browser QA: all EIGHT distinct existing page icons clicked and correct route/aria-current checked (Dashboard, PC Ledger, Factory PC, CCTV Access, Handover, Data Import, Log Audit, User Management); both groups tested close/open by actual pointer, Enter and Space, with hidden children absent and focus tooltips present. Browser Back/Forward passed. Same native group button stays mounted and closed state survives a width toggle; all TEN expanded nav-row rectangles exactly match the initial expanded baseline and no compact nodes/styles remain there. Tab traverses all ten controls in correct order without extra icon stops. Search opens/Escape closes. Real Appearance Light/Dark and Accent violet/green controls change guide color; both screenshots inspected. Reduced-motion group toggles work. At 1366px widths and 900/768/640 heights: ten rows hittable, rail 64px, horizontal overflow zero. Mobile 390px drawer remains native expanded, eight links present, PC click navigates and dismisses drawer. Exact original mode/accent/sidebar-cookie preferences restored; no captured runtime errors. Build and ten existing hostname tests passed. Detailed 19-section QA manifest: C:/Users/HIRO/AppData/Local/hermes/cache/scratch/sidebar-compact-checks.json. This is DEV interaction/build coverage, not a production IIS/auth deployment test. No business record/account/import writes; normal browser authentication only.

Documentation only published; default.vue and existing red wordmark/glow, PageHeader, CCTV/Handover/PC-label pending edits are excluded. Banner remains published from the preceding approved commit. No migration/production changes.

### Dashboard banner approved for GitHub publication (2026-10-17)

HIRO explicitly approved pushing the current dashboard banner. Publication scope: WelcomeBanner.vue + this checkpoint only. Final state: base --ui-bg in both modes, light edge/end 16%/14%, dark edge/end 0%/20%, no date plaque/background, transparent primary-outline Today badge with readable theme shades, one accent material surface and retained seeded stars/avatar/identity/time behavior. This supersedes all banner pending-approval notes below. Source exactly matches the last successfully built/probed revision; build + 10 tests and compiled dark/light value readbacks passed, with earlier real UI/accent/mobile/contrast/reduced-motion/layout checks recorded below. Existing red wordmark/glow, PageHeader and CCTV/Handover/PC-label changes remain LOCAL and excluded. No data/migration changes.

### Dark banner edge set to zero (2026-10-17)

HIRO specified --welcome-edge:0% for dark mode. Changed only dark:[--welcome-edge:10%] to dark:[--welcome-edge:0%] in WelcomeBanner.vue; exact backup comparison verifies the single-token change. Dark end stays 20%; light edge/end stay 16%/14%; border remains neutral via existing color-mix, not removed. Backup C:/Users/HIRO/AppData/Local/INFRA-CAP/backups/banner-dark-edge-zero-20261017-222446. Build + 10 tests passed; browser CSS-only probe linking actual compiled entry stylesheet read dark 0%/20% and light 16%/14%. DEV restarted; no full authenticated rerun needed/claimed for the one-value edit. Source remains LOCAL pending approval; docs-only published, unrelated edits untouched.

### Exact dark banner tint values revised (2026-10-17)

HIRO specified --welcome-edge:10% and --welcome-end:20% for dark mode. Changed only those two Tailwind dark custom-property values in WelcomeBanner.vue; exact comparison against the before-change backup proves no other source change. Light stays edge 16% / end 14%; transparent Today badge, date background removal and base --ui-bg surface preserved. Backup C:/Users/HIRO/AppData/Local/INFRA-CAP/backups/banner-dark-tint-20261017-221330. Build + 10 tests passed; actual offline compiled-CSS snapshots read back dark 10%/20% and light 16%/14%, transparent badge/no plaque. Temporary snapshots/server cleaned and DEV restarted. Source still LOCAL pending approval; docs-only published; other pending edits untouched.

### Banner base surface and transparent Today badge revision (2026-10-17)

HIRO specified removing the exact dark --welcome-surface:var(--ui-bg-elevated) override, removing the Today/date background, and making Today a transparent accent-following badge. Removed only that dark utility; the base --welcome-surface:var(--ui-bg) remains and now supplies both themes. Deleted the date plaque pseudo-element/styles and unused --welcome-date properties. Today is a primary outline UBadge with bg-transparent and accessible primary-800 light / primary-300 dark text shades. Date text itself remains plain and background-free. Other banner gradients/stars/avatar/content/logic unchanged. Only WelcomeBanner.vue changed; backup C:/Users/HIRO/AppData/Local/INFRA-CAP/backups/banner-surface-date-20261017-220324.

Authenticated UI verified real Light/Dark and violet→green controls, badge color change, transparent badge/date backgrounds, no date ::before, correct base surface in both themes, restored preferences, mobile/no overflow, reduced motion, identity and unchanged banner/metrics rectangles. Text contrast probes passed; Today label measured 6.52:1 light and 7.91:1 dark. Source AND generated production CSS have zero elevated welcome-surface override; source has no date-plaque/unused variable remnants. Build + 10 tests passed. Offline compiled-CSS-only snapshots from actual live data also verified both modes; not a production auth test. Temporary public snapshots/server cleaned, DEV restarted. Source remains LOCAL pending approval; only checkpoint docs published. Existing wordmark and unrelated pending edits preserved; no migration/production changes.

### Dashboard banner theme-material preview (2026-10-17)

HIRO requested a creative but modern/professional dashboard banner that matches dark/light themes. Only WelcomeBanner.vue changed: one smooth semantic-token surface (light pearl/accent tint 2→14%, dark graphite/accent tint 3→24%), accent-aware edge and restrained neutral depth, plus an out-of-flow translucent date plaque. Removed the previous stacked wash/420px blurred orb; kept the existing 46 seeded twinkling stars (quieter per mode), avatar/breathing halo, identity/role/greeting/date logic and exact content layout. No grid, second glow blob, extra canvas or timer. The entire script block is byte-equivalent after newline normalization. Before-change backup: C:/Users/HIRO/AppData/Local/INFRA-CAP/backups/dashboard-banner-theme-20261017-212804.

Actual authenticated Dashboard tests passed real UserMenu Appearance Light/Dark and Accent Color violet→green changes, restored original dark mode AND originally absent theme cookie, mobile 390px/no overflow/date hidden, reduced motion with html opacity 1/no html animation. At 1440px, banner remains exactly x232/y88/1184x134 and all three neighboring metrics-canvas rectangles match the baseline. Current name and stars preserved. Rendered-background contrast probes passed for greeting/name/date label/value: small text minimum 4.66:1 (existing role-badge contrast not asserted). Both screenshots inspected. Build + 10 hostname tests passed. Offline compiled production CSS-only snapshots from captured real live markup/palette verified both themes/local assets/visible banner/reduced motion; this is NOT a production auth-flow test. Production scope ID replaced for the probe, JS-triggered entrance marker removed only from static snapshots, minifier height rounding tolerated below 0.1px. Temporary captured-data public HTML and server removed. DEV restarted at localhost:3000. No account/record CRUD/import; normal login audit events only.

Banner source remains LOCAL for aesthetic approval; only checkpoint documentation published. Existing wordmark/glow, PageHeader and wording/PC-label pending edits preserved and not staged. No migration/production changes.

### Larger visible red halo preview (2026-10-17)

HIRO requested another radius increase. Halo blur is now 0.2em (previously 0.13em). Added 0.04em dilation on ONLY the halo emitter before blur so the broader light remains visible rather than becoming too faint; the softened core is still taken from undilated SourceGraphic. Enlarged filter region to -0.7em / 2.4em size. Red color, halo alpha 0.55, thin core/contour widths, white fill and 10s occasional cadence unchanged. Only AnimatedBrandText.vue changed; backup C:/Users/HIRO/AppData/Local/INFRA-CAP/backups/brand-larger-halo-20261017-204322.

Actual static-production full-cycle test passed leading sync, active/quiet visibility, opaque fill, stable geometry, reduced motion/print. Same-DOM/frozen-phase new/previous/halo-off capture comparison measured more visible red halo area (9803 vs 3066 qualifying pixels in the same 4x crop); screenshot inspected and all overrides/playback restored. Build + 10 tests passed; DEV confirmed the new halo, frontend restarted, temporary server stopped. Source remains LOCAL pending visual approval; docs-only published, last published brand source still green at 4e36e8e. Other edits/data/migration untouched.

### Slightly larger soft halo radius preview (2026-10-17)

HIRO requested a slightly larger, smoothly diffused glow radius. Increased only the tip halo blur from 0.1em to 0.13em and enlarged SVG filter bounds from (-0.3em, 1.6em size) to (-0.45em, 1.9em size) so the wider diffusion is not cut off by the filter region. Red color, halo alpha 0.55, softened core, tip/body widths, white fill, leading position and 10s occasional cadence are unchanged. Only AnimatedBrandText.vue changed; backup: C:/Users/HIRO/AppData/Local/INFRA-CAP/backups/brand-wide-soft-halo-20261017-203035.

Actual offline static-production full-cycle probe passed head synchronization, active/idle states, opaque white fill, fixed geometry, reduced motion/print and no external resources; screenshot inspected. Restored compact 14px DOM-only render probe also passed; DEV confirmed using the new blur. Build + 10 tests passed; frontend restarted and temporary server stopped. Source remains LOCAL for visual approval, only docs published; last published brand source green at 4e36e8e. Other edits/data/migration untouched.

### Softer red-only tip glow preview (2026-10-17)

HIRO requested a softer glow and RED color. Replaced the white/pink tip core with #ef4444, reduced its stroke from 0.09em to 0.075em, lightly blurred the core (0.015em) instead of directly merging the sharp SourceGraphic, widened halo blur from 0.075em to 0.1em and reduced halo flood opacity from 0.95 to 0.55. Body contour, leading-end alignment, white glyph fill and the existing 10s active/fade/quiet schedule remain unchanged. Only AnimatedBrandText.vue changed. Backup: C:/Users/HIRO/AppData/Local/INFRA-CAP/backups/brand-soft-red-tip-20261017-193423.

Actual login + offline static production full-cycle probes passed: red core, synchronized head, invisible idle interval, fully opaque computed white fill and fixed geometry; reduced motion/print passed. Screenshot inspected; compact 14px DOM-only render probe was restored afterward (not a claim of a fresh authenticated sidebar run). Initial independent before/after PNGs had unequal crop widths, so were NOT compared/resized; instead a same-DOM, same-phase reconstruction of the prior filter produced a controlled A/B with 119 previously bright/pink hotspot pixels now red. All temporary SVG overrides/playback restored. Build + 10 hostname tests passed, DEV restarted, temporary test server stopped. Source still LOCAL pending visual approval; only state docs published; last published brand source remains green at 4e36e8e. Other edits/data/migration untouched.

### Glowing leading tip on the red contour preview (2026-10-17)

HIRO requested glow at the front tip of the moving red line, not across the whole outline. Added a short bright-core tip (dash 6/354) with a localized red SVG halo, leading the existing 90/270 red contour. Body offset 360..0 and tip offset 276..-84 maintain an 84-unit difference so the highlight occupies the body's leading 84..90 end. SVG filter uses a unique Vue useId and font-scale userSpaceOnUse blur/bounds, so the halo renders at both login and sidebar font sizes instead of shrinking into invisibility. Opaque white glyphs still paint last; tip shares the body's 10s motion/fade/quiet envelope and is invisible throughout the existing 7.2s rest. Reduced motion/print hide both paths. Only AnimatedBrandText.vue changed this revision. Backup: C:/Users/HIRO/AppData/Local/INFRA-CAP/backups/brand-tip-20261017-182956.

Actual full-cycle login/sidebar dark/light/static-offline browser tests confirm synchronized leading-end offsets and alpha, visible active head, hidden idle tip/body, opaque white fill and fixed geometry. Collapse/expand passed; screenshots inspected. Same-phase halo-on/off pixel comparison verified 1308 localized red-light pixels (maximum red-channel increase 52), with temporary overrides/playback restored. Build and all 10 hostname tests passed; no external assets in production test; DEV restarted and temporary test server stopped. Red contour + tip source remains LOCAL pending visual approval; only state docs published, last published brand source still green at 4e36e8e. Other pending edits/data/migration untouched.

### Red contour preview (2026-10-17)

HIRO requested RED instead of green for the wordmark's thin moving letter edges. Shared AnimatedBrandText.vue now uses #ef4444; removed the unused green --brand-trace-color override from login and confirmed zero app-source references. White filled letters, stroke width, 10s occasional cycle (2.4s pass/fade by 2.8s/7.2s quiet), icon colors and layout unchanged. Both source files backed up under C:/Users/HIRO/AppData/Local/INFRA-CAP/backups/brand-red-20261017-175038.

Production browser verified eleven red strokes, opaque white fill, moving active frames, invisible stationary quiet frames, fixed geometry, reduced motion/print; screenshot inspected. Build and all 10 hostname tests passed; DEV restarted on localhost:3000, temporary production-check server stopped. Red visual source remains LOCAL pending approval (the last published brand version is green, commit 4e36e8e); only state documentation published for this preview. Other pending edits/data/migration untouched.

### Intermittent green contour approved for GitHub publication (2026-10-16)

HIRO requested occasional animation rather than continuous playback, then explicitly approved pushing to GitHub. The thin icon-matched green contour now makes one 2.4s pass, fades out by 2.8s, then remains invisible/stationary for 7.2s in a 10s CSS cycle. White base glyphs remain fully opaque and painted last throughout. No drawing slowdown, underline, gray border or changes to other animations. Before-change component backup: C:/Users/HIRO/AppData/Local/INFRA-CAP/backups/brand-intermittent-20261016-234616.

Actual full-cycle browser sampling verified moving visible active frames AND invisible stationary idle frames on login, authenticated sidebar dark/light, and cold-cache static production login with HTTPS blocked. White fill and geometry stayed fixed; reduced motion/print and collapse/expand passed. Production had zero external resources. Build, diff-check and all 10 hostname tests passed; DEV restarted on localhost:3000, temporary static server stopped. Publish scope is AnimatedBrandText.vue, BrandMenu.vue, login.vue, web/THIRD-PARTY-NOTICES.md and this checkpoint only. The previously previewed wordmark source is now APPROVED for origin/main publication, superseding all pending-approval wording below. Unrelated local PageHeader chevron, CCTV/Handover wording and PC Ledger label edits remain uncommitted/excluded; no data or migration changes.

### Thin green letter contour matching each icon (2026-10-16)

HIRO requested a thin GREEN line matching the icon. AnimatedBrandText.vue reduces the moving stroke to 0.06em and resolves its color from the same --ui-primary token as the sidebar badge; login passes --brand-trace-color:#00dc82 to match its fixed green network icon. Actual computed colors match exactly: dark/login rgb(0,220,130), light sidebar rgb(0,193,106). Removed the gray keyline path/styles and white glow instead of keeping a thick double border; no keyline/underline references remain in app source. Existing 2.4s contour motion retained; solid white base still paints last, geometry and surrounding icon/subtitle unchanged. Component backup: C:/Users/HIRO/AppData/Local/INFRA-CAP/backups/brand-green-20261016-232408.

Full-cycle browser checks on login/sidebar dark/light and cold-cache production login with HTTPS blocked verify exact icon color match, opaque white fill, moving edges and fixed wordmark geometry. Screenshot inspected; reduced motion/print passed, production had no external resources. Build and all 10 hostname tests passed, DEV restarted, temporary static server stopped. Initial login probe caught the existing page entrance; rechecked after local fonts/entrance settled, then geometry stayed fixed. Only the shared component and login trace-color attribute changed for this revision; other edits/data/migration untouched. Visual source remains UNCOMMITTED pending approval; state documentation only published. Supersedes the white/gray contour below.

### Letter-edge animation restored with visible contrast (2026-10-16)

HIRO explicitly clarified: animation must stay on the LETTER EDGES as before, not become an underline; make it more visible against white text. Removed the underline DOM/CSS/keyframe completely (zero app-source references). AnimatedBrandText.vue now renders each glyph's normalized 90/270 dash contour with a neutral slate keyline (0.13em stroke) and brighter wider white line (0.08em plus restrained edge-only halo), synchronized at 2.4s linear continuous motion. Both moving paths paint BEFORE the opaque white base glyph, ensuring the filled interior remains white and is never covered. No text transform/fade, no underline, no geometry/icon/subtitle changes. Backup: C:/Users/HIRO/AppData/Local/INFRA-CAP/backups/brand-contour-20261016-231628.

Actual full-cycle login/sidebar dark/light/static-offline browser tests passed: moving contour, perfectly synchronized contrast/white paths, solid-white base painted last on every sampled frame, fixed title geometry. Magnified dark screenshot inspected; reduced motion, print and collapse/expand passed. Production build, all 10 hostname tests and zero external-resource static-login check passed; DEV restarted, temporary test server stopped. Source remains UNCOMMITTED pending visual approval; only state documentation published. Other pending edits and data/migration untouched. This supersedes the underline experiment below, which did not honor the requested animation location.

### Visible traveling underline replaces imperceptible glyph edge (2026-10-16)

HIRO reported that the thin white-on-white glyph-edge animation was not visible. Kept all eleven base glyphs solid white at opacity 1 and replaced the decorative edge paths/keyframe with a separate 1.5px underline: a white 30%-width segment travels left/right using a single 2.4s alternating CSS transform, over a faint rail. Positioned absolutely inside the existing wordmark footprint; text/icon/subtitle geometry, size, colors and behavior remain unchanged. Existing neutral shadow keeps the white line legible on light surfaces. Reduced motion/print hide the underline, not the text. This deliberately departs from the original outline-loader mechanism to make motion perceptible without hollow letters. Removed trace paths/styles/old edge keyframes; app-source search confirms zero references. Durable before-change backup: C:/Users/HIRO/AppData/Local/INFRA-CAP/backups/brand-visible-20261016-230803.

Actual screenshot inspection and frame sampling on login and authenticated sidebar dark/light show visible line movement (67.15px travel in sidebar), fully opaque white letters and one geometry state. Collapse/expand, reduced motion and print passed. Cold-cache static production login with HTTPS blocked also passed with zero external resources; build and all 10 hostname tests passed. Initial browser probe was redirected to login; report labels corrected before authenticating and rerunning the actual sidebar tests. DEV restarted on localhost:3000; temporary static server stopped. Only AnimatedBrandText.vue changed for this revision, other pending edits/data/migration untouched. Visual source still UNCOMMITTED pending approval; documentation/fact change only published. Supersedes the faint/solid-edge previews below.

### Solid white brand fill, restrained edge animation (2026-10-16)

HIRO rejected the previous hollow/faint-fill appearance and requested a more professional treatment. AnimatedBrandText.vue now keeps the full base glyph fill white at opacity 1 permanently; only a thinner decorative outline receives a gentle pass/fade with a rest interval in a 5s cycle. Replaced the previous two continuous 2s animations with one scoped edge keyframe; old keyframe names have zero references in app source. No gradient, moving text, animated base opacity, new glow, new background, header/mark/ring/subtitle/layout changes. Reduced motion and print hide only the decorative trace, leaving solid white letters. Before-change backup: C:/Users/HIRO/AppData/Local/hermes/cache/scratch/brand-text-before-solid-20261016-225059.vue.

Browser retested over a whole cycle on login, sidebar dark/light and cold-cache static production login with HTTPS blocked: filled-base opacity stayed exactly 1, trace advanced, geometry remained fixed and native text sizing matched in every context. All eleven base glyphs were white; reduced motion/print passed, login completed, sidebar collapse/expand passed, screenshots inspected. Production build passed, hostname regression 10/10 passed via node.exe (initial redirected bare-node invocation hit `stdin is not a tty`; rerunning the native executable succeeded). DEV restarted, temporary static verification server stopped. Other pending source edits and data/migration unchanged. Visual source remains UNCOMMITTED for approval; this documentation/fact update only is published. This supersedes the faint-fill/2s treatment recorded below.

### White animated INFRA-BTCAP wordmark preview (2026-10-16)

HIRO requested the Lissy2019/fat-wasp-24 Uiverse effect in Vue while retaining white text. Live Uiverse page was security-blocked, so the actual matching HTML/CSS was fetched from its official uiverse-io/galaxy archive and rendered locally as the reference. AnimatedBrandText.vue adapts its 2s stroke-dasharray/dashoffset loops to eleven Public Sans 700 letter outlines generated from the app's existing local font (fontTools/HarfBuzz used only in an isolated generation tool, no app dependency/runtime conversion). White currentColor, no reference cyan gradient, faint white base fill and a neutral shadow for light-background legibility. BrandMenu and login reuse the SFC; native hidden text preserves original font metrics, tracking and line-height; a single accessible text label remains and the decorative SVG is aria-hidden. Reduced-motion/print render solid static white glyphs. Existing network marks/rings/subtitles/controls unchanged. Source MIT attribution and Public Sans OFL text retained in web/THIRD-PARTY-NOTICES.md.

Actual browser measurements across login, sidebar dark/light and cold-cache static production login with HTTPS blocked: eleven white glyphs, multiple dash/offset states per full cycle, one title/icon geometry state, equal dimensions when compared to the native text sizer, and static white fallback under reduced motion. Login submitted successfully through saved credentials; collapse removed the wordmark while preserving the mark center at x=32, expand restored it. Magnified screenshots inspected. Static render recorded zero external resource entries; temporary verification server stopped afterward. Build/diff-check and all ten existing hostname tests passed; DEV restarted on localhost:3000. No record/user data changed (normal sign-in audit event only). Backup: C:/Users/HIRO/AppData/Local/hermes/cache/scratch/brand-wordmark-before-20261016-223620. These four visual/notice files remain UNCOMMITTED awaiting aesthetic approval; only this state documentation is published. Other pending PageHeader and wording edits preserved. Migration package untouched.

### Canonical chassis corrected to Notebook, not Laptop (2026-10-16)

HIRO explicitly corrected the direction during clarification: `terbalik saya mau pakai chasis Notebook sesuai file xlxs yang di import. chasis laptop hapus saja`. Notebook is now canonical. PC Ledger New choices and sheet description are Desktop/Notebook/Tablet, and the hostname helper maps Notebook -> NB; Laptop is no longer supported by the generator. This supersedes the Laptop naming in the earlier hostname/Tab notes. Existing custom/legacy values remain truthfully visible in Edit, but no current DEV record contains Laptop after the authorized conversion. Factory PC already used Notebook; no Factory source/data change was needed.

Before writing, backed up all three source files and complete snapshots of both DEV registers to C:/Users/HIRO/AppData/Local/INFRA-CAP/backups/notebook-canonical-20261016-221345. PUT only values.chassis='Notebook' on PC Ledger entity 10 IDs 1835 and 1332 (the only two Laptop rows). Each exact record was immediately re-read and every other value compared unchanged. Full readback verified PC Ledger stays 28 records: Desktop 16, Notebook 4, Tablet 8, zero Laptop; Factory PC stays 10 records with its original 5 Desktop/3 Notebook/2 Tablet. No record deletion or hostname/SN/identity rewrite; two normal update-audit events expected. Verified change manifest is in that backup folder.

Ten Node tests passed after switching NB cases to Notebook and asserting Laptop is unsupported. Browser confirmed no Laptop in PC Ledger's filter/New/Edit choices, Notebook + Tab focuses Computer S/N, and the real NB hostname candidate remains BAL141NB29384. Both migrated records' Edit dialogs showed Notebook and were cancelled. Build/diff-check passed; dev restarted. Publish canonicalization and state docs only. Independent local PC Hostname wording edits, PageHeader chevron preview and old CCTV/Handover wording edits are preserved outside this commit. Production database and flashdisk Migration package untouched.

### New PC hardware order and next-hostname suggestion (2026-10-16)

New PC record's first Hardware & System row is now Computer Chassis | Computer S/N | JAPAN Hostname (HIRO's `computer n/n` interpreted as the existing Computer S/N label, not a rename). Remaining rows/labels are unchanged. Edit retains its original order and legacy select. Native Tab after committing Chassis now goes to S/N, then Hostname, following the new New-form order; this supersedes the earlier Chassis-to-Manufacturer destination. The existing Identity-completion-to-Hostname behavior is intentionally retained.

Choosing Desktop/Laptop/Tablet in New re-reads every unfiltered PC Ledger API page and proposes BAL{sequence}PC/NB/TB29384 respectively. Sequence is the numeric maximum for that code plus one, never a gap fill; empty starts 001, minimum three digits, no truncation/wrap past 999. Unrelated formats/suffixes do not count. Pure BigInt helper and strict paginated read adapter live in app/utils/pcHostnames.ts; tests/pcHostnames.test.mjs uses Node's built-in runner (no new dependencies). Read errors/incomplete/non-advancing pages show the existing reserved warning, never fabricate a candidate. Request generations ignore stale responses after a different selection, cancel/reopen, Edit or unmount; newer manual hostname typing wins over an in-flight response. Field spinner/temporarily disabled Add record preserve dimensions; hostname stays editable. Same-value selections use the native update event and can refresh. No backend/schema changes: actual DEV metadata reports japan_hostname.isUnique=false, so this is a suggestion with existing client Save duplicate checks, NOT an atomic reservation or concurrent uniqueness guarantee.

Verification: ten Node tests passed, including NB123+NB125=>NB126, independent codes, empty/invalid/large sequences, a max on page two beyond 500, deduplication and failed/incomplete reads. Browser tested real API candidates for all three types via Tab/Enter/pointer, filtered-table independence, S/N navigation, pending-save lock, manual typing during latency, rapid switching, cancel/reopen, offline error, both themes, Edit preservation and 1280x720/640; modal remained 896x743.5 at 1080p. A separate live row BAL140NB29384 appeared during work (id 1835); it was preserved, the stale test oracle was refreshed, and Laptop then correctly suggested BAL141NB29384. Read-only before/after comparison of all 28 IDs/values passed unchanged during the final test run. No test records saved/deleted. Build/diff-check passed and dev restarted. Backup: C:/Users/HIRO/AppData/Local/hermes/cache/scratch/pcledger-before-hostname-auto.vue. Publish only this functional change/tests/documentation; PageHeader chevron preview and old CCTV/Handover wording remain uncommitted. Migration package untouched.

### New PC Identity Tab selection and Hardware focus (2026-10-15)

New PC record's Staff Name, Email Address and GID SuggestInput fields now explicitly opt into `selectOnTab` (new optional default-false prop). Forward Tab accepts the highlighted existing GID suggestion through the normal pick/fill path; all three identity values and provenance chips come from that same row. Once all three are nonempty, the page cancels Tab's extra native step and focuses Japan Hostname after nextTick. Explicit Enter/pointer GID picks also focus Japan Hostname after filling all three. Manual entry does not steal focus mid-typing; forward Tab after the completed triad advances to Hostname. Shift/modifier/IME Tab does not accept; empty/no-match/Escape retains manual/navigation behavior. Edit and other shared SuggestInput callers keep Tab-to-dismiss behavior.

Browser tested each of the three entry fields with a real imported synthetic GID row, a different arrow-highlighted row, Enter/pointer picks, manual completion, Shift+Tab and Escape cancellation. Edit Tab did not pick or skip fields, Factory PIC Tab did not fill Email, and prior Chassis Tab still selected Laptop then focused Manufacturer. Japan Hostname focus passed at 1920x1080, 1280x720 and 1280x640. Tests exposed a pre-existing 1px divide-y border when a list was teleported into the PC modal; a New-only content-wrapper class suppresses that accidental border. Before/during/after suggestion/pick sizes now stay 896x743.5 at 1080p; no global or Edit styling change. All dialogs cancelled; no records saved. Build/diff-check passed, dev restarted. Backup: `C:/Users/HIRO/AppData/Local/hermes/cache/scratch/identity-tab-before`. Publish this functional change and state documentation only; PageHeader arrow preview and old CCTV/Handover wording remain uncommitted. Migration package untouched.

### New PC record chassis typing and Tab selection (2026-10-15)

Only New PC record replaces its fixed USelect with a same-height (36px) native UInputMenu over the existing Desktop/Laptop/Tablet choices. Typing filters the dropdown; plain forward Tab activates the highlighted real listbox option (or first matching visible allowed option), then keeps native Tab navigation into Computer Manufacturer. No manual focus traversal or shared SuggestInput change. Selection goes through the native option path, preserving canonical displayed value and form model; directly assigning model/open had left the old search prefix visible and was rejected during testing. Empty/no-match and Shift+Tab do not select. Edit retains its original USelect and legacy-value support. Labels, field order, save payload and other pages remain unchanged. Backup: `C:/Users/HIRO/AppData/Local/hermes/cache/scratch/pcledger-before-chassis-tab.vue`.

Live browser proved Des/Lap/Tab -> Desktop/Laptop/Tablet + focused Manufacturer, with prior Manufacturer text preserved. Non-first arrow highlight + Tab selected Laptop rather than the first option. Empty/no-match/Shift+Tab/Escape/Enter/pointer paths passed; form cancelled/reopened cleanly; Edit retained the old select. Modal dimensions stayed 896x743.5 before/during/after suggestions at 1920x1080, chassis stayed 36px in light/dark, Tab focus also passed at 1280x720 and 1280x640. All test dialogs cancelled; no records saved. Build/diff-check passed and dev restarted. This functional change is published with state documentation; the separate PageHeader chevron visual preview and pre-existing CCTV/Handover wording edits remain uncommitted. Migration package untouched.

### Sidebar chevron direction animation preview (2026-10-15)

HIRO requested collapse/expand signs moving in their own direction. PageHeader.vue now splits the existing local Lucide panel-left-close/open paint into two data-URI SVG masks on its native leadingIcon pseudo-elements: stationary panel frame and a chevron nudging 2px left for Collapse sidebar / 2px right for Expand sidebar. Cycle 1.6s with a rest. Native aria-label selects the direction; vendor button, dimensions, observer/remount/tooltip behavior, click handler and pre-existing click bounce remain unchanged. No icon provider/network or dashboard state rewrite added. Reduced motion/print leaves the readable static icon. Backup: `C:/Users/HIRO/AppData/Local/hermes/cache/scratch/sidebar-arrow-before.vue`.

Live browser: four pointer toggles with 115 sampled frames per state proved correct signed x movement, static frame transform and one button geometry state; labels/tooltips and actual sidebar collapsed state matched. Native keyboard Space toggled correctly; reduced motion passed; currentColor inheritance checked in both themes and magnified screenshot confirmed unduplicated frame/chevron. All eight shared-header routes rendered the expected expanded-state arrow. Sidebar restored expanded. Build and diff-check passed; dev restarted. No records/account status changed by testing. This PageHeader visual edit remains UNCOMMITTED pending approval; documentation only published. Previously approved user-status source is already on origin/main in 23901c9; unrelated CCTV/Handover wording edits remain local. Migration package untouched.

### Synchronized User status animation approved for publication (2026-10-15)

HIRO approved with `push github`: publish users.vue Active/Inactive decorative status outlines with shared 2.8s timing, zero delay and matching pulse phases. This supersedes the pending-preview status in both User status notes below. Exact source already passed build/diff-check, three-account browser synchronization (205 frames), stable-size and reduced-motion checks; no implementation changes since those tests. No account data, backend or Migration package changes. Include this state documentation; leave unrelated CCTV/Handover wording edits intact and uncommitted.

### User status preview timing revised: synchronized and faster (2026-10-15)

HIRO requested `buat efeknya bersamaan, timingnya agak cepat`. Removed the row-id inline delay and its CSS custom-property dependency; both Active and Inactive outline animations now share 2.8s duration and zero delay. Both use the same pulse start/peak/rest percentages, keeping distinct ring/breath visuals but synchronized cadence. This supersedes the staggered 4.8s/5.6s timings in the original preview below. Text, colors, geometry, account state and reduced-motion/print fallback unchanged. Backup before revision: `C:/Users/HIRO/AppData/Local/hermes/cache/scratch/users-status-before-sync.vue`.

Actual browser: three live Active badges recorded 205 frames, identical outline transform/opacity on every frame, 2.8s duration/0s delay on all, 89 motion states and one badge-size state. Reduced-motion suppression passed; no account writes. Source remains uncommitted pending visual approval; documentation-only publication continues. Migration package and unrelated local CCTV/Handover edits untouched.

### User Management status-badge animation preview (2026-10-15)

Only table Active/Inactive badges in users.vue opt into decorative outline motion. Active uses a subtle outward green ring over a 4.8s cycle with a long rest; Inactive uses a slower 5.6s outline-opacity breath. Phase follows stable user id, so rows do not pulse together. Existing status boolean, labels, colors, badge dimensions and all account/auth/API behavior stay unchanged; no dot/icon or extra width added. The pseudo-element never intercepts clicks; reduced motion and print hide it. Backup: `C:/Users/HIRO/AppData/Local/hermes/cache/scratch/users-status-before.vue`.

Actual browser measured all three existing Active accounts for 6.1s (92 frames each): multiple outline states, exactly one badge/row geometry state, text transform none, proper light/dark inherited success color, reduced-motion and print suppression. No real Inactive users currently exist: its animation was tested only by temporarily switching the DOM data-status selector (Active label/account untouched), recording 89 frames/52 opacity states and stable dimensions, then restoring the attribute. This is CSS-branch evidence, not a real inactive-account flow. No users created, edited, deleted or status toggled. Build/diff-check passed and dev restarted. This new visual edit remains UNCOMMITTED awaiting approval; documentation only published. Previously approved animations are already on origin/main in 65acb9b. Unrelated CCTV/Handover wording edits preserved; Migration package untouched.

### Animation previews approved for GitHub publication (2026-10-15)

HIRO approved the pending visual set with `push github`. Publish the Save Changes/Delete record actions across all four registers, Audit list Action icons, both Data Import Choose Excel file buttons, and Users Add/Create/Delete buttons. This supersedes the uncommitted/awaiting-approval status in the three preview notes below. Their recorded build, browser, layout, theme and reduced-motion verification remains applicable; no source changes were made after those tests other than a CSS comment. Keep the pre-existing unrelated CCTV/Handover suggestion wording/log-message edits out of this animation commit and leave them intact locally. No backend, database or Migration package changes.

### Import and User action-button animation preview (2026-10-15)

Choose Excel file (both PC Ledger import and GID List tabs, including the Choose another file state) now opts into existing save-style hover/focus lift, sheen and upload-icon nod. Users toolbar Add User reuses Add Record's plus pop/lift; New Create user uses the existing primary lift/sheen without adding an icon or changing width; Delete user uses the existing error-colored lift/sheen/trash tilt. Edit user's Save changes is intentionally unchanged. Only opt-in classes in data-import.vue/users.vue and a CSS comment changed; no handlers, types, labels, validation, parsing or API changes. Backup: `C:/Users/HIRO/AppData/Local/hermes/cache/scratch/import-user-animation-backup`.

Browser measured all five targets at 1920x1080: 73 frames per target, multiple button/sheen states, stable button/dialog dimensions at 0.001px precision, exact opt-in/no-opt-in size equality, no idle animation, and reduced-motion/disabled fallback passed. Both themes checked. Clicking each Choose button reached its real hidden file input with native chooser intercepted; no workbook selected/imported. Add opened the real Create dialog; native submit type retained; Create/Delete dialogs cancelled without submission, existing three users remained displayed. Edit confirmed no Create-only class. Build and diff-check passed, dev restarted. All visual source changes (including earlier record actions and Audit list preview) remain UNCOMMITTED awaiting HIRO approval; only this state note is published. Migration package untouched.

### Audit Action-column icon animation preview (2026-10-15)

Only audit.vue list Action-column glyphs now animate: sign-in moves inward, failed sign-in gives a small alert tilt, create rises, update makes a short writing tilt, delete lowers/fades slightly then returns. Eight existing action identifiers map to five shared CSS keyframes. Labels, semantic colors, Rejected tags, original icons, filters, stats cards, table layout and API behavior remain unchanged. Each 5.6s cycle includes a long rest and uses stable row-id phase staggering. Reduced motion and print leave fully visible static glyphs; no timers or network calls added. Backup outside repo: `C:/Users/HIRO/AppData/Local/hermes/cache/scratch/audit-action-before.vue`.

Build and diff-check passed. Read-only browser filters found seven real categories; each recorded 91-92 frames over 6.1s with multiple icon states but exactly one label/row geometry state, and reduced-motion fallback passed. User updated currently has no real audit rows, so its live-record branch is unverified; it shares the tested Record updated keyframe/selector group. Light/dark inheritance, stationary text, unchanged filter icons and print suppression verified. No records/users created, edited or deleted for testing; saved admin sign-in adds its normal login audit event. Audit visual edit remains UNCOMMITTED pending HIRO approval, along with the earlier Save/Delete preview; only this documentation is published. Migration package untouched.

### Save Changes / Delete record hover animation preview (2026-10-15)

PC Ledger, Factory PC, CCTV Access and Handover now opt in their Edit Save Changes and confirmation Delete record buttons to a 2px hover/focus lift, theme-aware shadow and single sheen. Existing check icons nod; existing trash icons gently tilt. Ledger buttons remain text-only with their original dimensions. New/Add submit actions and other pages are unchanged. Handlers, native submit types, loading props and labels remain intact; disabled states, reduced motion and print suppress motion. CSS is shared but opt-in only.

Backed up all five affected files outside the repo to `C:/Users/HIRO/AppData/Local/hermes/cache/scratch/record-action-animation-backup`. Build and git diff --check passed. Live browser tested all eight Edit/Delete targets: 85 frames each, multiple lift/sheen states, exactly one button/dialog size state, idle motion absent, reduced-motion fallback correct. Both themes and disabled Delete controls checked on all four pages; all four New forms lack the Edit-only animation class. All dialogs cancelled; no Save/Delete submitted. Dev restarted after build and remains live on localhost:3000. Source animation changes remain UNCOMMITTED pending HIRO visual approval; only this preview-state documentation is published. Pre-existing CCTV/Handover wording edits preserved. Migration package untouched.

### Approved animation set: audit, metrics, branding and actions (2026-10-14)

User approved publishing the pending previews with `ok push adn update memory`. Final login/sidebar identity is the local SVG server rack/network mark in LoginNetworkIcon.vue (32px login, 22px sidebar inside unchanged 32px badge). Port lights and packets animate sequentially; old whole-glyph rotation removed, existing rings retained. Network-grid and fingerprint experiments are superseded. Sidebar colors inherit currentColor; no remote assets added.

AuditStatIcon.vue gives the four Log Audit cards distinct motions: activity trace, entering arrow, lifting bin lid with falling paper, shield pulse/echo. ServerMetricsIcon.vue animates the Dashboard header activity line/packet/ripple only while metrics status is live; polling/chart logic unchanged. Add Record toolbar actions on PC Ledger, Factory PC, CCTV and Handover opt into record-add-hover: 2px lift, accent shadow, single sheen and plus bounce, idle otherwise. Sign In has hover lift/sheen/forward arrow and pressed feedback; loading disables submit. Sign Out preserves red styling and uses a hover/keyboard-highlight sweep with departing icon. Sidebar avatar keeps its initials still while accent dots orbit its circumference; collapsed alignment retained.

Verification across the preview turns: actual builds and diff checks passed; browser traces proved distinct icon motion without layout shifts, all four Add Record actions opened their dialogs and were cancelled, login succeeded, Sign Out cleared the token and returned to /login. Dark/light and reduced-motion checks passed; collapsed brand/avatar centres remained at x=32. Changes are frontend-only and use local SVG/CSS. No production database or migration package changes. Pre-existing unrelated CCTV/Handover suggestion wording edits remain outside this animation commit.

### PC Ledger Identity placeholders remain stable (2026-10-13)

Identity SuggestInput placeholders in `pcledger.vue` are now static per field: Staff Name = `Search or enter a staff name`, Email Address = `Search or enter an email address`, GID = `Search or enter a Global ID`. Previously the first modal opening showed `No GID list imported yet` until the asynchronous fetch completed, then switched to search text. The placeholder no longer depends on candidate count; suggestion loading and manual entry remain unchanged. Browser MutationObserver during a delayed-network first opening captured exactly one placeholder state; the last synthetic GID suggestion still appeared. Cancel only, no record saved. Build and diff-check passed. Migration untouched; unrelated CCTV/Handover wording edits excluded.

### Added 500 varied synthetic GID records in DEV (2026-10-13)

Authorized addition only to `gid_list` entity 12 in the local DEV API (`InternalApp_Dev` on 192.168.4.3); no old rows were changed or deleted. Before writing, all 32 old rows were backed up to `C:/Users/HIRO/AppData/Local/INFRA-CAP/backups/gid-list-before-500-2026-10-13.json`; the exact 500-row generated manifest is `C:/Users/HIRO/AppData/Local/INFRA-CAP/backups/gid-list-synthetic-500-2026-10-13.json`. Generated records are clearly synthetic: GIDs start `T26`, emails use reserved `.test` domains, names combine 80 given and 50 family names. All 500 new GIDs, names, emails and employee numbers are each unique; five safe email subdomains contain 100 records apiece. Authenticated API GET all pages verified 532 total (32 original unchanged + 500 new), with no missing/mismatched generated values. This is DEV data, not a production seed; the migration package and production database remain untouched.

The API caps each page at 500. `data-import.vue` GID List and `pcledger.vue` smart-suggestion loader previously read only page 1, so they now page until all items arrive; no other layout or page changed. Live browser displayed `532 of 532 GIDs`. A record from beyond the first page (`LAILA WIJAYA`, GID `T26400500`) was offered in New PC Ledger and choosing it filled matching Staff Name/Email/GID; New Factory PC email suggestion for that record filled matching PIC/Email. Both forms were cancelled without saving. `npm run build` and `git diff --check` passed. Earlier uncommitted CCTV/Handover wording edits were preserved and excluded from this change.

### Factory PC New Record PIC ↔ Email GID autofill (2026-10-13)

Only New Factory PC record: PIC suggestions use `gid_list.name`, Email suggestions use `gid_list.email`; each option carries its source GID row. Explicitly choosing either field by pointer or Enter fills BOTH PIC and Email from that same row, replacing any stale pair. A blank source counterpart clears the previous value rather than leaving a mismatched identity. Merely typing changes no sibling field, and manual entry remains allowed. Both identity inputs show a reserved GID provenance chip after selection; manual typing clears the chip for the edited field. The Email SuggestInput opts into native `type=email` so the global text auto-capitaliser does not uppercase manually typed addresses. Optional `showOnSuggestionsUpdate` (default false) refreshes only a focused Factory suggestion input if its reference list arrives after the user starts typing. Chassis/Model/OS still fill only themselves; Edit Factory PC remains plain fields.

Live browser: selecting PIC `LI LI OH` by pointer filled Email `lili.oh@test.com`, replacing a deliberately stale address; selecting that Email by Enter filled the matching PIC, replacing a deliberately incorrect name. Typing alone did not fill the other input; native Email kept `lili.oh` lowercase. Slow-network simulation showed a PIC dropdown opening once the GID source arrived despite an earlier keystroke. The modal's y/height stayed fixed across dropdown/selection at 1920x1080, 1280x720 and 1280x640. Handover's shared SuggestInput retained native text inputs; Factory Edit stayed plain. All interactions were cancelled, no Save; API showed 10 Factory PC records during testing. `npm run build` and `git diff --check` passed. Migration package untouched; pre-existing CCTV/Handover wording edits excluded from this commit.

### Factory PC New Record smart suggestions (2026-10-13)

New Factory PC record now offers smart suggestions in exactly four inputs: PIC from `gid_list.name`, Chassis from `pc_ledger.chassis`, Model from `pc_ledger.computer_model`, and OS from `pc_ledger.os_name` (not OS architecture). It resolves source entities by slug, reads every records page at the API's 500-row cap, trims/counts distinct nonempty values and sorts by frequency/name. A pointer or Enter pick fills only the selected input: no auto-filled Email, no other field overwritten. Manual input still works if a source is unavailable. Original labels, placeholder text, field order, save payload and status controls remain unchanged; Edit Factory PC still uses its original plain inputs and does not load these suggestions. A page-local CSS rule on the custom modal content wrapper suppresses the 1px `divide-y` border that otherwise shifts the centred dialog 0.5px when a teleported suggestion opens; it does not affect PC Ledger's modal.

Live browser/API: GID List had 32 rows and PC Ledger 27 rows; New PIC offered a real GID name, Chassis offered Laptop, Model offered existing Surface GO variants, and OS offered Microsoft Windows 11 Pro. All four were picked successfully (Enter for PIC/Model; pointer for Chassis/OS); Email stayed empty. Modal y/height and input layout were unchanged while options appeared at 1920x1080, 1280x720 and 1280x640; dropdown hit targets remained clickable, with Model flipping above the input when space was tight. Edit retained its saved values and plain inputs; cancelled without saving. Factory PC API still reported 10 rows; no records were changed. `npm run build` and `git diff --check` passed; migration package untouched. Pre-existing uncommitted wording changes to CCTV/Handover were preserved, not included in this commit.

### Handover Part Name and Brand suggestions (2026-10-13)

New Handover and Edit Row now also use SuggestInput for Part Name and Brand. Suggestions come from the matching fields (`nama_barang` and `merek`) in existing Handover records, not from unrelated PC Ledger columns. Each form opening fetches all Handover pages (500-row API ceiling), trims and counts nonempty values, deduplicates exact strings, and sorts by frequency then text; each selected option only fills its own field. Existing placeholders, field order, required status (Part Name required, Brand optional), QTY, Recipient's already-implemented GID/PC Ledger suggestions, save mapping, signature and export remain unchanged. Free text still works and failed suggestions fetching does not block the form. The same Handover-local modal body border fix continues to prevent movement while a dropdown is open.

Live browser: New typing `Filter` offered the stored `Filter Air`, selected with Enter; `Omr` offered `Omron`, selected by pointer, without altering the other field. Edit initially showed its stored Part/Brand/QTY and Recipient/Remarks; Brand picked via Enter and Part Name via pointer changed only those respective inputs. Cancel/reopen restored original stored values, no row written. On New and Edit, Part/Brand dropdowns remained correctly attached, clickable and geometry-stable at 1920x1080, 1280x720, 1280x640; Section from PC Ledger and GID identity dropdowns still appeared. Empty-save required outlines for Part Name and Name still worked. `npm run build` and `git diff --check` passed. Migration package untouched. Existing uncommitted CCTV/Section wording changes were preserved and excluded from this commit.

### Handover Recipient suggestions — New and Edit (2026-10-13)

Both Handover forms now use the shared SuggestInput for Employee No and Name (real imported `gid_list`: `employee_no` and `name`) and Section (PC Ledger `lokasi`/Location, all records paged 500 at a time, distinct nonempty values counted and sorted). Explicit GID selection fills only Employee No + Name together; Section selection updates only Section. Typing without selection never changes sibling fields, free text is still allowed, and a missing reference entity/API leaves the inputs editable. Sources load when either modal opens. Names, field order (`Employee No | Name`, `Section | Remarks`), original placeholders, optional/required status, save mapping, signature and table/export all remain unchanged. Edit initializes with saved values unchanged, and hint chips have reserved height. A Handover-only body-border rule prevents Nuxt UI's `divide-y` from adding a 1px border when the suggestion panel is teleported into the modal (otherwise the dialog shifts upward 0.5px).

Verified live at 1920x1080: New Name keyboard selection filled the real GID's number+name; Section mouse selection picked Office from PC Ledger, without changing identity; manual text entry cleared the Section hint. Edit opened with its stored recipient values and Remarks intact; Section Enter updated only Section, Name mouse selection updated only identity; cancel/reopen restored all original persisted values. New form still opened with empty recipient inputs; all three old placeholders remained. Required Name red ring still appeared on an empty Save attempt. Modal and Recipient geometry remained identical before/after suggestions at 1920x1080, 1280x720 and 1280x640 for New and Edit; 1280x640 still scrolls. `npm run build` and `git diff --check` passed. No record was created/updated, no migration package change, and an unrelated pre-existing uncommitted CCTV wording change was left untouched.

### CCTV Access Edit Row smart suggestions (2026-10-13)

Edit Row now reuses the same three Requestor suggestion fields and order as New Record: Employee No | PIC Name from GID List, Section from PC Ledger Location (`lokasi`). Opening Edit loads both sources, without overwriting its existing values; only explicitly picking a GID suggestion changes Employee No/PIC Name, and only explicitly picking a Location changes Section. Free text remains supported. No change to save payload, signatures, table rows, API, schema, or other pages.

Verified against an existing live CCTV row at 1920x1080: Edit opened with its three persisted Requestor values intact and the requested order; typing `Off` offered Office (4 uses) and clicking it changed only Section. Typing a known GID employee number then Enter updated only the two identity fields; Section stayed Office. Dropdown did not shift modal/Requestor geometry at 1920x1080, 1280x720 or 1280x640. Cancelling and reopening restored all three original persisted values; New Record still opened blank in the same order. No test row was saved. `npm run build` and `git diff --check` passed. A separate pre-existing uncommitted copy edit to the Section provenance wording was preserved but excluded from this commit. Migration package untouched.

### CCTV Access Section suggestions from PC Ledger Location (2026-10-13)

On New Record only, Section now uses the same SuggestInput as the identity fields, but its source is the real `pc_ledger` entity's `lokasi` (Location) values, NOT the GID List or CCTV's own Section values. It fetches the ledger on each New form open (paginating at the API's 500-row ceiling), trims and counts nonempty values, dedupes exact strings and sorts by frequency then name. Selection fills only Section, displays the reserved 'Selected from PC Ledger locations' chip, and remains editable as free text; typing a new Section clears the chip. Employee No and PIC Name continue using GID with two-field smart fill. Edit form keeps its original Section plain input and order. No data/schema changes, other pages untouched.

Live browser at 1920x1080: 'Off' offered 'Office — used 4 times'; pointer and Enter each selected Office and left identity fields empty. Direct read of PC Ledger API returned 27 rows with eight distinct nonempty Location values and Office count 4 (source verified, not fabricated); no rows created. Typing a manual 'New section' left it intact and removed the provenance chip. The dropdown did not change modal y, height or Purpose y; stability also passed at 1280x720 and 1280x640 (the latter retains its existing 66px body scroll). Blank Save still outlines Section red; Edit kept Section | Employee No | PIC Name without suggestions. `npm run build` and `git diff --check` passed; migration package untouched.

### CCTV Access GID dropdown layout-shift fix (2026-10-13)

Root cause was NOT the reserved smart-fill chip or panel height. SuggestInput teleports its fixed-position dropdown inside the dialog to keep pointer clicks inside Reka. Nuxt UI's `divide-y` targets each direct child except the last: with the dropdown appended, modal body gains a 1px bottom border and the centred modal grows 1px / shifts upward 0.5px. Scoped CSS on only `.cctv-record-modal[data-slot='content'] > [data-slot='body']` keeps body border-bottom-width at zero; the existing header divider stays 1px, dropdown and pointer interaction remain unchanged. A/B in live browser: before fix / simulated old border 1px -> modal y=216.125 h=647.75; restored border 0 -> y=216.625 h=646.75. Verified 8-result lists from both Employee No and PIC Name at 1920x1080, 1280x720 and 1280x640: modal y/height and Requestor section y identical before/after dropdown in all six cases; 640px retains its preexisting 66px scroll. Click suggestion still fills both requestor fields and keeps modal open. Build and diff-check passed; no data, other pages or migration package changed.

### CCTV Access New Record requestor layout and GID smart suggestions (2026-10-13)

New Record only: Requestor first row is Employee No | PIC Name | Section (existing label spelling preserved); Purpose and PIC by ISD remain on row two. Reused the existing SuggestInput component for Employee No and PIC Name, loading the real imported `gid_list` lazily on New form open. Its rows contain employee_no, name, email, gid, but no Section; an explicit pointer or keyboard pick fills the first two fields and leaves Section manual and untouched. Typing alone never fills siblings. Both fields show the existing reserved provenance chip and required-field ring; form Edit retains its original Section | Employee No | PIC Name order and plain inputs. Required-field warning order now matches New form. No database schema, record, table, export or other page changed. The shared SuggestInput gained only an optional invalid prop (default false), preserving other callers.

Verified live at 1920x1080: first-row labels x=532/821/1111; real GID suggestion for LI LI OH selected both by mouse and Enter, filling employee number 006455 and name while Section stayed manual; modal stayed open and Purpose Y/section height were identical before/after pick. Blank-input Save attempt produced red rings on both smart fields (no record saved). Edit opened in its original order without suggestions. Dark/light screenshots checked. At 1366x768 and 1280x720 the action buttons remain visible without body overflow; at 1280x640 the body scrolls 66px and actions require scrolling (do not claim no overflow at that height). `npm run build` and `git diff --check` passed. Migration package untouched.

### CCTV Access and Handover table-header accent (2026-10-12)

Changed only the table `<th>` text class from `text-muted` to `text-primary` on CCTV Access and Handover, including the Actions header. No table backgrounds, cells, other pages, global theme settings, layout or data changed. Verified at 1920x1080 in the live browser: all 11 CCTV and 10 Handover headers used green `rgb(0,220,130)` with the default dark theme; selecting violet through the actual UserMenu changed all headers on both pages to `oklch(0.702 0.183 293.541)`. In light mode with violet they resolved to `oklch(0.606 0.25 292.717)`. Screenshot checked in light and dark; restored isolated browser to green/dark. `npm run build` and `git diff --check` passed. Migration package untouched.

### Factory PC statuses consolidated to Active / Inactive (2026-10-12)

HIRO explicitly requested only two choices in Edit and table values matching them. This supersedes the legacy-third-option behavior described in older sections below. `factorypc.vue` now uses the same fixed Active/Inactive segmented options for New and Edit, removes editOriginalStatus/statusOptions dead code, and refuses Save with a clear error if an unmigrated record in another environment still carries a foreign status (no silent conversion on open/save). The table and status filter remain bound to the real API data; they were not faked with display-only mappings.

Before changing live data, read all ten Factory PC dev rows (entity 11, IDs 211-220), verified their known status set and saved the full original API response to `C:/Users/HIRO/AppData/Local/INFRA-CAP/backups/factorypc-status-before-2026-10-12.json` outside the repository. Chosen operational mapping: In Use and Standby -> Active (in service/available); Repair and Retired -> Inactive (out of service). PUT only `{values:{status}}` to each row, then GET that exact row and compare ALL other field values to the snapshot. All ten updates/readbacks passed. Final API has 8 Active, 2 Inactive, total 10; live table has only those statuses; status filter lists All statuses, Active, Inactive; Add/Edit both show only the two equal-width segments, default/select state correct. `npm run build` and `git diff --check` passed. Ten record-update audit entries are expected. Migration package was not changed; the separate production DB, if it has legacy rows, requires its own explicitly approved data migration.

### Historical Edit status behavior (superseded 2026-10-12)

The same segmented status control now appears in Edit, replacing its old free-text Status box. Existing rows contain four legacy values (In Use, Standby, Repair, Retired), not Active/Inactive: each Edit form therefore adds its own original status as a third selectable segment rather than silently mapping or dropping it. That original option remains available after choosing Active/Inactive, so the choice can be reversed before Save. New still shows exactly two equal-width segments, Active selected by default; rows already storing Active/Inactive will show two on Edit. Controls are scoped to Factory PC; no database migration.

Verified real browser at 1920x1080 on one row of each of the four legacy statuses: three options shown, original selected, payload status untouched on open; selecting Active changes payload, selecting original restores payload, control remains 36px tall and modal height 415px throughout. New still has two choices, default Active, ten rows unchanged. No Save, Delete or Create action; npm build and diff-check passed. Backup at scratch/factorypc-edit-segment-backup.vue. Migration package untouched.

### Factory PC segmented status (2026-10-12)

Replaced the New-form bare radio appearance with an Active / Inactive segmented control via per-instance URadioGroup UI slots; vendor single-selection, keyboard focus and Space activation retained. Equal-width halves, 36px outer height matching OS/Remarks, rounded border, soft primary selected surface, neutral inactive text, 150ms color transition disabled for reduced motion. Hidden circular indicator, full segment hit area; no repeated animation. Active default/reset and legacy Edit textbox unchanged. Browser at 1920x1080 verified pointer selection near segment bottom, ArrowLeft focus then Space activation, exact 36px alignment, equal halves within subpixel rounding, unchanged 415px modal height, reset Active, and reduced-motion transition none. No CRUD writes. Migration package untouched.

### Factory PC compact field layout (2026-10-12)

Moved Status and Remarks into the Hardware section after OS; removed the separate Status and notes section. Desktop layout is Chassis | Model | SN, then OS | Status | Remarks. Shared Add/Edit field ordering updated; controls and data behavior unchanged (New Active/Inactive radios and placeholders, Edit legacy status textbox). Browser verified at 1920x1080 in both Add/Edit: the three labels have identical Y positions and increasing X positions; no Status and notes heading. Screenshot inspected, build and diff-check passed. No records saved, migration package untouched.

### New Factory PC placeholders and status radios (2026-10-12)

Only the New Factory PC record form now shows seven textbox placeholders: PIC "Name of person in charge", Email "name@company.local", Chassis "Desktop, Notebook, or Tablet", Model "PC model", SN "PC serial number", OS "Operating system (e.g. Windows 11)", Remarks "Additional notes (optional)". Status uses Nuxt UI URadioGroup, horizontal, Active / Inactive with Active as the new-record default. Label Inactive replaces the awkward "not Active". The default is in blankForm so Cancel/reopen resets it.

Existing records still carry legacy statuses (In Use/Standby/Repair/Retired); Edit keeps its original status textbox/value rather than silently converting data to the new two-state vocabulary. No database fields or existing values migrated, no changes to PC Ledger or other pages. Factory-only optional placeholders do not appear in Edit. Backup: scratch/factorypc-form-controls-backup.vue.

Verified actual browser at 1920x1080: all seven placeholders, real pointer selection of Inactive unchecks Active and produces payload {status: "Inactive"}, Cancel/reopen restores Active, modal remains 896x519.5 before/after selection. Opened an existing row in Edit: zero radio controls and payload status "In Use" preserved. No Save/create/delete action executed; ten rows remain. npm run build and git diff --check passed. Memory synchronized; source/doc changes committed and pushed together. Migration package untouched.

### Animation approval and publication (2026-10-11)

HIRO approved publishing all pending animation changes with "push up date memory". This supersedes the uncommitted/awaiting-approval status in the historical preview notes below. Publish the shared RecordAddIcon component, PC Ledger and Factory PC Add/Edit headers, CCTV and Handover Add/Edit headers, both Data Import card-header icons, Users Add/Edit header plates, and explicit offline user-icon bundle entries to origin/main. No pending visual approval remains for this set.

Verification already completed on the exact source being published: npm run build and git diff --check passed; actual browser sampling at 1920x1080 proved changing glyph transforms with constant modal/header dimensions and reduced-motion support. Static production previews with internet blocked proved embedded SVGs for every branch tested and zero remote resource entries. User title/description accessibility preserved. No CRUD data changed, no migration package updated. Project state is synchronized with holographic memory; migration-package updates still require a separate explicit request.

### PC Edit and User header-icon animation preview (2026-10-11)

Animated the existing pencil on Edit PC record in both PC Ledger and Factory PC using RecordAddIcon; their Carbon Add icons retain the same animation. Added header plates to Add user (lucide:user-plus) and Edit user (lucide:user-pen), with the same accent halo and 3.6s sway/drift. Users uses UModal's title slot and a per-instance relative padded wrapper; vendor accessible title/description IDs, close button, #body UForm, actions and account behavior remain unchanged. Title and description align at x744 with the icon plate ending x732 (12px gap). Backup: scratch/user-and-pc-edit-icon-backup.

Runtime caught a missing user-pen mask: dynamic props on a custom component were not included by the icon scanner. Explicitly bundled lucide:user-plus and lucide:user-pen in nuxt.config.ts; no fallback/provider/network policy relaxed. Rebuilt and retested both branches. At 1920x1080 all six probes (PC Add/Edit x2 plus User Add/Edit) sampled 80 frames/80 distinct glyph transforms each; PC modal stays 896x743.5, Factory 896x519.5, User Add 576x649.5 and User Edit 576x725.5. Reduced-motion disables glyph and halo for all six. User accessible title/description preserved; final rendered screenshot inspected. Actual static production preview with internet blocked confirms all six embedded SVG masks, running animation, zero remote resource entries. npm build and diffcheck passed. No record/user saves or deletions. Dev preview live on localhost:3000; ALL visual animation edits and two added bundle entries remain uncommitted pending HIRO visual approval. Documentation alone committed/pushed; migration package untouched.

### Extended header-icon animation preview (2026-10-11)

HIRO requested animation on CCTV Access Add/Edit, Handover Add/Edit, and the specific content-card header plates for Import PC Ledger and Import GID List (not navbar/tab/button icons). RecordAddIcon now accepts optional name with the original Carbon data-add default; those six targets opt in using their existing video/package/square-pen/file-up/upload glyphs. Existing outer plates, modal entrance animations, typography, layout, and original PC Add animation remain unchanged. Same gentle 3.6s sway/drift and accent halo; no scaling of glyph/text/modal. Backup: scratch/icon-animation-extend-backup.

Verified all SIX targets at 1920x1080: 80 sampled frames and 80 distinct glyph transforms each. CCTV Add/Edit modal stays 896x618.75, Handover Add/Edit stays 896x662.75, each import plate stays 36x36. Reduced motion disables glyph and halo in all six. Build and git diff --check passed. Actual static production preview with internet blocked also rendered all six embedded SVG masks and active animations with zero remote resource entries. No saves/imports/deletes, no record mutations. Preview is live on localhost:3000; these visual edits remain UNCOMMITTED pending HIRO's visual approval, together with the original PC Add preview. Only this state documentation is committed/pushed. Migration package remains untouched.

### Full offline runtime and Add-icon animation preview (2026-10-11)

Installed local `@iconify-json/streamline-cyber` 1.2.2; sidebar and login network logo are explicitly in clientBundle with Carbon data-add. Fixed unsupported icon options: `provider: 'none'`, `fallbackToApi: false`, `sizeLimitKb: 256`, and serverBundle under icon, not ui.icons. Removed obsolete clientBundleFallback/size options. Sidebar uses canonical streamline-cyber:network, same appearance/animation as before. Production-only CSP allows same-origin scripts/styles/fonts/API plus embedded images/local blob downloads; external fetches/resources are denied.

Production-path testing exposed a real API URL problem: Nuxt prepended /INFRA-CAP/ to concatenated API paths. useApi now passes path and explicit baseURL separately; dev default remains /api, production base (/INFRA-CAP/) defaults to /INFRA-CAP-api/api (the sibling IIS app plus the backend /api routes). Tested the actual static build under /INFRA-CAP/ using a read-only proxy that strips the IIS application path, not fake responses. Dashboard metrics, PC Ledger 27 rows, Factory PC 10, CCTV 13, Handover 5, Users 3 and Audit all loaded real data. Login logo also works offline.

Audit of 9 unique current pages (Dashboard, PC Ledger, Factory PC, Data Import, CCTV, Handover, Users, Audit, Login) with cold cache and remote endpoints blocked: zero external fetch/XHR, zero remote resources, zero missing visible icons, zero normal CSP violations/errors. Deliberate Iconify fetch was rejected by CSP connect-src before any remote resource request. Actual Excel export produced a valid 10180-byte workbook; Data Import parsed packaged Excel into 26 preview rows without importing. Local API traffic remains allowed. No CRUD writes. Source-only build/restart performed; Migration package NOT changed.

ANIMATION PREVIEW, NOT YET COMMITTED (taste changes wait for HIRO): new shared RecordAddIcon.vue used ONLY by Add modal headers in PC Ledger/Factory PC. Glyph gently tilts -4 to +5 degrees and drifts 1.5px; separate accent halo breathes, without scaling the glyph or modal. 3.6s CSS cycle; reduced-motion disables both. Static production verification sampled 225/230 frames, 224/230 distinct glyph transforms, constant modal width 896 and heights 743.40625/519.421875, no network/CSP issues. Dev preview also verified live at localhost:3000 after clean restart. Edit pencil/toolbar unaffected. Leave these two page edits + new component pending approval; commit/push the offline/network/API fix separately.

### Carbon Add icons, local/offline (2026-10-11)

Only the Add modal header icons in PC Ledger and Factory PC now use `i-carbon-data-add` (Iconify `carbon:data-add`). Edit retains Lucide pencil, toolbar Add Record retains Lucide plus. Added exact dependency `@iconify-json/carbon` 1.2.28 and lockfile; local icon set at `web/node_modules/@iconify-json/carbon/icons.json`, containing data-add. Explicit `icon.clientBundle.icons: ['carbon:data-add']` guarantees bundling of the dynamic add/edit name; collection list includes carbon alongside lucide.

Verified actual static `.output/public` build served from localhost:4181, not merely the dev server. Browser cache disabled and HTTPS/Iconify endpoints blocked: both Add forms render Carbon's embedded data:image/svg+xml mask, primary green color, 19x19px. Both Edit forms retain pencil; toolbar plus unchanged. Build exit 0; no CRUD writes. Flashdisk Migration package NOT touched.

Separate offline risk discovered during verification: existing sidebar `streamline-cyber:network` still attempts https://api.iconify.design/streamline-cyber.json?icons=network. Earlier comments claiming all runtime icon fallback is disabled were not reliable. Carbon itself makes no remote request and renders under the block. Sidebar icon left unchanged as outside this Add-form revision; needs its own local bundling fix. npm install also reported 18 audit vulnerabilities (1 low, 2 moderate, 9 high, 6 critical); no broad dependency upgrades were performed.

### Toasts follow the selected accent (2026-10-11)

Success notifications previously used fixed semantic `success` (green), not the user's selected accent. PC Ledger, Factory PC, Users and Data Import success toast calls now use `primary`; CCTV/Handover notify wrappers map success to primary. Errors remain error/red; import warnings remain warning/amber. No global success token or non-toast component styling was changed. Nuxt UI's default toast color already resolves to primary.

Verified live at 1920x1080 on all six routes using toast-rendering probes (no CRUD writes): violet then orange, including changing accent while the same toast remained open. Progress bars and available icons exactly matched resolved primary colors, violet oklch(0.702 0.183 293.541) and orange oklch(0.75 0.183 55.934). CCTV/Handover probes used their actual notify wrapper. Actual PC Ledger Excel export also produced a primary-colored Export ready toast. Error probe stayed red. Build exit 0; theme restored to green/zinc in the isolated test browser.

HIRO explicitly requires that the migration package NOT be updated or rebuilt until he asks. No migration files were changed by this revision.

### Identity retrieval chips (2026-10-11)

New PC record: picking a GID List suggestion from Staff Name, Email Address, or GID now displays `Auto-filled from the GID List` under all three retrieved Identity fields, rather than only the input where the pick occurred. PC Ledger owns `identityHints`; SuggestInput accepts optional `sourceHint` with `update:sourceHint` and defaults to its existing local chip behaviour for other callers. Typing manually clears only that field's chip. `blankForm()` clears all Identity chips on create/edit reset; missing source values are not marked as retrieved. Manufacturer/Model/Location retain their existing local chips.

Verified in the running browser at 1920x1080: Staff Name via mouse, Email and GID via Enter all retrieved LI LI OH / lili.oh@test.com / 70D8456 and displayed three identical visible chips. Manual Email edit cleared only Email's chip; another GID retrieval restored all three. Manufacturer still showed `Selected from existing records`. Modal height remained 743.5px before/after retrieval. Cancel/reopen reset all three values and chips; no record was saved, table remained 26 rows. `npm run build` exited 0 (existing Nitro dependency/unused-import warnings); `git diff --check` passed. Existing flashdisk migration package was not regenerated by this source revision.

## 1. Konsep

Aplikasi web internal dengan **metadata-driven generic CRUD engine** (pola EAV).
User bisa membuat entitas baru (master data / transaksi) **lewat UI tanpa rewrite kode** —
satu set endpoint melayani semua tipe data.

## 2. Tech Stack

| Layer | Teknologi |
|---|---|
| Backend | ASP.NET Core 10 (`net10.0`), SDK 10.0.401 |
| ORM | EF Core 10 + SQL Server (EF migrations) |
| Auth | JWT HMAC-SHA256, password di-hash dengan BCrypt |
| Frontend | Nuxt 4.5.2 (`ssr: false` = SPA statis murni) + Nuxt UI 4.11.2 + Tailwind v4 |
| Deploy | IIS (2 application), tanpa Node.js runtime di server |

**Lokasi project:** `C:\Users\HIRO\Projects\InternalApp`

```
InternalApp\
  api\                 ASP.NET Core 10 Web API
    Domain\            Identity.cs (AppUser/AppRole/AppUserRole), Dynamic.cs (DynamicEntity/Field/Record/RecordValue)
    Data\              AppDbContext.cs + Migrations\
    Services\          TokenService, DynamicRecordService (inti CRUD engine), DynamicSchemaService, SeedService
    Controllers\       Auth, Users, Entities, Fields, Records
    test-e2e.ps1       15 test E2E (PowerShell)
  web\                 Nuxt 4 SPA
    app\               srcDir Nuxt 4: pages/, components/, composables/, layouts/, middleware/, types/
      pages\           login.vue, index.vue, users.vue, entities.vue, data/[slug].vue
      components\      DynamicFieldInput.vue
      composables\     useApi.ts, useAuth.ts
      assets\css\      main.css
    deploy\            web.config.spa
    nuxt.config.ts     ssr:false, baseURL /INFRA-CAP, offline icon bundling
  deploy\              build-release.cmd
  DEPLOY.md            panduan IIS lengkap
  PROJECT-SUMMARY.md   file ini (backup holographic memory)
```

> **Catatan offline:** dependency `@iconify-json/lucide` WAJIB ada di `package.json`.
> Kalau dihapus, ikon kembali diambil dari `api.iconify.design` saat runtime dan akan hilang
> di server kantor yang tanpa internet.

## 3. Model Data (EAV)

| Tabel | Isi |
|---|---|
| `DynamicEntity` | definisi entitas (Name, Slug, Kind=Master/Transaction, DisplayField) |
| `DynamicField` | definisi kolom (Type, Required, Unique, LookupEntityId, MaxLength) |
| `Record` | satu baris data (soft delete via `IsDeleted`) |
| `RecordValue` | nilai per field — kolom terpisah: `TextValue`/`NumberValue`/`DateValue`/`BoolValue`/`LookupValue` |

`FieldType`: Text, TextArea, Number, Decimal, Date, Boolean, **Lookup**, Email.
`RecordValue.NumberValue` → `HasPrecision(18,4)` (WAJIB untuk nilai uang; default SQL Server `decimal(18,2)` akan truncate diam-diam).

### Endpoint utama
```
POST   /api/auth/login              → JWT
GET    /api/auth/me
GET    /api/entities                → semua entitas + metadata field
POST   /api/entities                → buat entitas runtime (Admin)
GET    /api/records/{entityId}      → list + search + filter + paging
POST   /api/records/{entityId}      → create
PUT    /api/records/{entityId}/{id} → update
DELETE /api/records/{entityId}/{id} → soft delete
GET/POST/PUT/DELETE /api/users      → user management (role Admin)
```
Role: **Admin** (full), **Manager** (data, bukan user), **Staff** (transaksi).
Seed: `admin` / `Admin@123`, sample entity Customer / Product / Sales Order.

## 4. Environment

| | DEV (rumah) | PROD (kantor) |
|---|---|---|
| Client | PC 192.168.2.8 | — |
| DB | 192.168.4.3:1433 (**Express/Linux Ubuntu**, db `InternalApp_Dev`, sa) | SQL Server 2022 **SE lokal server** (db `InternalApp`) |
| API | `localhost:5099` | `10.89.6.237/INFRA-CAP-api` |
| Web | `localhost:3000` (Vite proxy `/api`) | `10.89.6.237/INFRA-CAP` |
| CORS | tidak perlu (proxy) | tidak perlu (**same origin**, 2 IIS app) |

> ⚠️ DB prod **tidak bisa** dijangkau dari 192.168.4.3 (IP private, jaringan terpisah) — itu sebabnya config dipisah.

## 5. Deploy (IIS)

Dua application di bawah Default Web Site → **same origin, nol CORS, tanpa ARR**:
- `/INFRA-CAP` → static SPA → `C:\inetpub\INFRA-CAP`
- `/INFRA-CAP-api` → ASP.NET Core → `C:\inetpub\INFRA-CAP-api`

Build: `deploy\build-release.cmd` → `dist\web` + `dist\api` (untuk flashdisk).
`web/deploy/web.config.spa` di-copy jadi `web.config` di root site SPA (rewrite `.*` → `index.html` untuk SPA fallback).

**Edit di server (3 wajib):** `appsettings.Production.json` → `ConnectionStrings:Default`, `Jwt:Key` (min 32 byte, unik), `Seed:AdminPassword`.
**WAJIB:** app pool `INFRA-CAP-api` → Environment = **Production** (selain itu load connection string dev yang tidak terjangkau).

## 6. Progress

### ✅ Selesai & terverifikasi (real output)
- [x] API build 0 error
- [x] EF migration `20260930135956_InitialCreate` applied ke `192.168.4.3/InternalApp_Dev`
- [x] **15/15 test E2E lulus** (`api/test-e2e.ps1`): login, CRUD, unique/required/lookup guards, search-pierces-lookup, 401 guard, runtime-entity-creation, paging, soft-delete
- [x] `nuxt generate` → 1.2M SPA statis, **nol artefak Node**, 4 route ter-prerender, `/INFRA-CAP/` ter-bake di asset path
- [x] **Offline-safe**: 56 ikon lucide ter-bundle lokal (`@iconify-json/lucide`) — diuji dengan semua CDN diblokir, ikon tetap tampil
- [x] Browser: login → dashboard (data live dari SQL Server)
- [x] Browser: `/data/customer` & `/data/sales_order` — **kolom & widget auto dari metadata**, lookup dropdown berisi record master, format angka id-ID
- [x] Browser: create-from-UI (customer, user, warehouse), search "Kabel" (=nama produk) menemukan SO
- [x] Browser: **EDIT** — prefill data lama, simpan, dikonfirmasi di DB (`updatedBy=admin`, `updatedAt` terisi)
- [x] Browser: **DELETE** — konfirmasi menyebut nama record, soft delete terverifikasi (hilang dari list, `GET` tunggal → 404)
- [x] **Exception handler global** — exception domain dulu membocorkan stack trace mentah ke browser; sekarang JSON bersih: 404 / 400+errors / 403 / 500 generic
- [x] **Entity Builder UI** (`/entities`) — buat/edit entity & field, 8 tipe data, soft-disable, delete, lookup self-reference dicegah
- [x] **Info audit UI** — toggle "Info audit" + badge per record. **VERIFIED di browser 2026-09-30**: badge `admin · 30 Sep 2026, 16.16` muncul di record yang sudah diedit, record yang belum diedit tetap `14.02`
- [x] **CCTV Log Book** (`/logbook/cctv`) — halaman khusus 12 kolom meniru form kertas "RECORDABLE MEDIA LOG BOOK", A4 landscape print. Data tetap di engine generic (entity `cctv_log_book`, 12 field). Backend kustom hanya `LogbookNumberService` + `CctvLogbookController` untuk nomor urut `1/2026/001` reset per tahun. Tanda tangan = canvas PNG (base64) di field Text tanpa MaxLength. **14/14 test di `api/test-logbook.ps1`**, alur UI lengkap diuji di browser (isi → tanda tangan → simpan → tampil → hapus)
- [x] **Tema dashboard** (2026-10-01) — sidebar `UDashboardSidebar` collapsible, command palette Ctrl+K, dark mode **sebagai default**, primary lime `#00C16A`, Public Sans. Ganti 17 warna aksen + 9 netral dan toggle terang/gelap **terverifikasi bertahan setelah refresh** (cookie `infra-cap.theme`, composable `useThemeChoice`). Offline-safe: Public Sans di-bundle dari `@fontsource`, bukan CDN
- [x] **Pembersihan dead code** (2026-10-02) — `app/pages/data/[slug].vue` (halaman CRUD generik metadata, tak terjangkau sejak Master Data/Transaksi dihapus) **dihapus**, beserta satu-satunya dependensinya `app/components/DynamicFieldInput.vue`, dan direktorinya. `apiGetRecord` di `composables/useApi.ts` ikut dibuang karena tak terpakai. Sisa halaman: `index.vue`, `login.vue`, `users.vue`, `logbook/cctv.vue`. Sisa komponen: `BrandMenu`, `PageHeader`, `SignaturePad`, `UserMenu`
- [x] **Lebar sidebar 240px → 208px** (2026-10-02) — lewat `:default-size="13" :min-size="11" :max-size="18"` pada `UDashboardSidebar`. Default vendor `defaultSize` = 15 dengan `UDashboardGroup unit="rem"` → 15rem = 240px. **Lebar collapsed tidak dikontrol prop ini** — itu dari `min-w-16` (64px) di theme sidebar root
- [x] **Welcome banner di body Dashboard** (2026-10-02) — komponen baru `web/app/components/WelcomeBanner.vue`, ditaruh di **body** halaman (bukan PageHeader — navbar terkunci 64px). Isi: kartu beraksen gradient (dua blob blur `aria-hidden`), avatar inisial (tanpa gambar remote — server kantor tanpa internet), sapaan sesuai waktu + nama lengkap + badge role, dan blok tanggal "Today" (`en-GB`). Greeting: <11 pagi, <15 siang, <18 sore, sisanya malam. **Waktu diambil dari ref `now` yang di-refresh tiap 60 detik, bukan `new Date()` langsung di template** — yang terakhir hanya ter-update bila ada re-render lain dan bisa basi diam-diam. `index.vue` perlu `useAuth()` lagi untuk ini. **Terverifikasi: nama + badge role di banner cocok persis dengan `GET /api/auth/me`** (Administrator / Admin), tidak ada yang di-hard-code; logika batas greeting diuji di jam 0/5/10/11/14/15/17/18/23. **Terverifikasi dengan DUA identitas**: admin → "Good night, Administrator" + badge Admin (cocok persis dengan `GET /api/auth/me`, tidak ada yang di-hard-code); operator01 (Staff) → "Good night, Operator Satu" + badge Staff, avatar "OS", sidebar "Operator Satu / Staff". Staff juga benar-benar see alert "Restricted access" di `/users` (bukan tabel) dan tombol Add User tersembunyi. User multi-role akan dapat beberapa badge — belum terlihat live
- [x] **Header final: title saja, subtitle dihapus** (2026-10-02) — `PageHeader` hanya punya prop `title`; tidak ada elemen lain setelah `<h1>` (terverifikasi `nextElementSibling` = null di ketiga halaman). Riwayat percobaan: (a) ditumpuk — navbar vendor terkunci `h-(--ui-header-height)` = 4rem = **64px**, isi dua baris (28px + 20px) = 48px menyisakan 8px, **jarak terukur tepat 0px** sehingga keduanya bersentuhan; (b) inline — secara teknis aman tapi HIRO lebih suka tanpa subtitle sama sekali. Karena subtitle dihapus, `index.vue` tak lagi butuh `useAuth()` — `welcomeLine` dan destructure `user`/`roleNames` ikut dibuang sebagai dead code. **Kalau subtitle mau dikembalikan, taruh di `UDashboardToolbar` DI BAWAH navbar** (pola resmi template), jangan di dalam navbar 64px
- [x] **Purpose di modal hapus tidak lagi di bawah labelnya — kelima field seragam** (2026-10-04) — HIRO menolak hasil sebelumnya dengan *"purpose nya jangan letak bawah. design yang bagus posisinya"*. Saya sempat memberi Purpose baris penuh dengan label di atas nilainya untuk mengakomodasi teks bebasnya; **persis itulah yang ditolak** — itu membuat Purpose satu-satunya field yang tidak berbagi ritme "label di kolom kiri" seperti empat lainnya. **AKHIR: kelima entri berbentuk identik.** `deleteDetails` **tidak lagi membawa flag `wide` sama sekali** — mesin itu dihapus, bukan dibiarkan tertidur: **0 referensi** `d.wide`, `wide: true`, atau `mt-0.5 line-clamp-3` tersisa di halaman yang tersaji; satu-satunya `col-span-2` yang tersisa milik field `tujuan` di form Add/Edit, bukan modal ini. `dl` kini `grid-cols-[7.5rem_1fr] items-baseline gap-x-5 gap-y-3 rounded-xl px-5 py-4` — **kolom label lebar tetap** sehingga kelima label sejajar dan kelima nilai mulai di x yang sama; itulah yang membuat blok ini terbaca sebagai satu unit yang dirancang, bukan lima pasang label/nilai yang longgar. Label jadi `text-xs font-medium uppercase tracking-wide text-dimmed`; nilai `text-sm font-medium text-default`. Purpose tetap `line-clamp-2 break-words` sehingga ia membungkus **DI DALAM** kolom kanan, bukan turun ke bawah labelnya, dengan teks penuh di `title`. **TERUKUR:** kelima baris melaporkan value-top dikurangi label-top sebesar **−3px**, artinya semuanya berbagi baseline yang sama — Purpose benar-benar sebaris dengan yang lain, termasuk saat membungkus dua baris ("Record a new CCTV access request."). Dialog 448×396. ESC menutup tanpa menghapus; server tetap 10 baris, 0 probe. **Catatan harness yang layak diingat:** tombol aksi sebuah baris bisa berada **di luar viewport** meski tabel tampak sudah ter-scroll — koordinat klik dari `getBoundingClientRect` mendarat di x=1393 pada viewport selebar 1280 dan kliknya ditelan tanpa error sama sekali; selalu `scrollIntoView({block:'center'})` target lalu ukur ulang sebelum mengirim event mouse sungguhan
- [x] **Field di modal konfirmasi hapus: Employee No, PIC, Purpose, Date, Section** (2026-10-04) — HIRO: *"yang ditampilkan di modal adalah employee no, PIC, purpose, date, section"*. Mengganti No / Date / Section / PIC menjadi, **persis urutan itu**: Employee No (`no_pegawai`), PIC (`nama_pemohon`), Purpose (`tujuan`), Date (`tanggal`), Section (`departemen`). Nomor `nomor` yang tersembunyi **dihapus dari dialog** — HIRO menggantinya dengan Employee No, karena itulah field yang benar-benar dipakai orang untuk mengenali sebuah baris; `nomor` adalah kunci berurutan yang tidak pernah muncul di UI. Computed `deleteNo` yang crisscross喂给它 dihapus outright, bukan dibiarkan menggantung: **0 referensi `deleteNo`** tersisa di source yang tersaji. Sekarang datanya digerakkan `deleteDetails` computed yang mengembalikan `{label, value, wide?}[]`, jadi **urutan field adalah data, bukan markup**. **Bagian yang tidak tb awhile jelas, layak diingat:** Purpose memakai `wide: true` dan mendapat baris penuh tersendiri, karena ia teks bebas yang bisa jadi beberapa kalimat — dipaksakan ke kolom nilai yang sempit bersama empat lainnya, ia akan membungkus jadi stub yang tak terbaca. Tapi membungkusnya sebagai dua anak `col-span-2` telanjang dari `grid-cols-[auto_1fr]` berarti `gap-y-2` milik grid **ikut** memisahkan label dari nilainya, sehingga "Purpose" terbaca sebagai keterangan-yatim melayang di atas teks, bukan sebagai sebuah field. Screenshot pertama mengonfirmasi masalahnya secara visual. **FIX:** bungkus tiap baris dengan `<div>` — sah di dalam `<dl>`, karena HTML5 mengizinkan wadah `<div>` yang mengelompokkan pasangan dt/dd — memakai `class="contents"` untuk baris biasa supaya tetap berperilaku sebagai item grid telanjang, dan blok `col-span-2` sungguhan untuk Purpose dengan `mt-0.5`. Jarak label-ke-nilai terukur turun dari satu baris *grid gap* menjadi **2px**, dan semua baris kini konsisten. Purpose juga `line-clamp-3` dengan teks penuh di `title`, sehingga entri yang sangat panjang tidak dapat meregangkan dialog tanpa batas. **TERVERIFIKASI:** dialog pada baris terakhir terbaca persis "Employee No 321331 / PIC Ngizzatuloh / Purpose biasa quality issue bro / Date 30 Sep 2026 / Section Stacking"; ESC menutupnya, server tetap 10 baris, 0 probe, 0 referensi `deleteNo`
- [x] **Subheader "User Directory" di halaman User Management, sama persis dengan sheet header CCTV** (2026-10-04) — HIRO: *"tambahkan subheader di halaman users. seperti CCTV Access Request Log"*. Dibangun **meniru blok itu persis**, bukan sekadar mirip: kartu `rounded-lg border border-default bg-elevated p-4` yang sama, split `flex flex-wrap items-center justify-between gap-3` yang sama dengan judul di kiri dan aksi di kanan, dan h1 `text-lg font-bold tracking-wide` yang sama. Judul dipilih **"Registered User"** supaya halamannya terbaca sebagai dua hal yang berbeda: "User Management" di navbar menamai **LAYAR**, "User Directory" di bawah menamai **REGISTER**. Hubungannya sama persis dengan "CCTV Access" (navbar) versus "CCTV Access Request Log" (sheet header). Kalau mau judul lain, cukup ganti satu string. Search, penghitung "N of M", dan tombol Add User semuanya pindah ke dalam kartu header itu; baris toolbar telanjang yang sebelumnya ada sudah hilang. **KENAPA BUKAN SUBTITLE PageHeader — dan ini bagian yang layak diingat, karena sudah dicoba dan gagal dua kali di project ini:** navbar dikunci ke tinggi tetap `h-(--ui-header-height)` = 4rem = 64px. Itulah sebabnya `PageHeader` hanya berisi judul dan **sama sekali tidak punya prop subtitle**; judul bertumpuk dengan subtitle terukur jaraknya **0px** dan keduanya terlihat menyentuh. Jadi sheet header diletakkan di BODY panel, di bawah navbar — persis di tempat halaman CCTV menaruhnya. **TERVERIFIKASI** kedua levelnya benar-benar terpisah dan berskala benar: h1 navbar "User Management" 20px dengan kelas `truncate text-xl font-bold`, h1 sheet "User Directory" 18px dengan kelas `text-lg font-bold tracking-wide`, yang latter berada di dalam kartu berbingkai. Search tetap berfungsi dari posisi barunya ("staf" → 2 baris, penghitung "2 of 3", dihapus → 3). Server tidak tersentuh: admin, operator01, staf04. **Catatan harness:** `document.querySelector('h1')` mengembalikan judul **NAVBAR**, bukan sheet header baru, karena `PageHeader` juga merender `<h1>` — probe pertama melaporkan "User Management" dan terlihat seperti perubahannya sama sekali tidak diterapkan. Gunakan `document.querySelectorAll('h1')[1]` di halaman ini
- [x] **"Create user" mustang bisa jalan dari UI — akar masalahnya roleIds bukan integer** (2026-10-04) — Toast error HIRO justru memuat jawabannya, dan saya melewatkannya karena menguji buta: *"The req field is required; The JSON value could not be converted to System.Int32. Path: $.roleIds[0] | LineNumber: 0 | BytePositionInLine: 109."* **PELAJARAN PENTINGNYA:** itu **satu error dengan bayangannya**, bukan dua. Body yang gagal bind membuat parameter `req` jadi null, sehingga ASP.NET **juga** melaporkan "The req field is required" — pesan yang terkenal itu hanyalah gejala turunan. **Penyebab sebenarnya ada di kalimat setelah titik koma.** Saya sudah menguji endpoint create langsung dengan tujuh cara dan semuanya lolos, karena saya mengirim `roleIds: [3]`, angka asli; `USelectMenu` mengirim bentuk lain. **FIX:** helper `normaliseRoleIds()` yang dipakai di create, update, **dan** guard "at least one role" — sehingga pemeriksaan tidak mungkin berbeda dengan yang dikirim — menerima number, string angka, atau objek `{label, value}` utuh, menghapus duplikat, dan **membuang** apa pun yang bukan angka finit, sehingga entri liar menghasilkan error validasi bersih, bukan body yang tidak bisa di-bind. **TIGA CACAT LAINNYA** ikut diperbaiki di pass yang sama, ketiganya ditemukan dengan mengukur, bukan dengan membaca. (1) Field Role adalah field **terakhir** sebelum footer, dan `USelectMenu` itu multiple select sehingga **tetap terbuka** setelah dicentang; karena tak ada apa-apa di bawahnya kecuali tombol, popup-nya terbuka tepat di atas "Create user" dan **menelan klik** — nol request terkirim. Satu field lebih atas, popup-nya membuka ke bawah menimpa input teks biasa dan tidak menutupi satu pun tombol. (2) Reaksi alami terhadap popup yang macet, menekan Escape, **membuang role** yang sudah dicentang, sehingga percobaan kedua gagal dengan "Select at least one role". (3) Modal dibangun ulang ke bentuk persis dialog CCTV (`title`/`description` sebagai prop UModal, UForm di slot `#body`, tombol di dalam form) dan setiap UFormField diberi `name` yang cocok dengan key state, ditambah `@error="onFormError"` — karena `onSubmitWrapper` UForm menjalankan `_validate()` **lebih dulu** dan kalau gagal hanya `emits("error")` **tanpa pernah memanggil `props.onSubmit`**, dan tidak ada yang mendengarkan di sini, sehingga submit yang ditolak terlihat identik dengan tombol mati. **TERVERIFIKASI end-to-end setelah perbaikan:** membuat `zzok(Manager)` lewat UI sungguhan, lalu `zzmulti(Admin+Staff)` dengan mencentang dua role — yang sekaligus menjawab pertanyaan HIRO: **YA, satu user bisa memegang beberapa role** (`AppUser.UserRoles` sebuah koleksi, `CreateUserRequest` menerima `List<int> RoleIds`, select-nya `multiple`, dan `[Authorize(Roles=...)]` membaca semua claim). Ketiga user sekali pakai dihapus (204 ×3); server kembali ke admin, operator01, staf04; CCTV 10 baris, 0 probe. **Catatan:** recorder `window.fetch` tidak membuktikan apa pun di sini — ofetch menangkap `fetch` sebelum patch, sehingga request asli tidak terlihat; hanya respons server yang bisa diandalkan
- [x] **Toggle Status tidak bisa menonaktifkan Admin aktif terakhir** (2026-10-04) — HIRO bertanya *"bagaimana kalau akun administrator deactivated?"*; setelah saya jelaskan lockout-nya dan menawarkan tiga lapis, ia memilih yang UI saja: *"ya disable saja toggle inactive user untuk administrator"*. **LOCKOUT-nya, diukur dari kode bukan dikira-kira:** `/api/users` dijaga `[Authorize(Roles = "Admin")]` jadi hanya Admin yang bisa menyalakan kembali; cek login di AuthController adalah `if (user is null || !user.IsActive || !BCrypt.Verify(...))` jadi user inactive tidak bisa masuk; dan **tidak ada guard admin-terakhir di mana pun** — grep UsersController untuk "last"/"Last" kosong. Jadi menonaktifkan Admin aktif terakhir mengunci seluruh akun admin secara permanen, hanya bisa dipulihkan dengan edit database manual. UI bisa menyebabkannya tanpa suara, karena tombol hapus disembunyikan untuk `admin` tapi switch Status **tidak punya guard sama sekali**. Dua detail Worse yang ditemukan sambil menyelidiki: pesan gagal login adalah `Username atau password salah` — **string yang sama persis** dengan password salah, jadi admin tidak akan pernah tahu penyebab sebenarnya; dan JWT-nya **sepenuhnya stateless** (tidak ada hook `OnTokenValidated` yang consultar DB, `ExpireHours` default 8), jadi menonaktifkan diri sendiri **tidak langsung mengubah apa pun** — akses Admin penuh tetap berlaku sampai token kedaluwarsa. **IMPLEMENTASI:** computed `deactivateBlocked` — true bila akun yang diedit aktif, punya role Admin, dan **tidak ada user lain** yang aktif sekaligus Admin — dengan switch diberi `:disabled` dan penjelasan yang terlihat ("This is the only active Admin. Deactivating it would lock every admin account out, with no one left to switch it back on."). **DIKUNCI PADA "ADMIN AKTIF TERAKHIR", bukan pada username**, supaya pembatasan ini tidak hidup lebih lama daripada alasaneya. **TERVERIFIKASI di keempat kasus, bukan hanya kasus yang diblokir:** admin sendirian → switch checked DAN disabled, help tampil; operator01 (Staff) → checked, enabled, tanpa help; setelah membuat Admin kedua sekali pakai lewat API, **kedua akun admin jadi enabled tanpa help** — membuktikan kondisinya soal "yang terakhir", bukan sekadar soal memegang role; setelah account sekali pakai dihapus (204) guard-nya kembali. `isActive` admin tetap true sepanjang pengujian dan server kembali ke admin, operator01, staf04. **BATASAN JUJUR, juga tercatat di komentar kode:** ini hanya guard UI, jadi API tetap menerima `isActive:false` dari apa pun yang memegang token Admin yang valid — menutup kasus tidak sengaja, bukan kasus sengaja. Guard backend akan jadi perbaikan sebenarnya kalau HIRO mau. **Catatan harness:** meng-Probe "the switch" dengan `[data-state]` di dalam dialog akan mengenai trigger `USelectMenu` lebih dulu dan melaporkan `state: closed` yang menyesatkan; kontrol yang sebenarnya adalah `[role=dialog] [role=switch]`
- [x] **Footer tabel ala CCTV + teks "3 of 3" di sebelah search dihapus** (2026-10-04) — HIRO: *"buat tabel footer nya seperti table cctv access. lalu hapus teks 3 of 3 disebelah kotak search"*. **POIN STRUKTURALNYA**, dan kenapa ini butuh restrukturisasi dan bukan sekadar satu div tambahan: di register CCTV, **border-nya ada di kartu luar**, `overflow-hidden rounded-xl border border-default bg-elevated`, yang membungkus **area scroll (`.logbook-scroll`) dan footer sebagai saudara**. Halaman users sebelumnya menaruh border di container scroll itu sendiri, sehingga footer yang ditambahkan di dalamnya akan ikut ter-scroll bersama baris dan duduk di tepi yang salah. Jadi border dan radius **dipindahkan ke atas** ke kartu luar yang baru, area scroll tetap `max-h-[70vh] overflow-y-auto scrollbar-gutter-stable`, dan footer menjadi anak terakhir kartu. Markup footer persis sama dengan CCTV — `flex items-center justify-between gap-3 border-t border-default bg-default/30 px-4 py-2.5 text-xs text-muted` dengan jumlah di kiri dan `Showing {{ visibleUsers.length }} of {{ users.length }}` di kanan — kecuali kata tunggal/pluralnya **user/users**, sesuai halaman ini. Kartu header sekarang hanya berisi "Registered User" + search + Add User. **Kedua angka di footer mengikuti SEARCH**, tidak pernah total mentah, supaya tidak mungkin berbeda dengan baris di layar — alasan yang sama dengan count kiri CCTV yang mengikuti filternya. **TERVERIFIKASI:** diam "3 users | Showing 3 of 3"; search "staf" → 2 baris dan "2 users | Showing 2 of 3"; search tanpa hasil → "0 users | Showing 0 of 3" (nol yang benar, bukan bug lama CCTV di mana daftar yang terfilter jadi kosong terbaca "1 row / Showing 0 of 1"); dihapus → kembali 3. Dikonfirmasi footer adalah anak dari kartu berbingkai, dan teks "N of M" sudah hilang dari sebelah kotak search. Server tidak tersentuh: admin, operator01, staf04
- [x] **Subheader "Registered User" di halaman User Management** (2026-10-04) — HIRO: *"now remake users page design"*. **Pelajaran besarnya adalah jebakan CSS yang saya alami sendiri:** saya menata avatar dengan aturan scoped `:global(.dark) .users-avatar`, dan **transform scoped-CSS Vue tidak bertahan bila ada `:global()` di depan** — selector-nya runtuh jadi `.dark { background: color-mix(in oklab, var(--ui-primary) 18%, transparent) }` telanjang, yang **match ke elemen `<html>`** dan mewarnai **seluruh dokumen**, sidebar termasuk. Gejalanya sangat membingungkan: `getComputedStyle` pada html melaporkan `oklab(0.786 -0.175 0.079 / 0.18)` translucent oranye-ish sementara setiap elemen anak tetap melaporkan nilai gelap yang benar, dan screenshot `/cctvacc` yang diambil beberapa detik kemudian sempurna — jadi ini terlihat seperti artefak screenshot/transisi, bukan bug. **YANG MEMBUKA:** kueri "aturan mana yang benar-benar match html dan menyetel background", yang mengembalikan tepat satu entri, yaitu aturan `.dark` itu. **ATURAN YANG HARUS DIBAWA: jangan pernah menaruh `:global(...)` di depan selector scoped; dan kalau sebuah screenshot berbeda dengan getComputedStyle, cari aturan yang match elemen dengan nilai odd itu — bukan mengambil ulang screenshot.** Perbaikannya: hapus CSS kustom sepenuhnya dan pakai prop milik `UAvatar` sendiri, `color="primary" variant="soft"`, yang mengikuti aksen secara native tanpa aturan kustom dan tanpa risiko seperti itu. Perubahan desain: identitas kini **satu kolom** — avatar, nama lengkap, dan @username bertumpuk — karena Username dan Full Name sebelumnya dua kolom terpisah, sehingga satu-satunya hal yang benar-benar dikenali orang terbelah di tabel; header sticky uppercase, tabel dibatasi `max-h-[70vh]` dengan scroll sendiri, hover, skeleton loading, dan empty state; pencarian client-side dengan penghitung "N of M"; kolom Created kini menaruh `createdBy` di baris sendiri yang diredupkan, bukan menempel sebelah tanggal tanpa pemisah sehingga keduanya terbaca sebagai satu rentasan. Add/Edit menjadi UModal sungguhan (sebelumnya UCard inline di bawah tabel — penyebabnya slot `UModal #footer` yang menelan `@click` di tombol submit; solved dengan menaruh tombol **di dalam** `UForm`, sama seperti modal CCTV). Delete kehilangan `confirm()` telanjang dan mendapat dialog yang cocok dengan dialog CCTV. **Semua string Indonesia diterjemahkan** sesuai aturan app berbahasa Inggris (`Gagal memuat user`, `Pilih minimal satu role`, `Username tidak bisa diubah`); dead `removeUser` dan `toggleActive` dihapus. `overflow-y-scroll` diganti `overflow-y-auto` + `scrollbar-gutter-stable`: varian `scroll` selalu melukis track, yang dengan hanya tiga user memunculkan scrollbar permanen yang tak berguna. **TERVERIFIKASI:** search "operator" → 1 baris dan penghitung "1 of 3", dihapus → 3; modal edit menampilkan username disabled dengan "Save changes"; dialog delete membaca operator01 / Operator Satu / Staff; ESC menutup tanpa menghapus; baris admin tetap tanpa tombol hapus; server tetap Listed admin, operator01, staf04. **BUKAN BUG, SENGAJA TINGGALKAN:** tombol primary solid menampilkan teks **gelap** di atas hijau terang di dark mode (Create user terukur oklch(0.208) di atas rgb(0,220,130)). Itu `text-inverted` milik Nuxt UI sendiri yang berbalik untuk dark mode, tombol Save Row di CCTV terukur identik, dan mengubahnya akan merusak konsistensi seluruh aplikasi
- [x] **Modal konfirmasi hapus baris di-redesign penuh (dari `confirm()` native ke UModal)** (2026-10-04) — HIRO meminta *"redesign delete row confirmation modal. buat design dan animasi dan transisi smooth yang keren"*. Semula hanya `confirm()` native — dialog abu-abu milik browser, tidak bisa di-style, **tidak menampilkan baris mana** yang akan hilang, danEARCH tidak nyambung di aplikasi bertema. Diganti UModal sungguhan plus ref `showDelete` / `deleteTarget` / `deleting` dan fungsi `askDelete(row)` / `confirmDelete()`. **KEPUTUSAN DESAIN YANG BERARTI:** dialog mengulang **identitas baris** (No, Date, Section, PIC) dalam sebuah *definition list*. Aksi destruktif pada register bernomor harus membuktikan bahwa yang dikonfirmasi adalah baris yang **diamaksud**, dan baris tabelnya sudah tidak terlihat di balik backdrop. Ditambah: sapuan lembut `bg-error/20 blur-3xl` yang merembes dari kanan-atas, dipotong oleh `overflow-hidden` panel itu sendiri (trik yang sama dengan orb welcome dashboard, dikunci ke `error`); piringan bahaya 44px dengan `bg-error/10 ring-1 ring-inset ring-error/25 dark:bg-error/15`; Cancel sebagai neutral ghost dan Delete record sebagai `color="error"` solid dengan `:loading="deleting"`. **SOAL GERAKAN** — ditulis sebagai keyframe CSS biasa, **bukan** pembungkus `<Transition>`, karena elemennya selalu ada begitu UModal me-mount kontennya dan sebuah transition Vue butuh `v-if`/`appear` untuk memicu; menambahkan v-if sekadar untuk timing akan menaruh detail baris di jalur render yang berbeda dari sisa dialog. *Stagger*: ikon scale-in 300ms pada 0ms, judul rise 360ms pada 60ms, subjudul 110ms, daftar identitas 420ms pada 160ms, semuanya pada `cubic-bezier(0.22, 1, 0.36, 1)` yang **monotonik**, dengan sapuan bernapas 0,75→1 opacity dan 1→1,08 skala selama 5,5s mulai 420ms. Semua kurva monotonik — aturan app-wide tanpa scale itu soal **TEKS** (glif yang di-scale ter-raster pada ukuran antara dan terasa lembut, dan kurva non-monotonik bisa menyeret frame akhir menjauh dari posisi diam); keduanya tidak berlaku pada piringan ikon 44px, jadi yang itu boleh scale, tetap pada kurva monotonik agar mendarat persis di tempatnya. `transform` aman meski dialog-nya dipusatkan karena **Tailwind v4]** memancarkan pemusatan sebagai properti `translate` terpisah, bukan `transform`, jadi `transform` anak tidak bisa berkomposisi atau berebut dengan pemusatan induknya. `prefers-reduced-motion` mematikan kelima animasi. **TERVERIFIKASI END-TO-END di record sekali pakai, tidak pernah di data HIRO:** record yang ada dikloning jadi PIC "ZZ Delprobe" / Section "ZZ Del" (nomor otomatis 14), dialognya dibuka, identitas terbaca "No 14, 04 Okt 2026, ZZ Del, ZZ Delprobe", klik Delete record, dialog menutup, baris hilang, tabel kembali ke 10. Kebenaran server setelahnya: total 10, nol baris probe, nomor 4–13 berurutan. ESC menutup tanpa menghapus (10 baris tetap). Pencarian `confirm(` di halaman yang tersaji kini mengembalikan **0 kemunculan**, jadi tidak ada jalur mati yang ditinggalkan
- [x] **Counter tombol Filter jadi ikon sudut, dan UserMenu: menu menutup + Sign Out merah** (2026-10-04) — Dua revisi dari HIRO. **(1) TOMBOL FILTER** — *"user select jangan hilangkan teks Filter. lalu filter Counternya dijadikan icon di atas kanan tombol filter... pastikan jangan ada css yang bergeser"*. **PENYEBAB TEKSNYA HILANG:** `UButton` merender prop `label` ke dalam **DEFAULT slot**, jadi **konten apa pun di default slot akan MENIMPA label**. Markup lama menaruh `UBadge` di slot itu — itulah sebabnya kata "Filter" lenyap begitu ada filter aktif. Dan `ml-1` pada badge berada di baris flex tombol itu sendiri, sehingga aktivasi filter membuat tombol melebar dan mendorong Excel serta Add Record ke samping. **FIX:** `UButton` kini dibungkus `<div class="relative inline-flex">` dengan label dibiarkan utuh, dan counternya adalah **saudara yang diposisikan absolut** — `-right-1.5 -top-1.5`, 18×18, `bg-primary text-inverted ring-2 ring-elevated`, dengan marker class stabil `infra-filter-count`. Karena keluar dari flow, tombol kini **identik di setiap jumlah**: terukur `filterW 81px, filterX 921, excelX 1010` dengan 0, 1, dan 2 filter aktif, dan label terbaca "Filter" di ketiganya. Badge sengaja menonjol 6px dari sudut kanan atas dan memakai `ring` supaya terbaca **melayang di atas** tombol, bukan seperti takahan. Enter/leave opacity + translateY saja, tanpa scale, sejalan dengan sisa aplikasi. **(2) USERMENU** — *"setelah user pilih mode Light atau dark, close context menu nya. lalu font Sign Out buat warna merah dan sesuaikan warna efek hovernya"*. Ditambah `const menuOpen = ref(false)` yang di-bind sebagai `v-model:open` pada UDropdownMenu, di-set false di onSelect Light maupun Dark. Sign Out kini membawa `class: 'text-error data-highlighted:text-error data-[state=open]:text-error [&_svg]:text-error data-highlighted:before:bg-error/10'` — perlu karena kelas bawaan vendor adalah `text-default data-highlighted:text-highlighted` dengan ikon depan `text-dimmed group-data-highlighted:text-default`, jadi tanpa override item akan menjadi pucat saat hover dan kehilangan makna destruktifnya tepat saat kursor berada di atasnya. `[&_svg]` diperlukan karena ikon punya kelas warna sendiri yang menang secara spesifisitas. **TERVERIFIKASI:** warna Sign Out saat diam `oklch(0.704 0.191 22.216)` (merah), saat hover tetap merah dengan latar merah lembut `oklab(0.704 0.177 0.072 / 0.1)`; memilih Dark menutup menu dan menerapkan mode gelap, memilih Light menutup menu dan menerapkan mode terang, lalu gelap dipulihkan. Filter dibiarkan kosong, 10 baris utuh. Catatan harness: `tabular-nums` juga dipakai kolom angka tabel, sehingga probe "badge" dengan kelas itu memberi false positive — makanya saya buat kelas `infra-filter-count` khusus, yang memang praktik lebih baik
- [x] **Scrollbar tabel CCTV yang tak terlihat di dark mode — penyebabnya token yang TIDAK ADA** (2026-10-04) — HIRO melaporkan **"srollbar pada table list saat dark mode kurang terlihat jelas"**. Dengan membaca nilai terhitung alih-alih menebak, ditemukan **DUA cacat, bukan satu**. **(1)** Thumb dideklarasikan `background: var(--ui-border-strong)`, dan **`--ui-border-strong` TIDAK DIDEFINISIKAN DI MANA PUN** di Nuxt UI v4 — nama yang sebenarnya `--ui-border-muted` dan `--ui-border-accented`. `var()` yang tak ter-resolve membuat **seluruh deklarasi tidak valid**, sehingga thumb tidak melukis warna sama sekali. Yang krusial: **rule-nya tetap ter-compile**, itu sebabnya tidak ada yang tampak rusak di dev-tools — dia hanya tidak merender apa pun. **(2)** Fallback Firefox memakai `--ui-border`, yang di dark resolve ke `oklch(27.9% 0.041 260.031)` — **nilai yang sama persis** dengan `--ui-bg-elevated`, yaitu permukaan tempat scrollbar berada. Thumb yang dilukis dengan warna yang sama dengan latar-benef部分是 **tidak terlihat secara konstruktsi** di tema mana pun. **Yang kedua inilah penyebab sebenarnya**, dan ia akan tetap ada kalau hanya cacat pertama yang diperbaiki. **FIX:** thumb sekarang `--ui-text-dimmed` (dark: oklch(55,4%), jauh di atas permukaan 27,9%), hover `--ui-text-muted`, dan override `.dark` menaikkan tint track (14% vs 10% color-mix) serta hover ke `--ui-text-highlighted`. Firefox mendapat pemisahan dark/light yang sama lewat `scrollbar-color`, karena ia mengabaikan rule `::-webkit` sepenuhnya. Juga saya ganti dari shorthand `background` ke `background-color`, karena **shorthand itu me-reset `background-clip`** ke nilai awal dan akan membatalkan thumb berbentuk pil. **TERVERIFIKASI secara VISUAL, bukan cuma angka:** saya tambah 12 baris sementara agar tabel benar-benar overflow (`scrollHeight 1399 > clientHeight 756`), lalu ambil crop 4× tepi kanan tabel — dark menampilkan pil abu-abu terang yang **jelas terbaca** di atas permukaan navy, light menampilkan pil abu-abu tengah yang terlihat tanpa jadi ramai. Baris probe dihapus (12 × **204**), kembali ke **10 baris milik HIRO**, mode gelap dipulihkan. **PELAJARAN YANG BISA DIPERLUAS:** kalau sebuah scrollbar atau elemen bertema terlihat "tidak terlihat", **baca nilai token yang sudah ter-resolve di elemen itu dan bandingkan dengan permukaan di belakangnya**. `var()` yang invalid **gagal dengan diam-diam** dan tetap meninggalkan rule-nya di stylesheet. Yang juga layak diingat: tabel hanya overflow — jadi hanya menampilkan scrollbar — bila baris cukup banyak untuk melampaui `max-h-[70vh]`, jadi **semua pekerjaan scrollbar wajib diuji dengan baris sementara** atauokerskyutnya terlihat seperti tidak ada yang perlu diperbaiki
- [x] **Brand mark sidebar pakai ikon `streamline-cyber:network` (bukan huruf "IC")** (2026-10-04) — Di `web/app/components/BrandMenu.vue`, `<span>… IC</span>` diganti `<UIcon name="i-streamline-cyber:network" class="size-5" />` di dalam badge `size-8 bg-primary rounded-lg` yang sama; class `font-bold` dihapus karena memang untuk hurufnya. **TERVERIFIKASI rendering-nya — dan, yang lebih penting, bahwaTetap jalan OFFLINE,** karena project ini tidak bisa bergantung pada Iconify API. `nuxt.config.ts` menetapkan `clientBundle: { scan: true, size: 200000 }` sehingga ikon yang dirujuk di source **di-resolve saat BUILD time** lalu di-embed, dengan `clientBundleFallback: ''` sehingga **tidak pernah** diambil dari `api.iconify.design` saat runtime; komentar di sana menyatakan terang bahwa server kantor 10.89.6.237 tidak punya internet dan fetch runtime akan membuat **setiap ikon lenyap tanpa jejak**. Dikonfirmasi dengan inspeksi: span ikon membawa `class="iconify i-streamline-cyber:network size-5"` dan dilukis lewat **CSS mask** yang nilainya berupa `data:image/svg+xml,…` sepanjang **601 karakter** — di-embed, bukan di-fetch. Satu-satunya resource yang cocok `/iconify/` adalah dev server lokal yang menyajikan modul bundel. **YANG PERLU DIINGAT UNTUK NANTI:** `streamline` **bukan** collection yang terpasang lokal (hanya `@iconify-json/lucide`), jadi ikon ini di-bundle dari jaringan oleh mesin **build**, bukan dibaca dari `node_modules`. Itu aman untuk build di mesin ini, tetapi `npm install` di mesin tanpa internet tidak akan bisa me-resolve-nya. Kalau ikon ini suatu saat hilang, **cek dulu budget `size` clientBundle** (sekarang 200000) — overrun dropping ikon secara senyap. **Dua hal yang membuang waktu dan sebaiknya tidak diulang:** **(1)** endpoint `.svg` milik Iconify API mengembalikan **HTTP 403 untuk SEMUA ikon** dari mesin ini, termasuk `lucide:network` yang jelas ada — jadi 403 di sana **bukan bukti ikon tidak ada**; hanya halaman yang sudah ter-render yang jadi bukti. Endpoint `?prefix=`collection bekerja dan mengonfirmasi collection `streamline-cyber` ada dengan **500 ikon**, meski hanya mengembalikan metadata, bukan daftar nama. **(2)** Percobaan pertama saya menulis namanya `i-streamline-cyber-network` (dash, tanpa titik dua) dan **tetap tergambar**, menyelesaikan ke ikon yang sama — karena semua ikon lain di codebase memakai bentuk dash (`i-lucide-plus`) sebab lucide adalah collection default. Saya tetap mengubahnya ke bentuk kanonik dengan titik dua agar source **persis** seperti yang HIRO minta
- [x] **Avatar sambutan punya glowing breath effect** (2026-10-04) — HIRO meminta **"buat avatarnya punya glowing breath effect"**. Glow-nya diletakkan pada **wrapper `span` baru** di sekeliling `UAvatar`, **bukan** pada avatar itu sendiri, dan itu-load-bearing bukan sekadar estetika: avatar memakai `ring-4 ring-primary/15`, dan **ring Tailwind diimplementasikan sebagai `box-shadow`** — jadi menganimasikan `box-shadow` di avatar akan **menghapus ring itu sejak frame pertama** denyut. Wrapper punya kotak sendiri, sehingga glow bernapas mengelilingi ring yang tetap utuh. `.infra-avatar-glow` menjalankan `infra-breathe` selama **4,5s** dengan easing simetris `cubic-bezier(0.4, 0, 0.6, 1)` sehingga tarikan dan hembusan sama lama dan loop-nya **tidak punya sambungan yang terlihat**; keyframes menganimasikan cincin spread dekat (0,25rem 16% → 0,3rem 28%) ditambah bloom luar (0 spread/0% → blur 26px di 42%). **WARNA TIDAK DI-HARDCOD** — memakai `color-mix(in oklab, var(--ui-primary) N%, transparent)`, variabel yang sama dengan bintang dan orb glow, jadi halo **mengikuti aksen user otomatis**; hex literal akan jadi satu-satunya bagian banner ini yang tidak ikut tema. **TERVERIFIKASI lewat rekaman rAF:** **133 nilai `box-shadow` berbeda di 133 frame** selama 2,2s — jadi benar-benar bergerak tiap frame, bukan berkedip. Ganti aksen lewat UserMenu sungguhan terkonfirmasi: hijau → violet → rose → hijau, warna halo mengikuti tiap langkah. `prefers-reduced-motion` menghentikan denyut dan meninggalkan **halo statis** alih-alih menghilangkan glow-nya, supaya cincin aksen tetap terbaca sebagai hal yang disengaja; terverifikasi lewat `cdp Emulation.setEmulatedMedia`, `animationName` terbaca `none` dan shadow **identik byte-per-byte setelah 1,5s**. **DUA BUG SAYA SENDIRI YANG LAYAK DICATAT:** **(1) Uji reduced-motion pertama saya GAGAL** dan hampir saya kirim begitu saja: saya men-*patch* file dengan tool `patch()`, lalu **langsung menulis ulang file yang sama** dari variabel Python yang diambil **sebelum** patch itu — sehingga edit-nya tertimpa diam-diam dan guard-nya tidak pernah ada. Petunjuknya: reduced motion tetap melaporkan `animationName 'infra-breathe'`. Pelajaran: kalau satu gilir既能 patch file sekaligus menulisnya wholesale, **baca ulang file setelahnya dan pastikan perubahannya ada di DISK**. **(2) Red herring yang saya kejar dulu:** `box-shadow` terhitung pada avatar terbaca `rgba(0,0,0,0) 0px 0px 0px 0px` tiga kali padahal `--tw-ring-shadow` terdefinisi benar — **terlihat seperti ring-nya musnah**. Crop 3× avatar memperlihatkan ring-nya **tergambar jelas**, jadi serialisasi computed value untuk multi-layer `color-mix` shadow memang tidak bisa dipercaya; **konfirmasi secara visual sebelum bertindak** atas sebuah `box-shadow` terhitung
- [x] **Glow aksen lembut dari template nuxt.dev ditambahkan ke WelcomeBanner** (2026-10-04) — HIRO meminta **"tambahkan warna gradient soft nya seperti template yang saya tunjukkan"**. **DIUKUR DULU DI REFERENSI, dan temuannya mengoreksi sebuah asumsi: TIDAK ADA CSS gradient sama sekali di changelog-template.nuxt.dev.** Memindai seluruh elemen untuk `backgroundImage` yang mengandung "gradient", dan seluruh `::before`/`::after`, hasilnya **kosong**. Yang menghasilkan cahaya lembut itu merely **lingkaran biasa**: `<div class="absolute -right-1/2 z-[-1] rounded-full bg-primary blur-[300px] size-60 sm:size-100 transform -translate-y-1/2 top-1/2">` — terukur **400×400px** pada lebar 1920, background `rgb(0,220,130)` (primary tema), `filter: blur(300px)`, border-radius efektif lingkaran penuh, `z-index: -1`, terpusat vertikal. Jadi "gradient" itu **murni falloff blur dari cakram warna aksen pekat**. **SATU PENYIMPANGAN YANG SENGAJA:** referensi memakai `-right-1/2`, yang berarti `right: -50%` **DARI CONTAINING BLOCK**, jadi itu hanya berfungsi karena panel hero-nya (terukur 1249px) jauh lebih lebar dari orb 400px — overhang-nya saya ukur 625px. Banner sambutan jauh lebih sempit (terukur **1008px**), jadi `-right-1/2` akan menempatkan orb **seluruhnya di luar** banner dan ter-clip jadi tidak terlihat. Karena itu offset-nya diberikan dalam **piksel**: `right-[-120px] size-[420px] top-1/2 -translate-y-1/2 rounded-full bg-primary blur-[300px]`. `overflow-hidden` milik banner sendiri yang melakukan clipping — dan justru itulah yang membuatnya terbaca sebagai cahaya yang **merembes masuk dari tepi kanan**, bukan gumpalan melayang. Orb diletakkan di dalam wrapper dekoratif yang sudah ada (`absolute inset-0`, `pointer-events-none`, `overflow-hidden`, `z-0`) **sebelum** v-for bintang, sehingga bintang tergambar di atas glow. `bg-primary` adalah token semantik, jadi mengikuti aksen user. **TERVERIFIKASI** dengan mengganti aksen lewat UserMenu sungguhan dan membaca **orb DAN bintang** di setiap langkah: hijau `rgb(0,220,130)` → violet `oklch(0.702 0.183 293.541)` → amber `oklch(0.828 0.189 84.429)`, **langsung dan bersamaan**, tanpa reload dan tanpa JS saya. Dikembalikan ke hijau; cookie `infra-cap.theme` kembali green/slate, mode gelap tidak berubah; setelah reload **46 bintang** dan glow tetap `rgb(0,220,130)`
- [x] **Background WelcomeBanner jadi starfield twinkling seperti hero panel nuxt.dev** (2026-10-04) — HIRO meminta background sambutan welcome pada Dashboard dibuat seperti efek `section.relative.isolate...` di https://changelog-template.nuxt.dev/, **dengan syarat warna aksen harus ikut berubah saat user mengganti tema**. Saya **tidak menebak** efeknya — saya membuka situs referensi di browser dan **mengukur** elemen yang dia tunjuk. Temuan: section itu sendiri `background: transparent` dan `background-image: none`, jadi seluruh visualnya datang dari lapisan anak `<div class="absolute inset-0 pointer-events-none z-[-1] overflow-hidden">` yang memuat **50** span `.star`. Tiap bintang adalah lingkaran kecil: `width/height: var(--star-size)` terukur **1,04–3,00px**, `border-radius: 50%`, `background-color: var(--ui-primary)`, `transform: translate(-50%,-50%)`, `animation: twinkle 2s ease-in-out infinite` dengan delay acak per bintang terukur **0,93–4,88s**, dan keyframes-nya **opacity-saja**: `0%,100% { opacity: 0.2 } 50% { opacity: 1 }`. Dua blob blur aksen lama di `WelcomeBanner.vue` diganti **46 bintang** dengan konstruksi yang sama persis. **DUA DETAIL YANG BERARTI:** **(1) WARNA** — semua bintang memakai `var(--ui-primary)`, persis seperti referensinya; itu variabel yang ditulis ulang Nuxt UI setiap kali user mengganti aksen, jadi **tidak ada warna hard-coded** di mana pun. **TERBUKTI dengan benar-benar mengganti aksen lewat UserMenu sungguhan:** background terhitung bintang berubah dari `rgb(0, 220, 130)` menjadi `oklch(0.702 0.183 293.541)` **saat itu juga** begitu violet dipilih — **tanpa reload dan tanpa JS saya involvement** — dan bertahan setelah reload lewat cookie `infra-cap.theme`; lalu dikembalikan ke hijau. **(2) SEED-nya DIKUNCI** — posisi bintang dihasilkan dari PRNG mulberry32 ber-seed (20261004), bukan `Math.random`, karena posisi dihitung di `setup()` yang jalan di server untuk SSR **lalu lagi** di browser saat hydration; `Math.random` akan menghasilkan field berbeda tiap kali dan memicu hydration mismatch. Terverifikasi stabil lintas reload: tiga bintang pertama di `76,37%,85,15% / 27,45%,73,95% / 54,11%,4,85%`. Animasi **opacity-saja** dengan sengaja, seperti referensi — menganimasikan transform atau size akan me-raster ulang 46 elemen tiap frame tanpa imbalan visual. `prefers-reduced-motion` menghentikan kedipan tetapi bintang tetap terlihat pada opacity tetap 0,55 (terverifikasi lewat `cdp Emulation.setEmulatedMedia`, `animationName` menjadi `none`) — bukan dihilangkan, supaya banner tetap bertekstur. Bentuk wrapper persis mengikuti referensi (`absolute inset-0`, `pointer-events-none`, `overflow-hidden`) dengan konten dipindah ke `z-10`
- [x] **"Clear all" di popover filter sekarang MENUTUP popover** (2026-10-04) — HIRO meminta **"ketika user klik clear popup filter close"**. `web/app/components/LogbookFilterPopover.vue` dapat state lokal `const open = ref(false)` yang di-bind sebagai `v-model:open` pada UPopover-nya — sebelumnya UPopover berjalan dengan state internal saja sehingga tidak bisa ditutup secara programatis. Handler baru `clearAll()` melakukan `emit('clear')` lalu `open.value = false`, dan tombol Clear all memanggil handler itu alih-alih emit langsung. Ini **sengaja mengecualikan** Clear all dari aturan komponen yang popover **tetap terbuka** setelah kontrol lain dipakai supaya beberapa filter bisa digabung tanpa membuka ulang — setelah semuanya dibersihkan tidak ada lagi yang perlu digabung, dan panel kosong yang melayang di atas tabel yang pulih terlihat seperti kliknya tidak kena. **TERVERIFIKASI:** setelah memilih Today, popover tetap terbuka (baris 10 → 6, chip "Date: 2026-10-04 → 2026-10-04"); klik Clear all **di dalam** popover menutupnya dan mengembalikan 10 baris dengan chip kosong. Membuka ulang berfungsi dan sorotan preset kembali ke "All time" dengan benar. **CEK REGRESI PENTING setelah menambah `v-model:open`**, karena mengikatnya bisa merusak dismiss milik popover itu sendiri — klik pointer nyata di luar pada (700,700) **tetap** menutupnya, dan tombol **Escape** juga tetap menutupnya. Tombol Clear all terpisah di baris chip (di luar popover) tidak terganggu dan tetap mengembalikan 10 baris. **Catatan harness yang layak diingat:** `document.body.click()` adalah **false negative** untuk menguji dismiss popover — ia melaporkan popover masih terbuka padahal klik `cdp Input.dispatchMouseEvent` yang sungguhan di batch yang sama sudah menutupnya; selalu uji dismiss dengan rangkaian pointer nyata. Filter dan search dibiarkan kosong; 10 baris utuh
- [x] **Sinkronisasi memory ronde kedua, 2026-10-04** — `MEMORY.md` masih di 68% dan **tidak disentuh** sejak sinkron pertama, padahal sekitar sepuluh pelajaran menumpuk selama sisa sesi. **Ditambahkan ke MEMORY:** **(1) Disiplin scope** — pakai mekanisme tersempit yang memperbaiki gejala; theme override global `dashboardPanel` ditolak HIRO karena membocorkan scrollbar ke tiga halaman lain, jadi gejala per-halaman harus pakai `:ui` per-instance. **(2) Slot vendor tanpa `data-slot`** — body `dashboardPanel` memang tidak punya, dan itulah justru pemicu saya tergoda memakai override global; kontrol yang tidak punya elemen DOM sendiri (trigger `UButton` yang butuh cincin merah milik `UInput`) butuh **prop khusus**, bukan `:ui`. **(3) Entri harness ditulis ulang** untuk menyerap tiga jebakan baru: variabel `window` dari `browser_exec` sebelumnya **tidak bertahan** melewati `Page.reload` (menyvakan 404 saat hapus), dan yang paling penting — **halaman kosong dengan HTTP 200** yang disebabkan revert ter-skrip saya sendiri yang menjatuhkan kurung penutup `defineAppConfig`; kelas kegagalan itu didiagnosis dengan `git diff` dan `document.querySelector('#__nuxt').children.length`, **tidak pernah** dengan HTTP status. **Dipangkas:** entri jebakan INFRA-CAP ditulis ulang sekitar **45% lebih pendek** — enam jebakan dan bukti pentingnya dipertahankan, penjelasan panjang dibuang, karena write-up lengkapnya sudah ada di `fact_store` dan `MEMORY.md` diinjeksi ke **setiap** turn sehingga budget karakternya adalah sumber daya langka. **Ditambahkan ke USER:** garis keras HIRO antara bug per-halaman dan sisa aplikasi, serta pembedaan yang dia buat antara **"hide"** dan **"delete"** — "bisa di hide aja ... jangan di delete" berarti menekan **tampilan** scrollbar sambil mempertahankan panel tetap bisa digulir, dan dua kata itu tidak bisa dipertukarkan
- [x] **Scrollbar body halaman CCTV disembunyikan, tapi tetap bisa scroll** (2026-10-04) — HIRO meminta **"ok sekarang bisa di hide aja gak scrollbar pada body page cctvacc, jangan di delete"**. `:ui` pada `UDashboardPanel` milik cctvacc menjadi `body: 'cctv-panel-body overflow-y-scroll scrollbar-gutter-stable'`, dan style block non-scoped halaman menyembunyikan **tampilan** bar-nya pada `.cctv-panel-body`: `scrollbar-width: none` plus `-ms-overflow-style: none` untuk Firefox/Edge lama, dan `::-webkit-scrollbar { width: 0; height: 0 }` dengan track serta thumb transparan untuk Chrome/Edge. **Kedua keluarga properti itu perlu**, karena browser yang tidak mendukung keduanya tetap akan menggambar scrollbar. `overflow-y-scroll` **sengaja dipertahankan** — panel body tetap menjadi region yang benar-benar bisa di-scroll, dan wheel, keyboard, serta trackpad tetap berfungsi; hanya **tampilannya** yang ditekan, dan itulah arti "jangan di delete" dari HIRO. Ini justru membuat **fix flicker makin kuat**, bukan lemah: scrollbar selebar nol tidak memakan ruang layout, sehingga gutter terukur turun dari **15px menjadi 0px** — artinya lebar konten tidak mungkin berubah sama sekali. **TERVERIFIKASI:** panel body cctvacc terbaca `hasClass true, overflowY scroll, scrollbarWidth none, gutter stable, reservedPx 0`; Dashboard, User Management, dan Handover semuanya masih `hasCctvClass false, overflowY auto, scrollbarWidth auto`, jadi perubahan ini mustahil bocor. **SCROLLING TETAP JALAN — dibuktikan, bukan diasumsikan:** dengan 10 baris sementara ditambahkan (total 20) dan jendela diperpendek ke **1440×620** supaya panel benar-benar overflow (`scrollHeight 619 > clientHeight 556`), satu peristiwa wheel nyata memindahkan `scrollTop` dari 0 ke **63** — yang adalah tepat nilai maksimum (619−556), jadi panel ter-scroll sampai bawah, dan screenshot memperlihatkan panel sudah bergeser dengan **tidak ada scrollbar tergambar sama sekali**. Catatan: panel **tidak** overflow di 1920×1080 berapa pun jumlah baris, karena tabel dibatasi `max-h-[70vh]` sehingga tinggi konten panel konstan; jalur scroll hanya aktif di jendela pendek. Baris probe dihapus (10 × **204**), kembali ke **10 baris milik HIRO**, filter dan search dibiarkan kosong
- [x] **Fix scrollbar diFOKUSKAN ke halaman CCTV saja** (2026-10-04) — koreksi HIRO: **"waduh kenapa jadi muncul scrollbar disetiap page? yang terjadi flicker hanya di page cctvacc, harusnya lu fokus di page tersebut saja jangan mengubah tampilan page lain"**. **Dia benar:** saya memperbaiki secara global lewat theme override `dashboardPanel` di `app.config.ts`, dan itu membuat scrollbar terlihat permanen juga di Dashboard, User Management, dan Handover — tiga halaman yang tidak pernah punya bug itu. **Dua perubahan global dikembalikan:** blok `dashboardPanel` di `web/app/app.config.ts` (kembali hanya colors + button) dan `html { scrollbar-gutter: stable }` di `web/app/assets/css/main.css` (dihapus). Fix sekarang **per-instance di halaman cctvacc saja**: `<UDashboardPanel :ui="{ body: 'overflow-y-scroll scrollbar-gutter-stable' }">` di `web/app/pages/logbook/cctvacc.vue`. `:ui` bersifat **per instance**, jadi secara struktural tidak bisa bocor seperti theme override. **TERVERIFIKASI scope-nya persis benar:** CCTV Access membaca `overflowY=scroll gutter=stable reserved=15px`, sedangkan Dashboard, User Management, dan Handover semuanya membaca `overflowY=auto gutter=auto` (bawaan vendor), `html scrollbar-gutter` kembali `auto`, dan scrollbar dokumen terukur 0. Dashboard dan User Management saya screenshot untuk memastikan tidak ada strip. CCTV Access tetap berfungsi penuh: toolbar `Filter / Excel / Add Record`, chip Today menyaring 10 baris jadi 6 dengan chip "Date: 2026-10-04 → 2026-10-04", Clear all mengembalikan 10 baris. **PELAJARAN:** pakai mekanisme paling sempit lebih dulu. Theme override di `app.config.ts` adalah jawaban "memperbaiki semuanya sekaligus" — dan itu **insting yang salah** kalau gejalanya spesifik per halaman, karena diam-diam mengubah visual **setiap** layar. **KERUSAKAN SAYA SENDIRI YANG LAYAK DICATAT:** revert `app.config.ts` yang saya skrip Rebuild file itu dengan operasi string yang **menjatuhkan tanda kurung penutup `defineAppConfig`**, sehingga tertinggal `... }\n}` alih-alih `... }\n})`. **Seluruh aplikasi berhenti mount** — `#__nuxt` punya 0 anak dan `__NUXT_DATA__` hanya 28 karakter — padahal `/login` tetap mengembalikan **HTTP 200**, jadi pengecekan status code terlihat sehat. Gejalanya halaman benar-benar kosong tanpa satu pun input, yang terlihat seperti masalah browser atau server, bukan error sintaks. Ketemu lewat `git diff`, bukan dengan menebak. Aplikasi web gagal **SENGAJA** seperti ini: selalu diff file konfigurasi yang diedit tangan, dan setelah memperbaiki halaman kosong periksa `document.querySelector('#__nuxt').children.length` alih-alih memercayai HTTP status
- [x] **Sumber sebenarnya kedipan scrollbar: BODY `UDashboardPanel`, bukan tabel** (2026-10-04) — HIRO akhirnya **menyebut elemennya sendiri**: `#dashboard-panel-v-0-8-0 > div.flex.flex-col.gap-4.sm\:gap-6.flex-1.overflow-y-auto.p-4.sm\:p-6`, plus syarat pemicunya — terjadi begitu tabel **melewati 9 record** dan tabel itu sendiri punya scrollbar. Itu adalah scroll container milik panel, `flex-1 overflow-y-auto`. Dua perbaikan saya sebelumnya (scrollbar-gutter pada container tabel, dan pada `html`) **tidak mungkin menyentuhnya**, karena dia bukan salah satunya. **Terukur sebelum fix:** panel body punya `overflowY auto`, `scrollbarGutter auto`, `scrollHeight 583 > clientHeight 505`, dan scrollbar hidup **15px**. Saat filter mengubah tinggi konten sehingga melintasi ambang itu, scrollbar 15px panel datang-pergi, lebar body berubah, dan seluruh konten halaman meluncur kiri-kanan — persis gejala yang HIRO laporkan. **FIX, global bukan per halaman:** slot `dashboardPanel.body` milik vendor **tidak punya atribut `data-slot`**, jadi tidak bisa ditarget dari CSS halaman tanpa mengikat diri ke string class-nya; **override theme Nuxt UI di `web/app/app.config.ts`** adalah cara yang didukung framework, dan itu memperbaiki **semua panel sekaligus**. Override mengganti slot string menjadi `... flex-1 overflow-y-scroll p-4 sm:p-6 scrollbar-gutter-stable`. **Keduanya perlu, dan justru itu pelajaran dari dua ronde sebelumnya:** `scrollbar-gutter-stable` mereservasi 15px sehingga **tidak ada yang BERGERAK**, tapi tidak menghentikan scrollbar **BERKEDIP**; `overflow-y-scroll` (bukan `auto`) menggambar track secara permanen sehingga tidak bisa muncul-hilang. Terverifikasi terpasang di keempat panel (Dashboard, CCTV Access, User Management, Handover) dengan `overflowY: scroll, scrollbarGutter: stable`. **BATASAN JUJUR: SAYA TIDAK BERAPA-REPRODUKSI KEDIPANNYA DI LOKAL SAMA SEKALI.** Saya membuat 9 baris sementara sampai 18 baris, lalu melakukan A/B dengan menyuntik style runtime yang mengembalikan `scrollbar-gutter` ke `auto` — gutter panel tetap **15px** dan div dalam tetap **x=232**, **baik dengan maupun tanpa** fix, karena Chromium headless ini memakai **overlay scrollbar** yang tidak memakan ruang layout sehingga bug-nya tidak terlihat secara konstruktsi di sini. Fix-nya adalah obat standar yang benar dan angkanya mengonfirmasi sudah terpasang, tetapi **konfirmasi visual harus dilakukan di Chrome Windows milik HIRO** yang memakai scrollbar klasik. Catatan harness: variabel `window` yang di-set oleh `browser_exec` sebelumnya **tidak bertahan** melewati `Page.reload`, yang memicuMiles 404 saat hapus — selalu ambil ulang id entity setelah reload. Baris probe sudah dihapus (9 × **204**) dan tabel kembali ke **9 baris milik HIRO**
- [x] **Kedipan scrollbar itu sendiri dihilangkan, bukan hanya geser layout** (2026-10-04) — HIRO melaporkan scrollbar **"masih muncul sesaat lalu menghilang"** pada chip Today, select Section, dan select PIC Name. **Dia benar:** `scrollbar-gutter: stable` hanya mencegah 15px itu diambil/dikembalikan — itu **tidak** mencegah thumb muncul dan lenyap saat jumlah baris melintasi ambang 70vh. **FIX-nya membuat track selalu digambar:** `overflow-auto` pada container tabel diganti menjadi `overflow-y-scroll` + `overflow-x-auto`, **dikerjakan sebagai utility Tailwind di atribut `class`**, bukan sebagai deklarasi `overflow-y` di dalam CSS halaman — selector kelas biasa seri dengan `.overflow-auto` milik Tailwind pada spesifisitas (0,1,0) lalu kalah pada urutan sumber, jebakan yang sama seperti temuan `-translate-x-1/2` tadi. Jadi track scrollbar kini selalu mereservi ruangnya berapa pun jumlah baris. Styling scrollbar di halaman yang sama: track **12px**, track transparan, thumb `--ui-border-strong` dengan border transparan 2px sehingga thumb terlihat setebal 8px, hover `--ui-text-dimmed`, ditambah `scrollbar-width: thin` / `scrollbar-color` untuk Firefox. Versi pertama memakai border 3px di track 10px sehingga hanya menyisakan 4px — crop 2× memperlihatkan itu praktis tak terlihat, dan itu **menukar kedipan dengan user tidak tahu tabel bisa digulir**, WHICH adalah trade yang salah. **BATASAN LINGKUNGAN UJI SAYA:** Chromium headless di sini memakai **overlay scrollbar**, sehingga thumb tidak muncul di screenshot dan `::-webkit-scrollbar` diabaikan untuk layout (dideklarasikan 12px, `offsetWidth - clientWidth` tetap mengukur 10). Jadi saya **TIDAK bisa** mengonfirmasi thumb secara visual di sini; di Chrome Windows milik HIRO track-nya adalah scrollbar klasik yang memakan ruang layout dan akan terlihat. Yang bisa diverifikasi — dan sudah — adalah bahwa **tidak ada yang bergerak**. **VERIFIKASI FINAL di 1920×1080** lintas ketiga skenario yang disebut HIRO (chip Today, select Section, select PIC Name) plus Clear all dan mengetik di search: gutter dalam terpaku di satu nilai, kolom PIC SIGN terpaku di satu nilai (**1074**), gutter dokumen **0** sepanjang, jumlah baris berubah 12→7, 12→1, dan kembali — **STABLE di semua**
- [x] **Flicker scrollbar saat filter mengubah jumlah baris — dihilangkan** (2026-10-04) — HIRO melaporkan **"ketika saya klik chip Today, ada scrollbar flicker di luar tabel / pada bagian kanan layar"**. **AKAR MASALAHNYA, direproduksi dan diukur bukan ditebak:** tabel berada di dalam `.max-h-[70vh] overflow-auto` (kini `.logbook-scroll`). Rekaman saat klik Today memberi `t=0ms innerScrollbar=15px, PIC SIGN x=1079`, lalu `t=281ms innerScrollbar=0px, PIC SIGN x=1086`. Saat filter menyusutkan baris di bawah 70vh, **scrollbar di dalam hilang, container jadi 15px lebih LEBAR**, dan karena kolomnya `table-fixed` dengan persentase, seluruh kolom **berbagi ulang** — jadi seluruh grid meluncur sideways dalam satu frame; di tepi kanan layar itu terlihat sebagai scrollbar yang berkedip lenyap. Catatan: bug ini hanya muncul bila baris cukup banyak untuk menggulir; dengan segelintir baris dia tidak terlihat sama sekali. **FIX:** `scrollbar-gutter: stable` di **dua** tempat. `.logbook-scroll { scrollbar-gutter: stable }` di cctvacc.vue mereservasi gutter dalam secara permanen, dan `html { scrollbar-gutter: stable }` di `web/app/assets/css/main.css` melakukan yang sama untuk scrollbar **dokumen**, yang berganti-ganti setiap kali baris chip filter tumbuh dan menyusut (terukur 0 → 38px) pada jendela yang tingginya mendekati tinggi konten. Scrollbar tetap muncul dan hilang seperlunya — hanya saja tidak lagi menggeser apa pun. **TERVERIFIKASI di 1920×1080:** kolom PIC SIGN bertahan tepat di **x=1071** lintas Today, This month, This week, All time, Clear all, dan mengetik di search, dengan gutter dalam terpaku di **15px** di semua kasus (STABLE di enam skenario, sebelumnya melompat 7px). Juga diverifikasi di **1440×900, 1440×760, dan 1440×640**: kolom x tetap **839** di ketiganya, scrollbar dokumen 0 → 0 sepanjang. Filter, search, dan chip dibiarkan kosong; 12 baris utuh
- [x] **Animasi modal diperhalus berdasarkan pengukuran velocity** (2026-10-04) — HIRO meminta **"buat lebih smooth animasinya"**. Perbaikannya datang dari **MENGUKUR profil kecepatan**, bukan menebak angka. Yang terekam frame-by-frame dari versi pertama — semuanya tidak terlihat oleh mata: (1) opacity mencapai **1,00 di t=284ms** sementara dialog masih bergerak sampai **t=468ms**, jadi selama **184ms** konten meluncur **tanpa fade** pendukungnya; (2) kurva posisi `cubic-bezier(0.34, 1.36, 0.52, 1)` punya **y1 > 1**, jadi overshoot ke −0,52px lalu butuh **134ms lagi** untuk bergoyang balik ke nol — **melintas lalu menggantung di target itulah yang terbaca sebagai "belum settle"**; (3) kecepatannya **tidak monotonik** (−2,26, −2,07, **−3,40**, −1,34 px/frame) — ada lonjakan percepatan di tengah gerakan; (4) kurva per-field `cubic-bezier(0.22, 1, 0.36, 1)` punya kemiringan awal `1/0,22 = 4,5`, sehingga field yang bangun **melompat 0,23 opacity dalam SATU frame**. **FIX:** posisi dan fade kini menjadi **dua animasi terpisah dengan kurva dan durasi berbeda**, sehingga fade selesai sementara slide masih melambat. Semua kurva menjaga setiap titik kontrol y di bawah 1, yang menjamin gerak **monotonik** — settle, bukan bergoyang. `cubic-bezier(0.3, 0, 0.2, 1)` dipakai untuk kedua track posisi: kemiringan awal nol (tanpa jerk di frame pertama) dan kemiringan akhir nol (tanpa snap di frame terakhir), dengan puncak di tengah. Keluar **sengaja dipercepat** (`cubic-bezier(0.4, 0, 1, 1)`), sehingga modal pergi tegas, bukan menggantung. **TERVERIFIKASI setelah:** kecepatan dialog `0,00 → −0,08 → −0,27 → −0,52 → −0,81 → −1,09 → −1,30 → −1,35 (puncak) → −1,27 → −1,15 → −1,00 → −0,85 → −0,73 → −0,62 → −0,54 → −0,46 → −0,40 → −0,33 → −0,28 → −0,24 → −0,20 → −0,16` — monotonik, tanpa overshoot, tanpa spike; fade selesai di **t=362ms** sementara slide berjalan sampai ~440ms, jadi **fade mendahului slide**. Opasitas field naik progresif `0,003 → 0,032 → 0,102 → 0,221 → 0,384 → 0,553 → 0,696 → 0,805 → 0,884 → 0,938` dan lompatan terburuk per frame turun dari **0,230 → 0,169**. Total urutan justru **lebih pendek sekaligus lebih halus**: delay stagger dirapatkan dari 40/85/130/175/220/265/300ms menjadi **0/38/76/114/150/182/210ms**, sehingga field terakhir selesai di 530ms, bukan 600ms. Pemusatan tetap utuh (centreX 632 = pusat viewport, `translate: -50% -50%` dengan `transform matrix(1,0,0,1,0,0)` saat diam) dan semua field mencapai opacity 1. **ATURAN UMUM:** kurva springy yang overshoot terasa hidup sendirian, tetapi di dalam dialog terbaca ceroboh karena tidak ada elemen lain di layar yang mengalihkan perhatian dari goyangnya. Simpan overshoot untuk elemen dekoratif kecil (bounce panel User, yang memang HIRO minta) dan jadikan dialog selalu monotonik
- [x] **Reveal halus pada modal New/Edit Record** (2026-10-04) — HIRO meminta **"add effect motion smooth reveal pada komponen modal new record"**. Dibuat sebagai CSS di `web/app/pages/logbook/cctvacc.vue`, dengan dua marker class yang diteruskan dari template: `cctv-record-modal` pada UModal lewat `:ui="{ content: 'sm:max-w-4xl cctv-record-modal' }"` dan `cctv-record-grid` pada grid 3 kolom form. **Dua lapis:** dialognya sendiri `cctv-modal-reveal` (opacity 0→1 + translateY 12px→0, 340ms, `cubic-bezier(0.34, 1.36, 0.52, 1)` sehingga kurvanya sedikit overshoot) plus `cctv-modal-dismiss` yang lebih cepat saat menutup; lalu field-fieldnya **stagger** masuk sesuai urutan baca lewat `cctv-row-reveal` dengan delay 40/85/130/175/220/265/300ms dan `animation-fill-mode: both` sehingga tiap field menunggu di posisi awal sampai gilirannya. **FAKTA KRITIS, diukur bukan diasumsikan, dan itulah yang membuat ini aman:** vendor memusatkan dialog ini dengan `left-1/2 top-1/2 -translate-x-1/2 -translate-y-1/2`, dan **Tailwind v4 men.emit itu sebagai properti `translate` yang berdiri sendiri** — computed style-nya `translate: -50% -50%` dengan `transform: none`. Jadi menganimasikan `transform` itu **berkomposisi (compose) dengan** `translate`, bukan menimpanya, sehingga dialog tetap terpusat di setiap frame. Kalau pemusatannya memakai bentuk `transform` yang lama, keyframe yang sama akan melempar dialog ke sudut kiri atas. **Hanya translate + opacity, tidak pernah scale**, demi alasan re-rasterisasi/ghost text yang sama seperti bounce panel User; spring-nya datang dari kurva. Untuk mengalahkan utility vendor `data-[state=open]:animate-[scale-in_200ms...]` yang spesifisitasnya (0,2,0), selector-nya sengaja membawa **tiga komponen**: `.cctv-record-modal[data-slot='content'][data-state='open']` = (0,3,0), sehingga transisi vendor **tidak pernah dimatikan** dan timing focus-trap-nya tetap terjaga. CSS-nya diletakkan di dalam `<style>` non-scoped yang sudah ada, karena UModal teleport ke body dan aturan scoped tidak akan pernah sampai ke elemen content. `prefers-reduced-motion` dan print sama-sama membatalkan animasinya. **TERVERIFIKASI lewat rekaman rAF:** dialog opacity 0→1 dengan translateY `12 → 9,76 → 7,71 → 5,85 → 4,26 → 2,91 → 1,83 → 0,98 → 0,35 → −0,08 → −0,34` (overshoot sungguhan) sementara **`centreX` tetap 632 di setiap frame** — bukti pemusatan selamat; opasitas field terekam `0/0/0/0/0 → 0.14/0/0/0/0 → 0.67/0.21/0/0/0 → 0.84/0.58/0.04/0/0 → 0.98/0.95/0.87/0.66/0.19`, stagger yang bersih. Edit Row memakai UModal yang sama dan mendapat animasi yang sama. Data tidak disentuh: 12 baris, search dan filter dibiarkan kosong. **JEBAKAN HARNESS YANG BIKIN 500 DI SINI:** menambahkan CSS di akhir file `.vue` yang sudah diakhiri `<style>` akan meletakkannya **DI LUAR** block itu dan Vite gagal dengan "Failed to fetch dynamically imported module" — halamannya hanya menampilkan `h1` bertuliskan "500". Selalu selipkan **sebelum** `</style>`. Catatan lain: regex seperti `<style[^>]*>` memberi false positive bila sebuah komentar CSS menyebut teks literal `<style>`
- [x] **Sinkronisasi memory 2026-10-04** — `MEMORY.md` (lapisan yang **diinjeksi tiap turn**) dan `USER` sama-sama **belum disentuh** sepanjang sesi ini; semua turn sebelumnya hanya menyinkronkan `fact_store` + `PROJECT-SUMMARY.md`, yaitu lapisan deep-recall dan cadangan. Perintah "update memory" HIRO促使 pengisian lapisan yang tiap turn ikut terbaca juga. **Yang ditambahkan ke MEMORY:** enam jebakan INFRA-CAP yang tidak boleh dimunculkan lagi — search **tidak boleh** pernah mencocokkan kolom tanda tangan base64; auto-kapitalisasi **tidak boleh** menyentuh `/login` dan `/users`; persentase pada `<th>` hanya hint sehingga wajib `table-fixed` + `<colgroup>`; lebar popover bersarang milik **div panel dalam**; Tailwind v4 tidak menghasilkan utilitas `fill-*` semantik; API membatasi `pageSize` ke 500. Juga aturan **ukur di resolusi asli 1920** sebelum menyatakan perbaikan layout beres, dan aturan **"kebetulan yang cocok dengan gejala yang diharapkan bukanlah tes yang lulus"**; catatan pemulihan daemon browser serta rAF-recorder dan `innerText` yang melaporkan huruf besar; dan entri current-state yang menyebut route, toolbar `Filter | Excel | Add Record`, 为什么 `@media print` sengaja dipertahankan setelah tombol Print dihapus, satu computed `visibleRows` dipakai bersama oleh tabel/filter/export, dan route hapus `/api/records/{entityId}/{recordId}`. **Yang ditambahkan ke USER:** laporan bug satu-dua kata dalam bahasa Indonesia ("ngawur", "bahaya!", "masih sama") adalah **diagnosis literal** yang layak dijalankan sampai ke akar masalah — dan HIRO membedakan dead code dari kode yang kehilangan pemanggil
- [x] **Search cctvacc memperbaiki diri: tidak lagi mencocokkan base64 tanda tangan** (2026-10-04): tidak lagi mencocokkan base64 tanda tangan** (2026-10-04) — HIRO melaporkan hasil search **"masih ngawur"**. **BUG-nya, dibuktikan terhadap data nyata HIRO bukan ditebak:** `visibleRows` menyaring baris dengan `JSON.stringify(r.values).toLowerCase().includes(q)`, dan `r.values` memuat **kedua kolom tanda tangan sebagai data-URL PNG base64** sepanjang kurang lebih 2000 karakter masing-masing. Jadi pencarian itu **mencocokkan base64-nya sendiri**. Diukur sebelum/sesudah pada 12 baris miliknya: `sya` mengembalikan **4 baris** bukan 1 (Syaifuloh), `06` mengembalikan **10** bukan 2, dan yang paling menentukan `zzz` mengembalikan **2 baris padahal seharusnya NOL** — `zzz` tidak mungkin ada di field mana pun, jadi dua hasil itu murni derau tanda tangan. **Yang memperburuk:** search juga memanggil ulang API dengan debounce 300ms (`watch(search)` → `loadRows()` dengan param `search`) sementara computed menyaring ulang baris yang sama di klien — jadi **setiap ketikan mengunduh ulang seluruh register** termasuk ±4KB base64 per baris, dan dua request yang berlomba bisa mendarat tidak berurutan sehingga meninggalkan baris basi di layar. **Catatan penting: pencarian di server justru benar sejak awal** — `DynamicRecordService.ListAsync` hanya mencari field `IsSearchable` bertipe Text/TextArea/Email — jadi yang rusak hanya sisi klien. **FIX:** (1) `NON_SEARCHABLE = new Set(['tanda_pemohon','tanda_isd'])` plus `searchHaystack(values)` yang menyambung hanya nilai field nyata, melewati null/undefined; (2) `watch(search)` beserta bolak-balik ke API **dihapus** — search kini computed di klien seperti filter, jadi instan, tanpa payload, dan tidak bisa balapan; (3) komentar yang menyesatkan diperbaiki: halaman meminta `pageSize: 1000` tetapi `DynamicRecordService` membatasi ke `1..500`, jadi sebenarnya ia diam-diam mendapat 500; komentar sekarang menyebut 500 sebagai batas keras dan menyuruh menaikkan batas API lebih dulu bila register tumbuh melampaui itu. **TERVERIFIKASI:** `jono`→1, `sya`→1 (sebelumnya 4), `zzz`→**0** (sebelumnya 2), `06`→2 dan kedua hasilnya dikonfirmasi benar-benar baris **06 Okt** (Syaifuloh/Blasting, Kanri/ISD), `stacking`→2 (Rosmiwati, Ngizzatuloh), `ngizz`→1. Mengetik 5 karakter kini Issuing **NOL** fetch call (sebelumnya satu unduhan register penuh per jeda). Mengosongkan search mengembalikan 12 baris dengan footer "12 rows / Showing 12 of 12", dan Filter popover tetap bekerja mandiri ("This month" → 7 baris dengan chip "Date: 2026-10-01 → 2026-10-04"); filter dibiarkan kosong. Catatan harness: saat daemon browser macet dengan `PermissionError` di `bu-default.port`, jalankan `taskkill chrome.exe` dan `msedge.exe` lalu hapus file port tersebut
- [x] **Tombol Print dihapus, Add Record dan Excel diswap** (2026-10-04) — HIRO: **"hapus tombol print saya tidak butuh hapus juga codenya biar tidak meninggalkan deadcode. lalu swap posisi tombol add record dan excel"**. Toolbar sekarang **Filter | Excel | Add Record** — "Excel" tetap `soft` supaya keduanya masih terbaca sebagai satu kelompok, dan aksi utama Add Record berakhir paling kanan di tempat mata mendarat terakhir. Fungsi `printSheet()` dihapus bersama tombolnya; pencarian menyeluruh `printSheet`, `i-lucide-printer`, dan `label="Print"` di `web/app` sekarang mengembalikan **nihil**. **PEMBEDAAN PENTING yang saya angkat dan HIRO setujui: blok CSS `@media print` DIPERTAHANKAN dan itu BUKAN dead code.** Aturan itu tetap membentuk lembar untuk **Ctrl+P** yang dipicu browser — aplikasinya saja yang tidak lagi menawarkan tombolnya. Menghapus aturan tersebut akan membuat Ctrl+P mengeluarkan tabel **terpotong dan tanpa garis**, yaitu regresi nyata yang dibayar tanpa imbalan. Tersisa **empat** blok `@media print` dan semuanya bearsa: mematikan animasi untuk print/reduced-motion, guard `filter: none` agar tinta putih-di-kertas-putih tidak tercetak kosong, pentralisasi `.print:scroll-area` / `.print:sticky-head`, serta `@page` A4 landscape plus grid hitam solid. **TERVERIFIKASI:** urutan toolbar terbaca **Filter / Excel / Add Record**, tidak ada tombol Print, tidak ada ikon printer di DOM, tabel tetap ter-render, dan **export Excel tetap berfungsi setelah dipindah** (blob ter-intercept **81.587 byte**, MIME spreadsheet benar, ZIP magic `PK\x03\x04`) sehingga pemindahannya tidak merusak handler-nya
- [x] **DatePicker bertema dipakai juga di form Add/Edit Record** (2026-10-04) — HIRO meminta datepicker pada form add/edit record adapt sama dengan yang di filter. `UInput type="date"` di field Date modal diganti `<DatePicker v-model="form.tanggal" name="tanggal" placeholder="Pick a date" :invalid="fieldInvalid('tanggal')" />`. v-model berupa `yyyy-mm-dd` polos yang **persis sama** dengan bentuk `form.tanggal` yang sudah ada, jadi tidak ada plumbing tanggal yang berubah dan API tetap menerima `2026-10-20T00:00:00`. DatePicker mendapat prop baru `invalid?: boolean` yang memasang **cincin merah yang sama** dengan field wajib lainnya, karena trigger `UButton` tidak bisa menerima `:ui="{ base: 'ring-2 ring-error' }"` seperti `UInput`. **Picker terbuka di dalam modal tanpa meluber:** panel terukur **256×318** di y=198 dengan `panelBottom 516` vs `modalBottom 536` pada viewport 1280×569 — jadi sepenuhnya di dalam dialog; bahaya **popover bersarang** yang pernah menimpa TimePicker **tidak terulang**, karena DatePicker sudah meletakkan lebarnya di panel dalam. **TERVERIFIKASI END-TO-END ke API sungguhan, bukan dikira-kira:** Create dengan tanggal 12 Okt 2026 tersimpan dan kembali dari `/api/records` sebagai `tanggal "2026-10-12T00:00:00"` dengan `nomor "12"` otomatis dan kedua tanda tangan tersimpan (1934 / 1938 karakter); tabel merender "12 Okt 2026". Edit terbuka ter-prefill "12 Oct 2026", diubah ke 20 Okt tersimpan `"2026-10-20T00:00:00"`, **nomor "12" dipertahankan** (auto-number tersembunyi) dan kedua tanda tangan **utuh tidak berubah**. Validasi wajib tetap jalan meskipun DatePicker tidak merender hidden input: dengan tanggal dikosongkan peringatan berbunyi **"These fields are required: Date, Section, Employee No, PIC Name, Purpose / Details, PIC Sign, ISD Sign"** — **Date masuk daftar**, dan trigger-nya membawa cincin merah. Baris uji lalu dihapus; kembali ke **11 baris milik HIRO** (Ismedra, Gunawan, Simbol, Rosmiwati, Poki, Ayu, Kanri, Ngizzatuloh, Jono, Riswantod, Mahmudin). Dua jebakan harness yang layak diingat: route hapus adalah `/api/records/{entityId}/{recordId}` — memanggil `/api/records/{recordId}` mengembalikan **405**; dan header hari DatePicker di DOM tertulis "Mo Tu We" tetapi `innerText` melaporkannya **HURUF BESAR** oleh CSS, jadi pilih kalender yang terbuka lewat `div.w-64` di dalam `[data-slot=content]`, jangan mencocokkan huruf hari
- [x] **Auto-kapitalisasi DILARANG di `/login` dan `/users`** (2026-10-04) — koreksi eksplisit HIRO: **"jangan terapkan plugin ini pada halaman login dan user management. bahaya!"** Dia benar, dan saya terlalu longgar saat mengirimnya lebih dulu — saya Luck describing risikonya sebagai sekadar teoretis karena **"login tetap berhasil"**. Ditambahkan `EXCLUDED_PATHS = ['/login', '/users']` di `web/app/plugins/autocapitalize.client.ts`, diperiksa di awal handler `input` lewat `window.location.pathname`, cocok persis atau prefix subpath. **KENAPA KESELURUHAN HALAMAN, bukan opt-out per field:** kedua halaman itu deals dengan **IDENTITAS**, bukan prosa, dan username adalah **kredensial**, bukan keterangan. Di `/users` bahayanya adalah **kerusakan data**, bukan解决方法 kosmetik — mengapitalkan di sana berarti membuat user "budi" akan tersimpan **"Budi"**, dan sejak itu orang itu tidak bisa login dengan username yang diberikan. Di `/login` artinya aplikasi berhenti membandingkan yang diketik dengan yang tersimpan — yang kebetulan jalan hanya karena API kebetulan membandingkan username case-insensitive, dan itu **kebetulan, bukan jaminan**. Mengecualikan seluruh halaman sekaligus juga menutupi field apa pun yang ditambahkan ke kedua layar itu di kemudian hari, yang tidak bisa dijamin atribut `data-no-capitalize` per-field. **TERVERIFIKASI setelah perubahan:** username `/login` `budi santoso` tetap huruf kecil dan login dengan `admin` berhasil — jadi formnya kini mengirim persis seperti diketik; panel Add `/users` username `budi`, nama lengkap `siti aminah`, email `budi@corp.id` semuanya tetap huruf kecil; `/logbook/cctvacc` masih kapital seperti biasa (search `final inspection` → `Final inspection`, PIC Name `ngizzatuloh` → `Ngizzatuloh`). Tidak ada yang disimpan saat pengujian. **Pelajaran ke depan:** default-nya mengecualikan permukaan identitas dan kredensial dari perilaku apa pun yang menulis ulang input, tanpa perlu diminta
- [x] **Semua textbox otomatis kapitalkan huruf pertama** (2026-10-04) — HIRO meminta **"untuk semua textbox pada project ini pastikan huruf pertama otomatis convert ke kapital"**. **DIBUAT SEBAGAI DELEGATED LISTENER, BUKAN PER KOMPONEN:** plugin baru `web/app/plugins/autocapitalize.client.ts` memasang **satu** listener `input` di `document` pada fase **capture**. Ini penting karena setiap field teks di project ini adalah `UInput`/`UTextarea` yang merender `<input>` sendiri di dalamnya — helper v-model atau directive per call-site harus ditambahkan satu per satu, dan halaman baru berikutnya akan diam-diam melewatinya. Fase capture dipilih sengaja: huruf pertama diperbaiki **sebelum** handler v-model milik Vue membaca nilainya, sehingga model tidak pernah melihat versi huruf kecil dan tidak ada watcher yang menyala dua kali. **TIGA JEJAK YANG SECARA SENGAJA DIHINDARI, masing-masing terverifikasi di browser:** **(1) PASSWORD DILEWATI** — mengapitalkan password mengubah kredensial dan mengunci user keluar, karena hash BCrypt dibuat dari versi huruf kecil. Terbukti: mengetik `admin@123` tetap `admin@123`. **(2) DATA TERSIMPAN TIDAK PERNAH DITULIS ULANG** — hanya yang diketik *user* yang disentuh. Menulis ulang nilai yang sudah ada akan diam-diam mengganti nama akun (buka Edit pada user "budi", kotaknya menampilkan "Budi", di-save nama stored berubah, dan user itu tidak lagi bisa login dengan nama yang dia kenal). **Terbukti:** membuka Edit pada baris yang tersimpan sebagai `tujuan="biasa quality issue bro"` menampilkan persis string huruf kecil itu, tidak berubah. **(3) EMAIL juga dilewati** selain password, agar `budi@company.local` tidak pernah jadi `Budi@company.local`. Leapatan lain: `url`, `tel`, `number`, `date`, `time`, `datetime-local`, `month`, `week`, `search`, `color`, `range`, `file`, `hidden`. **ESCAPE:** atribut `data-no-capitalize`, dan `autocapitalize="off"/"none"` bawaan dihormati. Dua detail kecil: keystroke dengan `isComposing` diabaikan agar jendela kandidat IME tidak hancur di tengah komposisi; dan karakter yang kapitalnya **berbeda panjang** (`ß` → `SS`, `ﬁ` → `FI`) dibiarkan, karena menulis ulang itu mengubah panjang string — dan вместе itu posisi caret. Selain itu tidak perlu perbaikan caret, karena substitusinya selalu tepat satu karakter. **TERVERIFIKASI:** username login `budi santoso` → `Budi santoso`, dan **MASUK BERHASIL** meski field mengirim `Admin` alih-alih `admin` — ini membuktikan API membandingkan username secara **case-insensitive**, layak diingat kalau itu suatu saat berubah. Modal CCTV: `departemen`, `no_pegawai`, `nama_pemohon`, `tujuan` (textarea) dan `pic_isd` semuanya kapital; field tanggal dilewati. Panel User: username → `Operator01`, nama lengkap → `Siti aminah`, password tidak tersentuh, email tidak tersentuh. **Tidak ada yang disimpan saat pengujian** — tabel CCTV dan users dibiarkan persis seperti semula
- [x] **Kolom tanda tangan baru benar-benar sama di semua lebar layar** (2026-10-04) — HIRO melaporkan PIC Sign masih terlihat lebih lebar. **Akar masalahnya ternyata `table-fixed`.** Dengan layout **auto** bawaan, `w-[n%]` pada setiap `<th>` itu hanya **hint**, dan browser membagi sisa ruang **tidak rata**. Terbukti: **identik** di viewport sempit 1280px (132/132) tetapi **175px vs 132px** di layar kantor 1920px — padahal keduanya sama-sama mendeklarasikan `w-[11%]`. Jadi perbaikan chip `min-w` sebelumnya memang terlihat berhasil justru karena **saya mengujinya di viewport sempit**, bukan di resolusi asli HIRO. **Pelajaran: selalu verifikasi lebar kolom di 1920×1080 lewat `cdp Emulation.setDeviceMetricsOverride` sebelum menyatakan perbaikan lebar berhasil.** Fix: `<table class="table-fixed">` + `<colgroup>`. Dengan `table-fixed` persentase jadi otoritatif; karena kedua kolom tanda tangan mendeklarasikan **persentase yang sama**, keduanya diskalakan faktor yang sama dan karena itu **tetap sama persis di semua lebar layar**. **TERVERIFIKASI `diff=0` di 1280 (117/117), 1440 (117/117), 1600 (133/133) dan 1920 (165/165)**, tanpa horizontal overflow dari 1440 ke atas. **Bug yang saya buat sendiri dan langsung tertangkap:** `<colgroup>` pertama berisi **12 `<col>` untuk 11 kolom**, sehingga `Actions` diam-diam dapat 11% bukan 6% dan kolom Start/End Time melebar jadi 142px. Kedua kolom tanda tangan tetap sama di versi itu, tetapi **hanya secara kebetulan** — kesamaan itu bukan hasil yang dirancang. Pelajaran yang layak diingat: **kebetulan yang cocok dengan gejala yang diharapkan bukanlah tes yang lulus — hitung elemennya.** Guard print juga Finally dibuktikan benar-benar aktif dengan menyimulasikan media print lewat `cdp Emulation.setEmulatedMedia`: filter signature `invert(1)` di layar dan `none` di media print, background chip tetap transparan di keduanya, dan kolom tetap 165/165
- [x] **Signature di tabel: tinta dibalik, bukan kertas putih** (2026-10-04) — HIRO **menolak** solusi chip putih: **"saya tidak mau pakai bg-white"**. Pendekatan yang dia minta dan sekarang dipakai: **balik tintanya, bukan kertasnya.** `dark:invert` pada `<img>` = `filter: invert(1)`, yang membalik kanal RGB (hitam → putih) **serta membiarkan kanal ALPHA apa adanya** — jadi sel tetap memakai background tema dan tidak perlu piring putih di belakangnya. **TERVERIFIKASI:** computed `filter` = `invert(1)` di dark dan `none` di light, background chip `rgba(0,0,0,0)` di keduanya, dan screenshot menampilkan tinta putih di atas gelap / hitam di atas terang. Murni presentasi — PNG yang tersimpan tidak disentuh. **KONSEKUENSI PENTING yang saya angkat dan sudah di-guard:** tinta putih di kertas putih itu **tidak terlihat**, sehingga hasil print akan menangkap kolom tanda tangan kosong pada register bertanda tangan — persis kegagalan yang_register ini誕生cipkan untuk cegah. Ditambahkan `@media print { tbody img[alt="signature"] { filter: none !important } }` supaya print selalu memakai tinta hitam asli — sudah diverifikasi ada di stylesheet. **Lebar kolom:** kedua sel tanda tangan kini memakai chip **`w-[108px]` fixed, bukan `min-w`** — persentase pada `<th>` hanya *hint*, sehingga baris yang kebetulan punya tanda tangan ter-render lebih lebar daripada tetangganya yang cuma menampilkan "—". Kedua kolom kini tepat **132px**, di dark maupun light
- [x] **Tiga perbaikan: lebar kolom PIC Sign, tooltip collapse stuck, signature pucat di dark mode** (2026-10-04) — **(1) Kolom tanda tangan terlalu sempit, diukur bukan ditebak:** persentase pada `<th>` itu hanya **hint**, dan kedua kolom tanda tangan sama-sama mendeklarasikan `w-[8%]` padahal hasil render-nya **84px dan 58px** — membuat gambar terjepit hanya **60px**. Fix: `min-w-[104px]` pada chip putih pembungkus `<img>` (jadi dijamin punya ruang/ecara apa pun browser menormalisasi persentasenya), plus kedua kolom dinaikkan ke `w-[11%]` dengan mengambil ruang dari Purpose / Details (22% → 18%, kolom itu paling lega). Sekarang **129px dan 128px** — sama besar, seharusnya begitu dari awal. **(2) Tanda tangan pucat di dark theme:** PNG yang tersimpan adalah **tinta hitam di atas background TRANSPARAN**, karena background putih pada canvas SignaturePad itu CSS — dan CSS tidak ikut ter-*capture* oleh `toDataURL`. Di atas tabel gelap itu tampil sebagai **bercak pucat**, bukan tanda tangan yang terbaca. Fix: tabel sekarang menampilkan tanda tangan di **chip putih** (`bg-white dark:bg-white`), jadi tinta-di-kertas di **kedua tema**, sama seperti pad di form entry. Data tersimpan tidak disentuh sama sekali. **(3) Tooltip tombol collapse stuck di "Expand":** akar masalahnya `:key="bounceKey"` yang me-remount tombol — `MutationObserver` dibuat **sekali** di `onMounted`, jadi sejak remount pertama ia mengawasi node yang sudah **detached**; perubahan `aria-label` pada tombol hidup tidak pernah terlihat, `collapsed` membeku, dan tooltip-nya macet. **Ini mode kegagalan yang sama persis** dengan composable sidebar lama, dan alasan spring dibangun ulang dengan CSS murni: remount + observer tidak bisa digabung. Fix: observer sekarang hidup di callback template-ref `setCollapseBtn` yang **disconnect observer lama dan memasang yang baru ke elemen BARU tiap mount**, ditambah pembacaan ulang `nextTick` karena vendor mungkin menyetel `aria-label` satu tick setelah mount. **TERVERIFIKASI lewat 6 klik berturut-turut:** sidebar 64 → title **"Expand sidebar"**, 208 → **"Collapse sidebar"**, bergantian benar setiap kali
- [x] **Bounce gentle saat panel Add/Edit User tampil** (2026-10-04) — HIRO meminta bounce setelah panel tampil, dengan syarat **"jangan terlalu kuat efeknya"**. Konteks yang perlu diingat: **panel di halaman users itu BUKAN UModal** — melainkan `<UCard v-if="modalOpen" class="mt-6">` inline, dan memang **harus** begitu karena `#footer` slot UModal menelan `@click` tombol submit (terverifikasi: `onclick` null di node hasil render). Sisi buruknya: panel itu **tidak punya transisi sama sekali**, hanya muncul mendadak. Fix: animasi CSS `modal-bounce-in` pada kelas `.modal-bounce`, **300ms**, `translateY(14px) → 0` plus fade opacity. **HANYA TRANSLATE — bounce-nya datang dari kurva back-out yang overshoot** `cubic-bezier(0.34, 1.4, 0.52, 1)`, **bukan** dari scale. Scaling memaksa browser me-raster ulang teks, dan itu persis penyebab bug "ghost text" di sidebar; translate memindahkan piksel yang sudah di-raster, jadi rasa spring-nya sama tetapi teks tetap tajam. Jarak tempuh **14px** dengan overshoot **di bawah 1px** menjaga efeknya lembut — sesuai permintaan HIRO. `prefers-reduced-motion` membatalkannya. **TERVERIFIKASI lewat rekaman rAF pada kedua panel:** Add User `14 → 10,94 → 8,22 → 5,84 → 3,86 → 2,29 → 1,07 → 0,22 → −0,33 → −0,62 → −0,73` (melewati target) lalu settle di `transform: none`; Edit User memakai kurva yang sama dan ter-prefill benar dengan `operator01`. Hanya animasi masuk, tanpa animasi keluar — konsisten dengan keputusan pada baris tabel. Catatan: tombol Edit berikon saja tanpa `aria-label` maupun teks, jadi probe dengan `/Edit/` tidak menemukan apa pun — pilih berdasarkan posisi baris
- [x] **DatePicker kustom menggantikan input date native** (2026-10-04) — HIRO meminta tampilan datepicker di filter yang "keren". Komponen baru `web/app/components/DatePicker.vue`, bahasa desain sama dengan TimePicker: UPopover bertema dengan token semantik Nuxt UI sehingga ikut accent dan mode terang/gelap. **KENAPA BUKAN `<input type="date">`:** kontrol OS itu sama sekali tidak bisa distile, merender chrome browser sendiri plus ikon kalender yang tidak bisa distile, dan di mesin ini menampilkan urutan **US mm/dd/yyyy** padahal lembar kertas ditulis **dd/mm/yyyy**. **Desain:** header dengan prev/next bulan, baris hari kerja mulai **Senin**, grid **42 sel (6 minggu) tetap** supaya kalender tidak berubah tinggi saat paging, hari ini ditandai **ring primary**, dan **kedua ujung rentang diberi isian primary solid dengan hari di antaranya diberi tint** — sehingga rentang From..To terbaca sebagai satu pita, bukan dua tanggal terpisah. v-model berupa `yyyy-mm-dd` polos atau kosong. `parseIso` menyusun tanggal dari bagian **lokal**, alasan yang sama seperti perbaikan form entry: `new Date('2026-10-04')` di-parse sebagai UTC dan jatuh ke hari sebelumnya di WIB. **Dua bug yang ketahuan lewat pengukuran, bukan penglihatan:** (1) `w-64` pada `:_ui` content **diabaikan** karena picker ini **popover bersarang** dan vendor membatasi lebar content popover bersarang — panel keluar hanya **173px**, tiap sel cuma **19,6px** sehingga angka dua digit berdempetan. Fix: lebarkan diletakkan di div panel dalam (`w-64 p-3`) dan content disetel `w-max`. Sesudah fix: panel **256px**, sel **31×32**. (2) sorotan `between` butuh **kedua** ujung rentang, tapi picker From hanya menerima `rangeEnd`, sehingga hari di dalam pita tidak pernah menyala; sekarang kedua picker menerima kedua ujung. **TERVERIFIKASI:** **0** input date native tersisa di halaman; pilih 10 Okt lalu 20 Okt menghasilkan chip "Date: 2026-10-10 → 2026-10-20"; ujung 1 dan 4 solid sementara 2 dan 3 bertint; animasi paging bulan jalan (leave slide `0 → −1,78 → −5,34 → −8,64 → −10,89`, bulan baru masuk dari kanan). Sekalian memperbaiki **bug accessibility** yang saya temukan saat mengecek: karena slot chip harus selalu ada untuk animasi tinggi, label "Filtered by" dan tombol "Clear all" **tetap ada di DOM pada tinggi 0px** — screen reader tetap membacanya dan pengguna keyboard bisa fokus ke tombol yang tak terlihat. `v-if` sekarang diletakkan di **baris dalam**, bukan di slot; track tetap beranimasi karena kelas dan konten berubah dalam update yang sama
- [x] **Tabel tidak lagi melompat saat chip filter muncul** (2026-10-04) — HIRO melaporkan tabel bergeser ke bawah dengan tidak smooth. Baris chip sebelumnya dipakai `v-if` langsung di dalam flow, jadi begitu satu chip muncul tabel langsung terdorong **satu line-height dalam satu frame** — lompatan. **Fix: baris itu selalu ada, hanya TINGGI-nya yang dianimasikan**, lewat `grid-template-rows: 0fr → 1fr` pada wrapper `.chips-slot` (kelas `.is-open` menyetel 1fr) dengan `overflow:hidden; min-height:0` pada `.chips-clip` di dalamnya. Menganimasikan `grid-template-rows` adalah satu-satunya cara **CSS murni** untuk bertransisi ke tinggi konten yang **tidak diketahui**: track-nya menginterpolasi sehingga tabel terdorong secara progresif. `max-height` menuntut angka hard-coded yang langsung rusak begitu chip kedua membungkus ke baris baru; FLIP dengan JavaScript adalah pendekatan pengukuran rapuh yang sudah dua kali menyakitkan di project ini. `min-height:0` pada clip **wajib**, kalau tidak track 0fr tetap menyisakan tinggi intrinsik konten dan tidak pernah menutup. Kurva sama dengan animasi baris: **220ms cubic-bezier(0.22, 1, 0.36, 1)**, dan dibatalkan oleh `@media print` + `prefers-reduced-motion`. **TERVERIFIKASI lewat rekaman rAF** atas tinggi slot dan posisi tabel selama perubahan — baik lewat toggle kelas maupun lewat **jalur UI sungguhan** (klik preset "This month"), dan keduanya menghasilkan jejak yang identik: slot `0→12→21→28→32→34→36→37→38`, tabel `187→199→208→215→219→221→223→224→225`. **Sembilan langkah progresif** dengan ease-out, bukan lompatan tunggal 187→225. ⚠️ **Jebakan pengujian yang saya alami:** tes isolasi pertama saya menghapus `is-open` lalu menambahkannya kembali dua frame kemudian, sehingga slot tidak pernah benar-benar bergerak dan saya sempat menyimpulkan transisinya tidak berjalan. **Untuk menguji transisi, biarkan elemen sudah settle di state awal dulu, baru toggle lalu rekam. Catatan lain: computed `gridTemplateRows` untuk `1fr` terbaca **"38px"** — periksa `0px` vs `38px`, bukan keyword `fr`
- [x] **Animasi smooth saat semua filter di-apply** (2026-10-04) — Baris data dipindahkan ke dalam `<TransitionGroup tag="tbody">` di cctvacc.vue. State **loading** dan **empty** dipisah ke `<tbody>` masing-masing, karena tabel memang mengizinkan beberapa elemen tbody — itulah cara bersih mendapatkan daftar baris ber-key yang bisa dianimasikan tanpa wrapper div yang merusak layout tabel. (Catatan: pemisahan ini sempat menghasilkan **500 "Invalid end tag"** karena saya kehilangan pembuka `<tr>` untuk baris empty-state — selalu periksa seluruh tbody setelah merestrukturisasinya.) **CSS:** enter = opacity 0 + `translateY(-8px)` yang meluruh ke normal; move = FLIP; keduanya **220ms cubic-bezier(0.22, 1, 0.36, 1)**, dilindungi baik oleh blok `@media print` maupun blok `prefers-reduced-motion` yang **membatalkan sepenuhnya** (mengikuti aturan yang sudah dipakai utilitas `.anim-*` di main.css). **TIDAK ada transisi leave, dan itu disengaja** — sebuah `<tr>` yang sedang animasi keluar masih menempati slotnya sampai transisi selesai, sedangkan mencabutnya dari flow dengan `position:absolute` pada baris tabel membuat border dan perataan kolom seluruh tabel berantakan di tengah animasi; menghapusnya seketika sambil baris lain meluncur jauh lebih bersih. **Hanya `transform`, tidak pernah width/height** — aturan yang sama yang dulu menyebabkan bug "ghost text" di sidebar. **TERVERIFIKASI dengan merekam computed transform frame-by-frame lewat `requestAnimationFrame` di dalam halaman**, setelah membuat 4 record sementara (satu baris tidak bisa membuktikan apa pun): **ENTER** `matrix(1,0,0,1,0,-8)` opacity 0 → −5,47 → −3,53 → −2,19 → −1,31 → −0,77 → opacity 1. **MOVE** adalah bukti ter clearest: baris ALPHA yang bertahan meluncur dari **−183px ke 0** melalui −125,4, −81,0, −49,9, −30,0, −17,6, −10,0, −5,47, −2,81, −1,30, −0,51, −0,15, −0,02 — FLIP ease-out yang teksuranya konsisten. Keempat record uji dihapus (204 masing-masing), hanya row milik HIRO yang tersisa. Catatan harness: sampling dengan panggilan `js()` berulang dari Python **terlalu lambat dan sepenuhnya melewatkan** transisi 220ms — pasang perekam rAF di halaman **sebelum** memicu perubahan, lalu baca array-nya
- [x] **Filter jadi auto-apply, toggle Unsigned dihapus, tombol Excel** (2026-10-04) — Empat permintaan HIRO. **(1) Filter SEKARANG LANGSUNG BERLAKU — tidak ada tombol Apply dan tidak ada draft sama sekali.** Setiap kontrol di `LogbookFilterPopover.vue` menulis langsung lewat satu helper `set(key, value)` yang emit `update:modelValue`, dan preset quick-range emit from/to bersamaan. Ini **menghapus satu kelas bug** yang sebelumnya ada di komponen: draft terpisah bisa meleset dari nilai yang sudah diterapkan — persis seperti kasus popover yang pernah menampilkan tanggal lama dan switch ON padahal chip sudah hilang. Sekarang satu state, satu sumber kebenaran, tidak ada yang perlu direkonsiliasi, dan hack "apply on close" ikut hilang. Popover **sengaja tetap terbuka** setelah perubahan supaya beberapa filter bisa digabung tanpa dibuka lagi. **(2) "UNSIGNED ONLY" DIHAPUS** — alasan HIRO masuk akal dan saya tulis sebagai komentar kode: kedua tanda tangan **wajib** di form entry, jadi baris yang salah satunya kosong hanyalah baris yang sedang diisi, dan itu memang tidak seharusnya bisa dicari di dalam register. `unsignedOnly` dihapus dari objek filter, predicate, chip, dan `removeChip`. **(3) Tombol Export Excel → "Excel"** dan diberi `variant="soft"` agar sama dengan Print, sehingga dua aksi "keluarkan data" terbaca sebagai sepasang; Print tetap paling kanan. Urutan toolbar sekarang **Filter | Add Row | Excel | Print**. **TERVERIFIKASI dengan pointer event sungguhan**: klik "This month" langsung memunculkan chip "Date: 2026-10-01 → 2026-10-04" tanpa ada tombol Apply yang ditekan; pilih Section "a" langsung memunculkan chip "Section: a" dan placeholder-nya hilang, juga tanpa ada yang perlu diklik; tidak ada teks "Apply" maupun "Unsigned" di halaman; Clear all mengembalikan chip ke kosong dan tabel ke 1 baris. Filter sengaja saya tinggalkan dalam keadaan kosong agar HIRO membuka halaman dalam keadaan bersih
- [x] **Fix flicker pada filter Section / PIC Name** (2026-10-04) — HIRO melaporkan flicker saat memilih Section / PIC Name. Dua perubahan di `LogbookFilterPopover.vue`: (1) **`value-key=""` dihapus** dari kedua USelect — value-key kosong tidak bermakna untuk array string biasa dan memaksa select membangun ulang daftar opsi tiap update; (2) badan popover diberi **`min-h-[24rem]`** supaya daftar USelect yang terbuka tidak mengubah ukuran panel — panel yang ukurannya ikut isi kontenlah yang membuat seluruh popover melompat. **TERVERIFIKASI dengan mengukur bounding box popover di beberapa frame** saat memilih: `807,145,332,413` di **setiap** frame — sebelum daftar terbuka, saat terbuka, dan tepat setelah memilih. Diuji fungsional dengan 2 record uji (FINANCE/Zeta PIC, HR/Yuri PIC, karena 1 baris tidak cukup untuk menguji dropdown): Section=HR → 1 baris + chip; ditambah PIC=Yuri PIC → tetap 1 baris + chip kedua; kedua record uji dihapus, hanya row milik HIRO yang tersisa. ⚠️ **Pelajaran harness — dan di sini saya sempat salah:** `element.click()` sintetis pada opsi select Reka UI **TIDAK** memilih apa pun — opsi ter-highlight tapi tidak berubah, yang persis seperti kontrol rusak. Yang benar adalah `cdp('Input.dispatchMouseEvent', mousePressed lalu mouseReleased)`. **Sebelum menyalahkan aplikasi, uji ulang dengan pointer sequence sungguhan.** Saya sempat melaporkan ini sebagai "bug kegunaan nyata" dan harus mengoreksi diri sendiri
- [x] **Filter CCTV Log Book** (2026-10-04) — HIRO menyetujui rancangan yang dia ajukan, dan eksekusinya selesai. Komponen baru `web/app/components/LogbookFilterPopover.vue` + state filter di cctvacc.vue. **DESIGN: satu tombol "Filter" dengan badge jumlah filter aktif**, berada di antara Search dan Add Row, membuka popover — **sengaja BUKAN** tiga dropdown inline, karena toolbar sudah membawa Search, Add Row, Export, Print, dan kontrol inline tambahan akan memperkecil tabel di layar 1280px. Isi popover: **Quick range** (All time / Today / This week / This month, minggu mulai Senin), **From/To**, **Section**, **PIC Name** (searchable), switch **Unsigned only**, Clear all / Apply, dan baris informsional **"X of Y rows match"** yang berubah live. **Opsi dropdown diturunkan dari baris yang dimuat** lewat computed `sectionOptions` / `picOptions`, **tidak pernah hard-coded**, jadi daftarnya tidak mungkin basi. **Filtering berjalan di browser atas baris yang sudah dimuat**, bukan server-side: instan, dan tabel, penghitung baris, serta Excel export semuanya membaca **computed `visibleRows` yang sama** sehingga tidak mungkin berbeda pendapat. Konsekuensinya: `loadRows` pageSize dinaikkan **200 → 1000** karena filter bekerja pada himpunan itu; logbook yang lebih besar akan terpotong diam-diam dan filter tampak "kehilangan" baris — sudah ada komentar kode untuk menaikkan lagi. **Filter aktif ditampilkan sebagai chip yang bisa dihapus satu per satu** di bawah toolbar ("Filtered by [Date: x → y] [Section: ISD] … Clear all") memakai utilitas `anim-fade-up`, supaya tampilan saat ini tidak pernah ambigu dan tak ada yang salah print/export karena lupa filter masih aktif. **Tiga bug UX yang saya temukan dari screenshot, bukan dari menguji jalur bahagia:** (1) empty state tetap bilang "No rows yet / Use Add Row…" meski yang terjadi adalah filter menyaring semua — kini **sadar filter** ("No rows match your filter / Adjust or clear the filters to see the rest"); (2) penghitung kiri di footer mencetak total mentah DB sehingga terbaca "1 row / Showing 0 of 1" dan terlihat rusak — kini mengikuti filter; (3) setelah **Clear all**, chip hilang tapi popover masih menampilkan tanggal lama dan switch ON — tiga bagian layar berbeda pendapat; `LogbookFilterPopover` kini memantau `modelValue` dengan `{deep:true}` dan menyinkronkan draft **tanpa syarat** (aman, karena mengedit draft tidak menyentuh modelValue sehingga editan setengah jadi tidak pernah tertimpa). **TERVERIFIKASI**: Unsigned only → 0 baris + chip + badge + empty state benar; preset This month → chip "Date: 2026-10-01 → 2026-10-04"; klik X pada chip menghapus hanya filter itu; Clear all menyetel ulang chip, draft, badge, dan highlight preset sekaligus; Export diblokir "Nothing to export." saat filter menyembunyikan semua baris, dan mengekspor hasil terfilter bila tidak
- [x] **Lebarkan kolom header Excel: EMPLOYEE NO tidak lagi wrap** (2026-10-04) — HIRO melaporkan header "Employee No" wrap ke atas-bawah sehingga tinggi header bertambah. **Penyebabnya ketemu lewat PENGUKURAN, bukan tebakan:** canvas `measureText` dengan Calibri 11 bold, dinormalisasi terhadap lebar "0" (1 satuan lebar kolom Excel ≈ lebar digit), menunjukkan "EMPLOYEE NO" butuh **11,84 satuan** sementara hanya tersedia **12** — margin nol, jadi setiap perbedaan metrik font di Excel sungguhan membuatnya wrap. Itulah intinya: lebar yang terlihat lapang untuk huruf campuran akan **tipis sekali** untuk header UPPERCASE bold. `WIDTHS` baru = `[7,12,11,17,20,36,13,18,18,20,13]` (total 185, sebelumnya 180): EMPLOYEE NO **12 → 17**, dan kelebihannya diambil dari PURPOSE / DETAILS yang kelewat lebar (40 → 36, padahal hanya butuh 15,98). NO 6 → 7, SECTION 10 → 11, kedua kolom SIGN 12 → 13. **Aturan untuk ke depan: ukuran lebar kolom Excel terhadap label UPPERCASE yang diukur dengan font export itu sendiri — jangan pakai penglihatan atau hitungan karakter.** Terverifikasi lewat round-trip ExcelJS pada file hasil generate: tinggi header tetap **26**, widths terbaca `7,12,11,17,20,36,13,18,18,20,13`, 1 baris data, **2 gambar masih tertanam**. Catatan: canvas pengukuran memakai substitute Calibri yang ada di browser, jadi angkanya pendekatan — berguna untuk menangkap kasus nyaris batas seperti 11,84 vs 12, bukan untuk layout piksel-perfect
- [x] **Filter DITUNDA** (2026-10-04) — HIRO meminta menunggu sampai ia puas dengan hasil Excel export dulu. **Belum ada kode filter yang ditulis.** Rencana yang sudah disepakati nanti: tombol "Filter" di sebelah search box (bukan menumpuk dropdown di toolbar yang sudah penuh), isi popover = **Date range** (dengan preset cepat Today / This week / This month / All time), **Section** dropdown, dan **PIC Name** dropdown ber-search; kandidat tambahan **"Unsigned only"** untuk mencari baris yang salah satu tanda tangannya belum ada. Filter aktif ditampilkan sebagai **chip** di bawah toolbar supaya user tahu sedang melihat data tersaring (mencegah salah print/export), dan export otomatis mengikuti filter karena memakai baris yang tampil
- [x] **Fix: cell tanda tangan di Excel export tidak lagi berisi teks base64** (2026-10-04) — HIRO melihat `data:image/png;base64,iVBORw...` muncul di dalam cell PIC Sign / ISD Sign. **Penyebab:** `useExcelExport.ts` menulis nilai **semua** kolom apa adanya ke dalam cell — termasuk kolom tanda tangan, yang nilai tersimpannya memang berupa data-URL — lalu **terpisah** menaruh gambar hasil decode di atasnya. Jadi export berisi keduanya. **Fix: satu guard di pemetaan nilai**, `if (c.sign) return ''`. Gambar adalah isinya; cell tidak membawa teks. **TERBUKTI dengan round-trip, bukan dikira-kira:** export dilakukan dua kali, lalu **kedua file di-parse balik dengan ExcelJS di Node** (script pemeriksa harus berada **di dalam `web/`** agar `require('exceljs')` resolve — script di scratch tidak melihat `web/node_modules`). **SEBELUM:** `leaked data-URL: 2` di row2 col7 dan col11, keduanya diawali `data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAA`. **SESUDAH:** `empty: 2, leaked data-URL: 0`, dengan `IMAGES: 2` sehingga gambarnya tetap utuh. Ukuran file turun **18.939 → 13.971 byte** — itulah base64 yang hilang. Header terkonfirmasi: NO | DATE | SECTION | EMPLOYEE NO | PIC NAME | PURPOSE / DETAILS | PIC SIGN | START TIME | END TIME | PIC BY ISD | ISD SIGN. Pola yang berguna untuk dipakai lagi: mengintercept `URL.createObjectURL` di halaman menangkap blob workbook tanpa menunggu unduhan ke filesystem, dan browser harness **tidak bisa** meng-import bare specifier seperti `'exceljs'` — hanya path yang sudah di-resolve Vite — jadi round-trip lewat Node adalah cara paling andal untuk menguji file hasil generate
- [x] **Export Excel (tombol di samping kiri Print)** (2026-10-04) — **Pilihan library: EXCELJS, bukan SheetJS.** SheetJS tidak bisa meng-embed gambar, dan logbook CCTV itu **register bertanda tangan** — spreadsheet dengan dua kolom kosong bernama "PIC Sign"/"ISD Sign" praktis tidak berguna sebagai bukti audit. ExcelJS 4.4.0 menulis PNG asli ke dalam sheet, sehingga file hasil export ikut membawa tanda tangan. Dibuat `web/app/composables/useExcelExport.ts` dengan `exportLogbookToExcel({rows, columns, sheetTitle, fileName})`. ExcelJS di-load lewat **dynamic import di dalam fungsi** karena ~1MB dan aplikasi diserve dari server kantor — memaksa setiap pengunjungunduhnya hanya ada yang klik Export itu boros. Bentuk row sengaja longgar (`values: Record<string, any>`) supaya bisa dipakai entitas metadata apa pun, bukan hanya CCTV. Styling: header row di-freeze, fill gelap #233D4D sesuai sidebar aplikasi, header uppercase, tinggi baris 46 untuk memberi ruang gambar, dan kolom **NO tetap ikut diekspor** meski disembunyikan di layar ("register tanpa nomor urut bukan register"). Export mencakup **persis baris yang sedang tampil**, sehingga layar dan file tidak mungkin berbeda. **Posisi tombol: Export Excel tepat di KIRI Print**, dengan Print tetap paling kanan supaya posisi yang sudah dihafal tidak berubah. Urutannya Add Row → Export Excel → Print. **TERVERIFIKASI dengan mengintercept `URL.createObjectURL` lalu memeriksa blob-nya**, bukan sekadar menganggap unduhan berhasil: 18.939 byte, MIME spreadsheet yang benar, ZIP magic `PK\x03\x04`, memuat `xl/worksheets/sheet1.xml` **dan** `xl/media/` — bukti gambar tanda tangan benar-benar tertanam. ⚠️ **BELUM diverifikasi: workbook-nya belum dibuka di Excel** untuk memeriksa lebar kolom dan penempatan gambar secara visual — itu masih perlu dilihat manusia
- [x] **SignaturePad bisa MULTIPLE STROKE** (2026-10-04) — Gejala: user menandatangani, lalu klik lagi, **goresan pertama diam-diam terhapus**. Penyebab: `start()` di `web/app/components/SignaturePad.vue` memanggil `c.clearRect(...)` dan set `hasInk = false` pada **setiap pointerdown** — itu memang disengaja, komentar aslinya alasan supaya signature lama tidak muncul di bawah yang baru saat mengedit baris bertanda tangan. Alasan itu salah untuk cara orang menandatangani (nama dulu, lalu tanggal, lalu aksen). **Fix: kedua baris itu dihapus**, goresan sekarang menumpuk. Menghapus total kini jadi tugas **tombol Clear** yang eksplisit. `hasInk` **sengaja tidak** diset di `start()` — ia tetap berubah di `move()` pada piksel pertama, jadi placeholder "Sign here" dan tombol Clear hanya muncul setelah ada tinta sungguhan, dan klik tanpa gerakan tidak mem-export PNG yang tidak berubah. `end()` emit di setiap pointerup, jadi tiap goresan memperbarui data-URL tersimpan. Efek samping yang bagus: mengedit baris yang sudah bertanda tangan sekarang bisa **menambah tanggal di bawah nama yang sudah ada**. **TERVERIFIKASI dengan menghitung piksel alpha**: tiga goresan memberi **239 → 450 → 584** (naik monoton, sebelumnya reset tiap kali); Clear mengembalikan ke **0** dan placeholder muncul lagi; pad dua goresan tersimpan **510 piksel tinta dengan sebaran 36 baris** di PNG yang tersimpan — membuktikan gambar multi-goresan benar-benar tersimpan, bukan sekadar terlihat benar di layar. ⚠️ Catatan Membersihkan: DB punya baris (id 69, PIC "123", section "a") yang **bukan dibuat saya** — itu hasil testing HIRO di browser — jadi sengaja **tidak** saya hapus. Selalu listing baris sebelum menghapus, jangan bulk-clear
- [x] **Semua field CCTV wajib + tanda bintang + footnote + popup peringatan English** (2026-10-04) — Keputusan HIRO: **semua field wajib** (hanya kolom NO tersembunyi yang opsional karena di-generate server). Field wajib: Date, Section, Employee No, PIC Name, Purpose / Details, Start Time, End Time, PIC by ISD, PIC Sign, ISD Sign. Implementasi: array `REQUIRED` (berupa {key,label} urutan form) + ref `showErrors` + fungsi `fieldInvalid(key)`. **Footnote "* Mandatory — all fields must be completed."** ditaruh di **kiri** action bar (baris itu berubah dari `justify-end` ke `justify-between`). **Tiga hal yang perlu diingat:** (1) `required` pada `<UFormField>` dipakai **murni untuk tanda bintang merah** — ia merender `after:content-['*'] after:text-error` pada elemen label, dan **tidak** menempelkan atribut `required` ke input (terverifikasi `input.required === false`); (2) validasi bawaan UForm **dimatikan** dengan `:validate-on="[]"` di `<UForm>`, **dengan sengaja** — kalau dibiarkan, UForm akan memotong alur `@submit` dan menampilkan error per-fieldnya sendiri, dan pemotongan itulah yang membuat Edit dulu diam-diam tidak melakukan apa-apa; (3) `:color="'error'"` pada UInput **TIDAK bekerja** di Nuxt UI v4 — tidak ada atribut `data-color` sama sekali, dan input memakai `border-0` karena **wrapper** yang menggambar border. Yang berhasil adalah `:ui="{ base: 'ring-2 ring-error' }"`. TimePicker dan SignaturePad sama-sama mendapat prop `invalid` dengan efek `ring-2 ring-error`. Pesan peringatan berbahasa Inggris dan menyesuaikan jumlah: *"Date is required. Please complete the highlighted field."* vs *"These fields are required: A, B, C. Please complete all highlighted fields."* Dua pesan lama berbahasa Indonesia ("Purpose / Details wajib diisi.", "PIC Name wajib diisi.") sudah dihapus. **TERVERIFIKASI end-to-end**: dikosongkan 8 field → peringatan menyebut tepat 8 itu → diisi satu per satu → merah hilang bertahap → form lengkap tersimpan dengan kedua tanda tangan, nomor auto, dan waktu terkomposisi; record uji dihapus
- [x] **Marker TimePicker ikut pindah ring** (2026-10-04) — HIRO melaporkan "ring luar masih ada 01, ganti jadi 13". **Ternyata "01" itu BUKAN label ring luar** — label luar di spoke itu memang sudah "13" (terverifikasi: `12,13,14,15,16,17,18,7,8,9,10,11`). Itu **marker pilihan**, yang SELALU digambar di radius luar dan menampilkan nilai terpilih apa adanya. Karena nilai 01 (01:50 pagi) hanya ada di ring **DALAM**, marker-nya melorot ke ring luar dan menutupi label "13" — sehingga terbaca seolah ring luar masih menulis 01. **Fix: marker dan tangan sekarang mengikuti `selRing`** lewat `markerR = computed(() => (hourSelected && selRing === 'inner' ? R_INNER : R))`, dengan ujung tangan `Math.max(markerR - 14, 30)`, dan jari-jari marker 14 -> 13. Terverifikasi: nilai 01 -> jarak marker dari pusat **52** (ring dalam, outer labels terbaca jelas 12,13,14…); tekan spoke luar 2 -> jam **14**, jarak marker **78** (ring luar)
- [x] **Jam TimePicker dibatasi ke jam operasional 07:00-18:00** (2026-10-04) — Aturan bisnis: rekaman CCTV hanya boleh dicari antara jam 07:00 dan 18:00. Dial ditulis ulang sebagai **dua tabel nilai literal** (bukan wajah 12-jam + tebakan AM/PM): `OUTER = [12,13,14,15,16,17,18,7,8,9,10,11]` — dua belas jam kerja, dengan **12 tetap di posisi atas** supaya tata letak jam yang familier tetap terjaga — dan `INNER = [0,1,2,3,4,5,6,19,20,21,22,23]` untuk sisa hari di spoke yang sama. Gabungan keduanya masih mencakup **24 jam penuh**, jadi pencarian di luar jam kerja seperti 03:00 tetap bisa dicatat — hanya bukan tempat pertama yang dikenai jari. **Konsekuensi yang perlu diingat: pemilihan jam sekaranglookup langsung** (`hour = pendingInner ? INNER[i] : OUTER[i]`) dan seluruh logika tebakan AM/PM **dihapus**, sehingga label yang tercetak dan nilai yang tersimpan tidak mungkin lagi berbeda. **Dua bug yang saya buat dan temukan lewat pengukuran, bukan dikira-kira**: (a) patch saya **mengganti** uji per-item `selectedIndex === i - 1` alih-alih menambahkannya, sehingga **seluruh 12 label luar ikut ter-highlight**; (b) `selRing` default-nya 'outer', jadi membuka picker di 01:45 (jam yang hanya ada di ring **DALAM**) tetap menyalakan ring luar. `loadFromModel()` kini menyetel `selRing` dari `OUTER.includes(Number(hour))`. **TERVERIFIKASI dengan menekan spoke sungguhan**: spoke luar 2 -> **14**, spoke dalam 10 -> **22**, tekan menit tetap menutup popover, Start Time terbaca **22:15**
- [x] **Popover TimePicker tidak lagi melewati border bawah modal** (2026-10-04) — Penyebabnya ruang memang kurang: trigger Start Time di y~258, dasar modal 536, jadi tersedia ~278px sementara popover 276px **ditambah** offset 8px. Fix: ritme vertikal dipadatkan (`w-64 pb-2`, kotak jam `pt-3 pb-1`), `sideOffset: 6` + `avoidCollisions` + `collisionPadding: 8`, dan dial dikecilkan ke **`size-[190px]`**. ⚠️ **`size-48` TIDAK ter-generate** oleh build Tailwind project ini — SVG diam-diam jatuh ke lebar parent 256px, jadi untuk diameter dial harus pakai nilai arbitrer seperti `size-[190px]`. **TERVERIFIKASI dengan menyapu tinggi viewport 900/800/720/640/569**: dasar popover selalu **13–14px DI ATAS** dasar modal di semua tinggi
- [x] **`web/restart-dev.ps1` — NUXT_API_PROXY_TARGET itu WAJIB** (2026-10-04) — `web/nuxt.config.ts` hanya memasang proxy Vite dev untuk `/api` **jika env var `NUXT_API_PROXY_TARGET` di-set** (`proxy: process.env.NUXT_API_PROXY_TARGET ? {...} : undefined`). Kalau `npm run dev` dijalankan tanpa itu, SPA tetap normal dimuat tetapi **setiap request /api jatuh ke SPA dan mengembalikan index.html**. Gejalanya menipu: tombol **Sign In tidak melakukan apa-apa tanpa pesan error**, dan `fetch('/api/auth/login')` mengembalikan **status 200 dengan `<!DOCTYPE html>`**, bukan 401 — terlihat seperti handler login rusak, bukan proxy hilang. `web/restart-dev.ps1` sekarang set `NUXT_API_PROXY_TARGET=http://localhost:5099` sekaligus membersihkan `NUXT_APP_BASE_URL`; **pakai script itu** untuk restart dev server, jangan `npm run dev` polos
- [x] **Dial analog disederhanakan: tanpa OK/Cancel/hint, auto-close, ukuran konstan** (2026-10-03) — Permintaan HIRO: hapus teks "Pick the hour/minute", hapus tombol **Cancel** dan **OK**, **popover menutup otomatis** saat menit diklik, dan **ukuran tidak berubah-ubah**. Alur sekarang: buka -> tekan jam -> dial pindah ke menit -> tekan menit -> **popover tutup sendiri**. Setiap pilihan langsung di-`commit()` (emit `update:modelValue`) karena tidak ada tombol OK untuk menundanya; `cancel()` dihapus beserta konsep draft. **Cara ukuran dijaga konstan**: popover dipatok `w-64`, dial `size-52`, dan **ring dalam 24-jam tetap digambar di kedua langkah** — hanya `fill`-nya yang jadi `transparent` saat langkah menit (diverifikasi: fill inner = `rgba(0, 0, 0, 0)`). Sebelumnya ring dalam hanya ada di langkah jam, sehingga langkah menit memakai label lebih kecil pada radius lebih kecil dan seluruh dialog melompat tinggi. Terukur: **256x276 di kedua langkah, dial 208x208, identik**. Interaksi terverifikasi: tekan "14" ring dalam -> langkah menit -> tekan menit 15 -> popover tertutup otomatis, Start Time = **14:15**. Tombol Clear signature dikecilkan 28x28 -> **24x24** (`size-6`, ikon `size-4` -> `size-3.5`, `right-1.5 top-1.5` -> `right-1 top-1`), tetap icon-only + `aria-label`, tetap `bg-elevated` + tint error (bagian itu yang membuatnya kelihatan)
- [x] **TimePicker -> DIAL ANALOG + tombol Clear jadi icon-only** (2026-10-03) — HIRO mengirim gambar referensi time picker analog. **PENTING — Tailwind v4 TIDAK menghasilkan utilitas `fill-*` untuk nama warna semantik Nuxt UI.** Menulis `class="fill-elevated"` / `fill-primary` / `fill-muted` / `fill-default"` pada elemen SVG **diam-diam tidak melakukan apa-apa** dan bentuknya jatuh ke fill default SVG yang **hitam** — Akibatnya dial render sebagai piringan hitam dengan label tak terlihat. Bukti: pemindaian semua stylesheet untuk `.fill-(primary|elevated|muted|default)` = **0 aturan**, sementara `getComputedStyle(circle).fill` = `rgb(0, 0, 0)`. **Fix: bind fill lewat `:style` ke CSS variable Nuxt UI** — `--ui-bg-elevated`, `--ui-text-highlighted`, `--ui-text-dimmed`, `--ui-text-muted`, `--ui-color-primary-500`, `--ui-text-inverted`. Variabel ini ditulis ulang Nuxt UI setiap kali tema/color mode berubah, jadi dial tetap mengikuti accent pilihan user dan mode terang/gelap. **TERVERIFIKASI lewat UserMenu sungguhan**: dark+lime -> face oklch(0.279…), primary rgb(0,193,106); light+**violet** -> face oklch(0.968…), primary oklch(0.606 0.25 292.717), hand stroke sama; lalu dikembalikan ke dark+green. **Desain dial meniru gambar persis**: dua kotak (jam/menit) di atas, **ring LUAR** = wajah 12-jam (12 di atas, lalu 1–11 searah jarum), **ring DALAM** = ekuivalen 24-jam pada spoke yang sama (00 di atas 12, lalu 13–23), tangan dari titik pusat ke posisi terpilih, marker terisi di spoke terpilih, Cancel/OK di kaki. **Ring ganda adalah inti desainnya**: user yang berpikir 24-jam membaca angka 14 di ring dalam sementara jarinya di angka "2" ring luar. **Disambiguasi inner/outer**: pointer handler mengukur jarak dari pusat; hit di dalam `(R_INNER+R)/2` dianggap ring 24-jam dan membalik AM/PM, sedangkan ring luar mempertahankan half yang sedang aktif. Dead zone 14px di sekitar titik pusat. Menit memakai 12 spoke yang sama dengan inkremental 5 menit. Draft disalin dari model saat popover dibuka sehingga Cancel membuang seluruh sesi. **Interaksi terverifikasi**: tekan "14" ring dalam -> hint berubah jadi "Pick the minute", tekan menit 30, OK -> Start Time jadi **14:30**. Catatan: `colorMode.preference` app ini `'dark'`, jadi set cookie `nuxt-color-mode` manual **tidak berpengaruh** — hanya toggle UserMenu yang jalan. **Tombol Clear signature jadi ICON-ONLY** (28x28, `aria-label="Clear signature"`), teks "Clear" dihapus atas permintaan HIRO
- [x] **Polish TimePicker (step 5 menit, close on minute) + tombol Clear signature + hapus subtitle PIC by ISD** (2026-10-03) — (1) **Subtitle "From your account." pada PIC by ISD DIHAPUS** (HIRO). (2) **`minuteStep` default TimePicker 15 -> 5** (HIRO minta "pilihan menit akumulasi 5 menit"); file default-nya 15, bukan 5 — sudah dikonfirmasi dengan membaca file, bukan diasumsikan. **Klik MENIT langsung menutup popover** tanpa harus klik di luar (sesuai permintaan HIRO), sementara klik **JAM tidak** menutup — memang masih harus pilih menit. `commit()` diubah dari `(h, m)` jadi `({h?, m?}, close = false)`. Ditambah: **auto-scroll kolom ke nilai terpilih saat popover dibuka** (`watch(open)` + `data-selected` + scrollTop centering) — tanpa itu roda jam selalu terbuka di 00:00 dan memilih 13:45 berarti menggulir 13 baris setiap kali; serta **header "Selected HH:MM AM/PM"** di atas kolom. Diverifikasi: klik menit 25 -> picker tertutup, Start Time jadi `00:25`; buka lagi -> klik jam 14 -> picker **tetap terbuka**, header jadi `14:25 PM`. (3) **Tombol Clear signature diperjelas** — sebelumnya cuma ikon eraser 14px berwarna `bg-white/90` di atas canvas **putih**, jadi nyaris tak terlihat (warna sama dengan latar!). Sekarang **pill berlabel** `border-error/40 bg-white/95 px-2 py-1 text-[11px] text-error` + ikon + teks "Clear", hover `bg-error hover:text-white`, focus ring, tetap hanya muncul saat ada tinta (`v-if="modelValue"`). Diuji dengan menggambar via PointerEvent sintetis: ada tinta -> tombol muncul & bisa diklik -> diklik -> canvas bersih (alpha 0) -> tombol hilang -> placeholder "Sign here" kembali. Catatan: tombol ini **overlay di sudut kanan atas canvas** (61x26 di pad 124x64) jadi menutup sedikit area tanda tangan — perilaku standar untuk signature pad, tapi kalau HIRO keberatan, pindahkan ke bawah canvas
- [x] **Revisi layout form CCTV + auto-fill + TimePicker + Department->Section** (2026-10-03) — Permintaan HIRO: susunan posisi bagus & profesional, Date otomatis today, Department->**Section** (header tabel **dan DB**), Start/End jadi time picker ("keren", tanpa ketik tanggal, ambil tanggal today otomatis), PIC by ISD otomatis dari user login, PIC Sign & ISD Sign bersebelahan kiri-kanan, dan **pas di modal tanpa scrollbar**. **Layout 4 baris di grid 3 kolom**: (1) Date | Section | Employee No, (2) PIC Name | Start Time | End Time, (3) Purpose / Details full width, (4) PIC by ISD | PIC Sign | ISD Sign. **Tanda tangan bersebelahan** karena masing-masing dapat **satu kolom masing-masing** — sempat dikasih `col-span-2` pada ISD Sign dan itu justru mendorongnya ke baris sendiri. **TimePicker** = komponen baru `web/app/components/TimePicker.vue`: tombol + popover dengan dua roda (jam/menit, step 5 menit), dibangun tangan karena dropdown native `<input type="time">` tidak bisa distyle senada. v-model menyimpan **waktu saja** ("HH:mm"); **tanggal disusun saat save** oleh `composeDateTime()` menjadi `dd/MM/yy HH:mm` (bentuk kertas), jadi mengedit satu field tidak diam-diam menulis ulang field lain. `openEdit` harus **memuris waktu** dari nilai tersimpan sebelum memberikannya ke TimePicker, kalau tidak picker menampilkan seluruh "03/10/26 09:00". **Auto-fill** (semua tetap bisa diedit — auto-filled bukan berarti terkunci): `openCreate` mengisi `tanggal`=today, Start/End=jam sekarang, dan `pic_isd`=`fullName || username` dari `useAuth()`. Helper: `todayIso()` (yyyy-mm-dd **waktu lokal**), `todayDisplay()` (dd/MM/yy), `currentUserName()`. ⚠️ `todayIso()` sengaja pakai komponen tanggal lokal, BUKAN `toISOString().slice(0,10)` yang lama — yang itu memakai UTC dan bisa bergeser sehari. **Department -> Section**: label di `SeedService.cs` **dan** di DB hidup diubah lewat `PUT /api/fields/{id}` (label runtime, jadi **tanpa migrasi**; `name` tetap `departemen`, jumlah field tetap 12). **Tanpa scrollbar**: modal `sm:max-w-4xl` + `body: 'p-4 sm:p-5'`; `UTextarea` butuh `class="w-full"` **selain** `col-span`, kalau tidak dia sizing ke isinya dan mengabaikan span. **TERVERIFIKASI end-to-end**: add -> `tanggal=2026-10-04`, `pic_mulai='04/10/26 13:45'` (tanggal hari ini + waktu pilihan), `pic_isd='Administrator'`, `nomor=1` auto; nol node scrollable di dalam modal; kedua canvas tanda tangan y sama dan x berbeda (benar bersebelahan). Record uji sudah dihapus (total kembali 0)
- [x] **Form Add/Edit CCTV -> UModal + 3 bug nyata ditemukan & diperbaiki** (2026-10-02) — Permintaan HIRO: form jadi modal (bukan panel di bawah tabel), transisi smooth/professional, dan add+edit diuji end-to-end. **BUG 1 — jangan taruh tombol submit di `#footer` slot UModal di codebase ini**: slot itu menelan `@click` (inilah alasan asli formnya tadinya inline panel). Tombol Save/Cancel tetap **di dalam `<UForm>`** pada `#body`. Field area dibungkus `max-h-[52vh] overflow-y-auto` supaya action bar selalu terjangkau tanpa scroll seluruh dialog. **BUG 2 — Edit TIDAK BERFUNGSI sama sekali** (padahal Create jalan, jadiHealthy-looked): (a) `openEdit` menaruh tanggal mentah dari API (`2026-10-03T00:00:00`) ke `<input type="date">` yang hanya menerima `yyyy-mm-dd` dan diam-diam render KOSONG; Date `required` → validasi UForm memblokir submit → modal diam saja. Fix: `form.tanggal = String(form.tanggal ?? '').slice(0, 10)` (`openCreate` sudah melakukan ini manual). (b) `save()` mengirim `nomor: null` **juga saat edit**, padahal komentarnya sendiri bilang jangan — `UpdateAsync` itu merge-only, jadi key yang **di-omit** tidak disentuh, tapi `null` eksplisit **menimpa** nilainya dan kena required+unique → setiap edit gagal "Validation failed". Fix: `if (editing.value) { for (const k of HIDDEN_FIELDS) delete values[k] } else { ... = null }`. **BUG 3 — error save tidak terlihat**: halaman ini pakai banner `toast` ref buatan sendiri (BUKAN `useToast` milik Nuxt UI) yang dirender di dalam dashboard panel, sedangkan `#__nuxt` punya `isolate` → stacking context sendiri, sehingga **z-index anak-anaknya tidak akan pernah bisa naik di atas UModal** yang di-teleport ke sibling body yang lebih akhir. Menaikkan ke z-[60] tidakowler berhasil (terbukti: `elementFromPoint` tetap kena backdrop). Yang berhasil: bungkus dengan `<Teleport to="body">` + `fixed left-1/2 top-20 z-[60]` (top-20 gunaa lewat navbar sticky 64px). **TERVERIFIKASI end-to-end**: create → 10 baris, tersimpan dengan nomor auto "10"; edit → id 65 dan nomor "10" **terjaga**, tanggal terjaga, tabel ter-update; toast error kini terbaca di atas modal yang terbuka. Sekalian dibenersih satu teks Indonesia nyisa di `SignaturePad.vue` ("Tanda tangan di sini" -> "Sign here"). Ditambah `api/run-tests.ps1` yang membaca password admin dari `appsettings.json` (`Seed.AdminUsername`/`Seed.AdminPassword`) ke `$env:INFRA_ADMIN_PASSWORD` (tidak pernah dicetak) lalu menjalankan kedua suite → **15/15 PASS**. ⚠️ **PERINGATAN: `test-logbook.ps1` MENGHAPUS semua baris yang sudah ada sebagai bagian dari cleanup-nya** — suite ini menghapus 9 record dummy, jadi **logbook sekarang KOSONG** (DB total 0)
- [x] **Judul sheet: "RECORDABLE MEDIA LOG BOOK" -> "CCTV Access Request Log"** (2026-10-02) — Dipilih HIRO dari empat opsi. Alasan yang dicatat di kode: sheet ini membawa **DUA tanda tangan** (PIC Sign pemohon + ISD Sign), jadi isinya catatan **permintaan akses yang telah disetujui**, bukan sekadar log akses pasif — kata "request" itu yang membawa makna. Sekalian konsisten dengan nama menu sidebar ("CCTV Access"). Hanya ada 2 kemunculan, keduanya di `web/app/pages/logbook/cctvacc.vue` (h1 + komentar doc); slug entity `cctv_log_book` dan semua nama field tidak berubah, jadi **tanpa migrasi** dan `test-logbook.ps1` tetap berlaku. **Ditulis dalam title case ("CCTV Access Request Log"), bukan ALL CAPS** — versi all-caps oleh HIRO dinilai terlalu "berteriak", dan di app ini tabel memang sudah memakai uppercase untuk header kolom. ⚠️ **Peringatan yang sudah disampaikan ke HIRO:** "Recordable Media LOG BOOK" itu istilah standar Retention Management/compliance — kalau ISD punya template form cetak resmi, nama itu bisa punya bobot administratif. **Cek ke atasan formulir dulu** sebelum menganggap rename ini final
- [x] **Nav: grup "Log Book" collapsible, default open** (2026-10-02) — Sidebar jadi: Dashboard / **Log Book** (`type: 'trigger'` + `defaultOpen: true`) berisi **CCTV Access** → `/logbook/cctvacc` dan **Handover** → `/logbook/handover` / User Management. Route `/logbook/cctv` **di-rename** jadi `/logbook/cctvacc` (file `pages/logbook/cctv.vue` → `cctvacc.vue` via `git mv`), judul halaman jadi "CCTV Access". Halaman placeholder baru `pages/logbook/handover.vue` memakai shell standar (UDashboardPanel + PageHeader — itu yang membawa tombol collapse sidebar) dan **sengaja belum tersambung API**: belum ada entity `handover_log_book` di DB; kalau dibangun, ikuti pola `cctvacc.vue` (slug entity di SeedService + storage lewat generic engine + layout form kertas yang ditulis manual). **Responsif untuk label panjang**: nav dirender dengan `v-for` atas grup-grupnya (sebelumnya hardcode `links[0]` dan `links[1]`, yang akan diam-diam membuang grup ketiga), vendor sudah pasang `truncate` di `linkLabel`/`childLinkLabel`, dan slot `item-label` menambahkan atribut `title` native supaya label terpotong tetap terbaca utuh saat di-hover (vendor tidak mendukung `title` per item). `:ui="{ link: 'min-w-0' }"` yang benar-benar membuat truncasi aktif di dalam flex row. **Terverifikasi dengan label panjang buatan** ("User Management & Access Roles") → tampil "User Managemen…" dengan ellipsis, sidebar tetap 208px (tidak melebar), `text-overflow: ellipsis` aktif, `title` berisi teks penuh; lalu label dikembalikan. Collapse grup terverifikasi: `aria-expanded` true → klik → false
- [x] **Struktur halaman final: 3 halaman saja** (2026-10-02) — Dashboard (`/`), CCTV Log Book (`/logbook/cctv`), User Management (`/users`). `app/pages/entities.vue` (Desainer Entitas) **dihapus dari disk**, link nav + cek `isAdmin` di layout ikut dibuang. Nav jadi daftar tetap 3 item; layout **tidak lagi memanggil `/entities`** sama sekali (`route`, `token`, state `entities`, `isAdmin` semuanya dead code lalu dihapus). `app/pages/data/[slug].vue` masih ada di disk tapi tidak lagi terjangkau dari nav
- [x] **Semua string UI jadi bahasa Inggris** (2026-10-02) — label nav, title/subtitle, tombol, header tabel, toast, pesan error login, branding sidebar ("Aplikasi Internal" → "Internal App"), item UserMenu (Warna aksen → Accent Color, Warna netral → Neutral Color, Tampilan → Appearance, Terang/Gelap → Light/Dark, Keluar → Sign Out), format tanggal `id-ID` → `en-GB`. Verifikasi browser: nol kata Indonesia tersisa di ketiga halaman
- [x] **Pembersihan Master Data + Transaksi** (2026-10-01) — HIRO menyatakan tidak butuh. Dihapus dari sidebar nav, command palette, dan kartu dashboard. Di DB: Customer (4 record), Product (3), Sales Order (4), Supplier214159 (0) dihapus via `api/purge-demo-entities.ps1` (delete record dulu, lalu entity — field ikut cascade). **Tersisa 1 entity saja: `cctv_log_book` (12 field, 0 record)**. Review Entitas (`/entities`) sengaja DIPERTAHANKAN untuk membuat entity baru
- [x] **Tombol collapse di navbar tiap halaman** (2026-10-02) — mengikuti template resmi `nuxt-ui-templates/dashboard` persis: `UDashboardSidebarCollapse` di slot `#leading` `UDashboardNavbar` tiap halaman, **bukan** di sidebar footer. Dibuat komponen bersama `web/app/components/PageHeader.vue` (prop `title`/`subtitle` + slot `#actions`) dipakai ketiga halaman, supaya tidak ada halaman tanpa cara expand. Vendor memetakan slot DEFAULT navbar ke slot "center" (terpusat), jadi judul harus lewat `#trailing`. Terverifikasi di browser di 3 halaman + lintas halaman (collapse di Dashboard → pindah ke logbook → expand dari sana): 240px → 64px → 240px
- [x] **Akar masalah `ResizeObserver loop`** ditelusuri sampai selesai — hanya muncul saat **HMR update**, bukan interaksi pengguna: 3× reload, 4× resize window, Ctrl+K, collapse, semuanya nol error. Artefak dev server, tidak ada di build produksi. **Artinya `resizable` bisa dikembalikan tanpa konsekuensi** — HIRO menyetujui penghapusannya, ternyata tidak terkait. Masih nonaktif di `layouts/default.vue`; boleh diaktifkan kalau drag-lebar diinginkan

### ⬜ Belum / belum terverifikasi
- [ ] **Hasil cetak PDF logbook** — `@page A4 landscape` sudah ada, tapi belum pernah dilihat output-nya. HIRO perlu cek sendiri: isi 1 baris → klik Cetak
- [ ] Toast `users.vue` & fix NUXT_E2005 — terkonfirmasi via grep + build, **belum diverifikasi visual**
- [ ] **`web.config` belum pernah diuji ke IIS sungguhan** — rewrite fallback ke `index.html` masih asumsi. **Ini risiko deploy tertinggi.**
- [ ] Belum ada test project otomatis (test selama ini ad-hoc PowerShell)
- [x] **Spring sidebar + centering semua icon** (2026-10-02) — **Spring sidebarnow CSS murni, tanpa state JS sama sekali**. Animasi di-key dari atribut milik vendor sendiri: `#dashboard-sidebar-app-v2[data-collapsed='false'] { animation: infra-sidebar-close }` dan `[data-collapsed='true'] { animation: infra-sidebar-open }`. Karena selector yang cocok berubah tiap flip, animasi restart dengan sendirinya. `transform-origin: left center` + `transition: width 320ms` (tanpa transisi width, transform-nya terlihat seperti glitch). Terverifikasi `data-collapsed` dan `animationName` berganti selaras dua arah. **JANGAN pasang ulang composable JS untuk ini** — `useSidebarCollapsed.ts` yang sudah dihapus gagal tiga cara: (a) template `:ref` pada **COMPONENT** memberi **component instance**, bukan DOM node, jadi `el.getAttribute()` melempar "el.getAttribute is not a function" dan **halaman jatuh 500**; (b) guard observer pakai flag `bound` di useState membuatnya mengawasi node yang sudah **detached** setelah re-mount, jadi state diam-diam beku; (c) `useState` dipanggil di **module scope** (di luar Nuxt instance) tidak pernah bind ke app. **Centering semua icon, berbasis ukur**: ketiganya persis di tengah saat collapsed (offset 0) — brand 0, avatar footer 0, nav icon 0. Masing-masing butuh `-ms-1` berbeda karena duduk di bawah padding berbeda: BrandMenu punya `px-4` header (16px) **plus** `px-1`-nya sendiri (4px), jadi mark 32px berada di x=20..52 dengan center x=36 vs center sidebar x=32. State expanded sengaja tetap **left-aligned**, jadi geseran hanya saat collapsed
- [x] **Fix ghost text — ROOT CAUSE SEBENARNYA (2026-10-02)** — Ghosthing **BUKAN** karena `scaleX` dan **BUKAN** spesifik halaman. Penyebab sebenarnya: saya pernah menambahkan `transition: width 320ms` ke spring sidebar, sehingga **lebar sidebar beranimasi** dan browser **me-layout ulang + me-raster ulang setiap label nav di SETIAP frame**. Terbukti langsung dengan sampling frame saat satu transisi collapse: lebar baris nav melangkah **129 → 165 → 174px** dalam tiga frame. Layout ulang per frame itulah ghost-nya. Terjadi di semua halaman; cuma paling kentok di item yang sedang dilihat mata (label User Management di bawah sidebar). **Fix: `transition: width` dihapus sama sekali** — lebar sekarang **lompat dalam satu langkah** (208 → 64, nav 175 → 31, konstan di semua frame) sehingga label di-layout sekali saja, dan bounce cukup transform murni pada piksel yang sudah di-raster. Terverifikasi: `nav[0]` dan `nav[last]` keduanya 31px collapsed / 175px expanded — **semua menu item kini transisi identik**. **Pelajaran: jangan pernah menganimasikan `width` pada container yang memuat teks; biarkan snap, animasikan transform saja**
- [x] ~~Fix ghost text saat transisi sidebar (percobaan 1)~~ (2026-10-02) — HIRO melaporkan "ghost text" pada label **User Management** saat collapse/expand. **Penyebab: keyframe spring sidebar memakai `scaleX`** untuk kesan squash-and-stretch; scaling memaksa browser **me-raster ulang teks pada ukuran berbeda** di tengah animasi, sehingga frame teks lama sempat masih terlihat. **Fix: spring sekarang TRANSLATE-ONLY** (`translateX`, 4 keyframe stop per arah, overshoot 8px/3px/-1px) — `translateX` memindahkan piksel yang sudah di-raster dan tidak pernah memicu raster ulang, jadi gerakannya tetap terbaca sebagai spring tapi teks tetap tajam. Terverifikasi dengan sampling frame saat collapse: computed transform kini `matrix(1, 0, 0, 1, x, 0)` **tanpa komponen scale**, meluruh 8.37 → 0.64 → 3.58 → 0.51 → −1.02 → 0.03. **Aturan: jangan pernah menaruh scale (atau transform apa pun yang memicu raster ulang) pada container yang memuat teks** kalau ghosting teks tidak diterima — kalau butuh kesan squash, taruh di layer dekoratif
- [x] **Polish tombol collapse: bounce + tooltip + centering avatar** (2026-10-02) — (1) **Bounce**: dua keyframe `infra-collapse-closed`/`infra-collapse-open` (260ms, `cubic-bezier(0.34,1.56,0.64,1)`, overshoot translate+scale) di `<style>` non-scoped `PageHeader.vue`, digerakkan `bounceKey` yang di-bind ke `:key` sehingga tombol **remount tiap klik** dan animasi mulai ulang (bukan sekali main). Diterapkan lewat `:ui="{ base: 'sidebar-collapse-btn hidden lg:flex' }"` — **base bawaan vendor adalah `hidden lg:flex`, jadi meng-override `ui.base` PASTI MENGGANTINYA** dan kelas itu wajib ditulis ulang atau tombol kehilangan visibility/layout. (2) **Tooltip**: state collapsed dibaca dari `aria-label` tombol sendiri lewat `MutationObserver` (vendor sudah meng>string "Collapse sidebar"/"Expand sidebar" dan tidak exposes prop reaktif); teks diberikan lewat atribut `title` native. Sengaja **tidak** memakai `useDashboard()`/`useDashboardState` — `useDashboard` itu util internal yang bukan auto-import. Karena `:key` me-remount tombol, observer **harus** di-disconnect di `onBeforeUnmount`, kalau tidak ia mengawasi node yang sudah lepas. (3) **Avatar di footer sidebar bergeser — diperbaiki berdasar UKURAN**: di sidebar collapsed 64px, center avatar ada di x=36 sedangkan center sidebar x=32 → **4px meleset**, karena footer punya `px-4` (16px) dan `p-1.5` tombol tidak sepenuhnya diserap `:square`. Fixпорядок Geser `-ms-1` (4px) pada wrapper `UserMenu`: **terukur offBy 36 → 0**. Koreksi yang "lebih besar" justru membuat BURUK (tercatat di komentar kode): `-mx-4` + `p-0` + `justify-center` mendorong avatar ke x=14, karena avatar tidak berada dalam konteks flex yang menengahkan di dalam `UButton`, jadi `justify-center` tidak bekerja dan negative margin cuma menyeret ke kiri. State expanded sengaja tetap left-aligned (center avatar x=40 di sidebar 208px), jadi geseran hanya saat collapsed
- [x] **Root cause sidebar "tetap lebar" — cookie, bukan HMR** (2026-10-02) — HIRO melaporkan sidebar masih 254px meski sudah hard refresh. Penyebab: `useResizable` default-nya `storage: "cookie", persistent: true`, dan kunci cookie-nya `${storageKey}-sidebar-${id}` → **`dashboard-sidebar-app`**. Cookie itu menyimpan `{size, collapsed}`, dan `size` dibaca **dari cookie, bukan dari `defaultSize`**, kalau cookie sudah ada. Jadi **`:default-size` cuma berlaku di kunjungan pertama** — mengubah prop itu tidak berefek sama sekali di browser yang sudah pernah, dan hard refresh tidak akan menghapusnya._checking localStorage justru mislead (tidak ada key dashboard di sana), makanya sempat terlihat seperti artefak HMR. **Fix: bump prop `id` sidebar (`app` → `app-v2`)** supaya cookie lama tidak pernah dibaca lagi. Terverifikasi: cookie baru `dashboard-sidebar-app-v2` berisi `size: 13`, sidebar render **208px**. **Aturan: setiap kali lebar default sidebar mau diubah, bump `id` lagi (v3, v4, …), atau hapus cookie `dashboard-sidebar-app` di devtools.** Lebar collapsed tidak dikontrol prop ini — dari `min-w-16` (64px) di theme sidebar root
- [x] **Kolom NO disembunyikan + auto-number di backend + animasi page load** (2026-10-02) — (1) Kolom **NO dihapus dari tabel DAN form** (sekarang 10 kolom data + Actions). Field `nomor` **tetap IsRequired + IsUnique di DB**, jadi backend wajib mengisinya — kalau tidak, setiap create 400 `NO wajib isi`. (2) Auto-number: `LogbookNumberService` mengimplementasikan interface baru level-namespace `ISequentialNumberProvider` (`Task<(bool handled, string value)>` — **bukan out param, async method tidak boleh punya out param** → CS1988); didaftarkan di `Program.cs`; `DynamicRecordService` menerimanya sebagai argumen ctor opsional. **GOTCHA mahal (3× gagal):** `MaterializeAsync` **langsung melempar exception** kalau ada field required yang tidak dikirim (branch `if (!has)`), jadi perbaikan yang jalan **setelah** materialize **tidak pernah tereksekusi**. Nomor harus disuntikkan ke `Dictionary` input **sebelum** memanggil MaterializeAsync agar mengalir lewat jalur validasi normal (termasuk cek unique). Create → generate nomor berikutnya; **Update harus MEMBACA NILAI TERSIMPAN dari `rec.Values` dan mempertahankannya** — kalau di-regenerate, baris akan bernomor ulang tiap save dan logbook cetak rusak. `SaveRecordRequest.Values` bersifat `init`-only, jadi buat salinan `new Dictionary<string, object?>(req.Values)`. **Terverifikasi**: probe API — create tanpa nomor → dapat `11`; edit tanpa nomor → tetap `11`; probe dihapus, NO kembali 1–10. Probe UI — baris "UI Create Probe" dibuat dari form sungguhan tanpa kolom NO, muncul (9 → 10), lalu dihapus. `test-logbook.ps1` **15/15 PASS**
- [x] **Animasi page load** (2026-10-02) — keyframes `infra-fade-up` / `infra-fade-in` / `infra-slide-left` dan utility `.anim-fade-up`, `.anim-fade-in`, `.anim-slide-left`, `.anim-stagger > *` di `main.css` (340ms, `cubic-bezier(0.22,1,0.36,1)`, stagger 60px hingga 6 anak). Dipakai: sidebar `anim-slide-left`, body logbook + grid dashboard `anim-stagger`, WelcomeBanner + kartu Modules `anim-fade-up`, body users `anim-fade-up`. Blok `@media (prefers-reduced-motion: reduce)` **membatalkan sepenuhnya** (opacity/transform dipaksa normal), bukan cuma memperpendek — partly-fade masih bisa memicu gangguan vestibular
- [x] **Format nomor urut logbook: 1, 2, 3, ...** (2026-10-02) — Ganti dari `1/2026/001` menjadi **integer polos**. `LogbookNumberService` kini parse `int.TryParse(raw.Trim(), ...)` lalu return `max.ToString()`. Konsekuensi: (a) **tidak ada komponen tahun lagi**, jadi penomoran **kontinyu seumur hidup logbook** dan tidak reset tiap Januari; (b) parameter `forDate` sengaja tidak dipakai (`_ = forDate;`) tapi tetap ada di signature agar controller & kontrak API tidak berubah — query `?date=` masih jalan, hanya tidak memengaruhi nomor; (c) nilai lama berformat `1/2026/001` **dilewati parser**, bukan ikut_requires angka, jadi tidak perlu migrasi. `test-logbook.ps1` diupdate: 4 assertion meng-hard-code format lama. Test "Nomor reset utk tahun" jadi "Nomor tidak dipengaruhi tanggal" dan **harus membandingkan dengan `$n2`, bukan `$n1`** — di antara kedua panggilan ada baris yang dibuat sehingga counter memang maju satu (membandingkan ke `$n1` itu bug saya sendiri dan gagal di run pertama). Suite kini **15/15 PASS**
- [x] **9 record dummy logbook** (2026-10-02) — NO 1–9, nama PIC varied (Budi Santoso … Joko Susilo), Department berselang-seling ISD/CAP, PIC by ISD varied, purpose berbeda-beda, 1 dari 3 baris tanpa PIC Sign agar kolom kosong terlihat saat print. Semua NO diambil dari endpoint `next-no` asli, bukan diketik. Angka **tidak lagi reset per tahun**
- [x] **Rename & reorder kolom CCTV, sinkron dengan form** (2026-10-02, lanjutan) — "Requestor Sign" → **PIC Sign** (header tabel + label form). **"PIC by ISD" dipindahkan ke tepat sebelum "ISD Sign"** supaya namaofficer ISD bersebelahan dengan tanda tangannya. Urutan final: NO, Date, Department, Employee No, PIC Name, Purpose / Details, PIC Sign, Start Time, End Time, PIC by ISD, ISD Sign, Actions. **Urutan field di form Add/Edit ikut disesuaikan agar sama persis dengan tabel** — sebelumnya order form dan tabel sudah berbeda. Hanya label + urutan tampilan yang berubah; **key field (`tanda_pemohon`, `pic_isd`) dan database tidak tersentuh**, jadi baris yang sudah ada dan jumlah 12 field tetap aman
- [x] **Redesign tabel CCTV + rename kolom** (2026-10-02) — (1) Rename: "Start Search" → **Start Time**, "End Search" → **End Time**, "Name Requestor" → **PIC Name** (header tabel, label form, **dan pesan validasi required di `save()`** yang masih berbunyi "Name Requestor wajib diisi" — mudah terlewat). (2) Tabel di-restyle: container `rounded-xl` + `overflow-hidden`, header sticky (`thead.print:sticky-head sticky top-0 z-10`) dengan label uppercase + tracking-wide + `text-muted`, `scope="col"`, zebra striping (`:class="i % 2 ? 'bg-default/20' : ''"` pada `v-for="(r, i) in rows"`), hover `bg-primary/5`, sel `border-b border-default/60` (garis bawah saja di layar), `align-middle` (bukan align-top), `tabular-nums` + `whitespace-nowrap` di kolom NO dan Date agar angka lurus, state kosong/loading pakai ikon, footer "N rows" + "Showing X of Y". Font `text-xs` → `text-sm`. (3) **Dampaknya ke cetak PDF — penting**: grid di layar cuma garis bawah, dan tabel berada di dalam container `max-h-[70vh] overflow-auto print:scroll-area` dengan header sticky; CSS print HARUS menetralkan keduanya atau hasil cetak terpotong setinggi satu viewport dengan header berulang tiap halaman. Ditambahkan `.print\:scroll-area { max-height:none; overflow:visible }`, `.print\:sticky-head { position:static }`, dan `th, td { border: 1px solid #000 }` supaya sheet cetak tetap berkotak penuh. (4) `min-w` 1600 → 1500 → **1180px**. Terukur: di 1920×1080 area scroll 1662px dan tabel pas **tanpa scroll horizontal sama sekali** (12 kolom terlihat); di 1280×900 area hanya 1006px sehingga ~174px masih overflow dan scroll horizontal jadi fallback yang disengaja, bukan memampatkan kolom tanda tangan sampai tak terbaca
- [x] **Pemangkasan UI CCTV Log Book** (2026-10-02) — (1) Sheet header kehilangan **"Name of System"** dan **"Dept"**; yang tersisa hanya judul + baris aksi (search / Add Row / Print), dan barisnya ganti `items-end` → `items-center` karena blok metadata sudah hilang. (2) Kolom **"Time Request" dihapus dari tabel** dan input **"Time Request" dihapus dari form** Add/Edit — jadi tidak ada data yang diisi tapi tidak pernah ditampilkan. **Field `waktu_diminta` di DB sengaja TIDAK dihapus**: `cctv_log_book` tetap **12 field** (tepatnya yang di-assert `test-logbook.ps1`), dan kini dicatat di const `HIDDEN_FIELDS = ['waktu_diminta']` di `cctv.vue` — `resetForm` membersihkannya, `openEdit` memuatnya dari row, `save()` mengirimkannya. `UpdateAsync` di backend bersifat merge-only (hanya menyentuh field yang ada di payload) jadi menghilangkannya pun sudah aman, tapi round-trip eksplisit menjaga niat terlihat dan mencegah backend berubah.drop data diam-diam. (3) Rename kolom: "PIC start search date/time" → **Start Search**, "PIC end search date/time" → **End Search** (header tabel + label form). Lebar yang dilepas diberikan ke Name Requestor 12→13% dan Purpose / Details 19→22%. Tabel kini 11 kolom data + Actions. **Terverifikasi di browser** (header, label form, nol teks "Time Request"/"Name of System"/"Dept") dan `test-logbook.ps1` tetap **14/14 PASS** dengan entity masih 12 field
- [x] **Test E2E dijalankan ulang setelah refactor kredensial** (2026-10-02) — `test-logbook.ps1` **14/14 PASS**, exit 0. Jadi perubahan ke env var **tidak merusak apa pun**. `test-e2e.ps1` **tidak bisa lulus lagi, dan itu BUKAN regresi**: suite itu menguji generic CRUD engine memakai demo schema (`customer` / `product` / `sales_order`) yang sudah **dihapus dari DB pada 2026-10-01**. Sebelumnya gagal menyesatkan di langkah 3 dengan HTTP 404 di `/api/records/` karena `$entCustomer` null — terlihat seperti API rusak. Sekarang ada pengecekan **PRECONDITION** yang mendeteksi fixture hilang dan `exit 0` dengan pesan jelas menyebut entity mana yang kurang + menunjuk `test-logbook.ps1` sebagai coverage engine yang sebenarnya
- [ ] Gotcha PowerShell: runner dengan `$ErrorActionPreference='Stop'` akan **BERHENTI** saat child script gagal seperti yang diharapkan — bungkus probe/negative-test dengan `Continue`, lalu kembalikan ke `Stop`
- `recordCount` di EntityDto belum ter-refresh setelah create
- ~~Route `/data/[slug]`~~ — sudah dihapus 2026-10-02; hanya tinggal 3 halaman
- [ ] Belum ada: export Excel/CSV, bulk delete + checkbox (HIRO belum memilih)

## 6b. Loop metadata terbukti penuh (2026-09-30)
Dibuat **nol kode** dari browser:
1. Entitas **"Warehouse"** dibuat dari `/entities` (slug `warehouse` auto-generated)
2. Field **"Kota"** ditambahkan dengan tipe **Lookup** → target Customer, display field "Nama"
3. `/data/warehouse` **otomatis** terbentuk: tabel dengan kolom "Kota", form berisi input teks + dropdown lookup berisi 3 customer nyata
4. Record tersimpan, lookup ter-resolve ke "PT Offline Test"

Read-only field di Entity Builder: field tipe Lookup tidak menampilkan "Panjang Maksimum"/"Nilai Default" (tidak relevan), dan pemilih target tidak menawarkan entity itu sendiri (mencegah self-reference).

## 7. Gotcha (penting, sudah ternoda)

1. **Nuxt 4 pakai `app/` sebagai srcDir** — assets di `web/app/assets`, bukan `web/assets`.
2. **Swashbuckle HARUS 6.9.0** — v7+ menarik Microsoft.OpenApi 2.x yang menghapus namespace `.Models`.
3. **Nuxt UI 4 `UModal` `#footer` menelan `@click` submit** (terverifikasi: `onclick=null` di node). Gunakan panel inline + `UForm @submit`.
4. **`NUXT_APP_BASE_URL` bocor lintas shell** — setelah `nuxt generate`, variabelnya persist dan `nuxt dev` berikutnya jalan dengan baseURL production → router menolak semua path. Selalu `unset` sebelum `nuxt dev`; `build-release.cmd` sudah meng-unset otomatis.
5. **Jangan `nuxt generate` lalu `nuxt dev` singkat** — cache `.nuxt` basi → "No match found for location". `rm -rf .nuxt` + restart.
6. **Banyak dev server menumpuk & merusak cache** — kill proses node dulu (PowerShell `Stop-Process`, tool ProcessManager sering timeout).
7. **Browser harness:** pakai selector `name`/`id` (bukan `type`) — `input[type=text]` bisa kena field yang salah. **Selalu `scrollIntoView` tombol sebelum klik** — tombol di y=943 pada viewport 569px diam-diam menelan klik dan tampak seperti handler rusak.
8. **Tool `write_file` kadang merusak file panjang** & memblokir overwrite (`stale_write_blocked`) → workaround: `rm` dulu lalu tulis, lalu read-back untuk verifikasi.
9. **PowerShell:** `$pid` readonly; bash merusak `$_` → selalu pakai file `.ps1` + `-File`, jangan `-Command`.
10. **Browser daemon mengunci file port** — `PermissionError` di `bu-default.port` → kill chrome/msedge lalu hapus file `.port`.
11. **Notifikasi watch-pattern bisa replay log lama**, dan HMR bisa memunculkan `ReferenceError` sesaat. **Selalu konfirmasi ke file sumber + kode yang benar-benar disajikan dev server sebelum mengejar error.**
12. **Exception handler switch** butuh `object body =` + cast eksplisit di satu branch (CS8506, bentuk anonymous type berbeda-beda).
13. **URL Rewrite** di IIS wajib untuk SPA fallback (route `/data/customer` saat refresh harus jatuh ke `index.html`).
14. **`export function` ilegal di dalam `<script setup>`** — memicu `<script setup> cannot contain ES module exports`, halaman mati 500 + "Failed to fetch dynamically imported module". Taruh helper bersama di `composables/`.
15. **Tidak ada route middleware di app ini** — jangan tulis `definePageMeta({ middleware: 'auth' })`, itu melempar "Unknown route middleware: 'auth'". Auth ditegakkan API (JWT); `data/[slug]` dan `users.vue` juga tanpa middleware.
16. **`dotnet run` TIDAK hot-reload** — edit backend tidak terlihat sampai proses pemegang port 5099 di-kill dan direstart. Gejalanya: test gagal seolah-olah logikanya salah padahal kodenya sudah benar.
17. **Query nomor urut wajib filter `!Record.IsDeleted`** — kalau tidak, row yang sudah soft-delete ikut mengonsumsi nomor dan meninggalkan celah permanen di logbook cetak.
18. **Canvas butuh pointer sequence penuh** — `press → move → release` lewat `cdp('Input.dispatchMouseEvent')`; `click_at_xy` tunggal tidak menghasilkan tinta.
19. **Notifikasi watch-pattern tidak selalu basi.** Dari 5 notifikasi berturut-turut pada sesi tema, 4 replay log lama, tapi **1 benar** (`ReferenceError: appConfig is not defined`) karena HMR menangkap kondisi tengah saat file sedang diedit. Bedanya: pesan yang menyebut **nama variabel** bisa ditelusuri ke file; pesan generik browser (`ResizeObserver loop`) tidak menunjuk apa pun. Jangan generalisasi "semua watch notification itu basi" hanya karena beberapa pertama begitu.
20. **`rm -rf .nuxt` butuh persetujuan eksplisit** dan bisa timeout tanpa jawaban. Kalau terblokir, restart saja — Vite rebuild sendiri dari `nuxt.config` yang berubah dan hasilnya tetap bersih.
21. **`useDashboard` BUKAN auto-import dan BUKAN API publik** — util internal Nuxt UI di `node_modules/@nuxt/ui/dist/runtime/utils/dashboard`. Kalau dipakai, harus `import { useDashboard } from '@nuxt/ui/runtime/utils/dashboard'`. Dua jebakan sekaligus: (a) tanpa import → `ReferenceError: useDashboard is not defined`; (b) bahkan dengan import, komponen custom di dalam **slot** sidebar tidak_andalkan context-nya sehingga `toggleSidebar` jatuh ke fallback dan tombol jadi **no-op** (gejalanya diam-diam: `sidebarCollapsed` tidak pernah berubah, `aria-label` tetap). **Solusi: pakai komponen vendor `UDashboardSidebarCollapse` apa adanya, override hanya `ui.base`.** Jangan tulis ulang logika dashboard.
22. **Posisi `absolute` di dalam slot menunjuk ke container terdekat, bukan sidebar.** Untuk menaruh elemen di tepi/ tengah sidebar, beri `:ui="{ root: 'relative' }"` pada `UDashboardSidebar` lalu pakai `right-0 top-1/2 -translate-x-1/2 -translate-y-1/2`. Tanpa itu, `top-1/2` mendarat di tengah header bar.
23. **Slot content di-evaluasi dalam scope komponen yang mendefinisikan slot**, bukan yang merender slot. Jadi `inject()` di komponen anak slot akan mencari context milik layout — bukan sidebar.
24. **Diagnosa HMR**: `ResizeObserver loop` / `__vnode` null / `Cannot set properties of null` / `Cannot read properties of null (reading 'flags'|'parentNode'|'type')` — semua itu **hanya muncul saat HMR update**, karena Vite menukar komponen live sementara node-nya dilepas. **Tidak terjadi dari interaksi pengguna dan tidak ada di build produksi.** Cara memastikan: `rm` file-nya (bukan diedit), restart dev server, lalu tunggu — kalau log bersih, error sebelumnya murni artefak HMR.
25. **Posisi collapse button di template resmi adalah `#leading` slot `UDashboardNavbar` TIAP HALAMAN**, bukan di sidebar footer. Dua percobaan gagal sebelum ketemu: (a) pill `absolute` di border kanan sidebar — bisa diklik tapi cuma karena `ui.base` di-override, tidak sesuai template; (b) baris penuh di sidebar footer — **rusak**, footer punya `px-4` dan area kontennya cuma 32px saat collapsed (`min-w-16` = 64px), jadi UserMenu + gap + tombol 32px = 70px meluber keluar sidebar dan berada DI BAWAH `div` konten utama. Bukti: `document.elementFromPoint()` di tengah tombol mengembalikan `div` konten, bukan tombol — klik expand swallowed, `aria-label` tidak berubah. Jangan ulangi. (c) Slot DEFAULT `UDashboardNavbar` dipetakan vendor ke slot "center" (terpusat, `hidden lg:flex`) — judul yang ditaruh di slot default diam-diam terpusat. Pakai `#trailing`.
26. **Halaman tanpa navbar = sidebar terkunci.** Kalau sebuah halaman tidak punya `UDashboardNavbar`, tombol collapse tidak ada di sana; user yang collapse di halaman lain lalu pindah ke halaman itu tidak bisa expand lagi. Karena itu dipakai komponen bersama `PageHeader.vue`, bukan menulis navbar manual per halaman.
27. **`write_file`/patch bisa merusak indentasi kalau `old_string` dipakai untuk penghapusan baris kosong** — satu patch saya sempat menggabungkan dua baris jadi satu (`...>            <div class=...`). Selalu baca ulang surroundings setelah patch struktural.
28. **Notifikasi watch-pattern dari proses yang sudah mati** muncul terus-menerus (puluhan kali) dan semuanya basi. Yang membedakan pesan nyata: nama **variabel** (`ReferenceError: appConfig is not defined`) bisa ditelusuri ke file; pesan internal framework (`__vnode`, `flags`, `parentNode`) tidak menunjuk apa pun. Verifikasi dengan `process(action='log')` pada **proses yang sedang hidup**, bukan yang ada di notifikasi.

## 7b. Akun dev (DB `InternalApp_Dev`, 2026-10-02)
| id | username | Nama | Role |
|---|---|---|---|
| 1 | `admin` | Administrator | Admin |
| 2 | `operator01` | Operator Satu | Staff |
| 3 | `staf04` | Staf Empat | Staff |

Password `operator01` **di-reset** atas permintaan HIRO dan disimpan di Hermes vault (handle `vault_935e089374bf`, identifier `operator01`); `admin` = `vault_38735d9c5d78`. **Nilai password sengaja tidak dicatat di sini** — hanya lokasi penyimpanannya.

Reset dilakukan lewat `PUT /api/users/2` memakai JWT admin yang sudah aktif di sesi browser, jadi tidak ada password admin yang perlu diketik. Password lama dipastikan mati (401), yang baru pasti hidup (200).

> Catatan keamanan: role berasal dari JWT, jadi user tanpa role sama sekali **tidak bisa login** — `/api/auth/me` balas 401.

## 7c. Git & secret hygiene (2026-10-02)
Repo: remote `origin` = `https://github.com/prehiro/INFRA-CAP-BT.git`, branch `main`, commit awal `6336674` (57 file). `gh` CLI **tidak terpasang** di mesin ini dan tidak ada global `credential.helper`, tapi `git push` HTTPS tetap berhasil (kredensial tersimpan).

**Aturan yang wajib dijaga saat commit berikutnya:**

| File | Status | Alasan |
|---|---|---|
| `api/appsettings.json` | **git-ignore, jangan pernah di-commit** | berisi password `sa` SQL Server asli (192.168.4.3) + password admin aktif |
| `api/appsettings.example.json` | aman di-commit | template dengan placeholder |
| `api/appsettings.Production.json` | aman di-commit | hanya berisi placeholder `GANTI_*` |
| `api/*.ps1` (4 script test/utility) | aman | password admin dibaca dari env var |

**Menjalankan script E2E** (sekarang wajib set env var dulu):
```powershell
$env:INFRA_ADMIN_PASSWORD = '<password>'
powershell -NoProfile -ExecutionPolicy Bypass -File 'C:\Users\HIRO\Projects\InternalApp\api\test-logbook.ps1'   # 14/14
$env:INFRA_ADMIN_USER = 'admin'   # opsional, default admin
```

> `test-e2e.ps1` sekarang keluar sendiri dengan pesan SKIPPED karena demo schema sudah dihapus — itu perilaku yang benar, bukan kegagalan.
Kalau env var belum di-set, script berhenti dengan pesan yang jelas — bukan diam-diam gagal login.

Sebelum commit: `git status` dan pastikan `api/appsettings.json` tidak muncul di staged.

## 7d. Menjalankan API dev (2026-10-02)
`dotnet run` **memakai profil launchSettings** dan bind ke `http://localhost:5001`, bukan 5099. Untuk port yang benar:
```bash
cd /c/Users/HIRO/Projects/InternalApp/api
ASPNETCORE_ENVIRONMENT=Development dotnet run --no-build --no-launch-profile --urls "http://localhost:5099"
```
> Before build: **kill `Api.exe` dulu** (`Stop-Process`), kalau tidak MSB3021/MSB3027 file-lock.
> `dotnet run` tidak hot-reload — perubahan backend baru terlihat setelah proses holding port 5099 di-restart.

### JANGAN pakai `--no-launch-profile` tanpa `ASPNETCORE_ENVIRONMENT=Development` (2026-10-05)

Ini adalah root cause dari "API tidak bisa konek ke SQL Server" yang sempat dikira Durante 2 sesi. Gejalanya: `Win32Exception 258 - The wait operation timed out` (lama-lama `1225 - connection refused`) saat `MigrateAsync`, padahal SQL Server sehat.

Penyebabnya BUKAN SQL Server, BUKAN password, BUKAN firewall. `appsettings.Production.json` berisi connection string sendiri yang menimpa `appsettings.json`:

```
Server=localhost,1433;Database=InternalApp;User Id=<akun dedicated>;Password=***
```

Dan di mesin dev **tidak ada yang listen di localhost:1433** — SQL Server DEV ada di 192.168.4.3, jadi connectTimeout=30 habis lalu timeout. `Program.cs:13` membaca `GetConnectionString("Default")`, jadi file config yang menang menang.

`--no-launch-profile` membuat `ASPNETCORE_ENVIRONMENT` **tidak di-set sama sekali**, yang berarti ASP.NET Core jatuh ke `Production` (default) dan memuat `appsettings.Production.json`. Profil `http` di `Properties/launchSettings.json` justru menyetel `ASPNETCORE_ENVIRONMENT=Development`.

Gejalanya menipu karena errornya seolah-olah jaringan: timeout, refused, "server not found or not accessible" — semuanya konsisten dengan "SQL mati", padahal yang terjadi adalah konfigurasi menunjuk ke localhost.

Cara start yang benar (sudah dipakai 2026-10-05, API jalan healthy di 5099):

```bash
cd /c/Users/HIRO/Projects/InternalApp/api
ASPNETCORE_ENVIRONMENT=Development ASPNETCORE_URLS=http://localhost:5099 ./bin/Debug/net10.0/Api.exe
```

Menjalankan binary hasil build langsung (bukan `dotnet run`)yakni menghilangkan launchSettings sepenuhnya, jadi `ASPNETCORE_ENVIRONMENT=Development` yang kita set eksplisit itu yang benar-benar berlaku — tidak ada yang diam-diam menimpa.

Cek cepat kalau API Connectivity Timeout dan tidak yakin: `curl -s -m 10 http://localhost:5099/api/entities` → **401** = sehat (belum auth). 000 = proses mati.

> Di produzsi kantor file `appsettings.Production.json` memang itu yang BENAR (SQL lokal di 10.89.6.237), jadi file ini jangan dihapus — yang bahaya cuma membacanya di mesin dev.

## 7e. Notifikasi CCTV Access = toast yang sama dengan User Management (2026-10-05)

HIRO minta notifikasi "row added/deleted" di `/logbook/cctvacc` dibuat sama persis dengan yang di `/users`.

Sebelumnya cctvacc bikin notifikasi sendiri: `const toast = ref<{msg,kind}|null>(null)` + blok `<Teleport to="body">` dengan `top-20 z-[60]`, class success/error buatan sendiri, dan `setTimeout` 4 detik.

Sekarang pakai toast bawaan Nuxt UI yang sama dengan users.vue:

```ts
const toast = useToast()
function notify(msg: string, kind: 'success' | 'error' = 'success') {
  toast.add({ title: msg, color: kind })
}
```

Blok `<Teleport>` **dihapus**, bukan dinonaktifkan — grep membuktikan 0 sisa `toast.value` / `toast.msg` / `toast.kind` dan tidak ada elemen `<Teleport>` di halaman ini.

Kenapa `<Teleport>` itu perlu duluan: notifikasi yang render inline terkurung di stacking context `isolate` milik `#__nuxt`, jadi tidak bisa pernah di atas `UModal` (modal di-teleport ke sibling yang lebih akhir) — itu sebabnya "Validation failed" tidak terlihat di belakang modal. `<UToaster>` milik `UApp` sudah me-teleport ke body sendiri, jadi masalah yang sama tetap hilang.

> Fakta penting: `UApp` di `web/app/app.vue` sudah menyediakan `<UToaster>` untuk seluruh app. Itu sebabnya `users.vue` tidak menulis `<UToaster>` sama sekali, dan `grep UToaster web/app` kosong. Jangan tambahkan UToaster kedua di halaman manapun.

Tampilan sekarang: **kanan bawah**, ada tombol X, ada progress strip berwarna (hijau sukses / merah error).

Teks juga disamakan dengan users.vue (tanpa titik di akhir):

| Sebelum | Sesudah |
|---|---|
| `Row added.` | `Record created` |
| `Row updated.` | `Record updated` |
| `Row deleted.` | `Record deleted` |
| `Gagal menyimpan.` | `Could not save the record.` |
| `Gagal menghapus.` | `Could not delete the record.` |
| `Gagal memuat data.` | `Could not load the data.` |
| `Entity CCTV Log Book belum ada di database.` | `CCTV Log Book entity not found in the database.` |

Sudah diverifikasi end-to-end di browser 1920x1080: toast validasi error, record asli dibuat (tanda tangan digambar di kedua canvas, 341/339 piksel tinta) → "Record created", lalu dihapus lewat dialog konfirmasi → "Record deleted". Baris probe sudah dihapus, tabel kembali ke 10 baris milik HIRO, User Management tetap 3 user.

> Catatan harness: tombol aksi di baris tabel **tidak punya aria-label**, jadi cari lewat class ikon (`i-lucide:trash-2`, `i-lucide:pencil`) di dalam baris target — bukan lewat nama aksesibel. Toast hilang dalam ~5 detik, jadi pemicu dan pembacaan harus dalam satu panggilan js() yang sama.

## 7f. Role field di User Management = kartu radio (2026-10-05)

HIRO minta pilihan role pakai tampilan radio button. Komponen baru `web/app/components/RolePicker.vue` menggantikan `<USelectMenu multiple>` di `web/app/pages/users.vue`.

Tiap kartu berisi: indikator bulat (berisi saat dipilih), chip ikon, nama role, dan **deskripsi role yang selalu terlihat** — sebelumnya deskripsi hanya muncul di dalam popover yang tertutup.

Sengaja TIDAK memakai radio sungguhan: `AppUser.UserRoles` sebuah collection, `CreateUserRequest` menerima `List<int> RoleIds`, dan `[Authorize(Roles=...)]` membaca semua claim — jadi satu user memang bisa memegang beberapa role. HIRO sudah ditawari pilihan dan memilih mempertahankan multi-select. Karena itu komponen memakai `role="checkbox"` + `aria-checked`, bukan `<input type=radio>`.

State terpilih: border primary + `bg-primary/8` + chip ikon bernuansa. Helpertext: "Select at least one. A user can hold more than one."

`roleItems` yang sekarang tidak terpakai sudah **dihapus** dari `users.vue` — dan kali ini dibuktikan di runtime, bukan cuma grep: membuat user lewat form sungguhan → "User created" → server mengembalikan roles `['Admin','Staff']`; lalu diedit untuk menurunkan Admin → `['Staff']`; lalu dihapus (server kembali ke admin/operator01/staf04).

### Jebakan penting: ikon HARUS pakai `<UIcon>`

`<span class="iconify i-lucide:shield-check">` berukuran benar tapi **tidak terlihat sama sekali** (`mask-image: none`). Nuxt UI me-resolve SVG dan menyuntikkan CSS `mask-image` saat RENDER, dan hanya komponen `<UIcon>` yang memicu itu — nama class saja tidak melakukan apa pun.

Ini terlihat persis seperti kegagalan bundling offline, padahal BUKAN: ikonnya memang ada di `.nuxt/nuxt-icon-client-bundle.mjs` (68 ikon ter-bundle), dan menghapus `.nuxt` lalu restart dev server tidak menolong karena tidak pernah ada aturan CSS yang dibuat untuk span mentah.

> Selalu pakai `<UIcon :name="..." />`. Jangan pernah menulis span `iconify` manual.

Dua jebakan harness terkait:

- Span **terlepas** yang di-append ke `body` bukan tes ikon yang sah (CSS disuntik saat render, jadi selalu terbaca MISSING). Teslah elemen asli di dalam modal.
- CSS mask yang dihasilkan ada di tag `<style>` yang di-inject runtime, bukan di `.nuxt/ui.css`, jadi grep file build tidak membuktikan apa pun.

## 7g. Dialog Add/Edit User tidak lagi scroll (2026-10-05)

HIRO: "i dont want scrollbar in its modal form". Dialog Add user lama tingginya **854px** di viewport 1080p, jadi body UModal scroll dan baris Cancel/Create harus di-scroll dulu untuk dijangkau.

Diperbaiki dengan **redesign, bukan menyembunyikan scrollbar**:

1. `web/app/pages/users.vue` — susunan field satu kolom `space-y-4` jadi `grid grid-cols-2 gap-x-4 gap-y-3.5`:

   | Username | Full Name |
   |---|---|
   | Password | Email |
   | Role | (col-span-2) |
   | Status | (col-span-2) |

   Modal dilebarkan `sm:max-w-lg` → `sm:max-w-xl`, padding body `p-5` → `p-4 sm:p-5`, dan dua help text dipersingkat.

2. `web/app/components/RolePicker.vue` — kartu role dari dua baris (p-3, indikator size-5, nama di atas deskripsi yang wrap) jadi **satu baris ringkas**: `items-center px-2.5 py-1.5 rounded-lg gap-2.5`, indikator size-4, ikon size-3.5, nama role, lalu deskripsi satu baris ter-truncate dengan `title` untuk teks penuh. Deskripsi role adalah kalimat panjang Bahasa Indonesia, dan membiarkannya wrap adalah penyumbang tinggi terbesar.

Hasil: dialog **854px → 582px**.

Sudah diukur across beberapa tinggi viewport (ini yang penting — satu cek di 1080p akan berhasil padahal laptop 1366x768 masih scroll):

| Viewport | Scroll? |
|---|---|
| 1080 / 900 / 800 / 768 / 720 | tidak |
| 640 | 5px lebih |
| 569 | 70px lebih |

Jadi di jendela sangat pendek masih scroll, tapi laptop 1366x768 (viewport efektif ~640–720) sudah bersih.

Create diverifikasi ulang **setelah** field diurutkan ulang: isi berdasarkan posisi DOM (sekarang Username, FullName, Password, Email), pilih Admin+Staff → "User created" → server `['Admin','Staff']`; user buangan dihapus, server kembali ke admin/operator01/staf04.

> Pelajaran: "tidak mau scrollbar" itu soal pengguna bisa mencapai tombolnya — turunkan tinggi konten, jangan sekadar menyembunyikan batangnya. Dan selalu sweep beberapa tinggi viewport, jangan hanya mengukur di layar sendiri.

## 7h. Deskripsi role dibuat Bahasa Inggris (2026-10-05)

HIRO: "pls use english for role description". Isi deskripsi role adalah **data di database**, bukan teks di frontend.

Isi database sekarang:

| Role | Description |
|---|---|
| Admin | Full access: manage entities, fields, users, and all data |
| Manager | Manage master and transaction data, cannot manage users |
| Staff | Enter and view transactions, read-only for master data |

Table-nya adalah **`Roles`**, bukan `AppRoles` — query dengan `AppRoles` gagal dengan "Invalid object name 'AppRoles'". Table lengkap di `InternalApp_Dev`: `dbo.Roles`, `dbo.Users`, `dbo.UserRoles`, `dbo.Entities`, `dbo.Fields`, `dbo.Records`, `dbo.RecordValues`, `dbo.__EFMigrationsHistory`.

### Dua edit wajib — jebakan yang sama seperti rename Department→Section

`EnsureRoleAsync(name, desc)` di `api/Services/SeedService.cs` hanya mengisi `Description` kalau row-nya **belum ada**:

```csharp
if (r is null)
{
    r = new AppRole { Name = name, Description = desc };
```

Jadi **mengedit seed saja tidak mengubah apa pun** di database yang sudah ada. Row live di-update dengan SQL langsung ke `192.168.4.3/InternalApp_Dev` (@d/@n parameterized, masing-masing role 1 row).

Tidak ada endpoint API untuk mengubah role — `GET /api/users/roles` satu-satunya route roles dan read-only, jadi script DB langsung adalah satu-satunya opsi tanpa menambah migration.

> Konsekuensi yang perlu diingat: database **baru** otomatis dapat teks Inggris dari seed, tapi database lain yang sudah ada — terutama `InternalApp` di server kantor 10.89.6.237 — masih menyimpan baris Bahasa Indonesia sampai UPDATE yang sama dijalankan di sana. Seed tidak akan memperbaikinya.

Sudah diverifikasi: `GET /api/users/roles` mengembalikan teks Inggris, kartu RolePicker di render `"Admin | Full access: manage entities, fields, users, and all data"`, regex `/kelola|Akses penuh|Input dan lihat|transaksi/i` terhadap `innerText` modal return false, dan dialog tetap 582px tanpa scrollbar.

## 7i. Animasi modal + page load di User Management (2026-10-05)

HIRO minta animasi modal Add/Edit User sama seperti modal cctvacc, plus animasi saat page load. `web/app/pages/users.vue` sekarang mengikuti motion CCTV.

### Fakta struktural penting: harus NON-SCOPED

Style block users.vue tadinya **hanya `<style scoped>`**. Aturan scoped compiled menjadi `.users-record-modal[data-v-xxx]`, yang **tidak akan pernah match** elemen content dialog — karena `UModal` di-teleport ke `<body>` dan node hasil teleport tidak membawa scope id milik komponen ini.

Jadi CSS animasi harus dipindah ke blok `<style>` **non-scoped** tersendiri yang ditambahkan setelah blok scoped — persis seperti yang sudah dilakukan cctvacc.vue (di sana ada dua `<style>` biasa). Setelah dipindah, file punya 1 blok scoped + 1 blok non-scoped.

> Verifikasi dengan regex yang **hapus komentar HTML dulu**, karena komentar penjelas menyebut teks literal `<style>`. Pencarian `<style[^>]*>` yang naif melaporkan 3 hit untuk 2 blok asli.

### Animasi

Selector tiga komponen `.users-record-modal[data-slot='content'][data-state='open']` = specificity (0,3,0), mengalahkan utility vendor `data-[state=open]:animate-[scale-in...]` (0,2,0) **tanpa** mematikan transisi vendor (yang harus dimatikan juga akan menghilangkan timing focus trap).

DIVERIFIKASI dengan rAF recorder, bukan asumsi:

- `centreX` tetap tepat **960 di setiap frame** sementara `ty` berjalan 14 → 13.92 → 13.65 → 13.13 → 11.23 → 9.93 → 8.58 → 7.3 → 6.16 → 5.17 → 4.31 → 3.58 → 2.95 → 2.42 → 1.96 → 0 (monotonik, **tanpa overshoot**)
- opacity 0 → 1 selesai **sebelum** slide selesai — itulah pemisahan dua animasi dengan durasi berbeda
- enam field grid stagger: `0/0/0/0/0/0` → `0.01/0/0/0/0/0` → `0.48/0.13/0/0/0/0` → `0.85/0.6/0.22/0.02/0/0` → `1/1/0.94/0.78/0.48/0.17`
- state akhir tetap `translate: -50% -50%` dengan `transform: matrix(1,0,0,1,0,0)`, dialog 576×582, tanpa scrollbar

### Page load

Target `.users-page-block` (ditambahkan ke kartu header **dan** kartu tabel), dengan `:nth-of-type(2)` delay 90ms; delay terverifikasi 0s dan 0.09s.

Sengaja **tidak** dikaitkan dengan ref `loading`, jadi saat create/edit/delete memuat ulang, animasi tidak diputar ulang dan halaman tidak berkedut di bawah kursor. `prefers-reduced-motion` membatalkan semuanya.

Form diverifikasi ulang setelah perubahan: buat zzanim(Manager) → "User created", server `['Manager']`, lalu dihapus (kembali ke admin/operator01/staf04).

> Catatan: memory lama menyebut panel users adalah `<UCard v-if="modalOpen">` inline dengan animasi `modal-bounce-in`. Itu **sudah usang** — panelnya sekarang UModal asli di slot `#body`, jadi CSS bounce lama tidak lagi berlaku.

## 7j. Deskripsi role penuh, pesan password English, Full Name auto-capital (2026-10-05)

Tiga permintaan sekaligus.

### 1. Deskripsi role tampil penuh

`web/app/components/RolePicker.vue`: deskripsi dari satu baris ter-truncate + tooltip `title` menjadi **wrap penuh** di seluruh lebar kartu.

Karena deskripsi jadi 2–3 baris, kartu harus berubah dari `items-center` ke `items-start`, dan nama + deskripsi sekarang berada dalam **satu kolom `flex-1`** — di baris yang di-center, nama akan mengambang ke tengah vertikal deskripsinya sendiri dan terbaca tidak rapi. Indikator dan `UIcon` dapat `mt-0.5` agar rata ke baris pertama.

Dialog tumbuh 582px → **650px**, tapi sweep viewport tetap **tanpa scroll** di 1080/900/800/768/720, karena form dua kolom menyerap tinggi tambahan. Verifikasi: probe `scrollWidth > clientWidth` di semua anak kartu return **false**.

### 2. "Password minimal 6 karakter" → English

Teks yang HIRO lihat itu **server-side**, bukan help text (help sudah English). `api/Controllers/UsersController.cs`:

| Sebelum | Sesudah |
|---|---|
| `Password minimal 6 karakter` | `Password must be at least 6 characters` |
| `Username wajib diisi` | `Username is required` |
| `Username sudah dipakai` | `Username is already taken` |

`Password minimal` muncul **dua kali** (jalur create dan jalur update) — keduanya diubah. Help text client "Min. 6 characters." → "At least 6 characters." `dotnet build` 0 error, API di-restart. Ketiga respons 400 diverifikasi English lewat fetch langsung.

### 3. Full Name auto-capital — proteksi username dipertahankan

HIRO sebelumnya pernah bilang: "jangan terapkan plugin ini pada halaman login dan user management. **bahaya!**", dan `web/app/plugins/autocapitalize.client.ts` punya `EXCLUDED_PATHS = ['/login', '/users']` sebagai blok **seluruh halaman**.

Blok itu **persempit, bukan dihapus**: `EXCLUDED_PATHS` jadi `['/login']` saja, dan UInput username memakai `data-no-capitalize` (escape hatch yang sudah didokumentasikan plugin ini). Bahaya yang HIRO maksudkan nyata dan masih berlaku — capitalize username mengubah data, "budi" tersimpan jadi "Budi" dan orang itu terkunci dari akunnya.

Verifikasi memakai **keystroke asli** (set `.value` sintetis tidak memicu plugin): mengetik "budi" membuat username tetap `b` lowercase sementara Full Name menjadi `B`. Lalu dibuat user nyata dan dibaca balik dari server: username `zzlower`, fullName `Budi Santoso`.

Trade yang didokumentasikan di komentar plugin: opt-out per-field tidak otomatis menutupi field baru yang ditambahkan ke /users nanti — itu justru argumen asli kenapa blok se-page dulu dipakai.

> Jebakan harness: dispatch **keyDown-with-text sekaligus** `type='char'` untuk satu ketikan menyisipkan karakter **dua kali** ("b" → "bb"), dan Ctrl+A tidak membersihkan UInput terfokus lewat jalur ini. Pakai `type='char'` saja pada field yang sudah fokus dan kosong.

## 7k. Rename user tidak langsung update di Dashboard (2026-10-05)

HIRO: "when i rename the user, name in dashboard page not automaticaly change, i must manualy refresh the browser."

**Ini bukan normal — itu bug**, dan sudah diperbaiki.

### Root cause

`useUser()` (`web/app/composables/useApi.ts:23`) adalah `useState<User|null>('auth-user')` — sebuah ref **global** yang ditulis **hanya sekali**, oleh `login()` atau oleh `restore()` setelah full page load.

Dashboard `WelcomeBanner`, sidebar `UserMenu`, dan avatar initials semuanya derive dari situ:

```ts
const displayName = computed(() => user.value?.fullName || user.value?.username || '')
```

Jadi PUT berhasil mengubah **database**, tapi state cache tetap menyajikan nama lama. Tidak ada yang fetch ulang; hanya browser refresh yang menjalankan `restore()` → `apiMe()`.

### Fix

`refreshUser()` baru di `web/app/composables/useAuth.ts` — memanggil `apiMe()`, assign ke `user.value`, return boolean, return false kalau tidak ada token, dan **sengaja tidak** menghapus token atau logout saat gagal (network error sesaat tidak boleh mengeluarkan sesi yang masih valid).

`users.vue` sekarang mendestructure `refreshUser` dan memanggilnya setelah `await load()` **hanya** bila `editing.value.id === me.value.id` — mengedit akun orang lain tidak boleh mengubah siapa yang sedang login, dan create tidak relevan.

Karena banner/menu/initials semuanya `computed` dari `user`, **satu assignment itu** memperbarui semua permukaan sekaligus; tidak ada perubahan per-komponen.

### Verifikasi

Rename admin → "Rename Probe", save, lalu **klik link Dashboard di sidebar** (bukan `goto_url`, karena itu bisa memicu reload) → `h2` = "Rename Probe", sidebar = "RP | Rename Probe | Admin". Lalu dikembalikan ke "ADMINISTRATOR" dan dicek ulang → "ADMINISTRATOR" / "AD".

> Jebakan harness: mencocokkan baris user dengan `/@admin/` lebih dulu akan cocok ke **avatar sidebar**, bukan baris tabel — lalu `.querySelectorAll` pada undefined melempar. Batasi pencarian baris ke string sel tabel yang khas, misalnya email `admin@internal`.

## 7l. Glow accent di kanan atas modal Add/Edit User (2026-10-05)

HIRO: "add smooth gradient in the top right and this color will follow user selected theme accent color".

Diaplication sebagai **pseudo-element `::after`** pada `.users-record-modal[data-slot='content']`, di dalam blok `<style>` **non-scoped** (wajib, alasan sama seperti animasi reveal: `UModal` di-teleport ke body).

Resepnya disalin dari glow `WelcomeBanner` yang sudah diukur terhadap template referensi: **bukan CSS gradient**, melainkan lingkaran 380px berwarna `var(--ui-primary)` dengan `blur(90px)` dan `opacity: 0.28`, diposisikan `top: -140px; right: -120px`, `border-radius: 9999px`.

Karena warnanya `var(--ui-primary)`, glow **otomatis mengikuti accent** — ganti tema, warnanya ikut tanpa kode tambahan. Mode terang menurunkan opacity ke 0.18, karena 0.28 terbaca sebagai tint lembut di navy gelap tapi jadi noda berat di permukaan hampir putih.

Tiga keputusan yang sifatnya menentukan:

1. **`::after`, bukan elemen nyata** — slot `#content` milik `UModal` adalah hal yang membuat `@submit` form tidak pernah sampai ke `save()` di file ini juga, dan elemen nyata akan di-reparent vendor tiap perubahan state.
2. **`pointer-events: none`** — orb-nya lingkaran besar di atas header; tanpanya ia akan menelan klik tombol close. Diverifikasi dengan `elementFromPoint` bahwa hit test tetap sampai ke tombol close.
3. **`header: 'relative z-10'` dan `body: 'relative z-10'`** ditambahkan ke prop `:ui`, agar konten tergambar **di atas** glow yang z-0.

Elemen `content` sudah `overflow: hidden`, dan itu persis clipping yang dibutuhkan supaya glow terbaca sebagai cahaya yang merembes dari sudut, bukan blob melayang.

### Verifikasi

Membaca computed style `::after`:

| Accent | Warna glow |
|---|---|
| green | `rgb(0, 220, 130)` |
| violet | `oklch(0.702 0.183 293.541)` |
| green (dikembalikan) | `rgb(0, 220, 130)` |

Ganti accent lewat submenu **Accent Color** di sidebar, screenshot mengonfirmasi glow jadi violet, lalu dikembalikan ke green (cookie `infra-cap.theme` kembali `{"primary":"green","neutral":"slate"}`).

Tinggi dialog tetap **650px**, tanpa scroll di 1080/900/800/768/720. Form diverifikasi ulang dengan glow aktif: buat `zzglow`(Staff) → "User created", baris muncul, lalu dihapus; server kembali ke admin/operator01/staf04.

> Catatan harness:
> - Komentar HTML **tidak boleh** berada di antara atribut sebuah komponen di template Vue — pindahkan ke atas tag.
> - Submenu sidebar punya tiga anak: Accent Color / Neutral Color / Appearance; nama warna ada di span `[data-slot=itemLabel]`, bisa dipilih lewat teks seperti 'violet' atau 'green'.
> - Override viewport CDP **hilang diam-diam** setelah siklus login/navigasi. Selalu pasang ulang `setDeviceMetricsOverride` sebelum mengukur tinggi/lebar, atau akan mengukur jendela 1264×569 dan salah menyimpulkan ada regresi layout.

## 8. Permintaan terbuka ke HIRO

> **SQL Server kantor pakai Windows Auth atau SQL Auth?**
> Kalau Windows Auth → connection string `Integrated Security=True`, app pool harus jalan sebagai domain service account, dan DB user login-nya perlu `Enable Windows Authentication`. Jawaban ini menentukan langkah setup IIS.

## CCTV Access — glow accent di modal New/Edit Record (2026-10-05)

HIRO: *"cctv acces modal add glowing like add users modal"*.

`web/app/pages/logbook/cctvacc.vue`, pseudo-element `::after` pada
`.cctv-record-modal[data-slot='content']` — sama persis resepnya dengan glow di dialog
Add/Edit User (`users.vue`), bukan CSS gradient melainkan **lingkaran** berwarna
`var(--ui-primary)` dengan blur besar.

| | Users dialog | CCTV dialog |
|---|---|---|
| ukuran | 250px | **300px** |
| blur | 60px | **70px** |
| opacity (dark) | 0.14 | **0.13** |
| opacity (light) | 0.09 | **0.09** |
| posisi | top -110 / right -90 | top -130 / right -110 |

Nilai CCTV sedikit **diperbesar** hanya karena dialognya jauh lebih lebar
(`sm:max-w-4xl`, terukur 896×500) — orb ukuran users ikut menghilang di sudutnya.
Bobot visualnya sama, bukan lebih kuat.

Tiga keputusan yang menentukan:

1. **`::after`, bukan elemen nyata** — slot `#content` milik `UModal` adalah hal yang
   membuat `@submit` form tidak pernah sampai ke `save()` di file ini juga, dan elemen
   content sudah `overflow: hidden` yang persis memberi clipping supaya glow terbaca
   sebagai cahaya yang merembes dari sudut.
2. **`pointer-events: none`** — orb-nya besar di atas header; tanpanya ia menelan klik
   tombol close.
3. **`header: 'relative z-10'` + `body: 'relative z-10'`** ditambahkan ke prop `:ui`,
   supaya judul dan field tergambar di atas glow yang z-0.

CSS-nya di blok `<style>` **non-scoped** yang sudah ada, karena `UModal` di-teleport ke
`<body>` — aturan scoped tidak akan pernah sampai ke elemen content.

### Verifikasi

| Accent | Warna glow |
|---|---|
| green | `rgb(0, 220, 130)` |
| violet | `oklch(0.702 0.183 293.541)` |
| green (dikembalikan) | `rgb(0, 220, 130)` |

- Screenshot crop 2x sudut kanan atas (lewat `Page.captureScreenshot` + `clip`) menunjukkan
  bloom hijau maupun violet dengan jelas.
- `elementFromPoint` di tengah tombol close tetap mendarat di dalam tombol → orb tidak
  menutupi klik.
- Jalur submit form diuji ulang setelah perubahan `:ui`: **Save Row** pada form kosong
  memunculkan peringatan "These fields are required: Section, Employee No, PIC Name,
  Purpose / Details, PIC Sign, ISD Sign." → rantai `@submit` → `save()` utuh.
- Modal ditutup, tabel tidak berubah. Server 11 record, UI "Showing 11 of 11" — cocok,
  tidak ada baris probe.

> Catatan harness:
> - Teks aksesibel tombol user di sidebar adalah `ADAdministratorAdmin` (inisial + nama +
>   role digabung), bukan `Administrator`.
> - `.click()` sintetis pada item submenu **tidak** membukanya; pakai `cdp
>   Input.dispatchMouseEvent` pada rect hasil `getBoundingClientRect()`.

## Handover Log Book — module baru (2026-10-05)

HIRO: *"now let's make handover page. in this page records all IT parts hand over to user.
table header start with Taken Date, Part Name, Brand, QTY, Employee No, Name, Section,
Signature, Remarks. pls make effect and transision or animation same like cctv page"*

Menggantikan placeholder `handover.vue` yang dibuat 2026-10-02.

### Backend

Entity baru **`handover_log_book`** (SortOrder 20, DisplayField `nomor`, 10 field), di-seed
oleh `SeedService.SeedHandoverLogBookAsync`:

| Field | Label | Tipe | Wajib |
|---|---|---|---|
| `nomor` | NO | Text | ya (auto, unik) |
| `tanggal_ambil` | Taken Date | Date | ya |
| `nama_barang` | Part Name | Text | ya |
| `merek` | Brand | Text | — |
| `qty` | QTY | Number | ya (default 1) |
| `no_pegawai` | Employee No | Text | — |
| `nama` | Name | Text | ya |
| `departemen` | Section | Text | — |
| `tanda` | Signature | Text (data-URL PNG) | — |
| `catatan` | Remarks | TextArea | — |

**`LogbookNumberService` harus digeneralisasi** — ini bagian yang tidak obvious:
`TryNextAsync` membandingkan `entitySlug != CCTV_SLUG` dan mengembalikan `(false, "")`.
Untuk handover itu berarti field `nomor` (required + unique) kosong di setiap create →
validasi gagal. Diganti dengan `HashSet` `NumberedSlugs` + `NextNumberAsync(slug, …)`
yang menerima slug sebagai parameter (counter-nya memang sudah membaca field `nomor` milik
entity itu sendiri, jadi tiap logbook bernomor sendiri mulai 1). `NextCctvNumberAsync`
kembali jadi satu baris mendelegasikan, sehingga `CctvLogbookController` dan assertion
`next-no` di `test-logbook.ps1` tidak tersentuh.

Catatan operasional: `Api.exe` harus **dihentikan dulu** sebelum `dotnet build` —
MSB3027, apphost tidak bisa menimpa `Api.exe` yang sedang terkunci.

### Frontend

`web/app/pages/logbook/handover.vue` meniru `cctvacc.vue` dengan sengaja: panel shell dengan
`:ui` per-instance, toolbar Search | Filter | Excel | Add Record, `LogbookFilterPopover` +
chip yang bisa dilepas (animasi tinggi 0fr→1fr), grid `table-fixed` + `colgroup` (tepat 10
`<col>` untuk 10 kolom), transisi baris FLIP, keyframes reveal/dismiss modal, glow accent
`::after` (300px / blur 70 / 0.13), dialog konfirmasi hapus dengan motion stagger, dan blok
print A4 landscape.

Semua CSS spesifik halaman berprefiks `handover-`. Yang shared (`.chips-slot`, `.row-*`,
`.logbook-scroll`, print) **sengaja diduplikasi** dengan nilai identik, bukan diekstrak, agar
satu halaman tidak bisa dirusak oleh edit di halaman lain.

**Satu bug nyata yang ditemukan dari screenshot:** popover filter shared meng-hard-code
dropdown kedua sebagai "PIC Name" / "All requesters" — salah total di lembar yang tidak punya
kolom PIC. Diperbaiki dengan dua prop **opsional** `personLabel` / `personPlaceholder` yang
**default-nya string CCTV yang sekarang**, jadi markup CCTV tidak berubah sama sekali.
Diverifikasi live: Handover membaca Name / All recipients, CCTV tetap PIC Name.

Halaman ini juga memakai `tanggal_ambil` untuk filter tanggal dan `nama` untuk filter
persona (CCTV memakai `tanggal` / `nama_pemohon`), dan search haystack mengecualikan
`tanda` supaya base64 signature ~1800 karakter tidak pernah mencocoki kata pencarian.

### Verifikasi (di browser, bukan hanya build)

- **Create** — tanggal/nama/QTY ter-prefill, signature digambar di canvas via
  `cdp Input.dispatchMouseEvent`, Save Row → "Record created", `nomor` dari server = **"1"**,
  signature tersimpan sebagai data-URL 1846 karakter.
- **Edit** — QTY 1→3, signature bertahan, `nomor` **tidak** terhapus (membuktikan
 Kolom field tersembunyi bekerja).
- **Search** — "latitude" → 1 of 1; "zzzznotfound" → 0 of 1 + "No rows match your filter";
  dikosongkan → 1 of 1.
- **Filter** — preset "This month" → chip `Taken Date: 2026-10-01 → 2026-10-05`, slot `is-open`.
- **Delete** — dialog membaca Part Name / Name / Employee No / Taken Date / QTY = nilai asli
  baris; Delete record → 0 of 0, server mengonfirmasi total 0.

Baris probe **sudah dihapus**, jadi `handover_log_book` kosong dan siap untuk data asli HIRO.
Entity id 9 di DB dev.

## Handover — canvas signature diperbesar (2026-10-05)

HIRO: *"canvas signature too small i think, could you redesign the modal form so the canvas
can have biger space"*.

### Dua sebab, dan hanya memperbaiki satu akan terlihat seperti tidak terjadi apa-apa

1. **Layout** — pad cuma menempati **satu kolom** dari grid 3 kolom form.
2. **Wrapper `inline-block` di `SignaturePad.vue`** — ini yang sebenarnya. `inline-block`
   berarti elemennya shrink-to-fit, dan **canvas tidak punya lebar intrinsik**, jadi
   "fit the content" resolve ke lebar Sekitar placeholder "Sign here": **terukur 124px**
   di dalam kolom yang sebenarnya ~250px. Jadi kolomnya masih ada ruang, tapi pad tidak
   bisa memakainya.

### Perbaikan

Prop **opsional** `fullWidth` di `SignaturePad.vue` (default `false`, jadi dialog CCTV yang
sengaja menaruh dua pad berdampingan **tidak tersentuh**). Saat aktif, wrapper jadi
`block w-full` **dan** root ikut dapat `w-full` — root itu block biasa, tanpa itu wrapper
tidak punya ruang tambahan untuk tumbuh.

Field Signature di form handover sekarang `sm:col-span-2 lg:col-span-3` dengan
`:height="140"`. Form juga diurut ulang: **Name** dapat satu baris penuh (nilai free-text
terpanjang, sebelumnya tergelit di sebelah Brand yang mostly kosong) dan Section pindah ke
samping Employee No.

Nilai **140**, bukan lebih tinggi, itu disengaja: dialog terukur 642px dan tidak boleh mulai
scroll di laptop biasa — pelajaran yang sama dengan perbaikan dialog Add User.

### Terukur

| | Sebelum | Sesudah |
|---|---|---|
| Canvas | 124 × 64 | **856 × 140** (~15× luas) |
| Dialog | 505px | 642px |

Sweep tinggi viewport (bukan cuma 1080p): 1080/900/800/768/720 dialog tetap 642px dengan
`scrollHeight === clientHeight` (tanpa scroll); 640/569 juga overflow 0 dengan dialog
mengecil ke 576/505.

D drew di pad itu: 954 piksel tinta di canvas 856×140, tombol Clear muncul, signature
tergambar penuh selebar dialog di screenshot.

**CCTV diukur ulang sesudahnya** — dua pad tetap **124 × 64**, dialog 503px, overflow 0.
Benar-benar tidak berubah. Data tidak tersentuh: handover 0 baris, cctv 11.

### Jebakan Vue yang|biaya satu 500 untuk seluruh halaman

Menulis **dua binding `:class` pada elemen yang sama** ditolak outright oleh
`@vitejs/plugin-vue` dengan "Duplicate attribute", dan itu menjatuhkan **seluruh halaman**
sebagai 500 "Failed to fetch dynamically imported module" — bukan error lokal. Semua
conditional class digabung jadi satu ekspresi array.

Diagnosisnya lambat karena satu alasan spesifik: browser menampilkan `500 Internal Server
Error` **tanpa overlay**, dan `curl` ke `/_nuxt/components/SignaturePad.vue` mengembalikan
404 sementara `/_nuxt/pages/logbook/handover.vue` mengembalikan 200 — jadi pengecekan URL
langsung mengarah ke file yang salah. Error ini juga baru muncul **setelah** `.nuxt`
dihapus dan dev server direstart; sebelumnya dev server menyajikan module graph basi dan
errornya tertutup. Kalau halaman 500 tanpa overlay, screenshot halaman **segera** — jangan
berasumsi errornya ada di file yang sedang kamu edit.

## CCTV — redesign form + canvas signature diperbesar (2026-10-05)

HIRO: *"i want the cctv signature canvas also make it bigger, redesign the modal form make it
professional look"*.

### Dua canvas

Penyebabnya **sama persis** dengan yang ditemukan di Handover: tiap pad duduk di **satu kolom**
grid 3-kolom, **dan** wrapper `SignaturePad` itu `inline-block` sehingga canvas shrink-wrap ke
lebar placeholder "Sign here"-nya sendiri. Keduanya 124×64.

Diperbaiki dengan prop `full-width` yang sama plus **grid 2-kolom bersarang**
(`mt-3 grid grid-cols-1 gap-3 sm:grid-cols-2`), sehingga dua pad tetap **berdampingan** —
dan itu disengaja: dua tanda tangan itu justru inti lembar ini (pemohon dan petugas ISD
menyetujui permintaan yang sama). Memisahkannya ke baris berbeda akan menyiratkan keduanya
tidak berhubungan.

**Terukur 124×64 → 422×130**, sekitar 7× luas. Dialog 503px → 694px, overflow 0 di
1080/900/800/768 dan mengecil ke 656 di 720. Tinggi 130, bukan lebih, karena dialog ini tidak
boleh mulai scroll di laptop biasa.

Lebar dialog **sengaja tidak dilebarkan** — 896px (`sm:max-w-4xl`) sudah cukup untuk sepuluh
field; memperlebar hanya menambah panjang baris yang tidak dibutuhkan sekaligus membuat 768px
lebih repot.

### Tiga seksi

| Seksi | Isi |
|---|---|
| **Request** | Date, Section, Employee No; lalu PIC Name (2 kolom) + Purpose (1 kolom) |
| **Access window** | Start Time, End Time — **dua** kolom, karena kolom kosong ketiga akan terbaca sebagai field yang hilang |
| **Authorisation** | PIC by ISD (lebar penuh), lalu dua canvas signature |

Judul seksi kecil (11px), uppercase, redup, masing-masing dengan `UIcon` kecil
(file-text / clock / pen-line) — menandai kelompoknya tanpa bersaing dengan label field di
bawahnya. Purpose dipendekkan dari `rows=2` lebar penuh menjadi `rows=1` satu kolom; itu yang
membayar tambahan tinggi canvas.

### Animasi stagger hampir rusak diam-diam — ini bagian menariknya

`.cctv-record-grid > *` dulu langsung menymatch field. Setelah redesign dibungkus tiga
`<section>`, `> *` hanya match **tiga section itu**. Tidak ada error, animasi tetap terlihat —
tapi setiap field di dalam satu section tiba sebagai satu slab, persis hal yang harus dicegah
oleh stagger. Diperbaiki dengan menymatch section **dan** `.cctv-record-grid > section > div > *`,
satu delay per SEKSI (0/70/140ms), dan pasangan signature paling akhir (210ms). Blok
`prefers-reduced-motion` dan `print` diperbarui dengan selector yang sama, kalau tidak keduanya
berhenti menutupi field.

### Verifikasi end to end (baris probe)

Isi sepuluh field, gambar di **kedua** pad, Save Row → baris muncul dengan **dua** image
signature (data-URL 4658 karakter masing-masing, jadi keduanya benar-benar tersimpan dan bukan
saling menimpa). Dialog hapus membaca Employee No / PIC / Purpose / Date / Section. Dihapus →
server kembali ke **11 baris CCTV, 0 handover, nol baris probe**.

> Jebakan harness yang memakan tiga percobaan: sesi login terus mati **dan** form diam-diam
> mengosongkan diri sendiri ("Username dan password wajib diisi") karena HMR reload dari edit
> CSS saya sendiri terjadi di antara fill dan submit. Mengisi **dan** submit dalam **satu**
> `browser_exec` call adalah pola yang bisa diandalkan; mengisi di satu call lalu submit di
> call berikutnya tidak.

## CCTV — urutan field form according (2026-10-05)

HIRO: *"change the position of date make it same line on section access windows, in order ->
Date, Start Time, End Time. Then in the request section in order -> Section, Employee No,
PIC Name, below that PIC by ISD, Purpose. then in Signature section make Signature title"*.

### Struktur hasil (dibaca ulang dari DOM, bukan diasumsikan)

| Seksi | Field |
|---|---|
| **Request** | Section, Employee No, PIC Name, PIC by ISD, Purpose |
| **Access window** | Date, Start Time, End Time |
| **Signature** | PIC Sign, ISD Sign |

Dua konsekuensi layout yang perlu diingat:

1. **Access window** berubah dari grid 2 kolom ke `sm:col-cols-3`, karena sekarang ada
   **tiga** nilai persis di baris itu — kolom kosong keempat akan terbaca sebagai field
   yang hilang.
2. **PIC by ISD pindah keluar** dari seksi Authorisation ke dalam Request. Itulah sebabnya
   seksi ketiga sekarang diberi judul **"Signature"**, bukan "Authorisation": isinya hanya
   dua pad, jadi judul yang lebih luas mengklaim lebih dari yang_isinya.

`sm:col-span-2` pada **Purpose** berpindah ke kolom lain di baris yang sama (sebelumnya
PIC Name yang 1 kolom; sekarang PIC by ISD 1 kolom dan Purpose 2 kolom), karena Purpose
adalah nilai free-text terpanjang sedangkan PIC by ISD hanya nama yang ter-prefill dari
sesi. `mt-3` pada grid pad dihapus karena `mb-2` pada judul seksi sudah memberi jarak itu —
`mt-3` itu hanya ada untuk menyingkiri baris yang sekarang tidak lagi memisahkan keduanya.

### Tingginya justru turun

Dialog **694px → 626px**ZBANpad tetap 130px, karena tiga field jadi satu baris
(Date + Start + End) dan Purpose pindah seeksip PIC by ISD — satu baris utuh hilang.
Sweep 1080/900/800/768/720 semua membaca 626px overflow 0; di 640 menyusut ke 576px dengan
pad 415×130, tetap overflow 0.

### Verifikasi

Diuji ulang end to end pada baris probe **sesudah** pengurutan: diisi mengikuti posisi
BARU, gambar di kedua pad (904 piksel tinta masing-masing), Save Row → baris muncul dengan
dua image signature 4658 karakter, dihapus → server kembali ke **11 baris CCTV, nol ZZ
Probe**.

CSS stagger tidak perlu diubah: selector-nya menyasar `> section > div > *`, dan
pengurutan ini hanya mengubah **field mana** di tiap seksi, bukan strukturnya.

## CCTV — baris kedua Request ditukar (2026-10-05)

HIRO: *"swap position of PIC by ISD and Purpose, keep purpose use 2 grid"*.

Purpose sekarang **pertama** dengan `sm:col-span-2`, PIC by ISD di kolom ketiga.
Grid tetap 3 + 3, baris tetap sama, tinggi tetap sama — hanya yang mana yang di kiri.

Diverifikasi dengan **membaca posisi label dari DOM**, bukan Apenas melihat screenshot:

```
Section      @x=532
Employee No  @x=821
PIC Name     @x=1111
Purpose      @x=532   <- kiri, 2 kolom
PIC by ISD   @x=1111  <- kanan, 1 kolom
```

Dialog tetap 626px overflow 0, dua pad tetap 422×130 berdampingan.

> Kebiasaan yang perlu dijaga: ketika permintaan pengurutan datang, **periksa juga blok
> komentar** di sekelilingnya, bukan hanya markup-nya. Komentar seksi di file ini masih
> menyebut urutan lama "PIC by ISD dan Purpose di bawah … 3 + (1 + 2)", dan komentar basi
> seperti itulah yang membuat orang berikutnya "memperbaiki" order-nya kembali.

## CCTV — icon plate penuh di title dialog (2026-10-05)

HIRO: *"add cctv icon in the form title, position in left title and subtitle"* →
*"make it full in the wrapper, dont separate the subtitle"*.

### Butuh TIGA putaran pengukuran, dan tidak satu pun melempar error

Gejalanya selalu cuma **angka piksel yang salah**, jadi tiap perbaikan harus diverifikasi dengan
`getBoundingClientRect`, bukan dengan dilihat saja:

1. **`size-9`/`size-10` diam-diam kalah.** `height` tetap dan `align-self: stretch` menyetel
   property yang **sama**; utility menang, jadi plate tetap bujur sangkar di header dua baris.
2. Ganti `w-10` + **`grid`** + `self-stretch` gagal **ke arah sebaliknya**, terukur 40×29:
   `display: grid`membuat alignment context sendiri, jadi `align-self` tidak pernah sampai ke
   cross axis baris dan elemen runtuh ke tinggi konten satu barisnya.
3. **Penyebab sebenarnya adalah tinggi header yang dikunci vendor**, bukan alignment plate-nya:
   header `UModal` membawa `min-h-(--ui-header-height)` — kunci 4rem yang sama yang membuat
   `PageHeader` jadi title-only di project ini — dan dengan `p-4 sm:px-6` bawaan, 32px padding
  -nya menyisakan content box hanya 32px untuk blok teks setinggi 41px. `min-h-0` membatalkan
   lantai itu sehingga **konten** yang menentukan tinggi, dan `items-stretch` pada header —
   bukan `items-center` — yang membuat semua item mengambil tinggi penuh baris.

**Hasil akhir terukur: plate 40×33 مقابل text block 33px** — persis sama, dan berlaku untuk
New Record (ikon video) maupun Edit Row (ikon square-pen).

### Kombinasi yang benar

```
header : relative z-10 flex items-stretch gap-3.5 p-4 min-h-0 sm:px-6
plate  : flex w-10 shrink-0 items-center justify-center self-stretch rounded-xl
         bg-primary/10 text-primary ring-1 ring-inset ring-primary/20 dark:bg-primary/15
```

Lebar tetap, **tanpa kelas tinggi sama sekali**, dan harus anak **flex** bukan anak grid.

### Kenapa #header diganti seluruhnya, bukan #title

`Modal.vue` me-render `<slot name="title">` **di dalam** `<DialogTitle>`-nya sendiri, yang
bersAUDARA dengan `<DialogDescription>`. Plate di slot itu hanya bisa setinggi baris title dan
tidak pernah bisa menj，dua baris — permintaan ini secara struktural mustahil dari #title.
Mengambil #header berarti mengambil alih tombol close juga (slot itu membungkus wrapper, slot
#actions, dan `<DialogClose>` sekaligus, Modal.vue baris 100–135), jadi tombol close dibangun
ulang sebagai `<button>` asli yang memanggil callback `close` milik DialogRoot.

**Kedua jalur penutupan diverifikasi masih jalan setelah pengambilalihan:** klik close menutup
dialog, ESC juga menutup, tabel tetap 11 of 11 di keduanya, dan `aria-label="Close"` terjaga.

Title dan subtitle kini **satu blok** (`min-w-0 flex-1`, title `leading-tight`, subtitle
`mt-0.5 text-sm leading-snug`) sehingga pasangan itu terbaca sebagai satu label dua baris,
bukan keterangan yang melayang di bawah judul. Tinggi dialog justru **turun**, 638 → **619px**,
overflow 0 di 1080/900/800/768/720.

> Pengulangan pelajaran project ini: kalau permintaannya soal **TASTE** bukan perilaku, tampilkan
> hasilnya dan tanya dulu sebelum commit. Versi pertama ikon ini saya commit lalu ditolak
> HIRO ("make it full in the wrapper, dont separate the subtitle") — bertanya memakan satu
> round, jauh lebih murah daripada mengirim header yang salah tampilan lalu revert.

## Handover — form disamakan dengan CCTV (2026-10-05)

HIRO: *"on new handover form adapt style from cctv form, then make remarks in the right of
name. make it use 2 colum grid. also make the section title like form cctv access"*.

Dua logbook yang terlihat berbeda terbaca sebagai dua aplikasi berbeda — jadi ini **salin
sengaja**, bukan desain paralel.

### 1. Header

Slot `#header` diganti seluruhnya, sama persis dengan CCTV: plate accent setinggi penuh
**40×29 terhadap text block 29px** (fills=true, terukur), ikon **package** untuk New Handover
dan **square-pen** untuk Edit Row, title+subtitle jadi satu blok `min-w-0 flex-1`, tombol close
dibangun ulang memanggil callback `close` milik DialogRoot.

Semua tiga fakta yang dipelajari di halaman CCTV dipakai ulang, **bukan** ditemukan ulang:

- slot `#title` **mustahil** menjangkau dua baris — `Modal.vue` me-render-nya **di dalam**
  `<DialogTitle>`, yang bersaudara dengan `<DialogDescription>`;
- `min-h-0` membatalkan lantai `min-h-(--ui-header-height)` milik vendor;
- `items-stretch` (bukan `items-center`) yang membuat item mengisi tinggi baris;
- plate butuh **lebar tetap, tanpa kelas tinggi sama sekali**, dan harus anak **flex**.

### 2. Tiga seksi

| Seksi | Isi (baris 1 | baris 2) |
|---|---|
| **Part** | Taken Date \| QTY | Part Name \| Brand |
| **Recipient** | **Name \| Remarks** | Employee No \| Section |
| **Signature** | Recipient Sign | — |

Permintaan spesifik HIRO — *Remarks di kanan Name* — terukur benar: **Name@x=204,
Remarks@x=631**, satu baris, Remarks di kanan. **Dua kolom** justru yang membuat pasangan itu
mengisi baris penuh; di tiga kolom akan ada celah.

Label field diubah dari "Signature" jadi "Recipient Sign" karena **seksi**nya sudah bernama
Signature — labelnya akan mengulang judulnya sendiri.

### 3. CSS stagger wajib ditulis ulang

`.handover-record-grid > *` dulu langsung match field. Sekarang anak langsungnya adalah tiga
`<section>`, jadi `> *` saja akan men-*stagger* tiga section itu dan **tidak ada field di
dalamnya** — kegagalan parsial yang senyap, karena animasinya tetap terlihat dan tidak ada error
yang muncul. Sekarang menyasar section **dan** `> section > div > *`, satu delay per section
(0/70/140ms). Blok `prefers-reduced-motion` dan `print` diperbarui dengan selector yang sama,
kalau tidak keduanya berhenti menutupi field.

Pad terukur 415×130, dialog 687px dengan overflow 0 di 1080/900/800/768, menyusut ke 656 di 720
dan 576 di 640.

### Verifikasi end to end (baris probe)

Create (807 piksel tinta, Save Row, nomor ter-assign) → Edit (judul berubah ke "Edit Row" dengan
ikon pena, QTY 1→5, signature 4446 karakter **bertahan** — itu lagi perilaku
omit-field-tersembunyi) → dialog hapus membaca Part Name / Name / Employee No / Taken Date / QTY
= nilai asli baris → dihapus → server kembali **0 baris handover, 11 baris CCTV, nol probe**.

## Handover — urutan kolom diperbaiki, Signature di tengah (2026-10-05)

HIRO: *"i want this position / Taken Date | Part Name / Brand | QTY / (baris kosong) /
Employee No | Name / Section | Remarks / make the signature section in the center of form"*.

Urutan sekarang dibaca **mendatar per baris**, bukan menurun per kolom — diverifikasi dengan
membaca label yang benar-benar ter-render per seksi:

| Seksi | Isi |
|---|---|
| **Part** | Taken Date \| Part Name · Brand \| QTY |
| **Recipient** | Employee No \| Name · Section \| Remarks |
| **Signature** | Recipient Sign |

Pasangan identitas (Employee No + Name) sengaja memimpin seksi Recipient — nomor dan orang yang
memiliki akun itu memang satu paket. Baris kedua brought Section dan Remarks.

> Catatan: ini **menggantikan** layout yang di-commit beberapa jam sebelumnya (Name | Remarks di
> baris 1, Employee No | Section di baris 2). Permintaan "pasangan kolom" dan permintaan
> "urutan baris" adalah dua hal berbeda, dan yang terakhir inilah yang berlaku.

### Centering butuh DUA mekanisme berbeda

Mencampur keduanya akan menghasilkan seksi yang setback centering-nya:

- **Judul seksi** di-center dengan `justify-center` pada flex row-nya sendiri. `items-center`
  tetap ada, karena sumbu itu soal menyejajarkan ikonnya.
- **Pad** di-center dengan `mx-auto` di dalam wrapper `max-w-2xl`, sehingga center-nya
  **terhadap dialog**. Merapitkannya ke kolom grid lalu `justify-center` adalah cara yang
  tampak wajar dan **diam-diam tidak melakukan apa-apa** di sini: pad adalah anak tunggal
  seksinya, jadi tidak ada kolom kedua untuk disejajarkan.

`max-w-2xl`, bukan lebar penuh, itu bagian yang disengaja — kotak signature yang diregangkan ke
856px bukan kotak signature, itu garis dengan gelayangan di atasnya. Pad terukur **672×130**,
lebar yang memang ditandatangani orang di kertas.

### Jebakan harness yang menghasilkan false negative

Pemeriksaan centering pertama saya membandingkan pad terhadap **border box** body modal dan
melaporkan leftGap 105 vs rightGap 120, yaitu "tidak|center". Padahal **sudah** center — padding
horizontal 20px milik body ikut terhitung di border box-nya, jadi perbandingannya dilakukan
terhadap kotak yang 40px lebih lebar dari konten sebenarnya. Diukur terhadap **content box
seksi lain** hasilnya leftGap 85 = rightGap 85 dan headingOffset 0 — itulah kebenarannya.

> **Aturan:** saat centering apa pun di dalam container berpadding, ukur terhadap **saudara seksi
> yang sama**, jangan pernah terhadap border box container-nya.

Sweep: dialog 687px dengan overflow 0 di 1080/900/768, menyusut ke 656 di 720.

Verifikasi end to end (baris probe): create (873 piksel tinta, Save Row, sepuluh field
tersimpan) → dihapus → server kembali **0 baris handover, 11 baris CCTV, nol probe**.

## Handover — Name tidak lagi ter-prefill, placeholder baru (2026-10-05)

HIRO: *"employee no placeholder change to 939432. do not fill name to Administrator put
placeholder Recepient"*.

Prefill itu ada karena form grid rata-rata dulu menganggap "menyerahkan part ke diri sendiri"
adali kasus umum — dan itu justru **bukan** apa yang yang terjadi pada handover. Petugas IT adalah orang yang
**menyerahkan**, bukan yang **menerima**, jadi prefill-nya mengarah ke pihak yang salah di baris
itu, dan membuat field terlihat terjawab sebelum labelnya sempat dibaca.

### Yang diubah

- `form.nama = currentUserName()` dihapus dari `openCreate`.
- Dua simbol jadi mati dan **dihapus**, tidak ditinggalkan: `currentUserName()` dan
  `const { user: me } = useAuth()`. Halaman ini sekarang tidak lagi memakai `useAuth` sama
  sekali — perlu dicek, karena `useAuth` tidak pernah ada di daftar import (itu auto-import),
  jadi sisa referensinya mudah terlewat.
- Placeholder Employee No `940900` → **`939432`**.
- Placeholder Name `"Recipient's full name"` → **`Recipient`**.

### Verifikasi

Dibaca ulang semua input yang ter-render: `nama` EMPTY dengan `ph=Recipient`, `no_pegawai`
EMPTY dengan `ph=939432`, `qty` masih ter-prefill `1`, `tanggal_ambil` masih hari ini.

Validasi wajib dicek ulang **karena prefill lama menutupinya** — menekan Save Row pada form
kosong kini melaporkan *"These fields are required: Part Name, Name, Signature"*, yang benar dan
membuktikan Name sekarang benar-benar wajib diketik. Sebelumnya error Name tidak akan pernah
terjevak di jalur create karena field-nya tidak pernah kosong.

Dialog tetap 687px, data tidak tersentuh (0 handover, 11 CCTV).

## Handover — label "Recipient Sign" dihapus (2026-10-05)

HIRO: *"Recipient Sign title to center"* → lalu langsung *"hapus saja Recipient Sign title"*.

Yang perlu dicatat adalah **kenapa** dua permintaan itu saling bertentangan dan hanya yang
kedua yang berlaku: judul seksi tepat di atas pad sudah berbunyi **"SIGNATURE"** dengan gaya
uppercase redup yang sama dengan Part dan Recipient, jadi label field satu baris di bawahnya
mengulang hal yang sama dua kali. Satu pad lebar di bawah judul Signature hanya punya satu
makna yang mungkin — label itu murni duplikasi, dan HIRO melihatnya begitu setelah label itu
dijadikan center di sebelah pad. Trik `ui.labelWrapper: 'w-full justify-center'` yang
ditambahkan sesaat sebelumnya ikut hilang bersamanya.

### Yang TIDAK BOLEH ikut terhapus

- **`name="tanda"`** — inilah yang mengikat field ke `form.tanda` di state `UForm`. Menghapus
  label tidak boleh berarti menghapus name.
- **`required`** — tetap menggambar asterisk merah dan tetap menggerakkan validasi halaman ini.

### Verifikasi

Seksi Signature kini me-render **nol label** sementara judulnya tetap berbunyi "Signature";
pad tetap center di lebar 672px dengan **leftGap 85 = rightGap 85**; dan menekan Save Row pada
form kosong **tetap** melaporkan *"These fields are required: Part Name, Name, Signature"* —
jadi field-nya masih wajib walau tidak lagi|SWEATKAN dirinya sendiri. Dialog 687px overflow 0,
data tidak tersentuh (0 handover, 11 CCTV).

> Pelajaran yang layak digeneralisasi: di project ini HIRO sudah **dua kali** meminta
> sesuatu di-center lalu meminta menghapusnya, dan dua-duanya permintaan kedua yang lebih baik.
> Tandranya: hal yang diminta di-center itu sudah berada persis di bawah judul yang
> mengatakan hal yang sama. Saat diminta menengahkan sebuah judul, cek dulu apakah judul itu
> memang perlu ada.

## Tema default: accent green + neutral zinc, dan restore yang benar-benar jalan (2026-10-06)

HIRO: *"make accent color green, and neutral color zinc as default theme for all user"*.

Sesi sebelumnya meninggalkan pekerjaan ini **setengah jadi dan belum di-commit**. Dua bug nyata
ketahuan waktu verifikasi — keduanya lolos dari pemeriksaan statis dan hanya muncul saat dijalankan.

### Bug 1 — `setPrimary` diam-diam ikut mengubah netral

`persist()` membaca `appConfig.ui.colors`, lalu menulis ulang **kedua** kunci ke cookie. Di luar
component setup `appConfig` bukan instance yang hidup, jadi `neutral` yang ditulis adalah nilai
default modul — **`stone`**, bukan `zinc`.

Terukur: `setPrimary('violet')` menghasilkan cookie `{"primary":"violet","neutral":"stone"}`.
Artinya memilih satu warna merusak pilihan warna lainnya.

Fix: helper `currentChoice()` yang membaca kedua kunci dari `appConfig`, memvalidasi tiap nilai
terhadap `VALID_PRIMARY`/`VALID_NEUTRAL`, lalu jatuh ke `DEFAULT_*` bila tidak valid. Tiap setter
persist dari situ. Sekarang satu sumber jawaban untuk "warna apa yang sedang aktif".

### Bug 2 — `restore()` dipanggil dari tempat yang salah, DIEMPAT KALI

`restore()` dicoba dari `onMounted` UserMenu → `onMounted` app.vue → plugin `onNuxtReady` →
plugin yang dipanggil langsung. **Keempatnya mengabaikan cookie.** Bukti yang makeshift: cookie
di-set ke violet/slate — warna yang **bukan** default lama, jadi tidak bisa dijelaskan oleh
migrasi — lalu di-reload, `--ui-primary` tetap hijau.

Penyebabnya `useCookie`: ref-nya di-resolve terhadap payload Nuxt instance yang sedang aktif, dan
panggilan dari `onMounted` komponen berjalan dengan effect scope komponen itu, bukan scope app.
Jadi ref yang dikembalikan bukan ref yang dibaca seluruh app. Yang justru tetap bekerja adalah
`setPrimary`/`setNeutral`, karena click handler di komponen ter-mount adalah konteks di mana ref
bersama itu memang di-scope.

Akibatnya `useCookie` **dibuang** sama sekali. Cookie dibaca dan ditulis langsung lewat
`document.cookie`. Kolornya tetap tinggal di `appConfig` — itu yang dibaca komponen Nuxt UI, dan
Nuxt UI memperlakukannya reaktif, jadi assignment memperbarui UI yang sedang berjalan.

Fix: plugin baru `web/app/plugins/theme.client.ts`, `restore()` dipanggil **langsung dari body
plugin** (bukan di dalam `onNuxtReady` — bentuk itu juga sudah dicoba dan gagal). `.client`
supaya tidak jalan saat SSR. Call site di `app.vue` dan `UserMenu.vue` dihapus, sisanya
komentar penjelas.

### Dua sumber kebenaran untuk satu setting

`app.config.ts` (`primary: 'green', neutral: 'zinc'`) adalah runtime truth yang dibaca
komponen; `DEFAULT_PRIMARY`/`DEFAULT_NEUTRAL` di composable adalah truth lapisan persistensi.
Keduanya diekspor dan saling-rujuk di komentar. Pernah melenceng: default lama green/slate
bertahan setelah file satu berubah.

### Migrasi cookie lama

Tanpa migrasi, permintaan ini hanya setengah jadi — dan kegagalan-nya tak terlihat di mesin yang
sedang menguji: setiap browser yang **pernah** membuka app (yaitu semua browser dengan user
sungguhan) tetap menyimpan slate-nya dan tidak pernah melihat default baru. Orang yang menguji di
profil baru akan melihat zinc dan melaporkan sukses.

`LEGACY_DEFAULTS = { primary: 'green', neutral: 'slate' }` diperlakukan sebagai **"tidak ada
pilihan"**, di-default-kan, lalu ditulis ulang. Trade-off ini eksplisit dan kecil: orang yang
memang pernah memilih tepat green + slate tidak bisa dibedakan dari yang tidak pernah memilih,
dan cookie-nya diperlakukan sebagai belum memilih. Alternatifnya — membiarkan cookie basi —
berarti perubahan default tidak terlihat sama sekali ke seluruh user base yang sudah ada.

### Verifikasi (semua lewat UI sungguhan + CDP, bukan baca cookie)

| Kasus | Hasil |
| --- | --- |
| Tanpa cookie | primary `#00DC82` (green), bg `oklch(0.21 0.006 285.885)` = zinc |
| Pilih **violet** | primary `oklch(70.2% 0.183 293.541)`, cookie `{primary:violet, neutral:zinc}` — **netral tidak ikut berubah** |
| Pilih **slate** | bg `oklch(0.208 0.042 265.755)`, cookie `{...neutral:slate}` — netral benar-benar berubah, ada bukti numerik |
| Reload setelah violet+slate | primary & bg **identik** → plugin restore bekerja |
| Cookie lama green+slate | ditulis ulang jadi `{primary:green, neutral:zinc}`, bg jadi zinc |
| Cookie rusak `%7Bbroken` | `#__nuxt` children = 1, path `/`, app tidak brick |
| Sweep `/logbook/cctvacc` (11 baris), `/logbook/handover` (1), `/users` (3) | semua render, primary ikut tema |

Submenu accent/neutral hanya terbuka setelah diklik dengan pointer sungguhan lewat
`Input.dispatchMouseEvent` — `element.click()` sintetis pada opsi select Reka UI tidak memilih.

Placeholder baru di handover ikut terverifikasi di dalam dialog Add Record:
`Keyboard / Mouse / Monitor / etc...` dan `Dell / Lenovo / HP / etc...`. Submit kosong tetap
memunculkan error → validasi form tidak ikut mati.

### Yang TIDAK saya ubah

Tidak ada theme override global. Permintaan ini memang tentang **default global**, jadi
`app.config.ts` yang tepat sasaran — bukan `dashboardPanel` atau slot lain yang pernah
membocorkan scrollbar ke halaman yang tidak benar.

## CCTV — chip preview tanda tangan diperbesar (2026-10-06)

HIRO: *"the sign preview in the table a bit small, can you improve"*.

Yang menghambat BUKAN kolomnya, tapi chip-nya — dan itu yang harus dibuktikan dulu sebelum
mengubah apa pun. Terukur di viewport kantor 1920: kolom PIC SIGN dan ISD SIGN **164px**,
`px-3` menyisakan 140px content box, sementara chip-nya hanya **108px**. Jadi ~32px dari tiap
kolom **tidak terpakai sama sekali**, dan tinta terkunci di 98×32.

PNG yang tersimpan rasio **3.2:1** (422×130), jadi yang membatasi adalah **lebar**, bukan
tinggi. Chip 132px + `h-10` menghasilkan tinta **122×40** — sekitar 27% lebih besar linear —
sambil **meninggalkan `<colgroup>` apa adanya**. Mengalokasikan ulang persentase kolom akan
memindahkan semua kolom lain dan berisiko merusak properti "dua kolom tanda tangan selalu sama
lebar" yang justru alasan `<table-fixed>` + `<colgroup>` ada di file ini.

### `max-w-full` itu WAJIB, bukan sekadar pengaman

Tabel membawa `min-w-[1180px]`, jadi di viewport **1280 atau 1440** kolom tanda tangan hanya
**117px** (93px content box), sementara di layar kantor 164px. **Terukur tanpa `max-w-full`:
chip 132px melebihi selnya sendiri sebesar 15px di kedua lebar itu** dan mendorong konten ke
kolom Start Time. Dengan `max-w-full`, chip menyusut mengikuti kolomnya.

Kekhawatiran yang wajar — "chip jadi mengikuti kolom, jadi baris yang berisi tanda tangan
selalu beda lebar dari baris yang berisi `—`" — **tidak berlaku di sini**. Ketidaksamaan itu
dari layout **auto**, di mana `w-[n%]` pada `<th>` cuma **hint** dan browser
membagikan sisa ruang tidak rata per baris. Under table-fixed + `<colgroup>`,
lebar kolom deterministik dan identik di semua baris, jadi `min(132px, sel)`
menghasilkan angka yang sama untuk semua baris.

### Cara mengukur tanpa menebak

Chip **LAMA dan BARU diukur berdampingan di sel yang sama** — node klon disisipkan ke DOM
yang sama lalu kedua-nya di-`getBoundingClientRect()` dalam satu panggilan. Ini menghapus
dua sumber kesalahan sekaligus: membandingkan angka antar sesi, dan menghitung dari CSS apa
yang seharusnya terjadi.

| viewport | kolom | chip LAMA / tinta | chip BARU / tinta |
| --- | --- | --- | --- |
| 1280 | 117px | 108px / 98×32 | 93px / 83×40 |
| 1920 | 164px | 108px / 98×32 | 132px / 122×40 |

### Trade-off yang harus dinyatakan

Di 1280 chip sekarang **mengecil** (tinta 83px, bukan 98px lama) karena chip yang lebih lebar
dari kolomnya akan mendorong sel tetangga. Di 1600/1920 — layar yang HIRO pakai — tinta jadi
**98×40 dan 122×40**, jelas lebih terbaca. Jadi permintaan "perbesar" terpenuhi di layar
kantor, dan di layar sempit luar biasa justru dikecilkan demi tidak merusak layout.

Sweep 1280/1440/1600/1920: tidak ada clipping atau pergeseran di lebar mana pun, jarak ke
kolom berikutnya tetap 12–20px, dan kedua kolom tanda tangan **tetap persis sama** di semua
lebar. Screenshot 1920 mengonfirmasi tinta terbaca, seragam, dan berada di dalam selnya.

> Catatan harness: perintah `Stop-Process` untuk restart dev server **diblokir tanpa
> persetujuan** dan tidak dicoba ulang. HMR ternyata sudah menyajikan kode baru — dibuktikan
> dengan membaca `className` yang tersaji, bukan dengan menganggapnya benar.

> Pelajaran yang lebih luas: **ukur dulu, baru ubah bagian yang terbukti menjadi pembatas.**
> Dugaan awal saya adalah kolomnya yang sempit; pengukuran membuktikan chip-nya yang kecil,
> dan kolomnya justru punya 32px yang tidak terpakai. Dan untuk data yang tidak bisa dibaca
> dengan yakin, mengatakannya adalah hasilnya — bukan mengisinya dengan tebakan.

## Signature PNG auto-crop kiri-kanan (2026-10-06)

Permintaan HIRO: *"make auto crop right and left the signature image result when there is
empty space"*. Commit `a4a34b0`, satu file: `web/app/components/SignaturePad.vue`.

### Masalahnya

Pad signature di dialog CCTV **422x130**, tapi tangan orang hampir nunca mengisi lebar
itu. PNG yang tersimpan jadi membawa margin kosong yang lebar, dan preview di tabel
mengecilkan **seluruh** gambar itu ke dalam chip setinggi 40px dengan `object-contain` —
jadi yang kecil adalah tintanya, bukan kotaknya.

### Yang dikerjakan

`exportDataUrl()` di `SignaturePad.vue` memotong margin transparan **kiri dan kanan saja**
(kedua sisi yang diminta), menyisakan bantalan **3 CSS px**, lalu mengembalikan PNG dari
canvas baru. Tinggi **sengaja** tidak disentuh: pad-nya pendek dan hampir penuh.

Tiga kondisi fallback, supaya tanda tangan tidak pernah hilang oleh crop:

| kondisi | hasil |
| --- | --- |
| ada tinta | dipotong + bantalan 3px |
| tidak ada tinta sama sekali | canvas penuh (seperti sebelumnya) |
| tinta < 16px (mis. satu titik nyasar) | canvas penuh |

Batasannya dihitung dalam **device pixel** karena backing store di-scale
`devicePixelRatio`; satu-satunya konversi yang perlu adalah `3 x dpr`.

### Efek samping yang WAJIB diperbaiki di perubahan yang sama

`paint()` menggambar ulang signature tersimpan dengan
`drawImage(img, 0, 0, width, height)` — meregangkan ke seluruh pad. Itu benar **hanya
selama** gambar tersimpan memang sebesar pad. Begitu export jadi lebih sempit dari pad,
mengedit baris akan **meregangkan** tinta melintasi lebar penuh: tanda tangan yang digambar
pada 55% lebar pad akan kembali pada 100%, lebih lebar dari apa pun yang bisa digambar user.
Terbukti di browser: record ter-crop 227px kembali **tergambar 422px**.

Fix: `paint()` sekarang menggambar pada **ukuran natural**
(`drawImage(img, 0, 0, img.naturalWidth, img.naturalHeight)`) dan tetap di kiri-atas,
supaya geometri yang ditandatangani user tetap sama saat diedit.

### Terverifikasi di browser (1920, bukan ditebak)

| yang diukur | hasil |
| --- | --- |
| goresan di 55% lebar pad -> PNG tersimpan | **113x130** (sebelumnya 422x130) |
| piksel tinta sebelum vs sesudah crop | **435 vs 435** — tidak ada yang terpotong |
| ink di dialog Edit untuk record ter-crop | **221px** dari PNG 227px (bukan 422) |
| tinta preview baris legacy (belum ter-crop) | 33x38 |
| tinta preview baris ter-crop | **68x40** |

Record lama **tidak tersentuh** — crop hanya berlaku saat export, jadi 13 record yang
sekarang ada tetap 422x130 dan tetap tampil apa adanya.

### Jebakan yang hampir menipu saya

Screenshot pertama **terlihat seperti crop justru memperkecil** tampilan: goresan uji saya
tinggi amplitudonya rendah, jadi memang melebar dan pendek. Angka yang mengalahkannya —
`vision` bilang "rows below look bigger", padahal tinta baris legacy hanya 33x38 vs 68x40
untuk yang ter-crop. Goresan uji kedua yang setinggi penuh mengonfirmasi arahnya benar.
Pelajarannya sama seperti di atas: **measurement menang atas screenshot**, dan untuk menilai
ukuran tinta, `naturalWidth x getBoundingClientRect()` lebih jujur daripada mata.

> Probe row yang dibuat untuk pengukuran (Crop Probe, Crop Realistic, Crop Edit,
> Full Height) **sudah dihapus semua**; tabel kembali ke 13 baris.

### BUG yang saya perkenalkan sendiri: tinta 2x besar + meleset di dialog Edit

HIRO melapor: *"in edit row modal, the signature is moved to the right"*. Dua defect nyata,
**keduanya konsekuensi dari crop di atas** — sudah diverifikasi ulang di browser, bukan
menebak.

**1. Tinta tergambar DUA KALI LEBIH BESAR di layar HiDPI.** `paint()` menggambar
`img.naturalWidth` (device pixel) ke dalam context yang **sudah** di-`scale(dpr, dpr)` oleh
`resize()`. Jadi di dpr=2 tinta keluar 2×. Di dpr=1 tidak terlihat sama sekali — itulah
alasannya lolos dari pengujian saya sebelumnya, dan **layar 1920 laptop HIRO yang
memunculkannya**. Terukur: PNG 201px tapi tinta gambar **392 device px**, mengisi setengah pad.

**2. Posisi dianggap "meleset ke kanan".** Crop membuang posisi asli tinta di dalam pad, jadi
`x = 0` hanya hasil "nempel di tepi kiri dengan ekor kosong panjang" — itu terbaca meleset,
bukan sekadar rata-kiri. `vision` bahkan melapor "left-anchored", jadi laporan mata dan
visi sama-sama salah arah; yang benar adalah **ekornya yang hilang penyeimbangnya**.

Fix di `paint()`: bagi dengan `dpr`, lalu **center horizontal**. Posisi vertikal tidak
disentuh karena export tidak memotong tinggi — jadi `y` masih informasi yang benar.

| kondisi | tintanya | jarak kiri | jarak kanan |
| --- | --- | --- | --- |
| dpr=2, SEBELUM | 392 device px (2×) | 5 | 447 |
| dpr=2, SESUDAH | **196 device px (1:1 dari PNG 201)** | **324** | **324** |
| dpr=1, SESUDAH | **196px** | **113** | **113** |

Kiri == kanan di kedua DPR = benar-benar center, dan ukuran tintanya cocok 1:1 dengan PNG
yang tersimpan, jadi tidak lagi dobel dan tidak gepeng.

> Pelajaran: **efek samping dari sebuah optimasi bisa tersembunyi justru di konfigurasi
> tempat saya menguji.** dpr=1 adalah kondisi yang justru MENUTUPI bug — yang hanya muncul
> di dpr>1 akan lolos semua test di sini. Untuk canvas HiDPI, DPR bukan detail, tapi
> **variabel uji yang wajib diaktifkan ulang setelah `Page.navigate`** (override kembali ke 1
> kalau tidak dipasang ulang di panggilan berikutnya).

## Handover — crop + preview yang sama dengan CCTV (2026-10-06)

HIRO: *"implement crop dan preview adjustment juga ke form handover"*. Commit `b64c7b8`,
satu file: `web/app/pages/logbook/handover.vue`.

### Yang sebenarnya perlu diubah — dan apa yang TIDAK

`SignaturePad.vue` itu **komponen bersama**, jadi crop saat export dan perbaikan
centering di `paint()` **sudah otomatis aktif di handover** begitu dua commit sebelumnya
tidak merusak apa pun. Yang belum ikut cuma **chip preview di tabel** — masih `w-[108px]`
+ `h-8` (tinta 98x32) sementara CCTV sudah `w-[132px] max-w-full` + `h-10` (122x40).

Jadi diff-nya hanya baris class chip itu. Menyalin seluruh mekanisme crop ke handover
justru akan jadi duplikasi yang harus diperbaiki dua kali di setiap perbaikan berikutnya.

`max-w-full` itu **wajib**, bukan defensif: tabel handover `min-w-[1240px]`, jadi di 1280
sel signature lebih sempit dari chip 132px dan akan **membanjiri** kolom Section + Remarks.
`<colgroup>` sengaja tidak disentuh — handover cuma punya SATUR kolom signature (11%), jadi
sifat "dua kolom signature sama lebar" milik CCTV tidak berlaku di sini.

### Pad handover lebih besar dari CCTV, jadi crop lebih menguntungkan

Pad signature handover **672x130**, bukan 422x130 seperti CCTV — karena form-nya `max-w-2xl`
dan di-center. Artinya margin kosong yang dibuang crop **jauh lebih lebar** di halaman ini.

| yang diukur | hasil |
| --- | --- |
| pad handover | 672x130 |
| goresan di 15–60% lebar pad → PNG tersimpan | **310x130** |
| chip 132px di dalam sel | muat di sel **135px** (overflow -3px) |
| tinta preview record ter-crop | 95x40 |
| dpr=2, ink di dialog Edit | **304 device px**, kiri **520** == kanan **520** |

### Jebakan: "0 rows" bukan berarti data hilang

Setelah delete probe lewat UI, tabel menampilkan **0 rows** padahal row asli HIRO
(Keyboard/Rama) bersama probe masih ada di server. Saya cek langsung ke API: `total: 2`,
record 140 (Chip Probe) dan 134 (Keyboard). Setelah **full reload** barisnya kembali 2 —
jadi itu state transien saat refetch, bukan data hilang.

Probe lalu saya hapus **lewat API** (`DELETE /api/records/9/140`) dengan `KEEP = {134}`,
dan script itu mencetak before/after-nya, jadi sekarang hanya ada **134** — row asli
HIRO utuh. **Jangan pernah percaya angka "0 baris" di UI sebagai bukti penghapusan**;
baca server.

`vision` juga salah di sini: melaporkan dua chip "tidak sama besar", padahal keduanya
**132x50 persis** — hanya border yang lebih terlihat pada baris yang tintaunya besar.

## Garis preview terputus-putus (2026-10-06)

HIRO: *"kenapa preview signature pada tabel tidak smooth line nya?"*.

### Penyebabnya BUKAN crop — tapi rasio pengecilan

Terukur di PNG asli yang tersimpan: `scaleX == scaleY == 3.25` untuk signature yang
setinggi penuh. Jadi goresan `lineWidth: 1.6` CSS px itu tiba di preview sebagai **~0.5
device px** — lebih tipis dari SATU piksel. Di bawah satu piksel, resampler tidak bisa
meng-blend garis, dia **membuang** pikselnya, dan kurva jadi putus-putus. Ink piksel di
preview melonjak dari 121 ke 101 di beberapa baris: bukti piksel hilang, bukan piksel
tersebar.

### Dua perbaikan, satu sebab yang sama

| perubahan | angka |
| --- | --- |
| `lineWidth` 1.6 -> **2.4** CSS px | setelah downscale ~0.7–1.8 device px, selalu >= 1 px |
| crop **semua sisi**, bukan hanya kiri-kanan | tinggi yang terpakai hanya **42%–89%**, jadi ini yang menurunkan downscale dari 3.25x ke 1.35x–2.41x |

Tinggi sengaja ikut dipotong: permintaan awal hanya menyebut kiri-kanan, tapi pengukuran
bilang **margin vertikal adalah buangan yang lebih besar**. `paint()` kini center di
kedua sumbu, karena crop tinggi membuang posisi vertikal persis seperti crop lebar
membuang posisi horizontal.

### Metrik verifikasi: JUMLAH KOMPONEN TERHUBUNG di preview

Ini tes langsung dari "apakah ini satu garis", bukan soalTF screenshot:

| baris | PNG tersimpan | preview | downscale | komponen |
| --- | --- | --- | --- | --- |
| **baru (Smooth Probe)** | 270x115 | 94x40 | 2.88x | **1** (satu garis utuh) |
| lama (Asdad) | 201x130 | 62x40 | 3.25x | 5 |
| lama (Riswanto) | 81x130 | 25x40 | 3.25x | 2 |
| lama (Riswanto) | 415x130 | 122x40 | 3.25x | 3 |

Round-trip juga diukur: PNG 270x115 kembali di dialog Edit sebagai tinta **264x110**,
`gapL == gapR == 79` dan `gapT == gapB == 10` — center di kedua sumbu, ukuran 1:1.

Record lama **tidak tersentuh**: crop dan lebar goresan sama-sama berlaku saat export, jadi
14 signature yang sudah tersimpan tetap memakai goresan tipis lama. Kalau HIRO mau
semua baris ikut mulus, itu butuh data migration, bukan perubahan kode.

### Dua jebakan yang menghabiskan waktu (dan wajib dicatat)

1. **JWT kedaluwarsa membuat save 401 SENYAP.** `api.log`: `SecurityTokenExpiredException
   IDX10223 ... ValidTo 10/5 23:16 UTC, Current 10/6 10:16 UTC`. Gejalanya menyesatkan:
   dialog **tertutup**, tidak ada toast error, tidak ada record baru — dan `window.__errs`
   berisi `[]`. Saya sempat hampir menyimpulkan ada bug di kode crop. Akar masalahnya
   **bukan kode sama sekali**. Jadi saat sebuah aksi UI "tidak terjadi", **baca log server
   sebelum menuduh kode**: `grep "Request starting.*POST" api.log` showed **nol** POST.

2. **Override CDP ke-1920 hilang tanpa jejak.** Viewport jatuh sendiri ke 1264x569, dialog
   jadi ter-scroll, dan koordinat klik saya meleset — jadi klik "Save" mendarat di
   tempat lain. Gejalanya identik dengan "tombol tidak berfungsi": dialog tertutup,
   tidak ada record. **Selalu pasang ulang `Emulation.setDeviceMetricsOverride` di awal
   call yang butuh koordinat**, jangan andalkan override dari call sebelumnya.

## Halaman Log Audit (2026-10-06)

HIRO meminta halaman baru berisi **semua aktivitas user** — "design plagus mungkin, professional
dan informatif. pastikan animasi dan transisi nya juga ada". reseller  belum ada audit sama sekali
(`grep -ril "audit\|activity"` kosong), jadi ini semuanya dari nol.

**Why bukan middleware:** kalau cukup sekadar mencatat request, middleware lebih mudah. Tapi
middleware akan mencatat **percobaan** yang gagal dan request yang lalu di-rollback. Log audit
harus berisi kejadian yang benar-benar terjadi. Jadi tiap endpoint mutating memanggil
`_audit.LogAsync(...)` **setelah** work-nya sukses.

Tiap baris login gagal tetap dicatat di kedua cabang (user tidak ada / password salah) —
log yang hanya berisi keberhasilan tidak bisa menjawab "ada yang mencoba masuk?".

**Isi kolom hanya nama field, tidak pernah nilainya.** `AuditDetails` menyimpan
`["nama_barang","qty"]` atau flag `passwordChanged:true`, bukan isi field. Free text, email,
dan data signature tidak ikut ter-copy ke tabel append-only yang dibaca lebih bebas
daripada logbook-nya.

`AuditController` **read-only by construction** — tidak ada endpoint write/update/delete,
dan tidak ada affordance hapus di UI.

### 500 saat `GET /api/audit`

```
g.GroupBy(a => a.Username).Select(g => new AuditActor(g.Key, g.Count()))
```

EF memaksa **client evaluation** (`g.AsQueryable().Count()`) → "could not be translated".
Perbaikan: project ke **anonymous type**, mapping ke `AuditActor` di memory. Blok agregat
`GroupBy(_ => 1)` juga diganti `CountAsync()` terpisah.

Pelajaran: `new T(...)` dari class DTO di dalam `.Select()` EF = client evaluation = 500.
Anonymous type dulu, mapping sesudahnya.

### Animasi baris harus dibuktikan, bukan diasumsikan

Claim "ada animasi fade-in" tidak terbukti hanya dari ada `<TransitionGroup>` di source.
Yang diukur: `Page.addScriptToEvaluateOnNewDocument` + rAF sampler, lalu baca `opacity`
per frame. Hasil: **16 nilai opacity berbeda, 0 → 1**, delay tetap `0.018s` (fixed, bukan
fungsi `loading`). Animasi nyata.

`window.__var` **tidak bertahan across  navigasi** — recorder harus dipasang via
`Page.addScriptToEvaluateOnNewDocument`, bukan `js()` sebelum `goto_url`.

### Kolom yang terpotong padahal tabel 45% kosong

Screenshot review menemukan TARGET fixed 150px → `"Handover Log Bo..."` ter-ellipsis,
sementara DETAIL memegang 991px yang sebagian besar kosong. **Kolom terpotong di sebelah
kolom kosong terbaca sebagai bug.** Rebalance: kolom wasi diberi ruang, IP masuk sebagai
kolom Source yang informatif (di dev selalu `::1`, di server kantor baru berarti).

Verifikasi harus hitung elemen: `<colgroup>` 6 `<col>`, 6 `<th>`, 6 `<td>`, colspan 6.
Kolom hasil di 1920: 150/170/188/210/116/764.

### Warna: satu makna = satu warna

Kartu "Deletions" with a stray dot  amber sementara baris yang dihitungnya merah. Dua hue untuk
satu kelas kejadian terbaca sebagai salah set-up . Sekarang keduanya `text-error`.

Baris gagal kehilangan action-nya (icon diganti cross generik, jadi tidak jelas action apa
yang ditolak). Sekarang icon + nama action tetap, state merah dibawa tag kecil "REJECTED" —
**warna tidak boleh jadi satu-satunya pembawa makna.**

### Posisi menu

`mt-auto` menempel di **group terakhir** sidebar. Group Log Audit terpisah mengambil slot
itu dan mendorong User Management ke atas. Log Audit harus di **group yang sama, sebelum**
User Management. Terukur: Log Audit y=943, User Management y=975, profil y=1024.

### Search tidak pernah menulis nilainya (bug nyata, bukan UX)

Input search terikat dengan `:value="search"` (satu arah) dan dibaca lewat `onSearchInput()`,
tapi handler itu **tidak pernah menulis `search.value`** — hanya menjadwalkan reload. Jadi
mengetik tidak mengubah apa pun: term tidak pernah masuk query.

`search` juga ikut ada di `watch([search, ...])`, yang justru **membatalkan debounce-nya**:
watcher tetap jalan tiap ketukan, jadi timer 280ms hanya menjadwalkan request kedua yang
identik. Satu jalur memiliki term (handler), watcher hanya memiliki select.

**Akibat tidak terlihat: mengubah ref bukan hal yang sama dengan meminta reload.** Setelah
`search` dikeluarkan dari watcher, `clearFilters()` jadi tidak memicu apa pun — tombolnya
mengosongkan input tapi tabel tetap menampilkan hasil 0 baris lama dengan
"Showing 0 of 0 events". Diperbaiki dengan `load()` eksplisit di dalam `clearFilters()`.

Verifikasi: request di-patch di halaman sebelum mengetik. Ketik 8 karakter
`operator` → **tepat 1 request**, bukan 8. Sesi bersih: `zzzznotathing` → 0 baris,
`handover` → 3, keduanya HTTP 200.

**HMR melayani kode basi setelah patch.** Right setelah patch, `zzzznotathing` mengembalikan
15 baris di browser padahal API-nya 0. Full reload → 0. Selalu uji state baru di sesi bersih;
HMR bukan bukti.

### Tabel fit in screen, nol page scrollbar

`max-h-[62vh]` membuat halaman scroll **dua kali**: panel body (1050 > 1016, jadi 34px
keluar) plus tabelnya sendiri. Diubah jadi rantai flex height:

`panel body:flex min-h-0 flex-col` → `content wrapper:flex min-h-0 flex-1 flex-col` →
`register card:flex min-h-0 flex-1 flex-col` → `table wrapper:flex-1 min-h-0`,
dengan filter bar dan pager `shrink-0`.

`min-h-0` wajib di setiap link: item flex default `min-height:auto` dan **menolak menyusut**
di bawah isinya, bukan melepaskan ruang.

Diverifikasi di 1920×1080, 1600×900, 1366×768, 1280×720 dengan tabel PENUH (16 baris):
`html scrollHeight == clientHeight` di semua resolusi, dan elemen yang scroll hanya
`.audit-table`. Panel body tidak overflow sama sekali.

Scrollbar panel body disembunyikan (`scrollbar-width:none` + `::-webkit-scrollbar{width:0}`)
dengan class `.audit-panel-body` via `:ui` **per-instance** — `overflow-y:auto` tetap
supaya viewport pendek tetap degrade jadi scroll yang berfungsi, bukan pager terpotong.

### Lebar kolom: vision menemukan kebalikan dari masalah lama

Setelah kolom Date ditambah, screenshot review menemukan kebalikannya: SOURCE 112px
untuk isi `::1` atau `—` (jarak kosong besar), sementara TARGET 200px membuat
`"Handover Log Book / #183"` **wrap dua baris**. Digeser: SOURCE 84px, TARGET 236px.
Hasil: cell TARGET seragam 57px (satu baris), nol ellipsis.

HIRO: *"ketika tombol delete record ditekan ada seperti popup muncul sepersekian detik
sebelum modal tertutup"* — di **CCTV Access dan Handover**.

### Bukan popup liar — itu toast yang memang dipanggil, tapi terlalu cepat

`notify('Record deleted')` dipanggil **di dalam** `confirmDelete`, sementara `showDelete`
baru di-`false` **dua baris berikutnya**. Terukur dengan MutationObserver:

| t (ms) | dialog | toast |
| --- | --- | --- |
| 16246 | **closed** (masuk animasi keluar) | none |
| 16263 | closed | **muncul** |

Jadi toast datang **17ms setelah** modal mulai menutup — masih di atas layar. Mata
membacanya sebagai popup nyasar.

### Fix: tunggu `after:leave`

`UModal` (Nuxt UI 4) meng-emit `after:leave` — sudah dicek langsung di
`node_modules/@nuxt/ui/dist/runtime/components/Modal.vue`, bukan dari dokumentasi:

```js
const emits = defineEmits(["leave", "after:leave", "enter", "after:enter", ...])
```

Toast sukses sekarang ditahan di `pendingDeleteToast` dan dilepas dari
`@after:leave`. `loadRows()` tetap jalan **langsung** — jadi tabel di belakang modal
sudah benar saat modal menutup; hanya toast yang ditunda. Toast **error** tetap inline,
karena saat delete gagal modal memang harus tetap terbuka.

Hasil terukur di Handover (probe baris buang, dihapus **berdasarkan identitas**):

| t (ms) | keadaan |
| --- | --- |
| 28833 | dialog `closed` |
| 29082 | dialog **hilang dari DOM** |
| 29091 | **toast muncul** — 258ms setelah modal hilang |

Sebelum: toast 17ms *sebelum* modal selesai menutup. Sesudah: 258ms *setelah* modal
hilang. Commit `6fdd62d`, kedua halaman memakai mekanisme yang sama.

### Pelajaran terpenting dari kejadian yang sama

Beberapa kali dalam sesi ini **koordinat klik meleset** (override CDP hilang, atau baris
bergeser setelah `loadRows()`), dan klik delete yang dimaksud mendarat di record lain.
`purge_ho_probe.py` sempat saya tulis dengan `KEEP = {"134"}` lalu saya nyatakan aman —
padahal targetnya dipilih dari `querySelectorAll('button')[1]`, **bukan dari ID**, jadi
"KEEP" itu tidak melindungi apa pun saat koordinat bergeser.

Aturan yang sekarang berlaku: **untuk operasi destruktif, pilih target berdasarkan ID dari
server, bukan berdasarkan indeks/posisi di DOM, dan print ulang sisa baris setelahnya.**
`audit_rows.py` dibuat persis untuk ini — ia mencetak `(id, nama)` dari API, jadi
"data hilang" langsung terlihat, bukan baru ketahuan dari angka baris di UI.

---

## Dashboard — panel System Metrics dirancang ulang (2026-10-08)

### Kenapa ini perbaikan, bukan sekadar poles tampilan

Panel lamanya rusak secara teknis, dan kerusakannya tidak pernah melempar error:

1. **Garis data lari keluar canvas.** `x = pad + (i/(n-1)) * width` memakai lebar penuh, bukan
   `width - 2*pad`, jadi titik terakhir jatuh di `x = width + pad` — di luar bitmap. Akibatnya
   garis selalu tampak menembus sumbu-Y vertikal.
2. **Bitmap tidak diskalakan DPI.** `canvas.width = clientWidth` tanpa `devicePixelRatio`,
   jadi setiap garis buram di layar HiDPI.
3. **`useFetch` dipanggil di dalam `setInterval`.** `useFetch` itu composable setup; dipanggil
   berulang dari timer ia membuat request baru tiap 8 detik, dan `setInterval` tetap menembak
   walau request sebelumnya belum kembali (request menumpuk saat API lambat).
4. **Sumbu tanpa satu pun angka** — digambar sebagai huruf L kosong, jadi tinggi garis tidak
   bisa dibaca.
5. **`ram` memakai `% Committed Bytes In Use`** — itu rasio terhadap commit limit, bukan
   pemakaian RAM fisik. Di panel berlabel "Memory" angkanya salah arti.
6. **`PerformanceCounter` mati di Windows non-Inggris.** Nama counter ("Processor", "Memory")
   hanya ada di Windows en-US. Di Windows Server kantor, kalau lokalisasinya bukan en-US,
   konstruktornya melempar exception dan `/api/metrics` menjadi 500.

### Yang berubah

**API — `api/Services/SystemMetricsService.cs` (baru), `MetricsController` jadi tipis.**
Sampler sekarang memakai `GetSystemTimes` + `GlobalMemoryStatusEx` (kernel32 langsung, tanpa
paket NuGet) sehingga bebas locale, dan CPU dihitung sebagai **delta antar dua sampel** — karena
itu service-nya **singleton**: baseline harus diingat antar-request. Implementasi lama
menyiasatinya dengan `Thread.Sleep(100)` **di dalam handler HTTP**; itu hilang. Paket
`System.Diagnostics.PerformanceCounter` **dihapus** dari `Api.csproj` setelah grep seluruh repo
memastikan tidak ada pemakai lain.

Kontrak JSON lama (`cpu`, `ram`, `disk`) **tidak berubah**, hanya ditambah field aditif:
`cores`, `host`, `os`, `uptimeSeconds`, `ramUsedBytes`/`ramTotalBytes`,
`diskUsedBytes`/`diskTotalBytes`, `diskDrive`. `ram` sekarang diturunkan dari dua angka yang
sama yang dicetak panel (used/total), sehingga persen dan "12,6 / 63,9 GB" mustahil bertentangan.

**Web — `MetricSparkline.vue` (baru) + `MetricsChart.vue` (ditulis ulang), `index.vue` berhenti
membungkusnya dengan UCard ganda.** Satu kolom per metrik (CPU | Memory | Disk); setiap kolom:
ikon + label, angka besar, sparkline canvas 70px, baris detail (`16 logical cores` /
`12.6 / 63.9 GB` / `377.6 / 464.8 GB (C:)`) dan `puncak x%`. Header: judul + pill `Live` dengan
titik berdenyut (`--ui-primary`) + jam pembaruan. Footer: `host | OS | up 3d 2h` dan
`Riwayat 60 sampel (5 menit)`.

Tetap **tanpa library chart**: 3 canvas × 60 titik, nol tambahan bundle — server produksi offline.

Keputusan yang disengaja, masing-masing punya alasan:

- **Skala Y mengikuti jendela tapi selalu berlabel.** Skala 0-100 tetap membuat host idle jadi
  garis mati; skala otomatis tanpa label membuat bentuk yang sama bisa berarti 5% atau 95%.
  Yang dipakai: puncak jendela × 1.25 → dibulatkan ke langkah enak (5/10/20/25/50/75/100), dan
  **label hanya di ujung** (0 dan max). Garis tengah sengaja tidak diberi label: dengan plafon
  25 garis tengahnya 12,5, dan label "13" di panel persentase terbaca seperti bug.
- **Kurva Fritsch-Butland (monotone cubic).** Catmull-Rom biasa *overshoot* — ia mengarang puncak
  yang tidak pernah terjadi dan bisa turun di bawah nol pada garis datar. Versi monotone tidak bisa.
- **Transisi antar sampel** 420ms dengan easing keluar kubik, dilewati total saat
  `prefers-reduced-motion`. Sampel baru masuk dari kanan; titik lama tidak bergeser.
- **Readout hover**: `pointermove` menggambar garis putus-putus vertikal, titik, dan bubble
  `20.54.19  5.6%`.
- **Polling = rantai `setTimeout`, bukan `setInterval`**, ditambah: tab tersembunyi
  (`document.hidden`) tidak dipoll sama sekali, dan setelah 3 kegagalan berturut intervalnya
  jadi 20 detik alih-alih menembak API yang mati tiap 5 detik. Kembali ke tab langsung poll.
- **Nilai ≥ 90% berubah ke `--ui-error`** — angka yang berubah warna, bukan badge tambahan,
  supaya tidak menambah keramaian.
- Nama OS dinormalkan di klien: .NET melaporkan `Microsoft Windows 10.0.26200` karena Windows 11
  masih mengaku 10.0. Build ≥ 22000 ditampilkan `Windows 11 (build 26200)`; tanpa itu panel
  terbaca seolah salah mengenali OS.

### Verifikasi (runtime, bukan hanya build)

- `/api/metrics` sebelum: `{"cpu":3,"ram":17,"disk":81.2}`. Sesudah: CPU `3` → `4.9` pada dua
  panggilan berjarak 6 detik (**bukti delta bekerja**), RAM 17% = 11.68/68.63 GB (konsisten
  dengan persennya), disk 81.2% = 405.3/499.05 GB.
- `dotnet build`: **0 error, 0 warning**. Log API: **26 × `GET /api/metrics - 200`**, nol error.
- Browser di **1920×1080 (resolusi kantor)** dan **1280×900**: `document.documentElement.scrollWidth == window.innerWidth` → tidak ada overflow horizontal; kolom 509px dan 295px.
- Warna angka dibaca dari `getComputedStyle`, bukan diasumsikan: `rgb(0,193,106)`,
  `rgb(56,189,248)`, `rgb(245,158,11)`.
- Hover dibuktikan dengan `Input.dispatchMouseEvent` di atas canvas: piksel tinta 9.534 → 10.937
  dan bubble `20.54.19 5.6%` tergambar.
- **Mode terang ikut dicek** (kelas `dark` dilepas): grid, isian area, dan label tetap terbaca.
- **Keadaan API mati diuji sungguhan, bukan disimulasikan** (proses API di-stop): pill jadi merah
  `API offline`, footer menampilkan `Metrik tidak tersedia (API tidak merespons).`, nilai terakhir
  **dibiarkan di layar** (tidak di-nol-kan supaya tidak terbaca seperti host baru reboot), dan dev
  server hanya mencatat **4** ECONNREFUSED selama jeda itu — bukti backoff bekerja, bukan menembak
  tiap 5 detik. Setelah API dihidupkan lagi panel kembali `Live` **tanpa reload halaman**.

### Catatan keamanan (belum diubah, disengaja)

`/api/metrics` masih **anonim**. Siapa pun yang bisa menjangkau API dapat membaca nama host,
versi OS, jumlah core, dan kapasitas disk tanpa login. Klien web sudah mengirim header
`Authorization` lewat `authHeaders()` di `useApi.ts`, jadi menambahkan `[Authorize]` ke
`MetricsController` tidak akan merusak panel. Belum diubah karena di luar permintaan — tunggu
keputusan HIRO.

### Lanjutan (2026-10-08, sore) — bahasa, Quick Actions, banner

Tiga permintaan HIRO sekaligus, semuanya selesai dan diverifikasi di browser:

1. **Panel System Metrics jadi bahasa Inggris** (`Beban host, sampel tiap 5 detik` → `Live host
   load, sampled every 5s`; `Diperbarui` → `Updated`; `puncak` → `peak`; `Riwayat 60 sampel (5
   menit)` → `60 samples (5 min)`; `Menunggu data…` → `Waiting for data…`; pesan error →
   `Metrics unavailable (API not responding).`). Jam memakai locale `en-GB` supaya tampil
   `21:11:26`, bukan `21.11.26` seperti format id-ID sebelumnya.
2. **Section Quick Actions dihapus** beserta seluruh markup/`NuxtLink`-nya (bukan disembunyikan).
   Halaman Dashboard sekarang berakhir setelah tiga kartu modul.
3. **WelcomeBanner di-enhance agar cocok di dark dan light mode.** Yang ditambahkan: dua wash
   gradien diagonal (`dark:` lebih kuat), grid aksen 44px yang di-mask supaya hanya muncul di
   area glow kanan, orb kedua yang lebih redup di kiri-bawah sebagai counter-glow, hairline
   aksen di tepi atas (memberi definisi di light mode, tempat bayangan nyaris tak terlihat), dan
   `ring-1 ring-inset ring-primary/10` pada kartu. Semua tetap memakai token aksen, jadi ikut
   berubah saat user ganti warna.

**BUG NYATA yang ketahuan saat verifikasi dan layak diingat:** rencana pertama saya membuat dua
set keyframes untuk bintang dan menukarnya per mode lewat `:global(html:not(.dark)) .infra-star`.
Vue mengompilasi selector itu menjadi **`html:not(.dark) { animation-name: infra-twinkle-light }`**
— bagian `.infra-star` **dibuang**, sehingga aturannya menempel ke elemen `<html>`, bukan ke
bintangnya. Akibatnya: rule light mode itu tidak pernah menyentuh satu bintang pun (computed
`animationName` bintang tetap nama versi dasar), **dan** karena selector yang sama saya pakai juga
di blok `prefers-reduced-motion`, di sana ia menjadi `html:not(.dark) { opacity: 0.55 !important }`
— yaitu **meredupkan SELURUH halaman** untuk pengguna yang mengaktifkan reduce-motion. Terdeteksi
bukan dari membaca kode, tapi dengan **membaca kembali `cssRules` dari stylesheet yang hidup** dan
mencetak aturan yang mengandung `infra-twinkle`. Perbaikan: buang `:global` dari file ini
sepenuhnya, pakai satu rentang opacity (0.14 → 0.85) yang enak di kedua mode, dan untuk apa pun
yang mode-dependent gunakan varian `dark:` Tailwind. Pelajaran umum: **`:global(...)` dengan
descendant di scoped CSS Vue tidak bisa dipercaya — verifikasi lewat cssRules, jangan dari tebakan.**

Verifikasi akhir (viewport 1920×1080): `cssRules` hanya menyisakan satu aturan
`@keyframes infra-twinkle-…`, `getComputedStyle(html).animationName === 'none'` dan
`opacity === '1'` (bukti bug peredupan itu hilang), 3 canvas hidup, teks Inggris ada, dan
`Quick Actions` tidak ada lagi di DOM. Dark dan light keduanya difoto dan diperiksa.

### Banner: revisi setelah "wah jelek" + twinkle dipercepat (2026-10-08)

HIRO melihat hasil enhance pertama dan langsung menolak: *"wah jelek bannernya"*. Setelah saya
zoom sendiri screenshotnya, penyebabnya jelas dan **bukan soal selera yang samar** — tiga hal
memang salah secara visual:

1. **Grid 44px** terbaca sebagai **artefak render / grid debug**, bukan tekstur.
2. **Orb kedua di kiri-bawah** menimbulkan bercak hijau pucat di bawah nama — seperti noda dan
   pencahayaan yang tidak rata.
3. **Dua wash gradien ditumpuk** di atas dua orb blur menghasilkan tampilan **blotchy** dan
   nuansa olive kotor, dengan tepi bidang terang yang terlihat tidak beraturan.

Yang dibuang: grid, orb kedua, wash kedua, hairline atas, dan `ring-inset`. Yang tersisa: **satu**
gradien horizontal (`from-primary/10 via-primary/[0.03]`, dark `from-primary/20 via-primary/[0.06]`)
+ orb glow dari tepi kanan yang opasitasnya per mode (`opacity-50` terang, `90` gelap) + bintang.
Satu gradien tidak bisa menghasilkan tumpang tindih berlumpur seperti versi dua-wash. Selanjutnya
twinkle dipercepat atas permintaan HIRO: durasi **1.60–4.00s → 0.64–1.58s** dan delay
**0–5.00s → 0.00–2.46s**; terukur dari `getComputedStyle` tiap bintang (46 elemen). Spread 5 detik
ternyata membuat sebagian bidang diam beberapa detik sehingga terasa beku.

### Ikon login INFRA-BTCAP dianimasikan (2026-10-08)

Glyph `streamline-cyber:network` di login page sekarang **berputar 18s linear infinite** dengan
opacity bernapas 0.7–1.0 dalam 3.5s, dan ditambah **dua cincin yang bergerak keluar lalu masuk
kembali** (scale 1 → 1.6 → 1, durasi 2.8s dan 3.4s dengan delay −1.7s sehingga fasenya bergeser
perlahan). Permintaan HIRO eksplisit: *"lingkaran tengah tetap seperti sekarang"* — jadi badge,
ukuran, border, dan animasi `pulse` box-shadow-nya **tidak disentuh**; cincin adalah child
`absolute` terpisah.

DUA JEBAKAN YANG DIHINDARI DI SINI:
- Rotasi dan sway ditaruh di **dua elemen berbeda** (wrapper vs ikon). Kalau keduanya di satu
  elemen, keduanya butuh `transform` dan yang belakangan menang per-property — salah satu
  animasi diam-diam tidak jalan.
- **Tidak ada scaling pada glyph.** Glyph di-raster ulang pada ukuran antara saat diskalakan dan
  terbaca soft saat bergerak; itu alasan yang sama kenapa app ini tidak pernah men-scale teks.
  Karena itu animasi badge sendiri juga tidak di-scale (HIRO memang minta badge tetap), dan
  cincin dibuat sebagai elemen terpisah.

Bukti runtime: `animationName` wrapper `logo-spin` 18s infinite, transform berubah
`matrix(-0.81248, 0.582989, …)` → `matrix(-0.995126, 0.0986087, …)` = ~144° → ~174° dalam 1.5s,
tepat 360°/18s. Cincin terukur `scale 1.251 → 1.480` (keluar) sementara cincin kedua
`1.461 → 1.426` (masuk) pada saat yang sama — jadi benar-benar keluar-masuk dan fasenya berbeda.
Badge tetap `transform: none`, `animationName: pulse`, kotak **44×44**. Visual di-zoom dari
screenshot: cincin terbaca sebagai halo, tidak memotong wordmark INFRA-BTCAP. `prefers-reduced-motion`
sudah mencakup `.logo-icon`, anaknya, dan `.logo-ring`.

### Brand mark sidebar ikut dianimasikan (2026-10-08)

HIRO: *"implement juga untuk icon infra-btcappada sidebar"*. Jadi `BrandMenu.vue` sekarang memakai
tiga gerakan yang sama: glyph berputar 18s, opacity bernapas 3.5s, dan dua cincin keluar-masuk
(2.8s dan 3.4s delay −1.7s). Badge-nya sendiri **tidak diubah** — tetap `size-8 rounded-lg
bg-primary` dengan glyph putih.

SATU PERBEDAAN YANG DISENGAJA dari versi login: **warna cincin memakai token, bukan hex literal.**
Login page itu permukaan gelap tetap dengan `#00dc82` hardcoded, sedangkan sidebar mengikuti theme
picker — jadi cincinnya `color-mix(in oklab, var(--ui-primary) 75%, transparent)`. Kalau saya
menyalin `rgba(0,220,130,…)` dari login, cincin itu akan jadi satu-satunya bagian mark yang tidak
ikut berubah saat accent diganti ke violet. `border-radius` cincin disamakan dengan badge (8px,
`rounded-lg`), kalau tidak sudutnya jadi dobel.

Terukur di runtime: badge `transform: none` dan kotak **32×32** di (20,16) — tidak berubah. Ikon
`brand-spin` 18s, transform berubah `matrix(-0.385149, -0.922854, …)` → `matrix(0.0235172,
-0.999723, …)` yaitu **−112.7° → −88.65° = +24° dalam 1.2s**, tepat 360°/18s. Cincin 1 turun
`1.5665 → 1.1194` (masuk) sementara cincin 2 naik `1.0941 → 1.5996` (keluar) pada saat yang sama —
kedua arah gerak terbukti, fasenya berlawanan. Kotak cincin di ujung luar 50×50 di (11,7): masih
di dalam header 64px, dan tepi kanannya x=61 sementara teks `INFRA-BTCAP` mulai di x=60 — jadi
hanya bersinggungan 1px pada opacity ~0.05 (praktis tidak terlihat). Di-zoom dari screenshot:
tidak ada clipping, glyph tetap center.

---

## PC Ledger — modul baru (2026-10-08)

HIRO: *"sekarang buat 1 page PC Ledger. saya mau membuat system pengganti excel manual ini. ada
fitur exportnya dan hasil exportnya mengikuti format excel ini
`D:\WORK\PANASONIC\Web\INFRA-CAP\reff\PC_Ledger.xlsx`. design yang bagus dan professional"*.

### Referensi dibaca dulu, bukan ditebak

File referensi itu `IT FORM SG031 Department PC Ledger Form v7`, **satu sheet bernama `Ledger`**,
16 kolom, 26 baris data. Strukturnya di-dump pakai ExcelJS (script di scratch, bukan di repo):
judul di baris 1 (bold 16pt, center, melintasi kolom A–D), catatan "Requests to IT Reps:-" di
**kolom C** baris 3–6 (baris 6 berisi dua baris teks dengan `\n`), "Department:" di **C9**,
header di **baris 10** (bold 12pt, center, fill `theme1`), data mulai **baris 11**, dan **semua
kolom C–P punya fill `FFFFFFCC`** — kuning muda, itulah arti "please fill in yellow columns".
Kolom A adalah spacer selebar 2.44. Lebar kolom asli disalin apa adanya ke export.

### Entity dibuat lewat API, bukan migration

`POST /api/entities` → **`pc_ledger` (id 10), 16 field**, kind `Transaction`. Field order
mengikuti sheet: `nomor` (required+unique, diisi server), staff_name, email, gid, japan_hostname,
computer_model, computer_sn, tanggal (Date), chassis, manufacturer, os_name, os_arch, lokasi,
remark2, remark3, departemen. Script pembuatnya disimpan di `api/create-pc-ledger-entity.py`.

**`departemen` adalah satu-satunya penambahan**, dan alasannya: workbook punya SATU sel
"Department:" di atas tabel, yang tidak mungkin mewakili nilai per baris. Jadi Department hidup
di record (bisa difilter di layar) dan ditulis kembali ke sel itu saat export; kalau baris yang
diexport punya lebih dari satu department, selnya diisi daftar gabungan.

### JEBAKAN YANG KETEMU SAAT RUNTIME (dua-duanya nyata, bukan teori)

1. **`nomor` tidak diisi otomatis.** `POST /api/records` pertama gagal 26 kali dengan
   `{"nomor":"No wajib diisi"}`. `LogbookNumberService.TryNextAsync` hanya melayani slug yang
   terdaftar di `NumberedSlugs` — cctv dan handover saja. Jadi entity baru **tidak** otomatis
   dapat penomoran: tanpa menambah `PC_LEDGER_SLUG` ke set itu, SEMUA create dari UI juga akan
   gagal 400. Pelajaran: menambah entity ber-`nomor` baru selalu butuh satu baris di service ini.
2. **`<SelectItem>` menolak `value: ''`.** Filter department/chassis saya isi opsi
   `{ label: 'All departments', value: '' }` dan **seluruh halaman jadi 500**:
   *"A <SelectItem /> must have a value prop that is not an empty string. This is because the
   Select value can be set to an empty string to clear the selection and show the placeholder."*
   Fix: sentinel `const ALL = '__all__'` untuk nilai "tanpa filter", dipakai di v-model, di items,
   dan di pengecekan filter. Awalan string kosong sebagai penanda "semua" adalah pola yang salah
   di Reka UI.

### Halaman

`web/app/pages/logbook/pcledger.vue`, route **`/logbook/pcledger`**, masuk grup **Log Book** di
sidebar (ikon `i-lucide-monitor`) — juga didaftarkan di command palette (dua tempat, karena
palette sengaja eksplisit).

Isinya: header sheet (judul + "IT FORM SG031 · Department PC Ledger Form v7 · N records"),
toolbar **Search | All departments | All chassis | Excel | Add Record**, tabel 15 kolom with
`table-fixed` + `<colgroup>`, header sticky, **kolom No dan Staff Name di-pin** (`position: sticky`
kiri) supaya identitas baris tetap terlihat saat 15 kolom di-scroll horizontal, klik header untuk
sort (No dan Date dibandingkan numerik/tanggal, bukan string — kalau tidak, 10 akan mendahului 2),
kolom mono untuk email/GID/hostname/S-N, footer "N records | Showing X of N", modal Add/Edit 3 seksi
(Identity / Hardware / System and placement), dan dialog delete yang mengulang identitas baris
(No + Staff Name + Hostname + Location).

**Tidak ada auto-capitalise di halaman ini.** Nilai identitas (`.\\capuser`, `JAPAN\\29384_DTS05`,
`pidbt.dts05@sg.panasonic.com`, `E0B5536/7`) dikopi apa adanya dari spreadsheet, dan app ini punya
aturan berdiri bahwa permukaan identitas/kredensial tidak pernah "dirapikan" otomatis.

### Import data lama

26 baris referensi diimpor lewat `api/seed-pc-ledger-rows.cjs` (ExcelJS → `POST /api/records/10`):
**created=26 failed=0, server total = 26**. Nilai disalin **verbatim**, termasuk yang berantakan dan
memang sudah dijalani departemen (`#NA` pada email, `E0B5536/7`, spasi ganda di `Surface GO  4`,
spasi di ujung `PC Display EVR `). Merapikannya di sini akan membuat data aplikasi berbeda dari
workbook yang masih dipakai departemen — itu satu hal yang tidak boleh dilakukan sebuah import.
Kolom Date di sumber isinya campur: angka serial Excel dan teks `OK` (seseorang mengetik status ke
kolom tanggal). Serial dikonversi; yang bukan angka **dibuang**, tidak dipaksa masuk field Date.

### Verifikasi export (dibandingkan langsung dengan file referensi)

Klik Excel di browser → file benar-benar terunduh (`C:\Users\HIRO\Downloads\PC_Ledger_2026-10-08.xlsx`,
10.027 byte), lalu dibandingkan field-per-field dengan `PC_Ledger.xlsx` memakai ExcelJS:

| yang dibandingkan | hasil |
| --- | --- |
| nama sheet | `Ledger` = `Ledger` |
| judul baris 1 + bold + size | identik (`true`, 16) |
| 4 baris catatan di kolom C | keempatnya identik |
| label "Department:" | identik |
| 15 label header baris 10 | identik, urutannya sama |
| 16 lebar kolom A–P | identik |
| fill kolom B–P pada baris data | `["none", FFFFFFCC × 14]` — sama persis |
| jumlah baris data | 26 = 26 |
| baris pertama & terakhir (spot check) | nilainya identik |

Render halaman juga sudah dikonfirmasi di browser: 26 baris, 15 kolom + Actions, footer
"26 records | Showing 26 of 26", dan "PC Ledger" muncul di sidebar.

### Pindah menu + pilih kolom (2026-10-08)

HIRO: *"menu pc ledger pindahkan keluar menu log book, letakkan diatas menu log book. pada table
bisa buat fitur hide column? jadi user bisa fleksibel mau tampilkan kolom yang diinginkan"*.

**Menu**: PC Ledger keluar dari grup Log Book dan dapat grup sendiri **di atas** Log Book —
urutannya sekarang `Dashboard | PC Ledger | Log Book (CCTV Access, Handover) | Log Audit | User
Management`. Alasan yang dicatat di kode: ini register aset, bukan log kejadian, dan di dalam grup
ia menghilang setiap kali Log Book di-collapse. Grup terpisah juga **tidak menggeser** aturan
`mt-auto` di layout — grup TERAKHIR tetap Log Audit + User Management, jadi keduanya tetap menempel
di atas tombol profile. Command palette ikut disesuaikan urutannya.

**Hide column**: tombol `Columns (15/15)` di toolbar membuka `UPopover` berisi `UCheckbox` per
kolom (lihat dulu `Popover.vue` di node_modules untuk memastikan nama slot-nya `#content`, bukan
menebak). Pilihan disimpan **per browser** di `localStorage` kunci `infra-cap.pcledger.columns`,
alasannya sama dengan cookie tema: preferensi cara membaca tabel bukan state departemen. Aturan:
minimal satu kolom harus tetap tampil (tabel kosong tanpa penjelasan terbaca seperti halaman rusak),
kunci asing dari build lama dibuang saat load, dan nilai localStorage yang rusak tidak boleh
membuat halaman mati — semua di dalam `try/catch` dengan fallback "tampilkan semua".

**Konsekuensi yang HARUS ikut diperbaiki — pin kolom sebelumnya hard-coded.** Pin dulu memakai
`th:nth-child(1)` (left 0) dan `:nth-child(2)` (left 5rem). Begitu No bisa disembunyikan, Staff Name
masuk ke slot pertama dan pin kedua masih di `5rem` → kolom kedua akan didorong 5rem ke dalam tabel
dan meninggalkan lubang kosong. Sekarang pin memakai kelas (`.pl-pin-first` / `.pl-pin-second`) dan
offset pin kedua **dihitung** dari lebar kolom pertama yang sedang tampil (`pinStyle()`), bukan
konstanta. Ditambah satu detail yang gampang terlewat: sel yang di-pin **harus opak**, karena hover
semi-transparan membuat kolom yang lewat di bawahnya tembus terlihat — itu tampilan sticky-column
yang rusak — jadi warna hover-nya di-`color-mix` ke permukaan opak, bukan ditumpuk di atasnya.

Verifikasi di browser (klik pointer sungguhan via CDP, karena `element.click()` sintetis tidak
dipercaya untuk komponen Reka UI): urutan sidebar terbaca `Dashboard, PC Ledger, Log Book, CCTV
Access, Handover, Log Audit, User Management`; tombol `Columns (15/15)` membuka popover berisi 15
checkbox; mematikan "Email Address" → header tinggal 14 kolom, label jadi `Columns (14/15)`, dan
`localStorage` berisi daftar kunci tanpa `email`; **reload halaman → kolom itu tetap tersembunyi
(14 kolom, label 14/15)** = persistensi terbukti; tombol "Show all" mengembalikan 15/15 dan
seluruh header. Pin terukur benar: kolom pertama `position: sticky, left: 0px`, kolom kedua
`position: sticky, left: 80px` (= 5rem, lebar kolom No), kolom ketiga `static`. Ditinggalkan dalam
keadaan semua kolom tampil.


### Font diseragamkan + animasi filter (2026-10-08)

HIRO: *"font nya samakan dong jangn beda-beda. lalu pastikan animasi filter nya buat smooth"*.

**FONT** — grep seluruh web/app menemukan hanya DUA tempat yang memakai typeface berbeda dari
Public Sans:
- `pcledger.vue`: kelas `.pl-mono` (ui-monospace / Cascadia Mono / Consolas) pada kolom Email, GID,
  JAPAN Hostname, dan S/N, plus satu baris di dialog delete. Register jadi terbaca seperti dua
  dokumen berbeda yang disambung.
- `TimePicker.vue`: kelas Tailwind `font-mono` di 6 tempat (stepper jam pada modal CCTV).
  **SENGAJA TIDAK saya ubah** — itu di halaman lain, dan mono di stepper jam bisa jadi memang
  disengaja supaya terbaca seperti jam digital. Tunggu keputusan HIRO dulu.

Yang dikerjakan: `.pl-mono` dihapus bersama flag `mono?: boolean` di tipe `Column` dan keempat
pemakaiannya (dead code dibuang, bukan dibiarkan), dan perataan digitnya dipindah ke
`font-variant-numeric: tabular-nums` di `.pl-table td`. Hasilnya satu typeface, tapi kode tetap
sejajar per kolom. Terukur: `fontFamily` sel = `"Public Sans", ui-sans-serif, system-ui, sans-serif`
dengan `fontVariantNumeric: tabular-nums`, dan aturan CSS yang menyebut Cascadia sudah tidak ada di
stylesheet (`monoRulePresent: false`).

**ANIMASI FILTER** — `tbody` sekarang `<TransitionGroup name="pl-rows">`. Dipilih TransitionGroup dan
bukan animasi CSS berbasis kelas, karena hanya dia yang tahu baris mana yang BENAR-BENAR ditambah dan
dihapus oleh sebuah perubahan filter; animasi berbasis kelas akan jalan ulang di 26 baris pada setiap
ketikan, termasuk 20 baris yang tidak berubah. Fade in 220ms / fade out 130ms, stagger `nth-child`
0–126ms (cap 10 langkah) mengikuti konvensi `.anim-stagger` di main.css, dan `prefers-reduced-motion`
mematikannya total.

**KEPUTUSAN YANG BUKAN KOSMETIK:** animasinya *opacity-only, tanpa translate*. Memberi `transform`
pada `<tr>` membuat ancestor yang ter-transform jadi containing block bagi descendant-nya, dan itu
mematikan `position: sticky` pada dua kolom yang di-pin selama animasi berjalan — jadi gerak
naik-turun sengaja tidak dipakai.

Terukur saat filter dijalankan: pada t=37ms ada **21 baris** dalam keadaan transisi (16 keluar +
5 masuk) dengan opacity minimum masih 1; pada t=95ms opacity minimum **0.902** — barisnya benar-benar
memudar di tengah jalan, bukan lompat; pada t=506ms transisi selesai dan DOM tinggal **5 baris**
(footer `Showing 5 of 26`). Kolom yang di-pin tetap `position: sticky, left: 0px` sepanjang animasi.


### Footer disamakan + transisi baris (2026-10-08)

HIRO: *"status footer samakan stylenya denga cctv access. animasi dan transisi hasil filter masih
kurang halus, terasa tiba-biba, coba enhance lagi"*.

**FOOTER** sekarang memakai kelas yang sama persis dengan register CCTV
(`flex items-center justify-between gap-3 border-t border-default bg-default/30 px-4 py-2.5 text-xs
text-muted`), dan **hitungan kiri mengikuti FILTER** (`{{ visibleRows.length }} records`) supaya
tidak mungkin berbeda dengan `Showing X of Y` di sebelahnya. CCTV pernah mencetak total mentah di
sana dan terbaca `1 row / Showing 0 of 1` yang tampak seperti bug. Kata bendanya tetap
"record/records" karena itu kosakata halaman ini; yang disamakan stylenya, bukan teksnya.

**TRANSISI** diambil dari cctvacc.vue, bukan dikarang ulang: `TransitionGroup` dengan
`enter-active-class` / `enter-from-class` / `move-class` / `move-active-class` dan nilai 220ms pada
`cubic-bezier(0.22, 1, 0.36, 1)` yang sama. Tambahan di PC Ledger: kelas **leave** (fade 260ms +
padding sel mengempis 240ms) karena CCTV sengaja menghapus baris keluar seketika, dan dengan 26
baris di layar itulah potongan keras yang HIRO rasakan.

Terukur, dengan sampel tiap 35-40ms:
- **FLIP move bekerja**: klik header "Staff Name" membuat **25 baris** transisi/ter-transform
  (seluruh daftar berubah urutan) dan `pinnedLeft` tetap 232 = `scrollerLeft` di SEMUA sampel —
  jadi transform pada `<tr>` **tidak** merusak pin kolom sticky. Ini yang saya khawatirkan dan
  ternyata aman.
- **Leave** memudar bertahap: opacity 1 → 0.980 → 0.853 → 0.530 → 0.252, bukan potong satu frame.
- **Padding sel mengempis**: tinggi baris keluar 43px → 27px, jadi 16px tingginya sudah kembali ke
  baris bawah sambil baris itu masih dihapus.

**KOREKSI ATAS KLAIM SAYA SENDIRI:** saya sempat menambahkan `max-height: 0` pada isi sel supaya
baris keluar mengempis total sampai 0, dan **itu tidak bekerja sama sekali** — diukur, barisnya
tetap 27px saat dihapus. Aturannya sudah saya HAPUS, bukan ditinggal seolah berfungsi.

**SISA MASALAH YANG JUJUR:** lompatan ~477px masih ada satu kali saat 18 baris dihapus serentak
(filter 26 → 8): baris di bawahnya naik dalam satu langkah besar. Ini persis peringatan yang sudah
tertulis di komentar cctvacc.vue. Perbaikan sesungguhnya berarti mengeluarkan baris yang keluar dari
alur tabel (`position: absolute` + spacer), dan itu menukar lompatan dengan tabel yang tidak bisa
mempertahankan lebar kolomnya sendiri. Belum saya kerjakan — dilaporkan ke HIRO lengkap dengan
angkanya, bukan ditutupi.


### Bounce saat baris mendarat (2026-10-08)

HIRO: *"can add bounce effect when column collide after filter?"*.

Kurva FLIP move diganti dari monoton `cubic-bezier(0.22, 1, 0.36, 1)` 220ms menjadi
**`cubic-bezier(0.34, 1.56, 0.64, 1)` 340ms** (ease-out-back klasik) — baris melaju sedikit melewati
garis akhirnya lalu mantul kembali ke tempatnya. Kurva yang sama juga dipakai untuk transform pada
baris yang BARU masuk, jadi baris yang datang mendarat dengan bounce yang sama; opacity-nya tetap di
kurva monoton karena kurva overshoot akan mendorong opacity melewati 1 di tengah jalan (di-clamp,
jadi tidak berbahaya, tapi hanya memperpendek fade tanpa manfaat).

340ms, bukan 220ms seperti register CCTV: pada tinggi baris 43px, overshoot dengan durasi lebih
pendek tidak terasa sebagai bounce, hanya terasa seperti mendarat agak telat.

**Aman meski aturan app ini menuntut kurva monoton** — aturan itu ada karena kurva non-monoton bisa
meninggalkan elemen di luar nilai akhirnya. Transisi CSS SELALU berakhir tepat di targetnya, dan
target di sini `transform: none`, jadi barisnya mendarat persis di garisnya; overshoot hanya ada di
tengah lintasan. Aturan itu juga ditulis untuk TEKS yang di-scale (glyph jadi soft di ukuran antara)
— ini memindahkan baris, bukan men-scale apa pun.

Terukur (klik header Staff Name, sampel tiap 30ms, top baris no. 5): `394 → 359 → 300 → 257 → 241 →
220 → 209 → **207** → 210 → 212 → 218 → 222 → **224 → 224 → ...`. Jadi: melaju 170px, **melewati
garis akhir sejauh 17px** (207 vs final 224), lalu mantul dan berhenti **tepat** di 224 dan tidak
bergerak lagi (`settledLast4: true`, 2 pembalikan arah).

Satu koreksi komentar: blok komentar transisi masih menulis "NO LEAVE ANIMATION, deliberately" dari
revisi sebelumnya, padahal animasi leave sudah ditambahkan. Sudah diperbaiki supaya tidak jadi
komentar yang membohongi pembaca berikutnya.


### Bounce antar kolom saat check/uncheck visible column (2026-10-08)

HIRO: *"maksud saya ketika ceklis visible column di check dan uncheck ada efek bounce antar column"*.

Jadi yang dimaksud bukan bounce baris setelah filter, tapi bounce **antar kolom** saat sebuah kolom
disembunyikan/ditampilkan. Dua mekanisme saya bangun dan UKUR di tabel hidup, dan **tidak satu pun
menghasilkan bounce** — jadi yang saya commit adalah bagian fungsionalnya saja, dengan komentar yang
menyebutkan kegagalannya, bukan animasi yang berpura-pura jalan:

1. **`transition: width` pada `<col>/th/td`.** Terbukti beranimasi di tabel ini (satu sel terukur
   256px → 32px lewat 14 nilai antara) dan ia memang menggeser kolom tetangga dengan halus, karena
   kolom yang menutup menyempit bertahap. Tapi ia **tidak bisa bounce**: kurvanya harus melewati
   lebar nol, dan lebar negatif tidak valid, jadi penutupannya selalu mendarat rata. Lebih buruk
   lagi, mekanisme ini juga **menyerap pergerakan** yang dibutuhkan FLIP: posisi sel berubah 0 pada
   saat FLIP mengukurnya, sehingga transformnya tidak pernah dipasang.
2. **FLIP pada sel** (`onBeforeUpdate` snapshot, `onUpdated` lepas ke kurva overshoot). Terukur:
   hook-nya **tidak pernah memasang transform** (0 sampel berisi transform inline sementara kolomnya
   berpindah 1240 → 1048 dalam satu langkah). Kode ini sudah **DIHAPUS**, tidak dibiarkan. Dugaan
   penyebabnya urutan update — snapshot dan pengukuran butuh `await nextTick()` plus layout paksa di
   antaranya — tapi itu baru dugaan, bukan perbaikan terverifikasi, jadi tidak saya tulis ke file.
   `tableEl` dan `ref="tableEl"` yang jadi tidak terpakai ikut dihapus, dan fade opacity pada sel
   yang disembunyikan juga (kolom sudah nol-lebar dan ter-clip, jadi fade-nya tak terlihat).

**Yang JALAN dan terverifikasi:** setiap kolom sekarang selalu dirender (bukan dihapus), kolom
tersembunyi dikuncupkan oleh `.pl-col-hidden` (lebar 0, padding 0, ter-clip instant), `visibleIndex()`
menjaga agar pasangan kolom yang di-pin tetap kolom VISIBLE pertama dan kedua (terukur: "1" di
left 0px dan ".\capuser" di left 80px setelah GID disembunyikan), dan kolom tersembunyi benar-benar
0px (1 header + 26 sel dapat kelas `pl-col-hidden`). Preferensinya tetap tersimpan per browser.

**STATUS JUJUR: efek bounce antar kolom BELUM ADA.** Langkah berikutnya yang paling masuk akal:
instrumentasi hook-nya lebih dulu (cetak kapan `onBeforeUpdate`/`onUpdated` benar-benar jalan dan
berapa dx yang terukur) sebelum menulis mekanisme ketiga — bukan menebak lagi.


### Bounce antar kolom — SELESAI, lewat instrumentasi dulu (2026-10-08)

HIRO: *"instrumentasi dulu — log kapan kedua hook benar-benar jalan dan berapa dx yang terukur —
baru tulis mekanismenya"*. Urutan itu saya ikuti, dan hasilnya menyelesaikan masalahnya.

**TEMUAN INSTRUMENTASI (yang mengubah segalanya):** logger sementara dipasang di `onBeforeUpdate`
dan `onUpdated`, plus satu `watch(visibleKeys)`. Setelah toggle kolom, log hanya berisi SATU entri:
`{"e":"watch:visibleKeys","count":14}`. **Kedua hook update TIDAK PERNAH JALAN** di komponen ini.
Jadi FLIP pertama bukan salah tulis — ia tidak pernah dipanggil sama sekali, dan itu sebabnya ia
diam-diam tidak melakukan apa pun. Menebak urutan update/`nextTick` (dugaan saya sebelumnya) arahnya
salah; masalahnya triggernya memang tidak pernah menyala.

**MEKANISME YANG DITULIS DARI FAKTA ITU:** FLIP digerakkan `watch(visibleKeys)` dengan
`flush: pre` (default). Dua alasan kenapa ini justru lebih tepat daripada hook:
- watch berjalan di fase pre-flush, jadi DOM masih memegang layout LAMA saat callback mulai — persis
  pengukuran "before" yang dibutuhkan FLIP;
- `await nextTick()` setelahnya membuat layout baru terbaca, lalu sel digeser balik dengan
  `translateX(dx)` dan dilepas ke kurva overshoot yang sama dengan baris
  (`cubic-bezier(0.34, 1.56, 0.64, 1)`, 340ms). Inline style selalu dibersihkan di timeout supaya
  FLIP tidak pernah meninggalkan transform yang salah.

**TERUKUR (klik GID untuk menampilkan kembali, sampel tiap 20ms, kolom JAPAN HOSTNAME):**
`1048 → 1124 → 1155 → 1181 → 1203 → 1220 → 1244 → 1252 → 1256 → **1259** → 1255 → 1252 → 1249 →
1246 → 1243 → **1240 → 1240 → ...` Jadi kolomnya bergerak 192px, **melewati garis akhir sejauh 19px**
(1259 vs final 1240), lalu mantul dan berhenti tepat di 1240 (1 pembalikan arah, 16 nilai berbeda).
17 frame terukur membawa transform aktif (penanda `T`), dan setelah selesai **nol** inline
transform/transition tersisa di baris itu.

Instrumentasi sementara sudah dihapus dari file; `tableEl` + `ref="tableEl"` sekarang benar-benar
dipakai oleh `measureLefts()`, dan `onBeforeUpdate`/`onUpdated` tidak lagi direferensikan.

### Bug: cuma row 1 yang bounce (2026-10-08)

HIRO: *"bro kenapa cuma row 1 yang bounce, saya mau semua row"*. Betul, dan itu bug saya:
`measureLefts()` mengukur lewat `tableEl.value?.querySelector('tbody tr')` — **baris pertama saja** —
jadi hanya sel di baris 1 yang dapat transform; 25 baris lainnya melompat.

Perbaikan: snapshot sekarang mengambil **semua** baris (`tbody tr` → array left per baris) **plus**
baris header (`thead tr` → left tiap `th`), lalu transform diterapkan ke setiap elemen yang memang
harus bergerak. Header ikut diukur bukan karena pelengkap: saat kolom disembunyikan, sel header juga
bergeser, dan kalau hanya body yang dianimasikan maka header sudah duduk di layout baru sementara
body masih berjalan — salah posisi selama 340ms penuh.

TERUKUR setelah perbaikan (klik GID, sampel tiap 20ms, kolom JAPAN HOSTNAME), dan keempat seri ini
IDENTIK:

| target | seri |
| --- | --- |
| header | 1240 → 1200 → 1164 → 1107 → 1085 → 1068 → 1054 → 1044 → 1032 → **1029** → 1030 → 1033 → 1039 → 1042 → 1045 → 1047 → 1048 |
| row 1 | idem |
| row 5 | idem |
| baris terakhir | idem |

Masing-masing: `distinct: 17, reversals: 1, overshoot: 19px`, berhenti tepat di 1048, dan tidak ada
inline transform/transition yang tersisa setelah selesai.

CATATAN PENGUKURAN yang sempat membingungkan: penghitung "elemen yang punya style.transform"
melaporkan 0 walaupun gerakannya jelas ada. Sebabnya FLIP memang mengosongkan `el.style.transform`
di frame berikutnya dan membiarkan **transition** yang menganimasikan dari nilai sebelumnya — jadi
`style.transform` sengaja kosong selama animasi berjalan, dan pengukuran yang benar adalah posisi
(`getBoundingClientRect().left`), bukan ada/tidaknya inline transform.

### Warna kolom No + Staff Name berbeda (2026-10-08)

HIRO: *"pada tabel no dan staff name warna nya kenapa berbeda?"* Ini bug saya, bukan maksud desain.

**Penyebab (terukur):** sel kolom pin dicat `var(--ui-bg-elevated)` = `oklch(0.274 0.006 286.033)`,
sedangkan sel kolom lain `rgba(0,0,0,0)` alias transparan sehingga memperlihatkan permukaan di
belakang tabel = `oklch(0.21 0.006 285.885)` alias `var(--ui-bg)`. Jadi dua kolom pertama duduk satu
tone lebih terang dari 14 kolom lainnya.

Kolum pin memang WAJIB opaque — kalau tidak, kolom yang lewat di bawahnya akan tembus saat scroll
(itulah kenapa `.pl-pin` punya background sejak awal). Yang salah adalah tokennya: tabel ini duduk di
`--ui-bg`, bukan `--ui-bg-elevated`. Saya ambil token yang lebih terang tanpa memeriksa permukaan di
bawah tabelnya.

**Perbaikan:** `.pl-pin` → `var(--ui-bg)`, dan hover pin `color-mix(... var(--ui-bg))` supaya tetap
opaque, sehingga mix-nya setara dengan hover sel biasa yang translucent di atas `--ui-bg`.
Satu penyesuaian penting: `.pl-table th.pl-pin` **di-set ulang ke `--ui-bg-elevated`** — kalau
dibiarkan mewarisi warna body, dua sel header pertama akan jadi gelap dan memotong pita header yang
memang sengaja satu tone di atas body.

**TERUKUR setelah perbaikan:** `bodyPin1` dan `bodyPin2` = `oklch(0.21 0.006 285.885)` = persis
`tokenBg`; `bodyNormal` tetap transparan; `headPin1` dan `headPin3` keduanya
`oklch(0.274 0.006 286.033)` (pita header tetap seragam). Semua berbasis token, jadi light mode ikut
benar tanpa hardcode.

### Tiga penyesuaian tampilan tabel PC Ledger (2026-10-08)

HIRO: *"hilangkan line antara kolom staff name dan email address. lalu buat header tabel text color
sesuai warna accent, sama seperti NO. warna antar row buat selang seling biar memudahkan view user."*

**1. Garis antara Staff Name dan Email Address — DIHAPUS.** Itu adalah `box-shadow: 1px 0 0
var(--ui-border)` pada `.pl-pin-second`, yaitu garis di tepi kanan kolom pin kedua. Rule-nya dihapus
dan kelasnya ikut dikeluarkan dari `pinClass()` supaya tidak meninggalkan CSS/kelas mati. Konsekuensi
yang saya terima sadar: saat register di-scroll ke samping, tidak ada lagi batas visual di ujung
pasangan kolom pin — yang menyembunyikan kolom yang lewat hanya latar opaque-nya. Terukur:
`boxShadow` sel Staff Name = `none`, dan tidak ada garis di screenshot.

**2. Warna teks header = accent, sama seperti NO.** `.pl-table th` dari `var(--ui-text-muted)` →
`var(--ui-primary)`. Terukur: SEMUA `th` (termasuk yang di-pin) = `rgb(0, 220, 130)` = `#00DC82`,
sama persis dengan token accent. Konsekuensinya `.pl-table th.is-sorted` (yang tugasnya cuma
mewarnai kolom terurut dengan accent) jadi tidak punya efek apa-apa lagi → rule itu dan binding kelas
`is-sorted` di markup keduanya dihapus, bukan dibiarkan terlihat bermakna. Penanda kolom terurut
sekarang murni panah ↑/↓ yang memang sudah ada.

**3. Warna baris selang seling.** Ditambahkan `.pl-table tbody tr:nth-child(even) td { background:
color-mix(in oklab, var(--ui-text) 7%, var(--ui-bg)) }` — lift netral (bukan tint warna accent), jadi
di dark mode jadi band lebih terang dan di light mode jadi band lebih abu, mengikuti tema tanpa
warna kedua yang harus dirawat.

Dua hal urutan yang penting dan sengaja didokumentasikan di file:
- Rule zebra dideklarasikan **SEBELUM** rule hover. Keduanya (0,2,0), jadi yang menang adalah urutan
  sumber — kalau terbalik, baris genap tidak akan menyala saat di-hover.
- Rule ini mengenai **semua** `td` termasuk yang di-pin, karena `.pl-pin` hanya (0,1,0). Jadi bandnya
  menerus melewati pasangan kolom pin, tidak berhenti di kolom kedua — kegagalan yang persis sama
  dengan kasus "No dan Staff Name warnanya berbeda" sebelumnya. Rule hover pin tetap (0,3,0) sehingga
  masih menang atas band.

Kekuatan band sempat 5% dan saya naikkan ke 7%: pada 5% terukur L 0.2455 vs dasar 0.21 (ada, tapi
terlalu tipis untuk membantu memindai baris, padahal itu tujuan bandnya). Pada 7% terukur L 0.2597 baik
untuk sel pin maupun sel biasa, dan terlihat jelas di screenshot. Hover pada baris genap tetap
bekerja: sel biasa jadi `oklab(... / 0.06)` translucent, sel pin jadi campuran opaque
`oklab(0.244569 ...)`.

### Samakan style tabel PC Ledger dengan tabel CCTV Access (2026-10-08)

HIRO: *"samakan style tabel dengan style table cctv access"*. Sebelum mengubah apa pun saya UKUR
tabel CCTV yang sedang berjalan (dark + light) dan menjadikannya patokan angka, bukan tebakan.

Angka patokan CCTV (dark) vs PC Ledger: `card` CCTV = `oklch(0.274)` alias `--ui-bg-elevated` radius
12px, PC Ledger `oklch(0.21)` radius 8px; `table-fontSize` 14px vs 13px; `th` 12px / padding 10px 12px /
tracking 0.3px vs 11px / 8px 12px / 0.44px; `td` padding 10px 12px dan border 60% vs 8px 12px border
100%; zebra = `--ui-bg` 20% di atas permukaan elevated (efektif L 0.261) vs campuran teks 7%;
`actionTd` padding 8px 4px align center vs 8px 12px align right; scrollbar punya gaya 12px sendiri vs
default browser.

Yang disamakan (semua terverifikasi dengan alat ukur yang sama):
- kartu tabel → `bg-elevated` + `rounded-xl` (12px)
- `overflow-y: scroll` (track selalu ada, tidak berkedip) + gaya scrollbar CCTV (track 12px, thumb
  `--ui-text-dimmed` pill dengan border 2px transparan). Disalin ke blok scoped halaman ini, BUKAN
  memakai `.logbook-scroll` milik cctvacc, supaya dua halaman tidak saling terikat.
- font tabel 13px → 14px
- `th`: 12px, padding 10px 12px, tracking 0.025em (0.3px)
- `td`: padding 10px 12px, border `border-default/60`
- zebra: formula CCTV (`--ui-bg` 20% di atas elevated) — terukur `oklab(0.2612)`, sama dengan nilai
  efektif CCTV
- hover: `primary` 5% (dari 6%)
- Actions: rata tengah, padding 8px 4px, dan pembungkus `inline-flex gap-1` DIHAPUS supaya tombolnya
  seperti di CCTV
- header band: campuran opaque `color-mix(bg 60%, elevated)` — terukur `oklab(0.2356)`, PERSIS warna
  yang dihasilkan header CCTV (`bg-default/60 backdrop-blur-sm` di atas elevated). Opaque dan bukan
  translucent karena di sini dua kolom pertama di-pin: header tembus pandang akan memperlihatkan kolom
  yang lewat di bawahnya.

Konsekuensi yang harus ikut berubah dan sudah dilakukan: karena kartu pindah ke permukaan elevated,
`.pl-pin` WAJIB ikut pindah ke `var(--ui-bg-elevated)` — kalau tidak, kolom No dan Staff Name kembali
berbeda warna (bug yang sama seperti sebelumnya). Terukur sekarang: sel pin baris ganjil =
`oklch(0.274)` = permukaan kartu, dan baris genap = `oklab(0.2612)` sama dengan sel biasa, jadi band
zebra tetap menerus melewati kolom pin.

TIGA PERBEDAAN YANG SENGAJA DIBIARKAN (dan alasannya):
1. **Warna teks header = accent**, bukan `text-muted` seperti CCTV. Ini permintaan HIRO satu pesan
   sebelumnya ("buat header tabel text color sesuai warna accent, sama seperti NO"). Kalau yang
   diinginkan benar-benar identik dengan CCTV, cukup bilang — satu baris untuk dikembalikan.
2. **Model lebar kolom**: PC Ledger `table-layout: fixed` + `min-width: max-content` dengan lebar rem,
   CCTV `min-w-[1180px]` dengan persentase. Tidak diubah karena fitur hide-column dan animasi bounce
   bergantung pada kolom yang benar-benar bergeser.
3. **Loading/empty state**: PC Ledger pakai div `p-12` biasa, CCTV pakai `<tbody>` khusus dengan
   `py-10`/`py-12` plus tombol Clear filters. Ini bukan chrome tabel, jadi tidak disentuh.

Catatan jujur soal zebra: formula CCTV itu di LIGHT mode hampir tidak terlihat (`--ui-bg` = putih di
atas permukaan elevated yang juga hampir putih; terukur 0.9736 vs 0.967) — itu sifat band CCTV sendiri,
bukan efek port ini, dan sudah didokumentasikan di komentar CSS-nya.

### Footer PC Ledger disamakan dengan CCTV (2026-10-08)

HIRO: *"footer pc ladger berbeda, coba samakan"*. Class string footernya SUDAH sama sejak sebelumnya,
jadi bedanya ada di WADAHNYA — dan itu terbukti begitu diukur, bukan diperkirakan.

**Penyebab terukur:** footer PC Ledger berada di dalam slot `#footer` UCard, dan UCard membungkus
slot itu dengan `<div class="p-4 sm:px-6">` (padding 16px 24px). Akibatnya:
- bar footer jadi **69px** tinggi, bukan 37px (ada pita transparan 16px di atas dan bawahnya);
- lebarnya **1616px** sementara kartunya 1664px — `bg-default/30` tidak bisa mengecat keluar dari
  wrapper, jadi pita abu-abu itu tidak menyentuh tepi kartu (24px menganga di kiri-kanan);
- UCard root memakai `ring` + `divide-y divide-default`, jadi ada garis pemisah ekstra di atas area
  footer yang tidak ada di CCTV.

Di CCTV, bar footer adalah **anak langsung** kartu (`div.overflow-hidden.rounded-xl.border.bg-elevated`):
37px, lebar penuh 1662px.

**Perbaikan:** `<UCard>` diganti `<div class="anim-fade-up overflow-hidden rounded-xl border
border-default bg-elevated">` — persis class string kartu CCTV — dan footernya dikeluarkan dari slot
`#footer` menjadi SIBLING dari area scroll di dalam kartu itu (dengan `v-if="!loading && rows.length"`
supaya tetap hilang saat loading/kosong). Tidak ada lagi wrapper berpadding, tidak ada `divide-y`, dan
`border-t` barnya mendarat di tepi kartu.

**TERUKUR setelah perbaikan (dibandingkan angka CCTV):** tinggi bar 37px (=CCTV 37), lebar 1662px
(=CCTV 1662), padding `10px 16px`, bg `oklab(0.21 ... / 0.3)`, font 12px, warna `oklch(0.705 0.015
286.067)`, border-top `1px solid oklch(0.274 0.006 286.033)` — semuanya identik; parent = `div`
kartu dengan class string yang sama, tinggi kartu 795px (=CCTV 795 = scroll 756 + bar 37 + border 2),
`barIsDirectChildOfCard: true`, `widthMatchesCard: true`, 26 baris tetap utuh.

### Transisi baris saat filter chassis diperbaiki (2026-10-08)

HIRO: *"pada saat filter by chasis transisi row kurang smooth, tolong perbaiki"*. Diperbaiki, dan
yang menemukan penyebabnya adalah instrumentasi, bukan dugaan.

**GEJALA TERUKUR SEBELUM PERBAIKAN (filter chassis Desktop, 26 → 16 baris):** baris yang tersisa
berpindah **-387px dalam SATU frame**. Nol frame membawa transform. Tinggi tbody turun dalam 4
langkah dengan lompatan terbesar -250px dalam satu frame. Jadi memang lompat, bukan meluncur.

**TIGA MEKANISME DIUJI, DUA DIHAPUS:**
1. **Transisi leave (fade + kolaps padding)** — sudah ada, dan justru inilah penyebabnya: selama
   baris yang keluar masih memegang ruangnya, posisi baris yang tersisa tidak berubah saat "move"
   diukur, jadi tidak ada transform yang pernah dipasang; saat leave selesai, sisa tingginya
   dilepas sekaligus (terukur ~250px dalam satu frame). Varian kedua (kolaps penuh termasuk
   `font-size: 0`) juga gagal: teksnya kolaps instan dan tombol Actions memegang tinggi baris di
   ~25px. **Kedua rule `.row-leave-*` DIHAPUS.**
2. **`move-class` milik Vue TransitionGroup** — dengan leave ada: 0 frame transform. Setelah leave
   dibuang: jalan di satu run, tidak di run lain. Tidak dapat diandalkan. **`move-class` /
   `move-active-class` DIHAPUS** beserta rule `.row-move` / `.row-move-active`.
3. **FLIP sendiri (dipakai)** — pola yang sama dengan animasi kolom, dan disempurnakan dua kali
   setelah diukur.

**DUA BUG SAYA SENDIRI YANG KETAHUAN LEWAT INSTRUMENTASI:**
- Watcher `flush: 'pre'` menerima **nilai BARU** sebagai argumen pertama, jadi "before" yang saya
  simpan justru urutan baru → kedua list identik, dy = 0, tidak ada yang bergerak. Perlu `oldV`.
- Pin dengan delta tetap diterapkan saat layout lama masih terpasang → baris didorong satu delta
  penuh dari layout basi dan sempat "pop" (terukur: baris di 918 melompat ke 1004 satu frame, baru
  meluncur ke 826). Penyebab lain: pada jalur filter, patch DOM Vue mendarat **lebih lambat** dari
  hook mana pun — dengan logger sementara, setelah filter row count masih 26 satu tick kemudian,
  satu frame kemudian, dan bahkan dari hook `flush: 'post'`.

**PERBAIKAN AKHIR:** pin **self-correcting per frame pakai `offsetTop`** (posisi layout, tidak
terpengaruh transform). `old offset - offset sekarang` = transform yang menahan baris di posisi
visual lamanya, benar baik patch sudah mendarat atau belum. Pin diterapkan tiap frame sampai layout
benar-benar bergerak dan bertahan satu frame lagi, baru dilepas ke kurva overshoot yang sama dengan
kolom (340ms). `data-id` ditambahkan ke setiap `<tr>` supaya baris bisa diidentifikasi lintas update;
baris baru/terhapus dilewati (yang baru milik animasi enter). Offset lama diambil di watcher pre-flush.

**TERUKUR SETELAH PERBAIKAN:**
- FILTER Desktop (26 → 16): 13 frame membawa transform; baris 200: `918 → 900 → 884 → 870 → 858 →
  849 → 841 → 835 → 830 → 827 → 825 → 824` = **11 frame gerak beruntun, step terbesar hanya -18px**,
  mulai dari posisi LAMA (tanpa pop) dan berhenti mulus. Sebelumnya: 1 frame, -86px.
- FILTER Notebook (16 → 2): 15 frame transform.
- SORT (25 baris bertukar posisi): 22 frame transform, 22 frame gerak per baris — jalur sort tetap
  jalan dengan mekanisme yang sama (sebelumnya pun jalan, sekarang lewat kode yang sama, deterministik).
- Tidak ada error di konsol; 26 baris utuh; tidak ada transform tertinggal setelah animasi.

### Scrollbar tabel berkedip saat filter chassis (2026-10-08)

HIRO: *"ketika saya apply filter chasis scrollbar pada tabel berkedip-kedip/flickering"*.

**PENYEBAB TERUKUR.** Konfigurasi `.pl-scroll` sudah benar sejak awal (`overflow-y: scroll`,
`overflow-x: auto`, `scrollbar-gutter: stable`, `max-height: 70vh`) dan kedua scrollbar memang selalu
ada (terukur: `clientWidth` 1650 = 1662 - 12 untuk bar vertikal, `clientHeight` 744 = 756 - 12 untuk
bar horizontal). Yang salah adalah **transform pada baris**: baris yang di-pin FLIP tetap dihitung
sebagai *scrollable overflow* milik container, jadi saat baris ditahan di posisi bawahnya, tinggi
area scroll ikut membengkak padahal konten aslinya baru saja MENJADI LEBIH PENDEK. Terukur saat filter
chassis: `scrollHeight` berjalan **813 → 795 → 779 → 765 → 753 → 744 → 736 → 730 → 727** dalam 10
frame sementara `clientHeight` 727 — artinya garis batas overflow bergerak terus di bawah scrollbar,
dan thumb-nya di-repaint tiap frame. Itu kedipannya.

**PERBAIKAN.** Tinggi area scroll **dibekukan selama animasi**: sebelum perubahan diambil
`scrollHeight` container (di watcher pre-flush), lalu tabel diberi `min-height` sebesar nilai itu
selama baris meluncur, dan dilepas setelah baris mendarat (`ROW_ANIM_MS + 120`). Karena baris yang
di-pin tidak pernah melebihi tinggi lama, `scrollHeight` jadi konstan sepanjang animasi; thumb
berubah tepat sekali setelah gerakan selesai, bukan berkedip.

**TERUKUR SETELAH PERBAIKAN (filter Desktop, 26 → 16):** `vOverflowToggles: 0` (sebelumnya 1),
`scrollHeightChanges: 0:1157, 61:1157px (min-height dipasang)` — tinggi **konstan 1157** sepanjang
animasi, `clientHeight` tidak berubah (744), `scrollWidth`/`clientWidth` tidak berubah.

**SISA YANG JUJUR BELUM BERES:** pada filter paling ekstrem (Notebook, 16 → 2) container-nya sendiri
menyusut 727 → 125 px karena kartu register menjadi pendek — itu perubahan layout struktural
(tinggi tabel mengikuti jumlah baris), bukan efek transform, dan pada jalur ini `min-height` beku
tidak terpasang (0 frame), jadi status overflow masih beberapa kali berubah selama transisi.
Perlu ditelusuri kenapa `movers` kosong di jalur itu.

### Tinggi area tabel dibuat TETAP (2026-10-08, lanjutan flicker scrollbar)

HIRO: *"filter chasis masih menyebabkan flicker scrollbar. mungkin bisa buat tinggi table nya tetap
seperti original, walau pun record banyak/dikit tidak berubah"*. Instruksinya tepat, dan itu memang
sumber kedua flicker yang belum tertutup.

**PERUBAHAN 1 — `.pl-scroll` dari `max-height: 70vh` menjadi `height: 70vh` (tinggi TETAP).**
Dengan `max-height`, kotak tabel tumbuh/menyusut mengikuti jumlah baris, jadi setiap filter
menggerakkan track dan thumb-nya sendiri — dan pada filter ekstrem (16 baris → 2) kotaknya
menciut 727px → 125px di tengah transisi. Tinggi tetap menghapus seluruh kelas masalah itu, dan
footer di bawahnya juga tidak bisa bergeser lagi. Konsekuensi yang diterima sadar: register yang
tersaring menyisakan area kosong tinggi di bawah baris terakhir.

**PERUBAHAN 2 — pembekuan tinggi scroll diterapkan untuk SETIAP perubahan daftar baris.** Sebelumnya
pembekuan dilakukan setelah pengecekan `movers`, jadi filter yang baris tersisanya tidak berpindah
(Notebook, 16 → 2) keluar lebih awal dan tingginya tidak pernah dibekukan — itulah celah yang masih
berkedip. Sekarang pembekuan dipasang lebih dulu, dan kalau tidak ada yang perlu dianimasikan
tingginya dikembalikan lewat timeout pendek (60ms).

**TERUKUR SETELAH PERUBAHAN (1920×1080):**

| filter | baris | tinggi container | clientHeight | vOverflow toggles |
| --- | --- | --- | --- | --- |
| awal | 26 | 756 | 744 | — |
| Desktop | 16 | **756** | 744 | **0** |
| Notebook | 2 | **756** | 744 | 2 |
| Reset | 26 | **756** | 744 | 1 |

`containerHeightChanges` = `0:756` di ketiga kasus → tinggi kotak tabel **tidak berubah sama sekali**
dari 26 baris ke 2 baris, dan `clientHeight` tetap 744 (track scrollbar tingginya konstan). Pada
filter Desktop: **0 toggle overflow** dan `scrollHeight` beku di 1157 sepanjang animasi.

**SISA 2 TOGGLE PADA FILTER NOTEBOOK, penyebabnya teridentifikasi bukan lagi soal tinggi:** DOM
sempat memuat **18 baris** selama 2 frame (terukur `rowCount 16 → 18 → 2`) padahal filter hanya
menyisakan 2 — baris lama dan baris baru sempat hidup bersamaan, kemungkinan dari animasi enter
TransitionGroup. Selama 2 frame itu konten melebihi container sehingga thumb muncul sekejap
(≈33ms) lalu hilang. Pembekuan tinggi tidak bisa menutupnya karena pembekuan hanya menaikkan tinggi
minimum, tidak bisa membatasi konten yang benar-benar lebih banyak. Menghilangkannya berarti melepas
animasi enter/TransitionGroup — belum saya lakukan tanpa persetujuan.

### Transisi baris dibuat lebih halus saat filter chassis (2026-10-08)

HIRO: *"ok sekarang saya mau transisi row nya lebih smooth ketika filter chasis"*.

Dua penghambat kehalusan ditemukan dari hasil ukur sebelumnya, dan keduanya diperbaiki:

**1. Ada stall ~1 frame di awal setiap glide.** Pin lama mensyaratkan layout sudah bergerak **dan**
masih bergerak pada frame berikutnya sebelum melepas animasi — jadi baris berdiri diam 16ms lebih
dulu, lalu mulai bergerak. Itu terbaca sebagai "hitch" tepat saat filter ditekan. Sekarang release
dilepas pada **frame pertama** layout terlihat bergerak (`if (movedNow || ++frames > 8)`), plafon 8
frame tetap dipertahankan sebagai jaring pengaman.

**2. Durasi rata 340ms membuat perjalanan jauh terasa terburu-buru.** Sekarang durasi mengikuti jarak
lewat `rowAnimMs(dy) = clamp(340 + (|dy| - 60) / 3, 340, 560)` ms, sehingga baris yang menempuh
ratusan piksel dapat waktu lebih banyak, dan baris yang cuma bergeser sedikit tetap gesit. Kurvanya
juga dilembutkan dari `cubic-bezier(0.34, 1.56, 0.64, 1)` (bounce kolom) menjadi
`cubic-bezier(0.22, 1.06, 0.36, 1)` — pada baris 43px, overshoot yang kuat terbaca sebagai goyangan
di ujung glide, bukan pendaratan. Timeout pembersihan ikut memakai plafon `ROW_ANIM_MAX_MS`.

**TERUKUR SETELAH PERBAIKAN:**
- FILTER DESKTOP (26 → 16), baris 197 menempuh 349px: `789 → 850 → 906 → 954 → 994 → 1027 → 1054 →
  1074 → 1091 → 1103 → 1113 → 1120 → 1125 → 1129 → 1132 → 1135 → 1136 → 1137 → 1138 → 1139 → 1138`
  = **20 frame gerak beruntun** (sebelumnya 11), deselerasi rata tanpa stall, mendarat dengan
  overshoot 1px (sebelumnya 2px). Baris 196 dan 201: 18 frame.
- SORT: 20-22 frame gerak per baris (sebelumnya 22 dengan kurva lebih keras).
- **Tidak ada regresi scrollbar**: `overflowToggles: 0` pada filter maupun sort, `clientHeight`
  tetap 744 (tidak berubah).

### Baris memanjang sesaat saat filter chassis (2026-10-08)

HIRO: *"ketika saya filter chasis desktop, row melebar sebentar lalu kembali normal, ini jelek
tolong perbaiki"*. Penyebabnya adalah perbaikan flicker saya sendiri di langkah sebelumnya.

**PENYEBAB.** Pembekuan tinggi scroll saya pasang sebagai `min-height` pada `<table>`. Pada tabel,
kelebihan tinggi **dibagikan ke baris-barisnya**, jadi selama animasi setiap baris ikut memanjang
(mencari tinggi ekstra) dan kembali normal begitu `min-height`-nya dilepas — persis "melebar sebentar
lalu kembali normal" yang dilihat HIRO.

**PERBAIKAN.** Pembekuan dipindah ke sebuah **wrapper `<div ref="tableWrapEl">`** yang membungkus
tabel di dalam `.pl-scroll`. Wrapper block menerima tinggi yang sama tanpa menyentuh baris sama
sekali. `tableEl` tetap dipakai untuk query baris; hanya target `min-height` yang berubah.

**TERUKUR SETELAH PERBAIKAN (filter Desktop, 26 → 16):**
- `rowHeightMin` = `0:43` dan `rowHeightMax` = `0:43` → **setiap baris tetap 43px sepanjang transisi**,
  tidak ada satu frame pun yang memanjang.
- `rowWidthMax` = `0:4304` (lebar baris tidak berubah), `scrollHeight` = `0:1157` konstan,
  `clientHeight` = `0:744` konstan, `overflowToggles: 0` → pembekuan tetap bekerja, tidak ada regresi
  flicker scrollbar.
- Wrapper menerima `min-height: 1157px` di frame 54 (`wrapperMinHeight`), tabel tidak lagi.

### Filter PC Ledger: Department dihapus, Location ditambahkan (2026-10-08)

HIRO: *"delete filter all departement. tambah filter by location. posisi allchasis di kiri, location
di kanan"*.

**DEPARTMENT DIHAPUS** karena memang tidak bisa memfilter apa pun: kolom `departemen` di data hanya
berisi SATU nilai ("Capacitor") pada seluruh 26 baris, jadi pilihannya cuma "All departments" +
"Capacitor". Yang dihapus: USelect-nya, state `filterDept`, baris penyaringan di `visibleRows`, dan
acuannya di nama file Excel. **`computed departments` SENGAJA DIBIARKAN** karena masih dipakai
`blankForm()` untuk mengisi default field Department di form tambah record — sudah saya beri komentar
supaya tidak dikira sisa.

**LOCATION DITAMBAHKAN** memakai field `lokasi` (label "Location", 8 nilai nyata: Office, PC Display
EVR, Pc Machine Final inspection #018/#019/#020/#035, Rack PC Ghatering - Server Room, X-DTS Project).
State `filterLocation`, computed `locations` (dibangun sama persis seperti `chassisTypes`), baris
penyaringan di `visibleRows`, dan USelect-nya. Ikut masuk ke acuan nama file Excel.

**URUTAN TOOLBAR** sekarang: Search | **All chassis** | **All locations** | Columns | Excel | Add
Record — chassis di kiri, location di kanan sesuai permintaan.

**TERUKUR DI BROWSER (1920×1080):**
- Posisi terukur dari koordinat X: `All chassis` di 1076, `All locations` di 1244 → chassis kiri,
  location kanan.
- `hasDepartments: false` → kontrol Department benar-benar hilang dari DOM/halaman.
- Opsi chassis: All chassis / Desktop / Notebook / Tablet. Pilih Desktop → 16 baris.
- Opsi location: All locations + 8 lokasi nyata. Dengan chassis=Desktop lalu lokasi=Office → 2 baris,
  footer "Showing 2 of 26" — kedua filter bergabung dengan benar.

### Lebar kolom PC Ledger dibuat responsif (2026-10-08)

HIRO: *"buat lebar kolomnya responsive? tujuanya agar lebih ramping dan tidak terlalu melebar"*.

**PENYEBAB LEBAR.** Setiap kolom punya lebar rem eksplisit yang totalnya 269rem = **4304px** di dalam
viewport 1650px, dan `.pl-table` memakai `min-width: max-content` sehingga tabel dipatok selebar
4304px. Hasilnya register 2,6 layar dan tiap kolom selebar nilai terpanjangnya.

**PERUBAHAN:**
1. `COLUMNS[].w` sekarang **persentase**, bukan rem — totalnya 95% + 5% untuk kolom Actions.
   Bagiannya dipilih manual, bukan hasil skala mekanis nilai rem lama (konversi proporsional akan
   memberi kolom No 1,8% alias 30px dan kolom Date 4%).
2. Colgroup: `c.w + '%'` (kolom tersembunyi `0%`), kolom Actions `5%`.
3. `.pl-table` `min-width: max-content` → **`min-width: 1200px`** sebagai lantai untuk layar sempit
   (model yang sama dengan tabel CCTV: full width + min-width + kolom persentase).
4. **Offset kolom pin sekarang DIUKUR, bukan hard-code** (`pinOffset` + `measurePinOffset()`), karena
   lebar kolom pertama kini bergantung viewport dan berubah saat kolom disembunyikan. Pengukuran
   melewati sel selebar 0 px supaya kolom yang disembunyikan tidak dianggap kolom pertama.
   Dipanggil saat mount, saat resize, saat `rows` berubah (register dimuat asinkron), dan setelah
   animasi show/hide kolom selesai.
5. `white-space: nowrap` pada `th` **dihapus**: dengan kolom persentase, judul panjang
   ("Computer Manufacturer", "JAPAN Hostname") tidak lagi muat dan akan menimpa kolom sebelah;
   sekarang membungkus seperti header register CCTV.

**TERUKUR SETELAH PERUBAHAN (1920×1080):** `tableWidth` 1650 = `scrollWidth` 1650 = `clientWidth`
1650, **`hOverflow: false`** (sebelumnya 4304 vs 1650). Lebar kolom: No 50, Staff 132, Email 165,
GID 83, Hostname 132, Model 116, S/N 116, Date 66, Chassis 83, Manufacturer 99, OS Name 116,
OS Arch 83, Location 149, Remark2 116, Remark3 66, Actions 83 — jumlah 1650. Pin tepat:
`staffStickyLeft: 50px` = lebar kolom No (50), dan posisi `th`/`td` kolom Staff Name sama-sama 283
(= tepi scroller 233 + 50). Tinggi baris header 57px (judul membungkus, tidak menimpa). 26 baris utuh.

**KESALAHAN SAYA YANG SEMPAT MEMBUAT HALAMAN 500:** `watch(rows, ...)` saya pasang sebelum `rows`
dideklarasikan, sehingga Vue menerima sumber undefined dan halaman gagal render ("Cannot read
properties of undefined"). Watcher itu sudah dipindah ke setelah `rows` dideklarasikan; tercatat juga
di komentarnya supaya tidak terulang.

### PC Ledger: kilatan abu-abu di header + tinggi header (2026-10-08)

HIRO: *"ada bug css pada tampilan header dimana ketika filter kolom di tick/untick terlihat ada
warna abu-abu terang. ohya table header juga terlalu besar height nya tolong sesuaikan"*.

**1. KILATAN ABU-ABU TERANG.** Sebabnya: warna pita header hanya dipasang pada elemen `th`.
Saat kolom di-tick/untick, sel header bergerak horizontal (FLIP kolom), dan selama beberapa frame
muncul CELAH antar sel - yang tembus adalah permukaan kartu (`--ui-bg-elevated`, abu-abu lebih
terang), bukan warna header. Perbaikan: `.pl-table thead` dibuat `position: sticky; top: 0;
z-index: 10` **dan** diberi warna pita yang sama dengan `th`. Thead membentang seluruh pita, ikut
lengket, melukis di bawah sel, jadi celah apa pun terisi warna yang SAMA. Ini juga struktur yang
dipakai register CCTV (`sticky top-0` pada thead-nya).
Terukur: `getComputedStyle(thead).backgroundColor` === `getComputedStyle(th).backgroundColor` ===
oklab(0.2356 ...); screenshot pita header yang diambil di tengah animasi toggle memperlihatkan pita
yang rata (kolom GID yang runtuh tidak lagi membocorkan warna terang).

**2. TINGGI HEADER.** Penyebabnya label panjang membungkus dua baris: 2 x 18px + 20px padding + 1px
border = **57px**. Perbaikan:
- `Column.short` (label pendek KHUSUS header tabel). `label` tetap utuh dan masih dipakai ekspor
  Excel serta popover pilihan kolom, jadi header Excel tetap sama dengan form IT FORM SG031.
  Singkatan: Email, JAPAN Host, Model, S/N, Chassis, Vendor, O/S Name, O/S Arch.
- Padding vertikal `th` 10px -> 8px (horizontal tetap 12px supaya tepi kiri teks sejajar dengan sel).
- Bagian kolom sedikit digeser agar semua label muat satu baris (chassis 6%, os_arch 6%; email 9%,
  staff_name 7%).
Hasil: semua sel header **35px**, satu baris, tanpa pembungkusan (sebelumnya 57px).

**DIVERIFIKASI:** lebar tabel tetap 1650 = scrollWidth = clientWidth; 26 baris; header tetap lengket
saat kontainer di-scroll (`theadTopVsScrollport: 0` pada scrollTop 300).

### Tinggi header PC Ledger dibuat tetap 35px di semua lebar viewport (2026-10-10)

HIRO: *"tolong adjust height nya header table ini"* + path DOM
`#dashboard-panel-... > div.anim-fade-up...bg-elevated > div.pl-scroll > div > table > thead`.

**SEBABNYA TINGGINYA TIDAK TETAP.** Diukur dulu (instrumentasi sebelum menulis mekanisme):
`thead` = **35px di 1920** tetapi **53px di 1600 / 1440 / 1280** — label header membungkus jadi dua
baris begitu kolom persentase menyempit (2 x 18px line-height + 16px padding + 1px border = 53px).
Jadi tinggi header berubah mengikuti lebar jendela, dan di jendela yang tidak penuh (atau browser
dengan zoom di atas 100%) headernya memang tampak besar. Perbaikan 57 -> 35 di sesi sebelumnya hanya
terasa di 1920 saja.

**PERBAIKAN.** Header dipatok SELALU satu baris:
- `th` : `white-space: nowrap; overflow: hidden` (tidak lagi membungkus).
- Rule baru `.pl-th-label` memegang ellipsis-nya sendiri (`overflow: hidden; text-overflow: ellipsis`),
  dan label itu dibungkus `<span class="pl-th-label">`. Penting: label berada di dalam flex row bersama
  ikon sortir, jadi kalau ellipsis dipasang di `th`, yang terpotong adalah ikon sortirnya, bukan teks.
  `min-w-0` pada span pembungkus agar label boleh menyusut.
- `<span ... :title="c.label">` pada label header: nama penuh tetap muncul saat hover, dan tetap ada di
  popover pilihan kolom serta ekspor Excel (keduanya memakai `label`, bukan `short`).

**TERUKUR SESUDAH (instrumentasi, 4 lebar):** `thead` **35px** di 1920 / 1600 / 1440 / 1280, satu-satunya
tinggi sel yang terukur di tiap lebar; **nol label terpotong** di keempat lebar itu (ellipsis hanya jaring
pengaman untuk lebar yang lebih sempit lagi); ikon sortir tetap tampil ("NO ↑" terlihat di screenshot);
26 baris; di 1440/1280 tabel mencapai `min-width: 1200px` sehingga muncul scroll horizontal yang memang
disengaja, bukan kolom yang dipaksa sempit.

### PC Ledger: default kolom + rename Remark (2026-10-10)

HIRO: *"set default filter table column adalah no,staff name,email,gid,japanhost,model,SN,chasis,
location,remark2,remark3. setelah itu rename remark2 jadi Remark1, dan Remark3 jadi Remark2"*.

**1. DEFAULT KOLOM = 11 dari 15.** Tambah `DEFAULT_VISIBLE` (nomor, staff_name, email, gid,
japan_hostname, computer_model, computer_sn, chassis, lokasi, remark2, remark3) dan `visibleKeys`
diinisialisasi dari situ, bukan lagi semua kolom. Yang tetap tersembunyi: Date, Vendor (manufacturer),
O/S Name, O/S Arch - tinggal satu klik di picker kolom.

**PENTING - KUNCI STORAGE DINAJIKKAN:** pilihan kolom disimpan per-browser di localStorage
(`infra-cap.pcledger.columns`). Setiap browser yang pernah membuka halaman ini sudah punya pilihan
15 kolom tersimpan, yang akan MENIMPA default baru tanpa terlihat - HIRO akan melihat "tidak ada
perubahan". Karena itu kuncinya jadi `infra-cap.pcledger.columns.v2`; nilai lama tidak pernah dibaca lagi.

**2. RENAME Remark.** Label (yang tampil) berubah, KEY tetap `remark2`/`remark3` karena itu nama field
di database; mengubah key = rename field di EAV store, perubahan yang jauh lebih besar.
- `COLUMNS`: remark2 -> label **Remark1**, remark3 -> label **Remark2** (header tabel + ekspor Excel).
- Peta label form (`os_arch`/`lokasi`/`remark2`/`remark3`/`departemen`) di file yang sama ikut diubah,
  supaya form Add/Edit tidak menunjukkan nama lama.
- Label field di DB ikut diubah lewat `PUT /api/fields/{id}`: remark2 (id 66) 'Remark2' -> 'Remark1',
  remark3 (id 67) 'Remark3' -> 'Remark2', dan dibaca ulang untuk konfirmasi. Halaman designer
  (/entities) jadi tidak lagi menampilkan kata lama.
- `api/create-pc-ledger-entity.py` juga diedit agar seed ulang di masa depan memakai nama baru.
Catatan: entity id pc_ledger sekarang **10** (bukan 7 - 7 adalah cctv_log_book; id bergeser setelah
entity demo dihapus dan dibuat ulang).

**TERUKUR SESUDAH (1920x1080):** label tombol picker "Columns (11/15)"; header tabel =
NO, STAFF NAME, EMAIL, GID, JAPAN HOST, MODEL, S/N, **REMARK1**, **REMARK2**, LOCATION (+ACTIONS),
4 kolom lain runtuh ke 0px; tinggi header tetap 35px satu baris; lebar tabel tetap 1650 = scrollWidth =
clientWidth (kolom yang tersisa menyerap bagian kolom tersembunyi: NO 64px, STAFF 150px, dst - jumlah
tetap 1650 sehingga tidak ada celah); 26 baris utuh.

### Modal PC Ledger disamakan background-nya dengan modal lain (2026-10-10)

HIRO: *"style background modal new pc record samakan dengan yang lain, begitu juga modal delete"*.

**SEBABNYA.** Modal New PC record dan Delete record tidak punya lapisan background yang dipakai
modal CCTV Access dan Users. Di dua halaman itu: modal form memakai kelas modal + glow aksen di sudut
kanan atas (::after pada elemen content), dan modal delete memakai wash merah (div terpisah) + band
footer di permukaan elevated. Di PC Ledger keduanya polos: `:ui="{ content: 'max-w-4xl' }"` dan
`'max-w-md'` tanpa kelas/lapisan apa pun.

**YANG DIUBAH (resepnya disalin apa adanya dari users.vue, yang memang jadi referensi):**
1. Modal form: `content: 'max-w-4xl pl-record-modal'`; wrapper dalamnya diberi `relative z-10` supaya
   seluruh dialog berada DI ATAS glow (satu kelas, karena modal ini memakai slot #content dengan
   header/body/footer buatan sendiri - beda dengan CCTV/Users yang memakai slot header/body vendor).
2. Blok `<style>` NON-SCOPED baru di kaki file dengan `.pl-record-modal[data-slot='content']::after`:
   lingkaran `bg-primary` 250x250 di top -110px / right -90px, `blur(60px)`, opacity 0.14,
   `pointer-events: none`, `z-index: 0`; plus override mode terang `:root:not(.dark) ... { opacity: 0.09 }`.
   Non-scoped itu wajib: UModal meneleportasi konten ke <body>, jadi rule scoped (yang dikompilasi
   jadi .pl-record-modal[data-v-xxx]) tidak akan pernah cocok.
3. Modal delete: struktur disamakan dengan modal delete Users/CCTV - wrapper `overflow-hidden rounded-xl`,
   wash merah `<div aria-hidden class="... -right-16 -top-24 size-48 rounded-full bg-error/20 blur-3xl">`,
   konten di atas wash, kotak identitas jadi `bg-elevated/60 ring-1 ring-inset ring-default` (dulu
   `border border-default bg-elevated`), dan footer jadi band `bg-elevated/40 px-5 py-4` (dulu satu div
   tanpa latar).

**TERUKUR SESUDAH:** modal form - elemen berkelas `pl-record-modal` (896x656), ::after ada dengan
w=250px h=250px bg=rgb(0,220,130) filter=blur(60px) opacity=0.14 top=-110px right=-90px z=0
pointer-events=none, wrapper `relative z-10` ✓. Modal delete - wash ada (oklab(0.704 0.177 0.072/0.2),
blur(64px), 192x192, aria-hidden="true"), kotak identitas `bg-elevated/60`, band footer `bg-elevated/40`;
teks judul di atas wash (terlihat jelas di screenshot).

**SENGAJA TIDAK DIUBAH:** animasi buka/tutup. Modal CCTV dan Users memakai keyframes reveal/dismiss
yang dinamai per modal (`users-record-modal[data-state='open']` dst); modal PC Ledger tidak punya
animasi itu sebelumnya, dan HIRO meminta bagian BACKGROUND-nya saja. Kalau animasinya juga mau
disamakan, itu tambahan terpisah.

### Field Department dihapus dari page PC Ledger (2026-10-10)

HIRO: *"hapus kolom departement dari page pc ledger, form add juga. departement tidak dipakai di page
pc ledger"*.

**YANG DIHAPUS (dan kenapa daftarnya sepanjang ini).** `departemen` bukan kolom tabel - ia muncul di
empat tempat lain, dan semuanya dibersihkan sekaligus supaya tidak meninggalkan dead code:
1. `FORM_SECTIONS` bagian Identity : `['staff_name','email','gid','departemen']` -> tanpa departemen.
2. Peta `LABELS`: entri `departemen: 'Department'` dihapus (form tidak lagi merender field itu).
3. `computed departments` dihapus. Ia dulu dipertahankan HANYA untuk mengisi field Department di
   `blankForm()` setelah filter Department dihapus; sekarang tidak ada lagi yang memakainya.
4. `blankForm()` : baris `form.departemen = departments.value[0] ?? 'Capacitor'` dihapus.
5. Placeholder input `:placeholder="key === 'departemen' ? 'Capacitor' : ''"` dihapus - tidak ada lagi
   field yang bisa bernilai 'departemen'.
6. Komentar kepala file diperbarui (dulu menulis department "filters on screen" - sudah tidak benar).

**YANG SENGAJA TIDAK DIHAPUS.** Ekspor Excel masih membaca `departemen` (baris ~770): workbook
IT FORM SG031 punya satu sel "Department:" di atas tabel, dan ekspor mengisinya dari nilai record.
Field di database + nilai 'Capacitor' pada record lama karena itu DIPERTAHANKAN - menghapusnya akan
membuat sel Department di file ekspor kosong dan sheet tidak lagi sama dengan form aslinya. Kode
pembacanya diberi komentar eksplisit supaya tidak dikira dead code di kemudian hari.

**DIUJI DULU SEBELUM MENGHAPUS (risiko data hilang).** `payload()` mengirim nilai dari form saja, jadi
kalau field dihapus dari form, apakah edit akan MENGHAPUS departemen pada record lama? Diuji ke API:
PUT parsial pada record 184 dengan hanya `{"values":{"staff_name":...}}` -> `departemen` tetap
'Capacitor' dan seluruh field lain utuh. API-nya **merge**, bukan replace. Jadi aman.

**TERUKUR SESUDAH (1920x1080):** tabel 12 sel header (11 kolom + Actions) - NO, STAFF NAME, EMAIL, GID,
JAPAN HOST, MODEL, S/N, CHASSIS, LOCATION, REMARK1, REMARK2, ACTIONS; 26 baris; tidak ada teks
"Department" di mana pun di halaman; form "New PC record" tinggal **14 field** (dulu 15) dan tidak
mengandung Department; filter chassis ("All chassis") tetap ada; halaman tetap render tanpa error.

**KESALAHAN SAYA SENDIRI DI TENGAH JALAN (dan sudah diperbaiki sebelum verifikasi):** satu patch
penghapusan `computed departments` salah menyerap baris berikutnya sehingga `const chassisTypes`
berubah nama menjadi `locations` - artinya ada dua `const locations` dan `chassisTypes` hilang
(error kompilasi, filter chassis rusak). Langsung diperbaiki; grep membuktikan `chassisTypes` sekarang
dideklarasikan sekali dan masih dipakai oleh `:items` filter chassis.

### Perbaikan: kolom Staff Name bergeser ke kiri saat kolom di-tick (2026-10-10)

HIRO: *"ada bug lagi, setiap kali filter kolom di tick, kolom staff name bergeser ke kiri. perbaiki"*.

**AKAR MASALAH (diukur per-frame, bukan ditebak).** Kolom Staff Name adalah kolom pinned kedua, jadi
posisinya = lebar kolom No yang **DIUKUR** (`pinOffset`), bukan nilai tetap. Karena kolom memakai
persentase, lebar kolom No ikut berubah setiap kali set kolom berubah: dari rekaman, kolom No
**64px -> 61px pada frame 7** saat Date di-tick. Tapi `measurePinOffset()` baru dipanggil di akhir
animasi (timeout `COL_ANIM_MS + 100` = frame 33), jadi selama ~430ms `left` kolom Staff Name masih 64px
sementara lebar kolom No sudah 61px - sel pinned **tertahan** di posisi lama oleh sticky, lalu
**melompat ke kiri 297 -> 294 dalam satu frame** begitu animasi selesai. Itulah pergeseran yang terlihat.
Besar lompatannya mengikuti seberapa banyak set kolom berubah (makin banyak kolom di-tick, makin besar).

**PERBAIKAN.** `measurePinOffset()` dipanggil di dalam watcher `visibleKeys`, tepat setelah layout
berubah dan SEBELUM snapshot `after` diambil (plus satu `await nextTick()` lagi karena binding `:style`
baru masuk DOM pada tick berikutnya). Dengan begitu offset pin sudah benar saat layout berubah, dan
kolom pinned ikut menjadi "mover" biasa di FLIP sehingga meluncur bersama kolom lain, bukan tertinggal
lalu mengoreksi diri di akhir.

**TERUKUR SESUDAH (trello per-frame, 1920x1080):**
- Tick ON (12 -> 13 kolom): `staffThCss` 64px -> **61px pada frame 8** (dulu frame 33); posisi sel
  header & body meluncur 297 -> 296 -> 295 -> 294 (frame 12-16) bersamaan; jarak terhadap tepi kanan
  kolom No (`gap`) 3.2px -> 0 tepat di frame 29; transform tersisa 0.
- Tick OFF (13 -> 12 kolom): `staffThCss` 61px -> **64px pada frame 7**; `transform: translateX(-3.17px)`
  terpasang frame 7 lalu dilepas frame 8; posisi 294 -> 295 -> 296 -> 297 -> 298 (overshoot) -> 297;
  gap kembali 0 di frame 14.
- Keadaan akhir kedua arah: `noW` 61px = `staffThLeft` = `staffTdLeft` = "61px", gapTh = gapTd = **0**,
  `leftoverTransforms` = 0, header dan body sejajar, picker membaca "Columns (12/15)".

### Sel Department dihapus dari ekspor Excel PC Ledger (2026-10-10)

HIRO: *"bro saya tidak butuh sel departement pada saat export excel, hapus saja code yang mengandung
departement"*.

**YANG DIHAPUS.** Blok penulis sel di ekspor: label `Department:` di (9,3) dan nilainya di (9,4),
termasuk pembacaan `departemen` dari record (`deptValues`, `deptCell`). Setelah ini **tidak ada satu pun
kode di halaman ini yang membaca field tersebut** - ia tadinya satu-satunya pembaca yang tersisa.

**ROW 9 TETAP ADA, hanya kosong.** Alamat baris di sheet ini absolut (notes di baris 3-6, header baris 10,
data dari baris 11), jadi menghapus barisnya akan memaksa penomoran ulang seluruh ekspor. Barisnya
dibiarkan sebagai spacer, dan komentarnya diperbarui supaya tidak lagi menyebut sel itu berisi apa pun.

**DUA KOMENTAR USANG DIPERBAIKI** (keduanya menyebut isi baris 9 yang sudah tidak ditulis lagi):
peta tata letak sheet di atas fungsi ekspor, dan komentar kepala file.

**DIUJI END-TO-END, bukan sekadar dibaca.** Browser diberi `Browser.setDownloadBehavior` ke folder
scratch, tombol Excel diklik, lalu file yang benar-benar terunduh diperiksa:
`PC_Ledger_2026-10-09.xlsx` (9.993 bytes, arsip xlsx valid, 143 string) - **sel C9 dan D9 KOSONG**,
baris yang ada: 1, 3, 4, 5, 6, 10, 11, ... 32 (baris 2, 7, 8, 9 memang kosong sesuai tata letak asli).

**SATU TEMUAN YANG PERLU KEPUTUSAN.** Masih ada satu string di workbook yang mengandung kata
"Department": judul form `IT FORM SG031 Department PC Ledger Form v7` (baris 1 sheet, dan teks yang sama
juga jadi subtitle di halaman). Itu **nama formnya**, bukan selnya - tidak saya ubah karena judul itu
milik form aslinya. Kalau mau diganti juga, bilang saja.

**CATATAN FIELD DI DATABASE.** Field `departemen` + nilai 'Capacitor' pada 26 record masih ada di entity
(deleting data bukan sesuatu yang pantas dilakukan diam-diam oleh perubahan UI). Sekarang tidak ada kode
yang memakainya. Menghapus field-nya adalah langkah terpisah yang butuh persetujuan eksplisit.

### Scrollbar horizontal yang berkedip saat kolom di-untick (2026-10-10)

HIRO: *"setiap kali filter kolom di untick, ada scrollbar muncul sebentar dibagian bawah tabel, saya
tidak mau itu terjadi"*.

**AKAR MASALAH (diukur per-frame).** Sel yang sedang memakai `transform` FLIP tetap dihitung sebagai
*scrollable overflow* milik scroll container - aturan yang sama yang dulu membuat scrollbar vertikal
berkedip saat filter chassis, kali ini di sumbu lain. Rekaman pada satu untick:

| frame | scrollWidth | clientHeight | scrollbar horizontal |
|---|---|---|---|
| 0 | 1650 | 756 | tidak |
| 8 (405 sel ber-transform) | **1657** | **744** | **muncul (track 12px)** |
| 17 | 1650 | 756 | tidak |

Jadi overflow transien 7px memunculkan scrollbar 12px selama ~9 frame, dan scrollbar itu memakan 12px
tinggi area tabel (clientHeight 756 -> 744) - dua gejala sekaligus.

**PERBAIKAN.** Selama animasi, scroll container diberi `overflow-x: hidden` supaya overflow transien
tidak bisa memunculkan scrollbar, lalu dikembalikan ke `auto` pada cleanup (timeout yang sama dengan
pelepasan transform), memakai `.pl-scroll` yang ditemukan dari `tableWrapEl.closest()`.
Container **dibiarkan apa adanya kalau scrollbar-nya memang sedang tampil** (layar sempit): menyembunyikan
lalu memunculkan kembali bar itu akan menyentak konten setinggi barnya sendiri - bug yang sama di sumbu
yang tidak diminta. Di lebar normal tidak ada bar horizontal sejak awal, jadi peralihannya tidak terlihat
dan tata letak akhirnya tidak berubah sama sekali.

**TERUKUR SESUDAH (rekaman per-frame, 1920x1080):** `overflow-x` auto -> **hidden** (frame 9) -> auto
(frame 36); **tinggi track scrollbar tetap 0 sepanjang 70 frame**; **`clientHeight` tetap 756** (tidak ada
sentakan); `scrollWidth` sempat 1651 pada frame 20 tapi karena overflow-x hidden tidak ada bar yang
muncul, dan setelah dikembalikan tetap 1650; header sticky tetap bekerja
(`theadTopVsScrollport: 0` saat scrollTop 300).

### Menu Device Ledger + halaman Factory PC (2026-10-10)

HIRO: *"sekarang ubah struktur menu sidebar, saya mau seperti ini: Device Ledger |- PC Ledger -> link url
tetap /pcledger |- Factory PC -> link url /factorypc. Pada halaman factory PC design/style/animasi
identik dengan halaman /pcledger, namun kolom tabel nya No, PIC, Email, Chasis, Model, SN, OS, Status,
Remarks, Actions"*.

**ENTITY BARU.** `factory_pc` (id 11) dibuat lewat API dengan 9 field: nomor (No, required+unique),
pic, email, chassis, model, sn, os, status, remarks. 0 record.

**HALAMAN BARU.** `web/app/pages/logbook/factorypc.vue` adalah SALINAN `pcledger.vue` yang diadaptasi -
bukan implementasi kedua - supaya design/style/animasi identik secara konstruksi: chrome tabel, hide
kolom + FLIP-nya, pasangan kolom pinned dengan offset terukur, tinggi header tetap 35px, penanganan
scrollbar, modal record dengan glow aksen, modal delete dengan wash merah. Yang diadaptasi: ENTITY_SLUG,
COLUMNS (9 kolom: No 4%, PIC 12%, Email 16%, Chassis 10%, Model 12%, SN 12%, OS 10%, Status 8%,
Remarks 11% = 95% + Actions 5%), DEFAULT_VISIBLE (9 kolom), FORM_SECTIONS (Ownership / Hardware /
Status and notes), LABELS, filter kedua (Location -> Status, karena entity baru tidak punya `lokasi`),
judul halaman, dan identitas baris di modal delete (PIC/Chassis).
**Excel export SENGAJA DIHAPUS** dari halaman ini (tombol + fungsinya) - tidak ada workbook yang harus
direproduksi, dan export itu khas IT FORM SG031 (judul, 4 baris catatan, lebar kolom). Kalau nanti mau
export untuk Factory PC, itu pekerjaan terpisah.

**BUG YANG SAYA TEMUKAN SENDIRI:** kunci localStorage pilihan kolom masih milik PC Ledger
(`infra-cap.pcledger.columns.v2`). Karena dua halaman ini punya daftar kolom berbeda, kunci bersama akan
membuat tiap halaman membuang pilihan halaman lain saat dimuat dan diam-diam kembali ke default. Sudah
diganti jadi `infra-cap.factorypc.columns`.

**MENU.** Grup "Device Ledger" (trigger, defaultOpen, ikon hard-drive) berisi PC Ledger (/logbook/pcledger)
dan Factory PC (/logbook/factorypc); entri flat untuk command palette juga ditambah.
CATATAN URL: HIRO menulis "/pcledger" dan "/factorypc"; URL PC Ledger yang berjalan adalah
`/logbook/pcledger` dan dia minta yang itu "tetap", jadi Factory PC diletakkan bersebelahan di
`/logbook/factorypc`. Kalau yang dimaksud adalah URL root `/pcledger` + `/factorypc`, itu memindahkan
kedua route dan perlu satu langkah terpisah.

**BELUM SELESAI DI TURN INI (jujur):**
1. `api/Services/LogbookNumberService.cs` sudah ditambah `FACTORY_PC_SLUG = "factory_pc"` dan dimasukkan
   ke set slug bernomor, TAPI API yang berjalan belum direstart. Kill proses `dotnet.exe` tadi BUTUH
   PERSETUJUAN dan promptnya tidak dijawab, jadi API masih memakai kode lama: membuat record Factory PC
   dari UI akan gagal validasi (field `nomor` required) sampai API direstart.
2. Verifikasi visual halaman Factory PC belum selesai karena daemon browser harness wedged
   (PermissionError pada bu-default.port); yang sudah terbukti: file bersih (0 referensi pc_ledger/
   staff_name/gid/Department/exportExcel) dan entity factory_pc ada di API dengan 9 field.

### Perbaikan: `</script>` hilang di factorypc.vue (2026-10-10)

Skrip adaptasi yang membuang blok Excel export ikut memakan tag `</script>` (rentangnya berakhir tepat
sebelum `<template>`, dan `</script>` ada di antaranya). Akibatnya Vite menolak file itu:
`[plugin:vite:vue] Element is missing end tag` dan halaman /logbook/factorypc menampilkan 500
"Failed to fetch dynamically imported module".

Terdeteksi DARI VERIFIKASI BROWSER, bukan dari pembacaan kode - pelajaran: menghapus blok dengan regex
"dari penanda X sampai sebelum Y" harus memeriksa pasangan tag yang berakhir di antaranya. Diperbaiki
dengan menyisipkan `</script>` sebelum `<template>`; `curl /logbook/factorypc` kembali 200.

### Factory PC: 10 record dummy, deskripsi, URL root, restart API (2026-10-10)

**RESTART API (HIRO: "eksekusi resart API") - dan pelajaran soal prosesnya.** Ternyata SERVER yang
memegang port 5099 bukan `dotnet.exe` melainkan **`Api.exe`** (PID 2776, anak dari run-host `dotnet.exe`),
jadi `taskkill /F /IM dotnet.exe /T` tidak menyentuhnya sama sekali - itu sebabnya percobaan pertama
"berhasil" tapi API masih memakai kode lama dan validasi `nomor` masih menolak. Selain itu bentuk
`taskkill //F //IM ...` DITOLAK MSYS sebagai "Invalid argument/option - '//F'", dan `cmd //c "..."` yang
dipakai lewat pipe hanya memunculkan banner cmd tanpa menjalankan perintahnya. Bentuk yang bekerja di
bash: `taskkill /F /PID <pid> /T` (slash tunggal). Setelah PID 2776 dimatikan, port bebas, API dijalankan
ulang dengan kode baru.

**10 RECORD DUMMY FACTORY PC - berhasil, 10/10.** `nomor` terisi otomatis oleh LogbookNumberService
(terlihat '10','9','8','7' pada urutan terbaru), yang sekaligus MEMBUKTIKAN restart + `FACTORY_PC_SLUG`
bekerja. PIC: Ahmad Fauzi, Budi Santoso, Citra Lestari, Dedi Kurniawan, Eka Wulandari, Fajar Nugroho,
Gita Permata, Hendra Wijaya, Indah Sari, Joko Prasetyo. Chassis Desktop/Notebook/Tablet, status
In Use/Standby/Repair/Retired, masing-masing dengan Remarks realistis. Total di API: 10.

**URL PINDAH KE ROOT.** `web/app/pages/logbook/pcledger.vue` -> `web/app/pages/pcledger.vue` dan
`.../logbook/factorypc.vue` -> `web/app/pages/factorypc.vue` (git mv), link sidebar + command palette
diubah ke `/pcledger` dan `/factorypc` (2+2 kemunculan). grep memastikan tidak ada sisa referensi
`/logbook/pcledger` atau `/logbook/factorypc` di web/. `/logbook/` sekarang hanya berisi cctvacc + handover.
`curl /factorypc` = 200.

**DESKRIPSI HALAMAN (rekomendasi HIRO).** Dipilih: **"Standalone PCs - not connected to the corporate
network or domain."** Alasannya: kalimat itu menyebutkan apa yang MEMBEDAKAN halaman ini dari PC Ledger
(yang domain-joined), bukan mengulang isi kolom. Alternatif yang saya pertimbangkan dan tidak dipakai:
a) "PCs outside the corporate domain - recorded separately for IT asset visibility." (lebih panjang,
   menekankan tujuan pencatatan) b) "Non-domain factory computers." (paling ringkas, tapi tidak
   menjelaskan kenapa dicatat terpisah). Deskripsi lama (warisan PC Ledger: "List of PC, Laptop, Tablet
   &middot; CAPACITOR Only") sudah diganti, jumlah record di belakangnya tetap ditampilkan.

### Halaman Data Import dengan tab (2026-10-10)

HIRO: *"buat halaman untuk data import, admin bisa import data file excel untuk halaman pc ledger.
posisi halaman ada diatas menu log audit. pada halaman tersebut saya mau ada navigation tab seperti di
web https://dashboard-template.nuxt.dev/settings (#dashboard-panel-settings > div.shrink-0...
min-h-[49px] > nav). Tab pertama Import PC Ledger, kedua GID List. pastikan style dan transisi sama
seperti page lain"*.

**HALAMAN BARU `/data-import`** (`web/app/pages/data-import.vue`). Tab bar-nya memakai komponen vendor
yang PERSIS dipakai template yang dia tunjuk - pola yang sama juga sudah dipakai halaman register di app
ini: `UDashboardPanel` + `UDashboardNavbar title="Data Import"` lalu `UDashboardToolbar` yang memuat
`UNavigationMenu` horizontal dengan prop `highlight`. Jadi tinggi bar (min-h 49px), border bawah, padding
dan indikator aktifnya adalah milik vendor, bukan tiruan. Tab diletakkan di QUERY STRING
(`/data-import?tab=import` / `?tab=gid`) dengan `exact: true` supaya menu bisa menandai satu tab aktif
tanpa child route. Transisi panel memakai `anim-fade-up` - kelas animasi standar app ini (main.css),
lengkap dengan guard prefers-reduced-motion yang sama seperti halaman lain.

**TAB 1 - Import PC Ledger.** File dibaca DULU di browser dengan ExcelJS, tidak ada yang ditulis sebelum
tombol Import ditekan:
- Baris header tidak di-hardcode. Skor tiap baris 1-15 berdasarkan berapa banyak label kolom yang
  dikenali; baris dengan skor terbanyak jadi header (pada export asli terdeteksi **Row 10**).
- Pemetaan label -> field `pc_ledger` (14 kolom; `No` sengaja TIDAK dipetakan karena API yang memberi
  nomor - field `nomor` required+unique, jadi mengirim nomor sendiri bisa bentrok).
- Ringkasan: nama sheet, baris header, jumlah kolom dikenali, jumlah baris siap import, baris kosong
  yang dilewati; plus badge kolom, preview 5 baris, lalu tombol "Import N record(s)" + ringkasan hasil
  (berhasil/gagal + pesan error pertama).

**TAB 2 - GID List.** Diturunkan dari record PC Ledger itu sendiri (tanpa entity baru): GID, pemiliknya,
dan jumlah PC per GID, dengan jumlah total di footer.

**MENU.** `Data Import` (ikon file-up) di grup yang sama, **DI ATAS Log Audit**, sesuai permintaan;
command palette ikut ditambah.

**TERVERIFIKASI DI BROWSER (1920x1080):** sidebar = Dashboard | Device Ledger (PC Ledger, Factory PC) |
Log Book (CCTV Access, Handover) | **Data Import** | Log Audit | User Management, dan menunya menyala
saat halaman dibuka. Tab bar menampilkan "Import PC Ledger" | "GID List"; klik GID List memindahkan URL
ke `?tab=gid`, mengganti isi panel, dan underline hijau pindah ke tab itu. GID List memuat data nyata:
8 GID, 26 PC tercakup (`.\capuser` 5, 7008269 Sepriadi 1, 7008318 Edy Purnomo 1, 7008386 Roestan 1,
7008512 Ratna Dewi 1, 29384_BALFI 4, 29384_DTS05 5, E0B5536/7 8). Tab Import diuji dengan file xlsx
nyata (hasil export halaman PC Ledger): "Sheet Ledger | Header row found Row 10 | Columns recognised 14
| Rows to import 26" + preview 5 baris + toast "File read - 26 row(s) ready to import".

**BELUM DIUJI, disebutkan terus terang:** langkah TULIS (menekan "Import 26 record(s)") sengaja tidak
saya jalankan supaya tidak menumpuk 26 baris duplikat di register dev. Panggilan per barisnya adalah
`apiCreateRecord` yang sama dengan tombol Add Record di halaman register (sudah terbukti jalan), tapi
klaim bahwa seluruh alur import 26 baris lolos belum saya buktikan.

### Data Import: header, import PC Ledger (layout tetap), import GID list (2026-10-10)

HIRO minta tiga hal di halaman Data Import, plus menjelaskan tujuan tab GID List.

**1. HEADER DISAMAKAN (ada tombol collapse).** Sebelumnya halaman ini memakai `UDashboardNavbar`
langsung; halaman lain memakai komponen lokal `PageHeader`, yang di komentarnya sendiri disebut
"carries the sidebar collapse control in the navbar's #leading slot, on every page". Sekarang halaman
ini memakai `PageHeader` juga - jadi tombol collapse, gaya, dan animasinya sama secara konstruksi.
Terverifikasi: tombol collapse terdeteksi di header (1), termasuk saat sidebar sedang runtuh.

**2. IMPORT PC LEDGER = LAYOUT TETAP.** Aturan deteksi header otomatis DIBUANG, diganti layout tetap
sesuai instruksi: data dibaca dari **row 11**, kolom **B..P (15 kolom)** sesuai urutan register
(No, Staff Name, Email Address, GID, JAPAN Hostname, Computer Model, Computer S/N, Date, Computer
Chassis, Computer Manufacturer, Computer O/S Name, Computer O/S Architecture, Location, Remark1,
Remark2). Kolom B (No) DIBACA tapi tidak dikirim: API yang memberi nomor (`nomor` required+unique).
- **Masalah nyata yang ketahuan dari uji:** percobaan pertama hanya 23 dari 26 baris masuk. Sebabnya
  kolom Date di file referensi bukan selalu tanggal - sebagian sel berisi angka serial Excel, dan
  beberapa berisi teks yang bukan tanggal sama sekali (di file referensi ada sel berisi "20"). API
  menolak field Date yang tidak bisa diparse, sehingga seluruh baris gagal. Ditambahkan
  `normaliseDate()`: Date asli, serial Excel 1900, dan string ISO semuanya diterima; yang benar-benar
  tidak bisa dibaca DIBUANG dan jumlahnya dilaporkan di ringkasan ("Unreadable dates dropped: 3"),
  bukan menggagalkan barisnya secara senyap.
- **UJI GANTI-ISI (HIRO mengizinkan hapus data lama):** 26 record lama dihapus lewat API, lalu file
  `D:\WORK\PANASONIC\Web\INFRA-CAP
eff\PC_Ledger.xlsx` diimpor lewat halaman: ringkasan
  "Row 11, columns B-P | 26 of 26 row(s) | 3 unreadable dates dropped", hasil **"26 imported, 0 failed"**,
  API `pc_ledger` total 26, nomor otomatis 1..26. Data verbatim (mis. "Surface GO  4" dengan dua spasi,
  email "#NA", gid "E0B5536/7") tetap apa adanya.

**3. IMPORT GID LIST.** File `gid_list.xlsx` (header di baris 1) hanya dibaca kolom **A, C, E, H** =
Global ID, Alphabet Name, E-mail Address, Employee No. Hasil uji: **32 added, 0 failed**
(32 baris, semua punya Global ID). GID yang sudah ada DILEWATI, jadi mengimpor ekspor baru hanya
menambah yang belum ada. Datanya disimpan di entity baru **`gid_list`** (id 12, 4 field: gid
required+unique, name, email, employee_no) - bukan di cache browser - karena ini akan jadi sumber
saran di form PC Ledger, dan supaya semua admin melihat daftar yang sama. Tab ini juga menampilkan
daftar tersimpan (Global ID / Name / E-mail / Employee No) dengan pencarian dan tombol Refresh.

### Smart suggestion + smart fill di form PC Ledger (2026-10-10)

HIRO: *"data [gid list] ini sebagai sumber data pada form add new pc record pada halaman /pcledger.
saya mau fungsi smart suggestion / smart fill pada saat user ngetik di text box staff name, email
address, gid. design fungsi yang saya mau bagus sebaik mungkin"*.

**KOMPONEN BARU `SmartFillField.vue`** dipakai untuk tiga field itu (Staff Name, Email Address, GID).
Tiga keputusan desain yang membuatnya terasa benar:

1. **Dropdown di-TELEPORT ke <body> dan berposisi `fixed`.** Form ini hidup di dalam body dialog yang
   `overflow-y-auto`; dropdown absolute di dalamnya akan TERPOTONG di tepi body - saran hilang justru
   saat field-nya ada di bagian bawah form. Teleport keluar dari kliping itu, `fixed` + rect input
   menjaga posisinya menempel di field. Konsekuensinya daftar ditutup saat scroll, karena input bisa
   bergeser di bawah panel fixed.
2. **Pencocokan DIRANKING, bukan sekadar difilter.** Prefix pada field yang sedang diketik > prefix pada
   tiga kolom lain > substring. Terukur: mengetik "li" di Staff Name menaruh **LI LI OH** di paling atas,
   lalu KHENG HUA **LIM**, KHWAN HOON LIEW - bukan urutan acak.
3. **CROSS-FIELD BOOST.** Kalau form sudah berisi nama/email/GID yang cocok dengan kandidat, kandidat itu
   dinaikkan. Jadi mengetik email setelah memilih nama akan menyarankan orang yang sama.
4. **PICKING FILLS, TYPING NEVER DOES.** Tidak ada yang ditulis ke field lain saat mengetik; hanya saat
   memilih. Setelah memilih, field menampilkan jejak kecil "Filled from GID list (70D8456)" yang hilang
   begitu diketik ulang - jadi jelas nilai itu datang dari mana tanpa perlu toast yang berisik.
   Keyboard: panah atas/bawah, Enter memilih, Esc menutup, Tab menerima. Kandidat di-dedupe per GID,
   maksimal 8 baris, teks yang cocok di-highlight.

**BUG YANG KETAHUAN DARI VERIFIKASI BROWSER (bukan dari baca kode):** dropdown tidak pernah muncul saat
mengetik. Sebabnya `show()` dipanggil sinkron tepat setelah `emit('update:modelValue')`, sementara
`matches` dihitung dari PROP milik parent yang baru kembali satu tick kemudian - jadi saat show()
berjalan daftarnya masih kosong dan fungsi itu keluar lebih awal. Diperbaiki dengan `nextTick(show)`
plus watcher nilai agar daftar ikut segar saat field lain mengisi field ini.

**TERVERIFIKASI END-TO-END (1920x1080):** membuka Add Record, mengetik "li" di Staff Name ->
dropdown muncul (fixed, z=60, header "GID list - picking fills name, email and GID"), urutan kandidat
LI LI OH lalu KHENG HUA LIM... -> Enter -> **Staff Name = LI LI OH, Email = lili.oh@test.com,
GID = 70D8456** ketiganya terisi dari satu pilihan + hint "Filled from GID list (70D8456)" -> tombol
Add record ditekan -> API mencatat record baru nomor 27 dengan ketiga nilai itu -> baris uji DIHAPUS
lagi, total kembali 26.

### Revisi form PC Ledger + tab Data Import (2026-10-10)

**1. GARIS AKSEN TAB TIDAK MENGIKUTI TAB AKTIF — diperbaiki.** Diukur dulu: SEBELUM perbaikan, KEDUA
item menu berwarna primary baik sebelum maupun sesudah berpindah tab, sebab vendor menandai item dengan
mencocokkan `to` ke route dan hanya membandingkan PATH, sementara kedua tab berbagi path dan hanya beda
query. Perbaikan: `active` diset eksplisit dari query. Terukur sesudah: "Import PC Ledger=AKTIF | GID
List=nonaktif", lalu setelah diklik menjadi "Import PC Ledger=nonaktif | GID List=AKTIF" + URL ?tab=gid.

**2. SARAN TIDAK BISA DIKLIK — akarnya `pointer-events: none`.** Portal dialog Reka membungkus isi portal
dengan elemen ber-pointer-events:none dan hanya mengaktifkannya pada elemen content, sehingga node yang
di-teleport ke <body> mewarisi none. Panel saran tergambar benar dan keyboard jalan (Enter dikirim ke input
yang ada DI DALAM dialog) tapi semua klik mouse ditelan diam-diam. Bukti: `elementFromPoint` di atas baris
saran mengembalikan INPUT di belakangnya (hit-testing melewati elemen ber-pointer-events:none). Perbaikan:
`pointerEvents: 'auto'` pada panel; sesudahnya elemen di titik itu adalah elemen DI DALAM list.

**3. DROPDOWN TIDAK BISA DI-SCROLL — diperbaiki.** Listener scroll memakai fase capture sehingga scroll
DI DALAM list dianggap scroll halaman dan menutup dropdown sebelum bisa digulir. Sekarang event yang
targetnya di dalam list diabaikan, plus `overscroll-contain`. Terukur: 8 baris, panel 288px vs scrollHeight
432px, setelah wheel `scrollTop=146` dan panel TETAP terbuka.

**4. DEFAULTS record baru:** tanggal = HARI INI (waktu lokal — picker mem-parse lokal, `new Date('yyyy-mm-dd')`
UTC dan bisa meleset sehari di WIB), O/S Name = "Microsoft Windows 11 Pro", O/S Arch = "64-bit"; semua tetap
bisa diubah. Terlihat di layar: Date "10 Oct 2026" + kedua field O/S terisi.

**5. DATE PICKER mengikuti logbook.** `<input type="date">` diganti komponen `DatePicker` milik app ini
(yang dipakai logbook), jadi kalender, warna aksen, dan mode gelap/terang sama. Terukur: `input[type=date]`
di dalam modal = 0.

**6. CHASSIS dropdown Desktop / Laptop / Tablet.** Nilai lama yang bukan salah satu dari ketiganya tetap
dimasukkan ke daftar, supaya baris lama berisi "Notebook" tidak jadi kosong. Terukur: kontrol "Pick a
chassis" ada di form.

**7. SARAN MODEL** dari model yang sudah pernah diinput (record register itu sendiri, paling sering dipakai
dulu, dengan keterangan "used N times").

**REFACTOR:** `SmartFillField.vue` diganti `SuggestInput.vue` yang generik, lalu SmartFillField DIHAPUS
(tidak dipakai lagi).

**BELUM TERVERIFIKASI DI BROWSER (disebut terus terang):** (a) rantai klik-mouse -> mengisi field sesudah
perbaikan pointer-events — penyebabnya sudah terbukti hilang di level hit-testing, tapi saya belum sempat
melihat sendiri satu klik mengisi field (probe terakhir menutup dialog sebelum nilai terbaca); Enter sudah
terbukti mengisi. (b) daftar opsi dropdown chassis belum dibuka. (c) saran model belum dipicu.

**KONDISI DATA:** saat verifikasi, register PC Ledger sempat terbaca 53 baris (impor 26 terduplikasi +
sisa baris uji). Dibersihkan kembali ke 26 baris (nomor 1..26) lewat API.

### Tiga perbaikan lanjutan (2026-10-10, setelah laporan HIRO)

**1. FLICKER SAAT KLIK TAB di halaman Data Import — diperbaiki.** Instrumentasi `document.getAnimations()`
per frame saat tab diklik menemukan `infra-fade-up` berjalan di `DIV.anim-fade-up.mx-auto`: kedua panel tab
membawa kelas animasi masuk, dan karena keduanya ditukar oleh `v-if`, tiap ganti tab me-mount panel baru
dan MEMUTAR ULANG animasi 340ms (fade + scale) di seluruh area halaman — itu yang terlihat sebagai
"membesar-mengecil". Elemen lain (spinner brand, hover menu) memang animasi tetap, bukan penyebabnya.
Perbaikan: animasi hanya untuk paint pertama (`entrance` ref, dilepas setelah 420ms); ganti tab bukan
animasi masuk. Terukur sesudah: `infra-fade-up` TIDAK ada lagi (`[]`) setelah tab diklik.

**2. KLIK SARAN MENUTUP MODAL — diperbaiki.** Sebelumnya panel saran di-teleport ke `<body>`, sehingga bagi
Reka node itu ORANG LUAR dialog; klik di atasnya dibaca sebagai klik di luar dialog dan modal ditutup.
Terukur: klik benar-benar mengenai list (`elementFromPoint` => node di dalam list) tetapi dialog tetap
tertutup. Perbaikan: panel di-teleport ke elemen `[role=dialog]` milik input (di dalam dismissable layer),
plus posisi dihitung dua tahap: panel diletakkan di 0,0, dibaca posisi nyatanya, lalu di-offset selisihnya
(persis baik dialog punya transform/tidak), dan bila ruang di bawah tidak cukup panel dibalik ke atas field
atau tingginya dibatasi. Terukur sesudah: `panel di dalam dialog: true`, klik baris saran mengisi Staff
Name/Email/GID (KHENG HUA LIM / khlim@test.com / 70D8447, trace "Filled from GID list (70D8447)") dan
dialog TETAP terbuka.

**3. Z-INDEX IKON ↵ vs header.** Header panel kini `sticky top-0 z-10` dengan latar `bg-elevated`, jadi
penanda ↵ pada baris tidak pernah tampil di atas header saat list digulir. Terukur: header z-index = 10.

### Flickering teks sidebar + header (2026-10-10, lanjutan)

**INSTRUMENTASI (3 metode, sesuai kronologi HIRO: refresh lalu klik tab GID List).**
(1) `document.getAnimations()` per frame, (2) `animationstart`/`animationend` di document, (3) MutationObserver
pada atribut `data-collapsed` sidebar dan pada `header h1`. Hasil: saat tab DIKLIK tidak ada apa pun yang
berubah pada sidebar maupun judul header (tidak ada animasi, tidak ada mutasi atribut, geometri konstan:
sidebar 208px, judul 114x28). Jadi klik tab di lingkungan ini bersih.

**TAPI penyebabnya ketemu di jalur LOAD, dan itu struktural.** Animasi spring sidebar dipicu LANGSUNG oleh
atribut vendor `data-collapsed` di CSS (`#dashboard-sidebar-app-v2[data-collapsed='false']`). Selector itu
juga cocok pada render PERTAMA, jadi setiap load memutar ulang translate 360ms di SELURUH batang sidebar —
semua teks menu bergerak serentak, persis keluhan "flickering teks pada seluruh menu sidebar". Hal yang
sama terjadi pada tombol collapse di header: kelas animasinya sudah ada sejak render pertama sehingga
tombol bounce (scale 0.88 -> 1.06 -> 1) di SETIAP load. Di mode dev keduanya bahkan baru jalan ~3.5 detik
setelah dokumen dimuat (terukur: animationstart pada t=3471ms), sehingga tampak seperti dipicu oleh klik
tab yang kebetulan dilakukan saat itu.

**PERBAIKAN.**
- Sidebar: animasi TIDAK lagi di-key ke atribut vendor. Layout menonton `data-collapsed` lewat
  MutationObserver (di `document.body`, `subtree: true`, agar tetap hidup setelah re-mount - versi lama
  pernah menonton elemennya sendiri lalu diam-diam mengawasi node yang sudah terlepas) dan menulis
  `data-spring-dir="close"|"open"` HANYA ketika nilainya benar-benar berubah. CSS-nya sekarang
  `[data-spring-dir=...]`, jadi CSS tidak bisa lagi memulai animasi sendiri: load bersih, dan penulisan
  atribut yang berulang/nir-perubahan juga tidak memicu apa-apa. Karena flip selalu bergantian
  close/open, nama animasinya berubah dan spring tetap restart saat dipakai.
- Tombol collapse di header: `armed` hanya di-set setelah flip PERTAMA yang nyata; nilai pertama yang
  terlihat (kondisi mount) hanya dicatat. Bounce jadi milik aksi collapse/expand saja.

**VERIFIKASI.** Saat load: `infra-sidebar-*` dan `infra-collapse-*` TIDAK ada, `data-spring-dir` = null.
Saat tombol collapse diklik: `infra-collapse-open` pada tombol DAN `infra-sidebar-open` pada sidebar
berjalan (`data-spring-dir` = open), jadi fitur aslinya tidak hilang.

**CATATAN JUSTRU:** saat load animasi `infra-fade-up` pada konten tercatat DUA kali (bukan bagian dari
sidebar/header). Belum saya ubah karena keluhan menyangkut sidebar dan header.

**BELUM BISA DIUJI DI SINI:** bila flicker itu ternyata berasal dari geometri scrollbar (bar yang
muncul/hilang mencuri ~15px lebar sehingga konten bergeser), lingkungan headless di mesin ini memakai
scrollbar OVERLAY sehingga lebar tidak pernah tersita - kelas bug ini tidak bisa direproduksi lokal.

### Teks chrome "bergetar" setiap refresh — akarnya FONT SWAP (2026-10-10)

**Kronologi yang benar (dari HIRO):** bukan klik tab, tetapi SETIAP REFRESH, dan terjadi di SEMUA halaman.

**BUKTI PENGUKURAN.** Perekam dipasang lewat `Page.addScriptToEvaluateOnNewDocument` sehingga ikut selamat
melewati refresh dan mulai dari awal dokumen, lalu merekam rect sidebar, label sidebar, judul header, dan
panel setiap frame. Hasil sebelum perbaikan: pada t=3668ms **lebar judul berubah 115.19px -> 113.70px
sementara left/top-nya TIDAK berubah** (270 / 17.5). Perubahan lebar tanpa pergeseran posisi adalah tanda
khas teks dirender ulang dengan font berbeda — bukan animasi, bukan scrollbar. `font-display: swap` pada
@font-face membuat paint pertama memakai font fallback, lalu Public Sans datang dan menggantinya.

**MENGAPA TERJADI DI SEMUA HALAMAN DAN SETIAP REFRESH.** @font-face Public Sans hanya dideklarasikan di
CSS aplikasi (`@import "@fontsource/public-sans/*.css"`), dan CSS itu di-inject oleh JavaScript. Pada
render pertama browser belum mengenal face-nya, jadi seluruh teks chrome (label sidebar + judul header)
digambar dengan fallback lebih dulu, kemudian dirender ulang begitu face dikenal dan berkas font tiba.
Karena itu letaknya di shell (semua halaman), bukan di satu page.

**PERBAIKAN.**
- Berkas font disalin ke `web/public/fonts/` sebagai aset statis (4 bobot latin: 400/500/600/700 woff2)
  supaya URL-nya stabil dan bisa di-preload.
- Deklarasi @font-face DIPINDAH dari CSS ke `nuxt.config.ts` -> `app.head.style`, jadi browser mengenal
  face-nya saat parsing HTML, sebelum JavaScript aplikasi jalan.
- Keempat berkas di-preload (`rel=preload as=font type=font/woff2 crossorigin`) sehingga font siap sebelum
  paint pertama. `app.head.link` dan URL di CSS memakai prefix `NUXT_APP_BASE_URL` karena produksi dilayani
  di bawah /INFRA-CAP.
- `@import "@fontsource/public-sans/*.css"` dihapus dari main.css agar tidak ada deklarasi ganda, dengan
  komentar yang menjelaskan mengapa deklarasinya sekarang ada di head.

**VERIFIKASI SESUDAH.** Judul header: **0 perubahan** — pengukuran pertamanya (t=6041ms, saat shell pertama
muncul) sudah [270, 17.5, **113.7**], yaitu lebar Public Sans, nilai yang sebelumnya hanya tercapai SETELAH
swap. Label sidebar dan sidebar root juga 0 perubahan. Berkas font tersaji 200 dengan 14632 byte asli.

**CATATAN TERKAIT (sudah dikerjakan sebelumnya di sesi ini).** Spring sidebar dan bounce tombol collapse
di header tidak lagi dipicu oleh atribut vendor `data-collapsed` (dulu ikut main di setiap load, seluruh
teks sidebar bergerak 360ms) — sekarang hanya saat aksi collapse/expand nyata.

### Rapikan dua catatan terbuka (2026-10-10)

**1. Animasi masuk halaman Data Import tidak bisa lagi jalan dua kali.** Sebelumnya kelas `anim-fade-up`
ada di dua wrapper per-tab yang ditukar `v-if`, jadi tab yang berubah tepat setelah mount bisa me-mount
wrapper baru dan memutar ulang fade 340ms (pernah terukur dua kali dalam satu load). Sekarang animasinya
dipindah ke elemen BODY milik panel (`:ui="{ body: 'p-6 anim-fade-up' }"`): elemen itu dibuat sekali dan
tidak pernah dibuat ulang oleh pergantian tab, jadi tidak ada yang bisa diulang. Ref `entrance` dan timer
420ms yang jadi tambalan sebelumnya DIHAPUS (tidak meninggalkan dead code).

**Verifikasi.** Saat load: `infra-fade-up` tepat SATU kali, targetnya `DIV.flex.flex-col.gap-4` (body panel).
Setelah 3x ganti tab bolak-balik: TIDAK ada `infra-fade-up` sama sekali (hanya spinner loader milik tombol
Refresh, yang memang memuat data).

**2. Area gulir tabel GID di halaman Data Import — sudah aman, tidak diubah.** Container-nya memakai
`overflow-y-scroll` (bukan `auto`), sehingga jalur scrollbar selalu tergambar dan lebarnya tidak pernah
tersita/hilang — kelas bug "geser 15px saat bar muncul/hilang" tidak mungkin terjadi di sana. Pengukuran
juga menunjukkan seluruh container gulir di halaman ini konstan (distinct=1) selama load + 3x ganti tab.
`scrollbar-gutter: stable` sengaja TIDAK ditambahkan karena akan menjadi perubahan visual tanpa manfaat.

### Animasi masuk PC Ledger & Factory PC (2026-10-10)

**Keluhan HIRO:** halaman dan tabel muncul tiba-tiba di /pcledger dan /factorypc; dia mau efek visual smooth
seperti halaman logbook.

**TEMUAN: animasinya JALAN, tapi habis sebelum data datang.** Diukur per frame. Sebelum perbaikan:
kartu tabel punya `anim-fade-up` sejak render pertama, jadi fade 340ms diputar SAAT kartu masih menampilkan
loader; pada frame ketika 26 baris akhirnya muncul, kartu sudah di opacity 0.875 — praktis gerakannya sudah
selesai dan tabel tampak muncul mendadak. Di logbook urutannya kebalikan (baris 13 sudah ada di t=4034ms,
animasi kartu baru di t=4174ms) sehingga yang terlihat adalah tabel terisi yang fade-in — itu sebabnya
logbook terasa smooth.

**PERBAIKAN.** Kelas animasi pada kartu tabel kedua halaman diganti dari statis menjadi
`:class="{ 'anim-fade-up': !loading }"` (pcledger + factorypc). Animasi kini dimulai tepat ketika fetch
selesai, jadi yang beranimasi adalah tabel yang SUDAH terisi. Kartu judul (sheet header) tetap beranimasi
saat mount — ritme dua langkah yang sama dengan logbook.

**VERIFIKASI.** PC Ledger: baris>0 mulai t=898ms, animasi kartu t=917ms; kartu tercatat opacity 0 (26 baris)
-> 0.21 -> 0.87 -> 1 selama ~904-1251ms = tabel terisi yang fade-up. Factory PC: baris>0 t=1213ms, animasi
t=1224ms; opacity 0 (10 baris) -> 1 pada ~1216-1557ms.

### Bug: suggestion list lompat ke pojok kiri atas (2026-10-10)

**Keluhan HIRO:** di form New PC record, posisi suggestion list berpindah ke pojok kiri atas begitu mengetik
2 karakter, di semua textbox identity dan textbox Computer Model.

**PENYEBAB.** Nilai yang diketik dikirim ke parent (v-model), lalu kembali sebagai prop. Ada DUA pemicu yang
lalu berjalan bersamaan: `onInput` memanggil `show()` (lewat nextTick) DAN `watch(props.modelValue)` juga
memanggil `show()` karena nilainya berubah. Setiap pemanggilan menjalankan pass penempatan dua tahap: set
panel ke 0,0, tunggu satu tick, ukur posisi nyatanya, lalu kurangi. Dengan dua pass yang tumpang tindih,
pass kedua mengukur posisi hasil AKHIR pass pertama lalu menguranginya, sehingga hasilnya mendekati nol =
pojok. Klik pertama (1 karakter) tidak terlihat karena saat itu `open` masih false sehingga watcher
melewatinya; ketikan kedua adalah saat `open` sudah true, jadi keduanya jalan - persis "ketika saya ketik 2
karakter".

**PERBAIKAN (tiga lapis).**
1. Echo guard: `lastEmitted` mencatat nilai yang kita kirim sendiri, dan watcher mengabaikan prop yang
   nilainya sama - jadi satu ketikan hanya memicu satu pass. Watcher tetap bekerja untuk perubahan dari
   LUAR (mis. field sebelah terisi oleh smart fill).
2. Sequence guard: tiap pass mengambil nomor urut dan hanya pass TERBARU yang boleh menulis hasilnya,
   sehingga pass yang sudah usang tidak bisa merusak posisi.
3. Seed + koreksi residu: alih-alih menaruh panel di 0,0 lalu mengukur, posisi awal diisi langsung dari
   koordinat dialog dan pengukuran hanya mengoreksi sisa selisihnya. Kalau panel belum sempat dirender saat
   pengukuran, yang berlaku adalah posisi seed - bukan 0,0 - jadi pojok tidak mungkin lagi terjadi.

**VERIFIKASI.** Staff Name: ketikan 'l','i' -> dxKiri 0, jarakBawah 5px, pojok=false; 'a' -> panel tertutup
karena tidak ada yang cocok (benar). Computer Model: 'o','p' -> jarakBawah 4-5px, pojok=false. Klik satu
baris saran tetap mengisi field dengan modal TETAP terbuka ("Optiplex 7010" masuk ke Computer Model).

### Form New PC record: space untuk trace + urutan section baru (2026-10-10)

**1. Form tidak melebar lagi saat saran dipakai.** Baris "Filled from GID list (...)" sebelumnya memakai
`v-if`, jadi begitu saran diterapkan baris itu muncul dan seluruh field di bawahnya bergeser. Sekarang
baris itu SELALU ada di layout dengan `h-4` (tinggi tetap) dan hanya disembunyikan dengan `invisible`
saat kosong. Verifikasi: `scrollHeight` form 502 sebelum dan 502 sesudah apply saran, dan label `Date`
tetap di Y=532 - tidak ada satu field pun yang bergeser, sementara trace-nya sendiri tampil
("Filled from GID list (70D8456)").

**2. Urutan section form disusun ulang sesuai permintaan HIRO.** Grid 3 kolom, jadi urutan array =
urutan visual baris per baris.
- IDENTITY: Staff Name | Email Address | GID (tidak berubah)
- HARDWARE dan SYSTEM: JAPAN Hostname | Computer S/N | Computer Chassis // Computer Manufacturer |
  Computer Model | Date // Computer O/S Name | Computer O/S Architecture
- PLACEMENT AND REMARKS: Location | Remark1 | Remark2
Pasangan O/S dipindah dari section terakhir ke section mesin; section terakhir menyusut jadi tiga field.
Label field tidak diubah (lihat catatan di laporan) - yang diubah hanya urutan dan judul section.

### Uji beban 1000 baris PC Ledger (2026-10-10, permintaan HIRO)

1000 baris dummy dibuat lewat API (63,7 detik, ~64 ms/request; biaya insert naik dari 49 ke 64 ms seiring
tabel membesar karena validasi nomor unik). Total di DB saat uji: 1027 baris. Baris dummy DIBIARKAN di
database supaya HIRO bisa mencoba sendiri; id-nya tersimpan di loadtest-ids.json (scratch) dan generator
serta penghapusnya siap dijalankan lagi.

**HASIL PENGUKURAN.**
- API: satu halaman 500 baris = **542 ms, 291 KB** (583 byte/baris). `pageSize=1000` dan `5000` tetap
  mengirim 500 baris - **API membatasi 500**, jadi 527 baris tidak bisa dijangkau endpoint ini.
- Halaman: DOM 500 baris = **8000 sel**, scrollHeight 21.535 px, footer berbunyi **"Showing 500 of 500"**
  padahal DB berisi 1027 - halaman tidak membaca `total` dari API, jadi jumlahnya menyesatkan.
- Waktu sampai baris terlihat (cache hangat, 2 kali): **3125 ms** dan **2912 ms**, dengan **satu frame
  macet 1617 ms / 1578 ms** tepat sebelum baris muncul - main thread diblokir saat merakit 8000 sel
  ditambah snapshot FLIP.
- Baca posisi seluruh sel (biaya snapshot FLIP): 7,8 ms untuk 8000 sel (0,98 us/sel) ~ 16 ms di 1000 baris
  - jadi snapshot-nya sendiri bukan masalah.
- Klik sort (jalur FLIP penuh): **satu jeda 334 ms** plus tiga hitch 60-80 ms = jelas terasa patah-patah.
- Search di API bekerja dari sisi server: "LOAD TEST 05" mengembalikan 100 baris dalam 198 ms.

**KESIMPULAN.** Di 1000 baris halaman masih terbuka, dan lambatnya bukan soal jaringan (LAN) melainkan
render 8000+ sel di klien plus snapshot animasi; yang lebih penting, separuh data tidak pernah termuat dan
angka di footer menyesatkan. Perbaikan yang disarankan: pakai paging + search/sort sisi server (API sudah
mendukung search dan sudah mengembalikan total/page/pageSize), naikkan batas pageSize khusus export Excel,
dan virtualisasi isi tabel untuk menghindari blokir main thread.

### Bersih-bersih setelah uji beban (2026-10-10)

1000 baris dummy uji beban DIHAPUS kembali lewat api/dedupe-pc-ledger.py (menghapus semua nomor di atas
26), sehingga PC Ledger kembali ke 27 baris. Generatornya (make-loadtest-rows.py + loadtest-ids.json di
scratch) tetap ada kalau mau uji ulang. Catatan: karena delete adalah SOFT delete (IsDeleted=true), baris
uji itu masih tersimpan di DB sebagai non-aktif - sama seperti baris yang dihapus lewat UI. Log Audit juga
mencatat 1000 pembuatan + 1000 penghapusan dari uji ini dan itu tidak bisa dibersihkan lewat API.

KOREKSI: pass pertama hanya menghapus 500 baris, bukan 1000 - karena script pembersihnya sendiri mengambil
satu halaman dan API membatasi pageSize ke 500. Ini persis masalah yang diukur di uji beban (klien yang
mengandalkan satu halaman akan diam-diam kehilangan sisanya), dan kali ini menimpa script saya sendiri.
Perlu dua pass sampai bersih total 27 baris (500 + 500). Pelajaran: setiap konsumen endpoint berpaginasi
WAJIB mengulang selama `page * pageSize < total`, tidak boleh mengasumsikan satu halaman cukup.

### Form New PC record: keunikan Hostname/SN + saran Manufacturer dan Location (2026-10-10)

**1. Japan Hostname dan Computer S/N wajib unik, dengan peringatan duplikat.** Pemeriksaan dilakukan dua
tahap dengan sengaja: (a) pindai lokal atas baris yang sudah dimuat - instan, tapi halaman hanya memuat
maksimal 500 baris (API membatasi pageSize), jadi duplikat di luar halaman itu akan lolos; (b) tanya API
dengan `search=<nilai>` lalu bandingkan persis, karena search API menemukan baris di mana pun. Peringatan
muncul di dua tempat: teks merah di bawah field ("Already used by No 26 - Capacitor Smart Wireless.") dan
banner ringkasan di bawah form saat tombol simpan ditekan. Tombol simpan MEMERIKSA ULANG sebelum menulis
(tidak mempercayai debounce 450 ms), dan bila ada duplikat penyimpanan dibatalkan. Saat mengedit record,
nilai record itu sendiri tidak dianggap duplikat. Kalau pemeriksaan API gagal (mis. jaringan), peringatan
dikosongkan dan penyimpanan TIDAK diblokir - kesalahan jaringan tidak boleh membuat form tidak bisa dipakai.

**2. Computer Manufacturer dan Location kini punya smart suggestion.** Sebelumnya hanya Computer Model.
Ketiganya memakai sumber yang sama: nilai berbeda yang sudah ada di register, diurutkan paling sering
dipakai, dengan keterangan "used N times" (satu helper `registerSuggestionsFor(key)` menggantikan computed
khusus model yang lama - tidak ada kode mati tersisa).

**VERIFIKASI (browser, 1920x1080).** Mengetik hostname yang sudah ada: muncul "Already used by No 26 -
Capacitor Smart Wireless." di field dan di banner, modal tetap terbuka, dan total DB tetap 26 (penyimpanan
benar-benar ditolak). Mengetik S/N duplikat: peringatan yang sama. Mengetik "De" di Manufacturer ->
"MANUFACTURERS ALREADY IN THE REGISTER | Dell Inc. | used 16 times". Mengetik "Off" di Location ->
"LOCATIONS ALREADY USED IN THE REGISTER | Office | used 4 times".

CATATAN: keunikan ini ditegakkan di sisi klien (form menolak menyimpan duplikat). Kalau ingin ditegakkan
juga di API/database, field perlu ditandai IsUnique - konsekuensinya importer Excel akan menolak baris
yang hostname/S/N-nya duplikat.

### Form New PC record: cek duplikat hanya saat Add record + placeholder (2026-10-10)

**1. Tidak ada lagi live check.** Debounce 450 ms dan query per ketikan DIHAPUS. Pemeriksaan duplikat kini
hanya berjalan saat tombol simpan ditekan (save() memanggil checkUnique untuk kedua field, lalu menolak
menulis bila ada duplikat). Satu-satunya perilaku langsung yang tersisa adalah MENGHAPUS peringatan yang
sudah tampil ketika nilainya diubah, supaya pesan merah tidak tertinggal di bawah field yang sudah
diperbaiki; banner ringkasan (formError) juga ikut dibersihkan saat itu.

**2. Placeholder.** Japan Hostname -> "PC hostname", Computer S/N -> "PC Serial number"
(FIELD_PLACEHOLDERS di pcledger.vue).

**VERIFIKASI (browser, 1920x1080).** Placeholder terbaca "PC hostname" dan "PC Serial number". Mengetik
hostname duplikat TANPA menekan apa pun: tidak ada peringatan sama sekali ([]). Setelah klik Add record:
muncul "Already used by No 26 - Capacitor Smart Wireless." di field dan banner ringkasan, modal tetap
terbuka, total DB tetap 26 -> 26. Setelah nilai diganti: error di field hilang.

CATATAN JUJUR: baris yang membersihkan banner berada di watcher yang sama dengan yang membersihkan error
field, dan watcher itu sudah terbukti berjalan (error field hilang saat nilai diganti), tetapi saya belum
sempat melihat banner-nya hilang sendiri di layar karena browser harness di sesi ini melepas halaman tepat
saat verifikasi terakhir.

### Perbaikan lanjutan form New PC record (2026-10-10)

**1. Hanya field yang duplikat yang merah - AKAR MASALAHNYA bukan logika cek, tapi string kosong.**
Terukur: setelah klik Add record, KEDUA input punya `aria-invalid=true`, padahal S/N tidak punya pesan error
sama sekali. Sebabnya, `checkUnique` menulis `''` untuk field yang aman, dan Nuxt UI memperlakukan error
yang "ada tapi kosong" sebagai error. Sebelum diklik, keduanya `invalid=false`. Perbaikan: `:error` di-bind
sebagai `uniqueErrors[key] || undefined`, jadi field yang bersih benar-benar tidak punya error.
Terverifikasi: hostname duplikat + SN unik -> `JAPAN Hostname invalid=true`, `Computer S/N invalid=false`.

**2. Japan Hostname dan Computer S/N otomatis kapital.** Watcher `flush: 'sync'` men-uppercase kedua nilai,
sehingga paste dan jalur smart-fill ikut tercakup dan tidak ada frame yang terlihat huruf kecil dulu.
Terverifikasi: mengetik "lower-abc123" -> nilai menjadi "LOWER-ABC123"; "sn-unik-xyz-9" -> "SN-UNIK-XYZ-9".

**3. Modal tidak lagi melebar saat notifikasi duplikat muncul.** Lebarnya sudah dikunci (`w-full` pada
content modal) dan baris banner diberi slot tetap (`min-h-[64px]`, alert hanya fade-in). Ukuran terukur
sebelum perbaikan terakhir: 896x722 -> 896x808, yaitu tumbuh 86px karena pesan error di bawah field
membungkus jadi 2-3 baris di kolom selebar sepertiga modal. Karena itu pesan per-field disembunyikan
(`error: 'hidden'` pada UFormField) dan dipindah ke banner yang slot-nya sudah disediakan; cincin merah di
field tetap ada sehingga field yang salah tetap jelas.

CATATAN JUJUR: perbaikan 1 dan 2 terverifikasi di browser. Perbaikan 3 (pesan per-field disembunyikan +
slot banner 64px) BELUM saya lihat sendiri hasil akhirnya karena browser harness melepas halaman tepat
sebelum pengukuran terakhir; dasar angkanya tetap terukur (896x722 -> 896x808) dan perubahannya hanya
menghilangkan tinggi pesan yang membungkus itu.

### Chip trace smart fill (2026-10-10)

"Filled from GID list (...)" di bawah textbox smart fill diganti dari baris teks kecil menjadi CHIP: ikon
sparkles + teks kecil di dalam pill (latar primary/10, ring inset primary/20, radius penuh), memakai bahasa
visual yang sama dengan badge filter di halaman yang sama. Barisnya tetap dipesan (h-5, naik 4px dari h-4)
sehingga munculnya chip tidak menggeser field, dan chip-nya muncul dengan anim-fade-in yang sudah ada
(fade 300ms), bukan muncul mendadak.

CATATAN JUJUR: perubahan ini presentasional dan BELUM saya lihat sendiri di browser - harness browser di
sesi ini berulang kali melepas halaman (Not attached to an active page / PermissionError pada bu-default.port)
tepat pada langkah pengukuran setelah halaman reload, sudah dicoba dua kali termasuk setelah kill chrome
dan hapus file port. Kelas yang dipakai sama persis dengan komposisi badge yang sudah ada di app
(bg-primary/10 + ring-1 ring-inset ring-primary/20 + rounded-full), jadi risikonya rendah, tetapi
penilaian akhir tampilan ada di HIRO.

### Kalimat chip smart fill + koreksi cakupannya (2026-10-10)

**Kalimat baru:** "Filled from GID list (70D8456)" -> **"Auto-filled from the GID List"**. Komponen chip
sekarang menampilkan teks dari pemanggil apa adanya (tanpa prefiks "Filled from"), dan kalimatnya disetel di
pcledger.vue sebagai `hint` pada saran dari GID List. Nomor GID dihapus karena sudah tampil di field GID itu
sendiri, jadi tidak ada informasi yang hilang.

**KOREKSI YANG DITEMUKAN SAAT ITU:** chip ternyata juga muncul di field Computer Model, Manufacturer, dan
Location, padahal pick di sana hanya mengganti satu field (autocomplete biasa), bukan smart fill. Akibatnya
chip bisa berbunyi aneh, mis. "Filled from Dell Inc.". Sekarang chip hanya muncul bila saran membawa payload
`fill` (yaitu smart fill yang benar-benar mengisi beberapa field sekaligus); pick biasa tidak mengumumkan
apa pun.

**STATUS VERIFIKASI:** harness browser di sesi ini masih tidak bisa dipakai (lihat catatan chip sebelumnya),
jadi tampilan kalimat baru belum saya lihat sendiri. Perubahannya hanya teks dan satu kondisi, tidak
menyentuh layout.

### Chip dikembalikan di Manufacturer, Model, Location (2026-10-10)

KOREKSI ATAS KESALAHAN SAYA: pada commit sebelumnya saya membatasi chip hanya untuk saran yang membawa
payload `fill` (smart fill GID List), sehingga chip hilang dari Computer Manufacturer, Computer Model, dan
Location. HIRO menolaknya: "kenapa chip nya lu hilangin di bagian comp manufacture, model, dan location".
Sekarang setiap pick menampilkan chip lagi, dan tiap sumber punya kalimatnya sendiri yang benar:
- saran dari GID List -> "Auto-filled from the GID List" (satu pick mengisi nama, email, dan GID sekaligus)
- saran dari nilai yang sudah ada di register (Model, Manufacturer, Location) -> "Selected from existing
  records"
Kalimatnya diambil dari properti `hint` saran, jadi komponen chip tetap generik dan kalimatnya bisa diubah
per sumber tanpa menyentuh komponen.

PELAJARAN: yang salah sebelumnya bukan cakupannya, melainkan KALIMATNYA yang belum cocok untuk pick biasa.
Menghapus fitur untuk menyelesaikan masalah teks itu keputusan yang salah; seharusnya cukup mengganti teks.

### Status baris uji beban di database (2026-10-10)

HIRO bertanya apakah 1000 baris uji beban masih ada di DB karena soft delete. JAWABAN: YA. Delete di
aplikasi ini soft (DynamicRecordService.cs baris 316-317: `if (rec.IsDeleted) return; rec.IsDeleted = true;`),
dan SEMUA pembacaan memfilter `!IsDeleted` (daftar, hitung total, ambil satu record, validasi lookup, bahkan
LogbookNumberService sengaja mengabaikan baris terhapus supaya nomornya bisa dipakai ulang). Jadi barisnya
masih ada di tabel `Records` dengan IsDeleted = 1, tapi tidak muncul di mana pun di UI dan tidak ikut dihitung.

Jumlahnya 1001 baris (1000 dummy uji beban + 1 baris sisa uji sebelumnya), hasil tiga kali jalan
dedupe (500 + 500 + 1). Baris aktif pc_ledger tetap 26 (terverifikasi lewat API). Log Audit total 2406 entri
- termasuk ~1000 pencatatan pembuatan dan ~1001 penghapusan dari uji ini, dan itu tidak bisa dibersihkan
lewat API.

Konsekuensi: baris itu hanya memakan ruang dan index. Bisa dibiarkan, bisa dikembalikan (IsDeleted = 0),
atau dihapus permanen - dua yang terakhir butuh akses SQL langsung (SSMS), karena endpoint API hanya bisa
soft delete dan mesin ini tidak punya sqlcmd/pyodbc.

### Paket migrasi flashdisk ke server produksi (2026-10-10)

HIRO minta panduan step by step yang newbie friendly dalam bentuk .docx plus semua file yang harus
dipindahkan, diletakkan di D:\WORK\PANASONIC\Web\INFRA-CAP\reff\Migration. Isi paket (131 MB):

- Panduan-Migrasi-INFRA-CAP.docx - 41 KB, 106 paragraf, 7 tabel, 10 bagian plus Lampiran A (penanganan
  masalah) dan Lampiran B (daftar isi flashdisk). Bahasa Indonesia, langkah bisa disalin apa adanya.
- deploy\api\ - hasil dotnet publish self-contained win-x64 (386 file, Api.exe, web.config,
  appsettings.Production.json). Tidak perlu memasang .NET runtime di server.
- deploy\web\ - hasil nuxt generate dengan NUXT_APP_BASE_URL=/INFRA-CAP, ditambah web.config buatan sendiri
  berisi aturan rewrite SPA dan MIME woff2/webmanifest.
- scripts\1-create-entities.ps1 dan scripts\entity-definitions.json - membuat 5 modul di DB baru
  (cctv 12 field, handover 10, pc_ledger 16, factory_pc 9, gid_list 4). Aman dijalankan berulang.
- excel\PC_Ledger.xlsx (26 baris) dan excel\gid_list.xlsx (32 baris) - data masuk lewat halaman Data Import.
- README-PERTAMA-BACA.txt dan _generate_guide.py (generator docx, supaya panduan bisa diperbarui).

RANCANGAN PENTING: server baru memakai database KOSONG. MigrateAsync membuat tabel, SeedAsync membuat role,
user admin, dan modul CCTV, lalu script membuat empat modul sisanya. Data hanya lewat impor Excel, jadi 1001
baris soft-deleted dan 2406 entri audit uji tidak ikut terbawa. Panduan menguji Api.exe secara berdiri sendiri
sebelum menyentuh IIS, supaya sumber masalah mudah dilacak.

KEBERSIHAN RAHASIA: appsettings.json bawaan publish tadinya memuat connection string dan password admin dev;
keduanya sudah diganti placeholder GANTI_. Sisa yang sengaja dibiarkan: Jwt.Key masih string dev yang
menjelaskan dirinya sendiri, tidak berbahaya karena appsettings.Production.json menimpanya dan environment
default sudah Production. Login SQL di appsettings.Production.json disamakan jadi infracap agar cocok dengan
langkah 2.2 di panduan.

CATATAN: installer .NET Hosting Bundle TIDAK bisa diunduh otomatis - aka.ms/dotnet/10.0/HostingBundle/win-x64
sekarang dialihkan ke bing.com dan mengembalikan 0 byte. Panduan menyuruh memeriksa Control Panel dulu
(cari Windows Server Hosting) dan hanya mengunduh dari dotnet.microsoft.com/download/dotnet/10.0 bila belum ada.


## Interactive 3D network rack diganti port sample (2026-11-14)

HIRO minta 3D canvas lama dihapus dan diganti interactive 3D network rack seperti sample
`D:\WORK\PANASONIC\Web\INFRA-CAP\reff\3d_24u_network_rack_cisco_switches.html` (2099 baris),
dengan syarat semua sumber internet dilokalkan karena server produksi tanpa internet.

Hasil: `web/app/components/Rack3DView.vue` ditulis ulang total (2240 baris) sebagai port setia
sample - rack 24U dengan pintu kaca, chassis switch Cisco lengkap (48 port RJ45 + 4 SFP + LED
instanced), UPS APC dengan LCD, cable management bar, badge hostname/IP di faceplate, HUD kanan
(Hardware & Inventory / Rack & Telemetry, editor switch, inventory drag-sort, preset kamera,
tooltip hover) - dengan penggantian sumber daya luar:
- three.js + OrbitControls dari npm (0.180.0), bukan importmap jsdelivr 0.164.1
- font Inter + JetBrains Mono dari @fontsource (paket baru di package.json), bukan Google Fonts
- Tailwind dari build aplikasi, bukan Play CDN
- renderer window-sized -> container-sized + ResizeObserver, pointer/tooltip relatif container

INTEGRASI DATA (bukan lagi demo): `switches` prop adalah satu-satunya sumber hardware. Posisi U
dibaca dari field `position`; baris tanpa posisi valid / di area UPS / bentrok U dijejalkan ke U
bebas di atas UPS, jadi setiap switch nyata muncul tepat sekali. Register switch asli (slot `#panel`,
CRUD per baris) tetap hidup di dalam canvas sisi kiri, dan Add/Edit/Delete memicu rebuild rack
lewat watcher `props.switches`. UPS selalu U01-U02.

TIDAK ADA DATA KARANGAN: register tidak punya kolom model/serial, jadi badge hanya menulis seri
("C9300"), tooltip serial = UNASSIGNED, dan baris "N/48 Active Ports" tidak ditampilkan. Pola LED
port diturunkan dari id record, murni visual.

DUA BUG LATEN YANG IKUT DIPERBAIKI:
1. `onUnmounted` didaftarkan SETELAH `await document.fonts.ready` di dalam onMounted async - hook
   itu tidak lagi terikat ke instance komponen, jadi teardown tidak pernah jalan dan WebGL context
   bocor setiap modal ditutup. Sekarang teardown didaftarkan sinkron di setup (`disposeScene`).
2. PORT SEMANTIK: sample memakai titik koma, versi port tidak. Baris yang dimulai `[...]` setelah
   statement berakhir (`ctx.fillStyle = '#090d16'` lalu `[0.22, 0.5, 0.78].forEach`, dan
   `const railFaceMat = new THREE.MeshStandardMaterial({...})` lalu `[-x, x].forEach`) dibaca JS
   sebagai index/member access pada nilai sebelumnya -> `undefined.forEach` -> seluruh scene gagal
   dengan pesan palsu "3D view is not available in this browser". Sembilan literal array seperti itu
   diangkat jadi const bernama. Ini penyebab kenapa sample aslinya jalan tapi port-nya tidak.

MODAL RACK DIPERLEBAR: `max-w-3xl` -> `max-w-7xl`, khusus modal rack di halaman Network Rack.
Sebabnya terukur: HUD sample 320px + register 232px pada modal 768px hanya menyisakan ~176px untuk
rak 24U. Perubahan ini page-local (hanya modal itu), bukan tema global.

VERIFIKASI: `npx nuxt build` lulus (exit 0, 19 route prerender). Scene dibuktikan render lewat
harness standalone (SFC di-lift: template + body onMounted + style scoped, three 0.180 dari npm):
0 error, canvas 1200x720, 24.294 triangle / 1.128 draw call, 8 switch nyata di U23/21/19/17/15/13/9
dan satu tanpa posisi dijejalkan ke U3, kamera di preset sample. Aplikasi sendiri TIDAK bisa
diverifikasi lewat browser harness (halaman Nuxt render kosong di harness - keterbatasan lama).

CATATAN PRODUKSI: @nuxt/fonts saat build mengunduh Inter + JetBrains Mono dari fonts.gstatic.com
(build-time, mesin dev masih online; runtime tetap lokal + CSP font-src 'self'). Kalau build harus
100% offline, provider google perlu dimatikan di nuxt.config.


### Switch list KIRI yang dihapus, bukan yang kanan (2026-11-14, koreksi)

HIRO: "maksud saya yang sebelah kiri bro". Jadi yang saya hapus sebelumnya (inventory list HUD kanan)
DIBATALKAN lewat `git revert 3dd35ec` (commit 32b1a72), sehingga HUD kanan utuh kembali: inventory
list drag-sort, kartu UPS di list, tombol remove per baris, dan label tab "Hardware & Inventory".

Yang dihapus sekarang adalah register switch di KIRI dalam canvas:
- `Rack3DView.vue`: div `.rack3d-register` + `<slot name="panel" />` beserta CSS-nya
- `network-rack.vue`: seluruh blok `<template #panel>` (judul "Switches in this rack", badge jumlah,
  daftar li per switch, tombol pensil/hapus per baris, baris error) -> komponen sekarang self-closing

KONSEKUENSI YANG HARUS DIINGAT: satu-satunya UI edit/hapus PER SWITCH ikut hilang. `openEditSwitch()`
dan `deleteSwitch()` di network-rack.vue sekarang tidak punya pemanggil (sengaja DIBIARKAN sesuai
pembedaan HIRO: kode yang sekadar kehilangan pemanggil beda dengan kode mati - dan menghapusnya
berarti menutup jalan mengembalikan fitur). Yang masih hidup: Add Switch (footer, dialog switch),
Edit Rack, Delete Rack, dan editor switch di HUD kanan - tapi editor HUD itu LOKAL, tidak menulis
ke database.

`detailError` dulu ditampilkan di panel kiri; sekarang pindah ke baris footer (mr-auto, min-h-5)
supaya kegagalan loadRackDetail/deleteSwitch tidak lagi senyap.

Modal tetap max-w-7xl: HUD kanan mengambil 320px dan 3D-nya memang lebih enak lebar; tinggal satu
baris kalau mau dikembalikan ke max-w-3xl.

Verifikasi: harness 0 error, canvas 1200x720, 24.294 triangle, `.rack3d-register` = 0,
`#inventory-list` = 1 (kanan kembali), 8 switch tetap U23/21/19/17/15/13/9 + satu di U3;
`npx nuxt build` lulus (exit 0).


### Footer modal rack dikosongkan (2026-11-14, lanjutan)

HIRO: "hapus tombol control pada footer nya". Seluruh baris footer modal rack dihapus: Close,
Add Switch, Edit Rack, Delete Rack. Sekarang modal rack hanya berisi canvas 3D (penuh), tutup lewat
tombol X di header.

Ikut dibersihkan: `detailError` (ref + 4 titik assignment) karena satu-satunya tempat menampilkannya
ada di footer itu, dan baris itu memang tidak pernah tampil saat gagal load (body dibungkus
`v-if="selectedRackDetail"`, jadi saat load gagal seluruh body kosong). Kegagalan load detail rack
sekarang jadi toast `color: 'error'`, kegagalan delete switch juga.

HITUNG ULANG AKSESIBILITAS CRUD SETELAH INI (penting, jangan sampai lupa):
- Rack: tambah MASIH bisa (toolbar "Add Rack" + klik denah -> openAddRack). Edit rack dan Delete
  rack TIDAK BISA lagi (tombolnya hanya ada di footer yang dihapus).
- Switch: tambah, edit, hapus TIDAK BISA lagi dari UI (satunya Add Switch di footer). Editor switch
  di HUD kanan masih ada tapi LOKAL, tidak menulis ke database.
Fungsi yang sekarang hanya tersisa definisinya: closeRackDetails, openAddSwitch, openEditSwitch,
deleteSwitch, openEditRack, deleteRack. SENGAJA belum dihapus: menghapusnya berarti menutup jalan
memasang ulang CRUD (mis. menyambungkan editor HUD kanan ke API), jadi ini kode yang kehilangan
pemanggil, bukan kode mati.

Verifikasi: `npx nuxt build` lulus (exit 0).


### Tone warna 3D rack ikut accent color (2026-11-14, lanjutan)

HIRO: "color tone nya sesuaikan accent color". Sebelumnya scene memakai cyan/teal bawaan sample.
Sekarang warna mengikuti accent aplikasi (`--ui-primary`, bisa diganti dari theme picker).

DUA LAPIS YANG DIUBAH:
1. CHROME HUD (Tailwind): 66 kelas `cyan-*`/`sky-*` dipetakan ke utilitas `primary` milik Nuxt UI
   (`text-primary`, `bg-primary/20`, `border-primary/40`, `from-primary`, `via-primary`,
   `shadow-primary/25`, `border-t-primary`/`border-b-primary` untuk indikator drag-sort). Dua
   pengecualian yang perlu opacity lebih kecil: `bg-cyan-950/80` -> `bg-primary/15` dan
   `shadow-cyan-950/20` -> `shadow-primary/10`. Terbukti semua utilitas ini benar-benar ada di CSS
   hasil build (`.bg-primary\/15`, `.border-t-primary`, `.shadow-primary\/25`, `.via-primary`).
2. SCENE three.js: nilai accent dibaca sekali per mount lewat elemen probe
   (`color: var(--ui-primary, #00c16a)` + getComputedStyle), lalu dipakai untuk rim light, glow di
   bawah rack, pinstripe pintu kaca, stripe aksen di faceplate switch, dan badge hostname/IP di
   canvas texture (lewat `accentCss` + `accentRgba(alpha)`).

YANG SENGAJA TIDAK DIUBAH: LED port (hijau/amber), LED SFP (cyan), dan kabel fiber (aqua) - itu
status/sinyal, bukan tone. Warna netral (steel, kaca, chassis, UPS merah APC) juga tetap.

CATATAN: accent dibaca per mount, jadi mengganti accent saat modal rack terbuka baru terlihat
setelah modal dibuka ulang. Terverifikasi di harness: var `#00c16a` -> glow/stripe hijau,
var `#8b5cf6` -> glow/stripe ungu, 0 error di dua-duanya.


### Preset kamera: Rear & PDU dihapus, dock di-center (2026-11-14, lanjutan)

HIRO: "hapus tombol rear & pdu, lalu centerkan view control button nya".
- Tombol `data-cam="rear"` (label "Rear & PDU") dihapus dari dock preset, dan entri `rear` di objek
  `presets` ikut dibuang supaya tidak menyisakan preset tanpa tombol. Sisa 4 preset: Angled View,
  Front View, Close-Up Ports, Bottom UPS.
- Dock preset dulu `left-1/2 -translate-x-1/2` -> terpusat pada SELURUH canvas, padahal HUD kanan
  (w-80 + right-3 = 332px) menutup sisi kanan, jadi secara visual terlihat geser ke kanan. Sekarang
  dock jadi bar `absolute bottom-3 left-0 right-0 flex justify-center px-3 sm:right-[336px]`
  sehingga titik tengahnya jatuh di area yang benar-benar kosong (di bawah sm HUD disembunyikan,
  jadi offset hanya berlaku dari sm ke atas). Baris tombol di dalamnya juga `justify-center`.
- Geometri rack tidak disentuh: pintu belakang berperforasi dan PDU 0U tetap ada di scene, hanya
  tombol preset-nya yang hilang (kamera belakang masih bisa dicapai dengan orbit manual).

Verifikasi: harness 0 error, 4 tombol cam terdeteksi (angled/front/ports/ups), `data-cam="rear"`
false, scene tetap 24.294 triangle; `npx nuxt build` lulus dan utilitas `sm:right-[336px]` benar
ada di CSS hasil build. CATATAN: pemusatan dock tidak bisa diukur di harness karena harness tidak
memuat Tailwind, jadi penilaian visual terakhir tetap di browser HIRO.


### Rack di-center terhadap area yang terlihat, bukan terhadap canvas (2026-11-14, lanjutan)

HIRO: "rack nya kurang tengah". Penyebabnya bukan posisi model: kamera mengarah ke (0, 0.72, 0) yang
memproyeksi tepat ke TENGAH CANVAS, padahal HUD kanan (w-80 + right-3) MENUTUPI sisi kanan canvas.
Jadi rak terlihat geser ke kanan di area yang benar-benar kelihatan.

Fix: `applyViewport()` di Rack3DView.vue. Kalau `#control-panel` tampil, kamera dikasih
`setViewOffset(w, h, Math.round((panel.offsetWidth + 12) / 2), 0, w, h)`; kalau panel disembunyikan
(< sm) `clearViewOffset()`. setViewOffset hanya menggeser frustum - FOV dan framing tidak berubah.
Fungsi ini dipanggil sekali saat mount dan dari ResizeObserver, jadi ikut menyesuaikan saat modal
di-resize.

ANGKA TERUKUR (harness 1200x720, panel 322px): `viewShiftX` 167, titik tengah rak `rackX` 433,
titik tengah area bebas `(1200 - 334) / 2` = 433. Rack kini tepat di tengah area pandang.

Harness ditambah dua hal supaya ini bisa diukur, bukan dikira-kira: probe `rackX`/`rackY`/
`viewShiftX` (proyeksi world point (0, 0.72, 0) lewat kamera) dan shim CSS harness-only yang memberi
`#control-panel` ukuran 320px karena Tailwind tidak dimuat di harness.


### Dock preset kamera kini ikut diperhitungkan vertikal (2026-11-14, lanjutan)

HIRO: "kurang naik, bottomnya ketutup control button". Basis rak memang jatuh di belakang dock
tombol kamera di bawah. `applyViewport()` sekarang juga menghitung `shiftY`:
`reserveY = dock.offsetHeight + 12` lalu `shiftY = Math.round(reserveY / 2)`, dikirim sebagai
parameter keempat `setViewOffset(w, h, shiftX, shiftY, w, h)`. Dock diberi `id="cam-dock"` supaya
tingginya bisa diukur langsung dari DOM (bukan angka hardcode), jadi kalau isi dock berubah tinggi
offset-nya ikut menyesuaikan.

ANGKA TERUKUR (harness 1200x720, dock 48px): `viewShiftY` 30, titik jangkar rak `rackY` 330 =
`freeCentreY` 330, basis rak `rackBaseY` 586 sementara dock mulai di 660 (koordinat canvas) -
jadi ada jarak 74px dan bottom rak tidak tertutup tombol lagi.


### Framing rak: center enclosure, dan fit baru setelah frame pertama (2026-11-14, revisi)

Permintaan HIRO "naik lagi" ternyata menutup dua bug nyata, keduanya ketemu lewat pengukuran:

1. CAMERA TARGET BUKAN UKURAN YANG BENAR. Kamera mengarah ke y=0.72 sementara enclosure rak
   membentang y=0..TOTAL_RACK_H (1.227). Selama yang di-center adalah titik target, rak tetap
   terbaca rendah walau targetnya pas di tengah. Sekarang yang di-center adalah enclosure-nya:
   proyeksikan y=0 dan y=TOTAL_RACK_H, ambil titik tengahnya.
   Box3.setFromObject TIDAK dipakai - bbox rackGroup ikut memuat pintu belakang dan kabel yang
   memproyeksi di bawah base, sehingga centre-nya meleset ~112px ke bawah (terukur: bbox bottom 728
   vs base 616).

2. PENGUKURAN DIAMBIL DARI KAMERA YANG BELUM SIAP. `Vector3.project()` membaca
   `camera.matrixWorldInverse`, yang baru benar setelah satu frame dirender. Panggilan fit saat
   mount / observer pertama / push data dieksekusi sebelum itu, sehingga hasilnya ngawur (sempat
   shiftY 288 - rak terdorong ke atas sampai terpotong, dan sempat juga 0 - tidak ada offset sama
   sekali). Fix: `fitViewport()` + wrapper `applyViewport()` dengan flag `frameRendered`; permintaan
   fit sebelum frame pertama ditahan di `fitPending` dan dijalankan sekali tepat setelah
   `renderer.render()` pertama. Ditambah `camera.updateMatrixWorld()` sebelum proyeksi.

Alasan teknis offset 1:1 sudah diverifikasi terpisah (halaman debug_offset.html): view offset 40 ->
konten naik tepat 40px, jadi `perUnit` bukan sumber masalah.

ANGKA TERUKUR (harness 1200x720, panel 322px, dock 48px): shiftX 167, shiftY 60, enclosure
top 103 / bottom 556 / centre 330, freeCentreY 330 (tepat tengah), dockTop 660 sehingga base rak
punya jarak 104px dari tombol kamera. `npx nuxt build` lulus (exit 0).
### Rack 3D jadi kabinet 42U (2026-11-15)

Permintaan HIRO: "ubah rack nya jadi model 42u". Bukan sekadar ganti angka - tiga hal ikut berubah:

1. SPEC RAK JADI SATU SUMBER DI ATAS SKRIP. U_HEIGHT 0.04445, TOTAL_U = 42, RACK_W 0.60,
   RACK_D 0.80, BASE_H 0.085, TOP_H 0.075 -> interior 42 x 0.04445 = 1.8669 m, total 2.027 m
   (kabinet 42U sungguhan). Deklarasi lama 24U di section 4 dihapus, bukan ditinggal dobel.
   Rel depan/belakang, side panel, pintu kaca, dan jumlah baris nomor U di tekstur rel
   (sekarang 42 baris, 64px per U seperti sebelumnya) semuanya turunan TOTAL_U.

2. KAMERA TIDAK LAGI ANGKA MATI. Posisi (1.45/1.15/1.95) dan target y 0.72 dikonversi jadi rasio
   terhadap TOTAL_RACK_H: CAM_TARGET_Y = H*0.587, CAM_PAN_Y_MAX = H*1.18, posisi H*1.182/0.937/1.589.
   Preset "Angled" dan "Front" ikut skala; "Close-Up Ports" dan "Bottom UPS" sengaja tetap absolut
   karena perangkat masih di U01 ke atas. Tanpa ini rak 2 m terpotong di frame.

3. Preset Front harus digeser: di H*1.671 dasar rak ketutup dock tombol kamera, dinaikkan ke H*1.900.

VERIFIKASI BROWSER (1200x720, login admin): rak tidak terpotong atas/bawah di Angled maupun Front,
pintu bisa dibuka, perangkat di bawah (UPS U01-U02 + switch U03) sesuai posisi fisik. HUD "36U Free"
dan dropdown Rack Slot sampai U42 (37 opsi, U42/U41/U40 di paling atas) - bukti turunan TOTAL_U,
bukan angka sisa. `npx nuxt build` exit 0 setelah edit terakhir.

Catatan rasa: proporsi 0.6 m x 2.03 m membuat kabinet tampak lebih ramping dan interiornya lebih
gelap/kosong dibanding 24U - konsekuensi fisik rak 42U berisi 6U, bukan bug render.
### HUD 3D dibelah dua, delete switch persisten, dialog delete baru (2026-11-15)

1. SIDEBAR DIBAGI DUA. Panel kiri (top-3 bottom-3 left-3, w-80) = "Rack hardware / Controls &
   telemetry" dengan tab Hardware (Switch Asset, Add Switch, Bottom UPS) dan Telemetry (door, side
   panel, LED, auto-orbit, slider). Panel kanan (#inventory-panel, w-72) = "Rack Inventory" dengan
   badge free-U dan daftar kartu yang tetap drag-to-sort. fitViewport sekarang menghitung dua inset
   dan menggeser proyeksi (rightInset - leftInset)/2 supaya rak center di BAND antara dua drawer;
   cam-dock memakai sm:left-[336px] sm:right-[304px]. Di bawah breakpoint sm drawer inventory tidak
   tampil (inventory hanya terjangkau di desktop).

2. BUG: HAPUS SWITCH TIDAK TERSIMPAN. Tombol Remove di HUD hanya memotong array lokal, jadi modal
   ditutup-buka switch-nya kembali. Sekarang tiap switch register ditandai fromRegister dan
   penghapusannya di-emit ke halaman (delete-switch), yang menjalankan jalur API yang sama dengan
   tombol delete register. Switch hasil tombol Add tetap lokal. Id switch lokal dibuat NEGATIF:
   sebelumnya nextSwitchSeq bisa bentrok dengan id register sehingga Remove bisa menghapus baris
   yang salah di database.

3. DIALOG DELETE BARU (menggantikan window.confirm). Satu komponen UModal di network-rack.vue
   melayani tiga aksi: switch, rack, floor plan. Isinya ikon trash + wash error, judul, penjelasan,
   kotak identitas record (Hostname/IP/Rack/U slot untuk switch; Rack/Floor/Switches untuk rack;
   Floor plan/Racks untuk floor), peringatan tidak bisa dibatalkan, footer Cancel + tombol aksi
   dengan TrashBinIcon (animasi trash-bin-hover global). State-nya `deleteRequest` berisi record,
   bukan boolean, supaya dialog bisa menyebut SIAPA yang akan dihapus.

4. TOMBOL DELETE RACK dipasang di header modal detail rak (ikon trash merah, kiri tombol X,
   aria-label "Delete <nama>"). Menghapus rack menutup modal detail dan membuang markernya.

5. Teks "UPS always mounts at bottom U01+..." di panel HUD dihapus atas permintaan HIRO.

GOTCHA: GET /network/floor-maps/{f}/racks/{r} TIDAK mengirim switchCount (hanya `switches`); angka
itu cuma ada di endpoint LIST. Dialog rack harus menghitung count = switches.length, kalau tidak
baris "Switches" tercetak undefined.

UJI (browser 1200x720, data uji dibuat lalu dihapus lagi): switch TEST-DEL/TEST-CAN dibuat via API,
dihapus dari HUD -> dialog muncul dengan data benar, Cancel menutup tanpa API call, Delete switch
menghapus di DB dan hilang setelah modal close-buka; rack TEST-RACK-DEL dibuat via API, dihapus dari
header modal -> dialog "Delete this rack?" (Switches 0), konfirmasi -> marker hilang dan API hanya
mengembalikan RACK A. Data akhir: 4 switch asli (BTCAP001/003/004/005), 2 floor plan. Build exit 0.
### Zoom Ikut Kursor Diperbaiki untuk Rak 2 m (2026-11-15)

Laporan HIRO: "saat saya zoom pada bagian atas rak, camera tidak mengikuti posisi pointer mouse".

AKAR MASALAH: fungsi onWheel (cursor-targeted zoom) punya clamp target vertikal sendiri yang
ditulis tangan pada era rak 24U:

    newTarget.y = THREE.MathUtils.clamp(newTarget.y, 0.05, 1.35)

Rak sekarang 2.027 m tinggi (42U), jadi titik di atas 1.35 m tidak bisa dijadikan target. Saat
kursor berada di bagian atas kabinet, focusPoint memang ter-raycast dengan benar, tetapi target
tertahan di 1.35 sehingga kamera hanya bergeser sedikit ke samping/depan - terlihat seperti zoom
mengabaikan pointer. Clamp pan milik OrbitControls sudah memakai CAM_PAN_Y_MAX (H*1.18), hanya
clamp di jalur wheel ini yang tertinggal.

FIX: newTarget.y memakai CAM_PAN_Y_MAX yang sama dengan jalur pan, jadi batas vertikal sekarang
turun dari tinggi kabinet, bukan angka mati dari model lama.

UKUR (probe sementara camera.target, lalu probe dihapus lagi; build bersih):
- Zoom 4 notch dengan kursor di bagian atas (y canvas 22%): target (0, 1.19, 0) -> (0.074, 1.442, 0.177)
  - y melewati 1.35, artinya batas lama sudah tidak mengikat lagi.
- Zoom 4 notch dengan kursor di bagian bawah (y canvas 80%): target -> (0.113, 0.805, 0.278), ikut turun.
- `npx nuxt build` exit 0.

Catatan pola: setiap perubahan tinggi rak harus menyapu SEMUA angka y/limit yang ditulis tangan -
pan, wheel, preset kamera. Yang ini lolos karena clamp-nya ada di fungsi terpisah dari spec rak.
### Ukuran Rak Bisa Dipilih: 19U / 22U / 27U / 42U (2026-11-15)

HIRO minta saat add rack bisa memilih size dan 3D-nya mengikuti.

BACKEND
- `NetworkRack.SizeU` (int) + migrasi `20261115055200_AddRackSizeU`.
  PENTING: defaultValue migrasi harus 42, bukan 0 - rack lama kalau dapat 0 akan jadi kabinet
  setinggi nol di 3D. Sudah diubah manual sebelum migrasi dijalankan.
- `RackInput` dapat `int? SizeU`; `ValidateRack` hanya menerima 19/22/27/42 (`AllowedSizes`).
- List/Get/ToDto sama-sama mengirim `sizeU`, create/update menyimpannya.
- API harus di-restart karena Api.exe terkunci (MSB3027): Stop-Process PID 23080 dulu, build,
  `dotnet ef migrations add`, lalu jalankan lagi di :5099 (MigrateAsync menerapkan migrasi).

FRONTEND
- `rackDraft` membawa `sizeU`; modal add/edit rack punya pemilih 4 kartu: tiap kartu menggambar
  glyph kabinet dengan tinggi proporsional (19/42 ... 42/42) + garis ventilasi, angka U, dan tinggi
  nyata dalam meter (1.00 / 1.14 / 1.36 / 2.03 m). Kartu terpilih: border + ring + glow primary.
- Chip `42U` di header modal detail + subtitle "2.03 m cabinet"; badge `42U` di marker peta.
- Rack3DView menerima prop `totalU` (default 42, dinormalisasi ke daftar yang diizinkan) dan
  mengeset `RACK_TOTAL_U` di baris pertama onMounted. Semua geometri, nomor rail, opsi slot,
  free-U, aria-label, dan teks loading memakai nilai itu. Parent memberi `:key` berisi id+sizeU
  supaya scene dibangun ulang saat ukuran berubah.

DUA JEBAKAN YANG KETEMU SAAT KERJA INI
1. `const RACK_TOTAL_U = 42` di module scope TIDAK bisa di-assign ulang - compiler Vue menolak
   (ILLEGAL_REASSIGNMENT). Harus `let`.
2. Sebuah patch script saya gagal menulis deklarasi prop (`defineProps` masih versi lama) padahal
   build sukses. Akibatnya `props.totalU` undefined -> 42 -> badge "40U Free" pada rack 19U.
   Yang membongkarnya adalah aria-label "3D view of a undefinedU network rack". Pelajaran: setelah
   patching blok deklarasi, grep deklarasinya - build hijau tidak membuktikan patch tertulis.

UJI (browser 1200x760, rack uji dibuat lalu dihapus lagi)
- TEST-19U: aria 19U, badge 17U Free (19-2), kabinet pendek; header "19U · 1.00 m cabinet".
- TEST-27U: aria 27U, badge 25U Free, kabinet lebih tinggi.
- RACK A (42U, 12 switch): aria 42U, badge 28U Free (42-12-2), 12 baris inventory - tidak regresi.
- Data akhir: RACK A (42U, 12 switch) + Rack D (42U, 0 switch). Build exit 0.
### Badge Ukuran di Marker Tidak Lagi Ikut Bergeser Saat Hover (2026-11-15)

Laporan HIRO: "pada mark icon di map ketika hover tulisan 42u nya bergeser ke bawah".

Sebab: badge `42U` diletakkan di DALAM `.ap-rack-body`, dan elemen itu yang di-scale 1.1 saat
hover (`.ap-rack-marker:hover .ap-rack-body { transform: scale(1.1) }`). Karena badge di-anchor ke
-bottom, pembesaran itu mendorongnya turun ~2 px.

Fix: badge dipindah keluar dari `.ap-rack-body`, jadi sibling di dalam `<button>` (button sudah
`position: absolute` sehingga tetap jadi containing block, dan posisinya persis sama). Scale hover
hanya menyentuh body, jadi badge tidak bisa bergeser lagi.

UPDATE (permintaan HIRO): isi badge di marker diganti dari ukuran (`42U`) menjadi NAMA rack
(`RACK A`, `Rack D`), dipotong dengan `max-w-[7rem] truncate` supaya marker bertetangga tidak
saling tumpuk. Chip ukuran tetap ada di header modal detail rak.

UKUR (browser 1200x760): rect badge sebelum hover [462,377,31,16] dan sesudah [462,377,31,16] -
identik; parent badge sekarang `ap-rack-marker`, bukan `ap-rack-body`. Catatan: animasi hover
di-scale dimatikan di browser harness ini (prefers-reduced-motion: reduce), jadi buktinya struktural
- transform pada body tidak mungkin lagi mengenai badge. Build exit 0.
### Panel OTB NETVEL Sebagai Isi Default Tiap U (2026-11-15)

HIRO: "saya mau secara default tiap u atas ada 1 unit OTB netviel seperti ini" (foto plate 1U hitam
dengan garis oranye bergelombang dan tulisan NETVEL di kanan).

UPDATE (koreksi HIRO): "maksud saya 1 buah aja OTB nya dan letaknya paling atas. tulisan nya bukan
NETVEL tapi NETVIEL" -> hanya SATU panel per rak, diletakkan di U paling atas yang kosong (biasanya
U42), dan wordmark diganti NETVIEL. Versi pertama (satu panel per U) terlalu ramai dan salah arti.

IMPLEMENTASI (Rack3DView.vue)
- `createOtbFaceTexture()` menggambar plate 1U: gradient hitam, garis highlight di tepi atas,
  gelombang oranye (naik di ~47% lalu rata ke kanan), wordmark NETVEL miring di kanan, dua sekrup.
- `buildOtbPanels()` dipanggil dari `rebuildRackEquipment()` setelah brush cable bar: SATU panel di
  U tertinggi yang kosong (dilewati kalau U-nya dipakai UPS/switch atau brush cable bar; kalau rak
  penuh, tidak ada panel).
- Panel = isi visual saja: tidak masuk switchesData, tidak muncul di Rack Inventory, dan TIDAK
  mengurangi/menambah angka free-U. Tidak ada hitbox, jadi tidak ikut hover tooltip.
- Material pakai array per sisi BoxGeometry (px,nx,py,ny,pz,nz) supaya tekstur NETVEL hanya di muka
  depan; sisi lain tetap logam gelap.

PENYESUAIAN TAMPILAN setelah lihat hasilnya di browser: oranye dibuat "printed" (#e2600c) tanpa
shadow/bloom dan plate dibuat lebih terang dari interior kabinet. Alasannya: panel ini diulang di
puluhan U, jadi glow membuat seluruh rak tampak seperti garis lampu oranye berulang - jauh lebih
ramai daripada plate aslinya.

VERIFIKASI: RACK A 42U (12 switch) -> probe sementara pada dynamicEquipmentGroup melaporkan tepat
satu group ber-kind 'otb' di U42 (lalu probe dihapus); switch tetap di U03..U25; badge tetap
28U Free. Build exit 0.
### Add Switch: Auto-Assign ke U Kosong di Bawah OTB + Benar-Benar Tersimpan (2026-11-15)

Dua permintaan HIRO: "saat user tambah switch pastikan add nya dibawah OTB jangan ke atas, pokoknya
ketika add auto assign ke U yang kosong jangan menimpa U yang sudah ada isi" dan "perbaiki juga
ketika switch yang saya tambahkan menghilang semua ketika modal ditutup-buka".

1. ALOKASI SLOT. `buildOtbPanels()` menyimpan `otbSlotU` (U tempat plate NETVIEL dipasang) dan
   `getFreeSlots()` mengecualikan slot itu di samping slot yang sudah terisi UPS/switch. Tombol
   "Add Cisco 1U Switch" sekarang memilih `Math.min(...freeSlots)` = U kosong PALING BAWAH di atas
   UPS, jadi perangkat baru selalu masuk di bawah plate OTB dan tidak pernah menimpa U berisi.
   Aturan pemilihan lama ("cari U yang punya jarak 1U") dibuang karena bisa melompat ke atas OTB.

2. HILANG SETELAH MODAL DITUTUP-BUKA. Penyebabnya: switch yang ditambahkan hanya hidup di
   `switchesData` komponen, sedangkan isi rak dibaca ulang dari register setiap modal dibuka.
   Sekarang komponen meng-emit `save-switch` (id null = create) dan halaman yang memanggil
   `apiAddNetworkSwitch`, lalu me-refresh detail rak sehingga daftar di canvas = isi database.
   Edit hostname/IP (debounce 700 ms) dan pindah slot (langsung) juga di-emit dengan id register,
   jadi perubahan nama tidak lagi hilang. Kalau API menolak, halaman mengembalikan canvas ke isi
   register dan menampilkan toast error.

3. SELEKSI TIDAK MELOMPAT. Setelah create, baris lokal ber-id negatif diganti baris register
   ber-id positif. `applySwitches()` dulu jatuh ke baris pertama; sekarang ia mengikuti HOSTNAME
   perangkat yang sedang dipilih, jadi editor tetap menunjuk switch yang baru ditambahkan.

VERIFIKASI (browser, RACK A 42U, 12 switch awal, OTB di U42):
- Add #1 -> "Adding SW-EDGE-13 (10.10.10.11) at U04", POST tersimpan (id 22, posisi U04).
- Tutup modal lalu buka lagi -> baris "U04 SW-EDGE-13 10.10.10.11" masih ada.
- Add #2 -> U06 (melewati U04/U05 yang terisi), Add #3 -> U08. Tidak pernah menimpa.
- Rename lewat input hostname -> PUT tersimpan di register (terbukti dari GET).
- Setelah add, editor tetap menampilkan switch baru (SW-EDGE-15), bukan baris pertama.
- Data uji sudah dihapus; register kembali 12 switch (BTCAP004 + DUMMY-SW-01..11).
### Setting HUD (UPS + Telemetry) Tersimpan Per Rak (2026-11-15)

Laporan HIRO: UPS yang ditambah/dihapus dan setting telemetry reset setiap modal ditutup-buka, di
semua rak. Penyebabnya: `upsModel`, `upsSerial`, `isDoorOpen`, `areSidesVisible`, `isTrafficRunning`,
`trafficIntensity` dan auto-orbit hanya variabel lokal komponen, jadi hilang setiap remount.

Solusi: simpan per rak di database, sebagai satu kolom JSON.
- API: `NetworkRack.HudSettings` (nvarchar(max), default '') + migrasi `20261115070305_AddRackHudSettings`;
  endpoint baru `PUT /api/network/floor-maps/{floorId}/racks/{rackId}/hud-settings` body `{ settings }`
  (max 4000 karakter); `hudSettings` ikut di GET detail dan ToDto.
  Blob JSON sengaja opaque: menambah toggle di HUD tidak perlu migrasi lagi.
- Web: prop `hudSettings` + emit `save-settings` (debounce 400 ms) dari Rack3DView; halaman memanggil
  `apiSaveRackHudSettings` lalu memperbarui `selectedRackDetail.hudSettings` supaya buka-ulang tidak
  perlu GET tambahan. Saat mount, `parseHudSettings` membekukan nilai SEBELUM geometri dibangun
  (upsModel menentukan tinggi UPS), lalu `applyStoredHudSettings` memutar ulang door/sides/traffic/
  orbit/intensity lewat handler tombol yang sama supaya label + warnanya ikut benar.
- `types/index.ts`: `hudSettings?` di `NetworkRack` + alias `NetworkRackDetail = NetworkRack`
  (alias ini sebelumnya TIDAK ADA padahal diimpor halaman - typecheck lolos karena build Nuxt tidak
  menjalankan tsc).

Hint di tab Telemetry juga diterjemahkan ke bahasa Inggris (`#view-rack` hint block).

VERIFIKASI (browser, RACK A): set UPS 5000VA + S/N TEST-SN-1234, buka pintu, pause traffic,
intensity 40% -> GET detail berisi JSON tersebut -> tutup & buka modal -> UPS 5000 masih aktif,
S/N masih TEST-SN-1234, pintu "Open (Click to Close)", traffic "Paused", intensity 40%.
UPS "None" juga bertahan (badge jadi 30U Free). Default rak dikembalikan: 3000VA / AS2408190442 /
pintu tertutup / traffic aktif / 75%.
### Switch Baru Masuk ke U Kosong PALING BESAR (2026-11-15)

HIRO: "setiap tambah switch baru assign ke nomor u yang paling besar dan kosong".

Perubahan: alokasi di tombol "Add Cisco 1U Switch" dibalik dari `Math.min(...freeSlots)` menjadi
`Math.max(...freeSlots)`. `getFreeSlots()` tetap mengecualikan U berisi UPS/switch DAN slot plate
OTB, jadi rak terisi dari atas ke bawah dan switch baru selalu mendarat tepat DI BAWAH plate OTB
(plate-nya tetap di U paling atas), tidak pernah menimpa U yang sudah berisi.

VERIFIKASI (RACK A 42U, OTB di U42): Add #1 -> "Adding SW-EDGE-13 (10.10.10.11) at U41",
Add #2 -> U40. Keduanya tersimpan di register (U41/U40) dan terlihat di 3D tepat di bawah plate OTB.
Data uji dihapus lagi (204), register kembali 12 switch. Build exit 0.
### Add Switch Tidak Lagi Menimpa U Cable Management (2026-11-15)

HIRO: "ketika add switch baru jangan menimpa u cable menagement".

Sebab: brush cable bar digambar di U tepat DI BAWAH setiap switch, tapi `getFreeSlots()` hanya
mengecualikan U yang berisi device + slot OTB. Jadi U yang sedang dipakai bar dianggap kosong dan
switch baru bisa ditaruh di situ (bar hilang, device menimpa).

Fix: helper baru `getCableBarSlots()` (U di bawah tiap switch yang tidak terisi device) dipakai oleh
DUA tempat sekaligus - `getFreeSlots()` dan `buildOtbPanels()` - supaya alokasi dan rendering tidak
mungkin berbeda pendapat. Slot bar kini ikut "terpesan".

Konsekuensi yang wajar: switch baru otomatis dapat jarak 1U di bawahnya (bar-nya), sama seperti pola
11 dummy switch yang sudah ada.

VERIFIKASI (RACK A, OTB U42): Add #1 -> U41, #2 -> U39 (U40 = bar milik U41, dilewati),
#3 -> U37. Tidak ada bar yang tertimpa. Data uji dihapus (204), register kembali 12 switch.
Build exit 0.
### Environment 3D Diterangkan (2026-11-15)

HIRO: "bisa terangkan lagi environtment nya agar tidak gelap banget".

Root cause kenapa sebelumnya gelap: material kabinet metalik (metalness tinggi) hampir tidak punya
respons difus, jadi tanpa environment map ia hanya menangkap dua directional light dan selalu tampil
hitam - menaikkan intensitas lampu tidak menolong, malah lantai yang jadi banjir hijau.

Yang diubah (Rack3DView.vue):
- Image-based lighting: `PMREMGenerator` + `RoomEnvironment` -> `scene.environment`. Ini yang benar-
  benar menerangkan body kabinet karena metal memantulkan environment.
- `scene.background` 0x06090f -> 0x0c121c (dan CSS backplate ikut), exposure 1.18 -> 1.32.
- Lampu di-rebalance supaya tidak dobel terang: hemi 0.75 -> 0.55, key 1.85 -> 1.9,
  rim aksen 0.9 -> 0.5 (ini yang dulu membanjiri lantai dengan hijau), plus `faceWash` directional
  putih dari sisi kamera 0.55 supaya muka kabinet kena cahaya.
- Lantai 0x090d16/roughness 0.25/metalness 0.75 -> 0x131c29/0.55/0.35 (tidak lagi seperti cermin
  hitam); warna grid 0x2f425e/0x1b2739 supaya ruangan terbaca.

VERIFIKASI (browser, RACK A, 1200x820): Angled dan Front view - lantai + grid ruangan terlihat,
body kabinet biru-abu bukan hitam, baris switch & plate OTB terbaca, tidak ada lagi genangan hijau.
Build exit 0. State HUD rak dikembalikan ke default (pintu tertutup, 3000VA, traffic aktif, 75%).
### Haze di Depan Switch/OTB Setelah Env Map (2026-11-15)

HIRO: "sepertinya fog lighting terlalu kuat saat zoom ke area switch / otb". Tidak ada `scene.fog`
di komponen - yang terlihat sebagai kabut adalah PANE KACA PINTU.

Sebab: kaca `MeshPhysicalMaterial` memakai reflectivity 0.9 + clearcoat 1.0, dan setelah scene
dapat environment map ia memantulkan seluruh ruangan yang terang. Saat kamera zoom ke switch/OTB,
pantulan itu menutupi hampir seluruh viewport dan terbaca sebagai kabut.

Fix (hanya kaca, tidak menyentuh lampu ruangan):
`envMapIntensity: 0.22`, `reflectivity: 0.9 -> 0.55`, `clearcoat: 1.0 -> 0.6`.

Catatan tuning: `scene.environmentIntensity` SEMPAT diturunkan ke 0.72 dan hasilnya body kabinet
kembali hitam (metal memang hampir 100% bergantung pada environment). Nilai itu dibatalkan - env
tetap 1.0, dan lampu dinaikkan sedikit sebagai kompensasi (hemi 0.85, key 2.15, faceWash 1.0,
rim 0.6).

VERIFIKASI (browser): Close-Up Ports - permukaan switch dan plate OTB tajam, celah antar U gelap
bersih, tidak ada lagi selubung abu-abu; Angled view tetap seterang versi yang HIRO setujui.
Build exit 0. State HUD RACK A dikembalikan ke default.
### Highlight Wash-Out Saat Zoom ke Switch/OTB (2026-11-15)

HIRO: "lighting terlalu terang ketika saya zoom switch dan otb nya, jadi warna nya pudar".

Sebabnya BUKAN intensitas lampu ruangan, tapi REFLEKSI ENVIRONMENT pada material perangkat:
chassis switch metalness 0.82/roughness 0.36 dan port metal metalness 0.92/roughness 0.25. Dengan
environment map, metal sehalus itu jadi cermin; saat kamera zoom, pantulan ruangan memenuhi chassis
dan warnanya pudar ke abu-abu terang. Ditambah `frontFillLight` (PointLight) yang dekat hardware,
yang jatuh 1/r^2 - makin dekat makin panas.

Yang diubah:
- `matSwitchChassis` envMapIntensity 0.42, `matPortMetal` 0.35, `matScrewChrome` 0.4 (kaca pintu
  sudah 0.22 dari perbaikan sebelumnya).
- `frontFillLight`: 1.35 -> 0.55, distance 5.2 -> 6.5, posisi z 1.45 -> 1.6, decay 1.2.
- `faceWash` 1.0 -> 0.7, `toneMappingExposure` 1.32 -> 1.18 (ACES sudah aktif).
- Body kabinet (matRackSteel/matRackTrim) SENGAJA dibiarkan env penuh: sempat dicoba 0.7 dan
  body langsung hitam lagi - kecerahan yang HIRO setujui bergantung pada env di material itu.

VERIFIKASI (browser): Close-Up Ports - chassis gelap kebiruan, LED hijau tetap pekat, port strip
tidak lagi melebur jadi pita putih, celah antar U bersih. Angled view tetap terang.
Build exit 0.
### Redupkan Saat Zoom dengan Pintu Terbuka (2026-11-15)

HIRO: "ya terlalu terang saat di zoom posisi pintu terbuka".

Pintu terbuka = kamera melihat langsung ke interior yang disinari `frontFillLight` (PointLight di
depan rak, z 1.6) + environment map. Kombinasi itu yang membuat baris switch menyala berlebihan
justru pada zoom dekat.

Setelan akhir (Rack3DView.vue):
- `renderer.toneMappingExposure` 1.32 -> 1.05 (ACES tetap aktif, jadi highlight roll-off).
- `frontFillLight` intensitas 1.35 -> 0.2, distance 6.5, decay 1.2 (sebelumnya 1/r^2 penuh).
- `faceWash` 1.0 -> 0.55.
- envMapIntensity perangkat: chassis 0.42, port metal 0.35, sekrup 0.4, kaca pintu 0.22.
- Body kabinet tetap env penuh supaya tidak balik hitam.

Dua tuas yang tersisa kalau masih perlu disetel: `toneMappingExposure` (global, 1.05 sekarang) dan
warna `ledMat` (LED strip, sekarang putih murni 0xffffff).

VERIFIKASI (browser, RACK A, pintu Open + preset Close-Up Ports): chassis navy gelap, LED cyan
terlihat tapi tidak menyilaukan, port strip tidak melebur, celah antar U hitam bersih. Build exit 0.
### Silau di Body Switch & OTB: Material Jadi Biang Keladi (2026-11-15)

HIRO: "masih silau dibagian body switch dan otb".

Setelah diukur, TIDAK ada pixel yang clip (max luminance: OTB 156, baris switch 192, frame 98 dari
255). Jadi kesilauannya bukan over-exposure, tapi HIGHLIGHT SPECULAR di permukaan metal + strip aksen
yang menyala.

Setelan akhir:
- `matSwitchChassis`: roughness 0.36 -> 0.6, metalness 0.82 -> 0.5, envMapIntensity 0.32
  (sebelumnya kilau key light menggambar pita terang di seluruh chassis).
- `matPortMetal`: warna 0x94a3b8 -> 0x64748b, roughness 0.45, metalness 0.7, env 0.25.
- `matCiscoTeal` (strip aksen): emissive 0.25 -> 0.08, roughness 0.45.
- OTB: matBody roughness 0.68/metalness 0.35/env 0.3; matFace roughness 0.62/metalness 0.18/env 0.3.
- `keyLight` 2.15 -> 1.7 ; exposure 1.05 ; frontFillLight 0.2 ; faceWash 0.55.

HASIL UKUR (Close-Up Ports, pintu terbuka, crop area canvas): mean 59.2 -> 57.1, p95 180 -> 162,
0 pixel > 230. Build exit 0.

Tuas yang tersisa kalau masih silau: warna `ledMat` (LED strip, masih putih murni 0xffffff) dan
`toneMappingExposure` (global).
### Hilangkan Efek Silau di Body Switch & OTB (2026-11-15)

HIRO: "masih silau, bisa coba hilangkan efek silau nya? ketika pintu dibuka".

Akar masalahnya bukan lampu ruangan, tapi TIGA permukaan yang saling menumpuk terang di depan
kamera saat pintu terbuka:
1. Deretan 48 port metal per switch - 48 bidang abu-abu terang berjajar, itulah yang terbaca sebagai
   pita menyilaukan melintang di body switch (dibuktikan dengan crop + vision: yang terang memang
   port, bukan LED).
2. LED instanced (MeshBasicMaterial, unlit) memakai warna neon apa adanya: 0x10ff70 / 0xffaa00 /
   0x00f0ff - jadi pixel paling terang di layar.
3. Strip aksen atas tiap switch memakai warna accent penuh.

Keputusan: buat permukaan perangkat praktis MATTE (tidak ada specular untuk dipantulkan), dan turunkan
warna emisif/LED. Semua di `Rack3DView.vue`:
- matSwitchChassis roughness 0.36 -> 0.88, metalness 0.82 -> 0.12, env 0.12
- matSwitchBezel 0.8 / 0.2 / env 0.15
- matPortMetal color 0x94a3b8 -> 0x39424e, roughness 0.9, metalness 0.15, env 0.05
- matCiscoTeal color accent*0.38, emissive accent*0.12 @0.04, roughness 0.7
- OTB matBody roughness 0.9 / metalness 0.08 / env 0.12 ; matFace 0.82 / 0.05 / env 0.12
- ledMat 0xffffff -> 0xc9d6e8 ; COLOR_GREEN_ON 0x10ff70 -> 0x0a9c45, AMBER 0xffaa00 -> 0xa06a00,
  CYAN 0x00f0ff -> 0x008fa0
- keyLight 2.15 -> 1.7, exposure 1.05, frontFillLight 0.2, faceWash 0.55

VERIFIKASI UKUR (Close-Up Ports, pintu terbuka, crop baris switch): p95 luminance 162 -> 125,
pixel >200 dari 2.57% -> 0.31%, tidak ada pixel clip. Build exit 0.
### Tampilan Switch Cisco: LED Kuning & Biru (2026-11-15)

HIRO minta tampilan switch mengikuti foto Catalyst 2960-X asli: "led yang berkedip-kedip ada di
bagian kuning dan biru".

Perubahan di `Rack3DView.vue`:
- PALET LED diganti total: `COLOR_GREEN_ON` sekarang KUNING 0xffc21a (aktivitas port), `COLOR_AMBER_ON`
  orange 0xff8a00 (port PoE), `COLOR_CYAN_ON` BIRU 0x3d8bff (LED status kiri + uplink SFP+), plus
  `COLOR_CYAN_DIM` untuk keadaan mati/berkedip. Nama konstantanya sengaja dipertahankan supaya
  animate loop tidak perlu diubah besar-besaran.
- POSISI LED PORT dipindah: dulu satu LED di atas/bawah tiap port, sekarang jadi STRIP 12 LED kuning
  di bawah setiap grup 12 port (persis pola faceplate asli), plus base plate gelap 0x1d1708.
  Jumlah instance tetap 57 per switch (5 status + 48 port + 4 SFP) sehingga alokasi InstancedMesh
  dan `ledStates` tidak berubah.
- LED status kiri (5 buah) jadi biru, satu orange (sys===4).
- Warna faceplate: bezel 0x1b2129 -> 0x2c333b, chassis 0x2d3540 -> 0x39424c (abu graphite seperti asli).
- Strip aksen hijau di tepi atas tiap switch DIHAPUS (sekarang metal biasa); hanya switch yang
  sedang dipilih yang diberi warna amber 0xfbbf24.

VERIFIKASI: dua frame berjarak 0.4 s di area canvas berbeda 8440 px (3.45%) - LED benar-benar
berkedip. Crop satu switch menunjukkan 4 grup port dengan strip kuning di bawahnya + LED biru di
kiri. Mint-green stripe sudah tidak ada lagi. Build exit 0.
### Faceplate Cisco 2960-X: Layout Ulang Sesuai Foto HD (2026-11-15)

HIRO: "masih kurang mirip, ini gambar yang lebih hd". Faceplate switch dibangun ulang mengikuti
referensi foto Catalyst 2960-X 48 port:

Tata letak baru di dalam `buildSwitch` (Rack3DView.vue):
- Lebar faceplate dibagi: blok kiri 0.072 m (services), area port, blok kanan 0.052 m (uplink).
- 4 GRUP x 12 PORT (2 baris x 6 kolom) dengan jarak antar grup 0.0072 m, tiap grup punya frame
  terangkat sendiri (matSwitchGroupFrame).
- PITA LED KUNING di bawah tiap grup (matLedBand) - LED port yang berkedip ditempatkan di dalam pita
  ini, 12 per grup, jadi terbaca sebagai strip seperti aslinya.
- Blok kiri: 2 RJ45 terisolasi + 2 port console + tombol mode + 5 LED status biru + badge hostname/IP
  kecil di sudut bawah.
- Blok kanan: 4 SFP+ cage dalam susunan 2x2 + kolom 4 LED status (2 berkedip biru) + kabel fiber
  untuk dua cage teratas.
- Top rail lebih terang (matSwitchTopRail) dengan TEKSTUR CETAK `createSwitchTopLabelTexture`:
  wordmark CISCO, "LAN BASE", label rentang port (1x/12x/13x/24x/25x/36x/37x/48x) di atas tiap grup,
  dan "Catalyst 2960-X Series" di kanan. Transparan supaya metalnya tetap terlihat.
- Tone: bezel 0x2a3340, rail 0x3f4a56, frame grup 0x232b34 (lebih gelap dari plate, seperti recess
  asli), pita LED 0x8a7420.
- `LED_COUNT_PER_SWITCH` naik 57 -> 61 (48 pita + 4 SFP + 5 status kiri + 4 status uplink).

VERIFIKASI: dua frame 0.4 s berbeda 1201 px (0.49%) - LED masih berkedip; terukur 2871 px kuning
(pita) di area switch. Build exit 0.
### Label Faceplate Dihapus + LED Status Pindah ke Bawah Port (2026-11-15)

HIRO: "hapus saja label cisco yang di kiri bawah ... led biru dan orange yang di atas kiri, pindahkan
ke bagian bawah port".

- Badge (model + hostname + IP) yang menempel di kiri bawah faceplate DIHAPUS TOTAL, termasuk sisa
  dead code-nya: `switchBadgeRefs` (Map + clear + set + blok refresh di `updateSingleSwitch3DLabel`)
  dan fungsi `createCiscoBadgeTexture` (53 baris). Grep akhir: 0 referensi untuk keduanya.
  `updateSingleSwitch3DLabel` tetap hidup karena masih memperbarui userData hitbox.
- 5 LED status (4 biru + 1 orange) dipindah dari tepi atas kiri ke baris pita port: `ly = bandY`,
  x mulai -halfW + 0.012 dengan pitch 0.0078.

VERIFIKASI: build exit 0; browser - canvas render normal (tanpa error), crop satu switch menunjukkan
kiri bawah bersih tanpa label dan LED biru/orange sejajar pita kuning.
### Port Square + LED Segitiga Hijau/Amber Acak (2026-11-15)

HIRO: "port buat bentuk square. lalu led pada bagian blok kuning buat random blink warna hijau dan
amber. bentuk lednya adalah segitiga sudut keatas untuk urutan 1, segitiga sudut kebawah untuk urutan
ke 2, begitu seterusnya sampai urutan led ke 48".

- GEOMETRI LED diganti dari box kecil menjadi SEGITIGA: `ledGeo` sekarang `THREE.ShapeGeometry` dari
  Shape 3 titik (`LED_TRI = 0.0034`). Satu geometry dipakai semua instance; orientasi dibalik lewat
  `dummyObj.rotation.z` = 0 (apex atas) atau Math.PI (apex bawah).
- URUTAN: di loop pita kuning, `portOrder = g * 12 + i` (0..47) -> rotation.z = portOrder % 2 === 0 ?
  0 : Math.PI. Jadi LED order 1 menghadap atas, order 2 ke bawah, bergantian sampai 48.
  PENTING: `dummyObj` dipakai bersama, jadi setiap penempatan LED lain (status/SFP) WAJIB reset
  rotation.z = 0, kalau tidak orientasinya ikut segitiga terakhir.
- WARNA: palet port jadi HIJAU 0x35e05f / AMBER 0xffb020 (dim 0x0b3a1c / 0x3d2600). Initial acak:
  `isPoEPort = isActive && Math.random() < 0.45`. Di animate, warna DIUNDI ULANG setiap kali LED
  menyala (`if (isOn && !state.isOn) state.isAmber = Math.random() < 0.45`), jadi blink acak baik
  ritme maupun warna. Status ditandai `state.isOn`.
- PORT SQUARE: `portSide = colPitch * 0.78` dipakai untuk lebar DAN tinggi housing/cavity; baris port
  jadi `rowY = [chassisHeight * 0.17, -chassisHeight * 0.13]` supaya dua bujur sangkar tetap muat;
  tinggi frame grup dihitung dari `(rowY[0] - rowY[1]) + portSide + 0.005`.

VERIFIKASI: build exit 0; 6 frame berturut-turut pada area faceplate -> hijau ~4.3-4.6k px dan amber
~4.4-4.7k px (seimbang, jadi kedua warna benar-benar berkedip acak). Screenshot close menunjukkan
port bujur sangkar dan pita LED berbentuk zigzag segitiga atas-bawah.
### LED Uplink di Bawah Port + Kolom LED Kanan Dihapus (2026-11-15)

HIRO: "4 port paling kanan buat led nya dibawah port. ada 4 led yang merepresentasikan ke 4 port
tersebut. hapus saja 4 led vertikal yang paling pinggir kanan".

- LED tiap SFP+ cage yang tadinya MENEMPEL DI ATAS cage dihapus dari loop cage.
- Kolom 4 LED vertikal di tepi paling kanan (status column) DIHAPUS TOTAL.
- Gantinya: 4 LED dalam satu BARIS HORIZONTAL di bawah blok cage SFP (`uplinkLedSpan = 0.036`,
  x mulai halfW - 0.044, y = bandY selevel pita kuning), satu LED mewakili satu port uplink.
  Dua pertama menyala biru (link aktif), dua sisanya off.
- `LED_COUNT_PER_SWITCH` turun 61 -> 57 (48 pita + 4 uplink + 5 status).

VERIFIKASI: build exit 0; zoom 2x pada baris switch menunjukkan 4 titik LED di bawah cage SFP dan
tepi kanan faceplate bersih tanpa kolom LED.
### LED SFP Tepat di Bawah Tiap Cage, Blink Port 1 & 3 (2026-11-15)

HIRO: "perbaiki posisi nya, 2 led tepat di bawah 2 port sfp. yang blink port 1 dan 3" -> dikonfirmasi
lewat pertanyaan: 4 LED, masing-masing tepat di bawah 1 cage SFP (2x2), yang blink hanya port 1 dan 3.

- Cage SFP dibuat sedikit lebih pendek (0.0110) dan barisnya dipisah sendiri (`sfpY =
  [chassisHeight * 0.19, -chassisHeight * 0.14]`) supaya tiap cage punya ruang untuk LED di bawahnya.
- LED ditempatkan DI DALAM loop cage pada `sy - 0.0068`, x = sx (persis di tengah cage di atasnya).
  Nomor port row-major: 1 = kiri-atas, 2 = kanan-atas, 3 = kiri-bawah, 4 = kanan-bawah.
  `blinks = portNo === 1 || portNo === 3` -> hanya LED kolom kiri yang berkedip biru.
- Baris 4 LED horizontal yang dibuat pada ronde sebelumnya DIHAPUS (digantikan penempatan per cage).
- Jumlah LED tetap 57.

VERIFIKASI: zoom ekstrem menunjukkan 2x2 cage dengan satu segitiga LED tepat di bawah tiap cage;
diff dua frame pada area SFP (x 800-900) berubah 48 px -> LED port 1 & 3 memang berkedip.
### UPS: Badge & Layar Merah -> Biru (2026-11-15)

HIRO: "screen ups merah ganti biru".

Yang merah di UPS ternyata BUKAN layar LCD-nya (LCD-nya memang sudah biru-gelap) melainkan BADGE
persegi di kiri layar, `matApcRed` 0xdc2626 (warna brand APC).

- `matApcRed` diganti nama jadi `matUpsBadge` dengan warna biru 0x1d4ed8, emissive 0x1e3a8a @0.28.
- Palet layar LCD dibuat biru penuh dan TIDAK lagi mengikuti warna accent tema:
  border '#3b82f6', header '#93c5fd', baris status '#a5f3fc', teks "ONLINE // GREEN MODE" diganti
  "ONLINE // NORMAL" (label lama menyebut GREEN padahal layarnya biru).
- Bar hijau di bawah LCD dibiarkan (indikator online), bukan bagian dari layar.

VERIFIKASI: screenshot Bottom UPS - badge kiri dan seluruh layar biru, tidak ada merah tersisa.
### LED SFP yang Berkedip: Port 1 & 2 (2026-11-15)

HIRO: "ganti led sfp yang kedip no 1 dan 2".

- `blinks = portNo === 1 || portNo === 2` (sebelumnya 1 dan 3). Nomor port row-major: 1 = kiri-atas,
  2 = kanan-atas, 3 = kiri-bawah, 4 = kanan-bawah. Jadi sekarang LED di bawah dua cage BARIS ATAS
  yang berkedip biru, dua baris bawah tetap mati.

VERIFIKASI: diff 3 frame pada area SFP (x 800-900) berubah 44 px; zoom ekstrem memperlihatkan LED di
bawah dua cage baris atas menyala/mati bergantian sedangkan dua LED baris bawah gelap.
### Drawer Rack Hardware & Rack Inventory Bisa Di-Collapse (2026-11-15)

HIRO: "saya mau sidebar rack hardware dan rack inventory memiliki fitur collapsible".

Kedua drawer di Rack3DView (kiri `#control-panel`, kanan `#inventory-panel`) sekarang punya tombol
chevron di header untuk menutup, dan tombol handle kecil di tepi canvas untuk membuka lagi. State
disimpan di localStorage `rack3d.drawers` = {"left":bool,"right":bool}, dipulihkan saat mount.

CATATAN PENTING (kenapa drawer DISEMBUNYIKAN, bukan mengecil jadi rail sempit):
Kotak drawer ini position:absolute; percobaan mengecilkan lebar lewat `w-[68px]`, `w-16`, bahkan
`style="width:68px !important"` TIDAK berpengaruh - computed width tetap 320px (hanya `display` dan
properti non-layout seperti background yang berubah). Yang berhasil: `v-show` (display:none) dan
tombol handle. Jangan buang waktu mengulang percobaan lebar itu.

- Tombol collapse: chevron di header tiap drawer (`title="Collapse panel"`).
- Saat collapsed: drawer display:none, muncul `<button title="Show rack hardware panel">` (kiri) dan
  "Show rack inventory panel" (kanan) yang menempel di tepi tengah canvas (z-30, glass-panel).
- `#cam-dock` ikut menyesuaikan: `sm:left-0` / `sm:right-0` saat drawer disembunyikan, kembali ke
  `sm:left-[336px]` / `sm:right-[304px]` saat tampil.
- Elemen dengan id (hud-toast, tab-*, view-*, input-*) tetap ada di DOM walau drawer ditutup, jadi
  seluruh script scene yang memakai $('id') tetap bekerja.

VERIFIKASI di browser 1400x900: collapse -> dua drawer display:none, dua handle muncul, dock melebar
penuh, localStorage terisi {"left":true,"right":true}; klik handle -> kembali flex dan localStorage
{"left":false,"right":false}; reload halaman -> state tetap; `#inventory-list` masih berisi 13 kartu
setelah drawer dibuka kembali. Build exit 0.
### Running Light di Grid Lantai 3D (2026-11-15)

HIRO: "animasi seperti running light pada garis-garis lantai nya, warnanya mengikuti aksen theme,
tapi jangan terlalu mencolok, buat yang kreatif".

`GridHelper(16, 32)` diganti dengan plane 16x16 ber-`ShaderMaterial` (`gridFloor`, y=0.0015,
transparent, depthWrite:false, renderOrder 1). Semua di Rack3DView.vue:

- Garis grid digambar di fragment shader dengan `fwidth` -> tebal konstan 1px berapa pun jarak kamera.
  Minor 0.5 m, major 2 m (major lebih terang), warna dasar tetap biru-gelap seperti GridHelper lama.
- DUA sweep bergerak: diagonal (dot(p, normalize(1,0.55))) lebih cepat dan tegak lurusnya
  (dot(p, normalize(-0.5,1))) lebih lambat, saling bersilangan. Bentuk pulsa `exp(-phase*tail)`:
  kepala tajam + ekor panjang, period 7.5 m dan 9.5 m.
- HANYA garis yang menyala saat sweep lewat (glow = lineMask * (0.12 + sweep*1.15)), jadi terbaca
  seperti arus mengalir di jalur kabel lantai, bukan blob cahaya.
- Warna memakai `uAccent` = accentColor theme. Intensitas rendah: kontribusi aksen max ~1.05x pada
  garis, alpha puncak ~0.62, ditambah fade radial (1 - smoothstep(30%,48% ukuran)) supaya tepi plane
  tidak terlihat.
- `uTime` dan `uTraffic` di-update di animate(): kecepatan = 0.4 + trafficIntensity, jadi sweep ikut
  melambat/memudar saat slider Traffic Burst Intensity diturunkan.

VERIFIKASI: dua frame berjarak 1.5 s pada area lantai berbeda 1524 px; screenshot dengan drawer
di-collapse memperlihatkan dua pita diagonal garis aksen yang bergerak, sisa grid tetap redup.
Build exit 0.
### Running Light Grid: Pulse Menyusur Garis + Ikut Aksen Live (2026-11-15)

HIRO: "terlalu nampak terpotong line nya, juga warnanya tidak follow color accent user".

DUA AKAR MASALAH YANG DIPERBAIKI:

1. GARIS TERPOTONG. Sweep sebelumnya melintasi lantai secara diagonal, jadi ia menyalakan potongan
   pendek di titik perpotongan dengan tiap garis -> terlihat seperti garis terpotong. Sekarang pulsa
   berjalan MENYUSUR garis (bukan menyeberanginya):
   - `g = abs(fract(p/0.5 - 0.5) - 0.5) / fwidth(...)` menentukan pixel ini ada di garis mana;
     keluarga garis (vertikal x-konstan vs horizontal z-konstan) dipilih dengan `g.x < g.y`, lalu
     koordinat sepanjang garis itulah yang dipakai untuk fase pulsa.
   - `linePulse()`: gaussian sempit `exp(-t*t*55)` dengan baseline dikurangi (`-0.01`) lalu di-clamp,
     period 6.5 m, offset `hash11(seed)` per garis supaya antar garis tidak seirama. Karena gaussiannya
     turun ke nol di dalam garis, ujung pulsa memudar halus - tidak ada potongan mendadak.
   - Ditambah keluarga kedua yang lebih lambat ke arah berlawanan (bobot 0.28) supaya tidak monoton.
   - Plane grid diperbesar 16 -> 44 m dan lantai dasar 24 -> 64 m; fade horizon `1 - smoothstep(31%..47%)`
     (sekitar 13.6..20.7 m) dan garis minor 0.5 m diredupkan lebih awal (`1 - smoothstep(7,16,r)`)
     supaya tidak moire di kejauhan -> garis sekarang mengalir sampai ujung pandangan, tanpa tepi.

2. WARNA TIDAK IKUT AKSEN. Sebelumnya `--ui-primary` dibaca SEKALI saat mount, jadi ganti warna di
   menu user tidak pernah sampai ke scene 3D. Sekarang ada registry `accentFollowers` +
   `followAccent(fn)`: rim light, glowPlaneMat, `floorLightUniforms.uAccent`, matCiscoTeal
   (color 0.38x + emissive 0.12x) dan glassStripeMat semuanya terdaftar. `refreshAccent()` membaca
   `--ui-primary` lewat probe span dan dipanggil tiap 0.5 s dari animate() (`accentPoll`); kalau nilai
   berubah, semua follower di-repaint.

VERIFIKASI di browser (1400x900, drawer di-collapse):
- Screenshot: grid netral + pulsa aksen menyusur garis dan memudar halus, garis sampai tepi viewport.
- Set `--ui-primary` = rgb(168,85,247) saat modal terbuka -> dalam ~1 detik pulsa lantai, glow bawah
  rack, rim light, mark ikon dan tombol jadi violet, tidak ada sisa hijau di lantai.
Build exit 0.
### Grid Lantai: Breathing Glow (menggantikan running light) (2026-11-15)

HIRO: "hapus saja efeknya floor nya ganti dengan line nya breathing glow dan warnanya mengikuti warna
aksen color yang sedang dipakai user".

- SELURUH kode running light DIHAPUS, bukan disembunyikan: `hash11()`, `linePulse()`, logika
  `alongZ`/`along`/`seed`, dua keluarga pulsa, dan uniform `uTraffic` (tidak dipakai lagi).
  Grep membuktikan 0 sisa referensi `linePulse` / `hash11` / `uTraffic`.
- GANTINYA satu napas global di fragment shader:
  `float breathe = 0.5 + 0.5 * sin(uTime * 1.25 - radius * 0.16);` -> siklus ~5 detik, dengan
  `- radius * 0.16` sebagai delay radial kecil supaya lantai terasa "menarik napas" dari dalam ke
  luar, bukan berkedip serentak.
- Garisnya sendiri yang diberi warna aksen: `lineColor = uAccent * (0.32 + breathe * 0.46)`,
  brightness `color = lineColor * (0.62 + breathe * 0.38) + uAccent * glow * 0.3`, alpha
  `glow * fade` di-clamp 0.6. Minor 0.5 m tetap diredupkan di kejauhan (`1 - smoothstep(7,16,r)`)
  supaya tidak moire; fade horizon `1 - smoothstep(31%..47%)` dari plane 44 m tetap ada, jadi garis
  tidak terpotong.
- Warna tetap LIVE: `uAccent` ada di registry `accentFollowers`, `refreshAccent()` membaca
  `--ui-primary` tiap 0.5 s dari animate().

VERIFIKASI (browser 1400x900, drawer di-collapse, tab di Page.bringToFront - tab background membekukan
rAF dan membuat efek tampak mati):
- Dua frame berjarak 2.4 s: 20.254 px area lantai berubah, p99 kanal hijau garis 93 -> 103 (swell),
  dan tidak ada lagi pulsa yang berjalan.
- `--ui-primary` diubah ke rgb(168,85,247) saat modal terbuka: seluruh garis lantai, glow bawah rack,
  rim light dan tombol jadi violet dalam ~1 detik, tanpa sisa hijau.
Build exit 0.
### Breathing Glow Dipancarkan dari Titik Tengah Rack (2026-11-15)

HIRO: "bisa buat breathe nya dimulai dari titik center rack?"

- Fase napas sekarang di-retard kuat terhadap jarak: `breathe = 0.5 + 0.5 * sin(uTime * 1.25 - radius * 1.6)`.
  1.6 rad/m -> jarak antar crest sekitar 3.9 m, kecepatan rambat 1.25/1.6 = 0.78 m/s, jadi swell
  konsentris benar-benar terlihat bergerak keluar dari kabinet (sebelumnya hanya 0.16 rad/m, praktis
  seluruh lantai bernapas serentak).
- Energi swell diredam saat menjauh: `energy = mix(1.0, 0.42, smoothstep(0.5, 18.0, radius))` dan
  dipakai pada glow, sehingga lantai di sekitar rack bernapas paling kuat.
- `radius` diukur dari pusat plane; `rackGroup` ada di world origin (tidak pernah di-set position-nya)
  dan plane grid juga berpusat di origin, jadi otomatis titik tengah rack.

VERIFIKASI: 3 frame berjarak 1 s di area lantai berubah ~9.900 dan ~8.900 px; profil p99 kanal hijau
per cincin berubah bergantian (mis. cincin ke-6: 92 -> 83 -> 83, cincin ke-8: 106 -> 92 -> 84) yang
menunjukkan pita brightness merambat keluar. Screenshot: garis lantai paling terang di sekitar kaki
rack dan meredup ke tepi. Build exit 0.
### Kenapa Garis Lantai Putih: THREE.Color Tidak Bisa Baca oklch() (2026-11-15)

HIRO: "kok line nya tetap warna putih tidak mengikuti warna aksen?"

AKAR MASALAH (diukur, bukan dugaan): `--ui-primary` di aplikasi ini BUKAN rgb, tapi oklch, mis.
`oklch(0.702 0.183 293.541)` untuk violet dan `oklch(70.2% 0.183 293.541)` dari getPropertyValue.
`new THREE.Color('oklch(...)')` tidak mengerti format itu, TIDAK melempar error, dan meninggalkan
warna default = PUTIH. Jadi seluruh permukaan ber-aksen di Rack3DView (garis lantai, rim light, glow
bawah rack, pita aksen switch, pinstripe pintu) render putih; mengubah aksen pun tidak mengubah apa
pun karena nilainya gagal diparse, bukan karena polling-nya rusak.

KENAPA TES SEBELUMNYA LOLOS: waktu memverifikasi "ikut aksen live", `--ui-primary` saya set manual
ke `rgb(168,85,247)` - string yang bisa diparse THREE.Color. Jalur asli aplikasi (cookie tema ->
appConfig -> oklch) tidak pernah diuji. Pelajarannya: uji lewat jalur yang dipakai user.

PERBAIKAN: resolver 1x1 canvas. `resolveAccentBytes(css)` menuliskan string CSS ke `fillStyle`,
menggambar 1 px, lalu membaca balik byte sRGB lewat getImageData - browser yang mengonversi oklch /
color-mix. Dipakai saat mount dan di `refreshAccent()`:
`accentColor.setRGB(r/255, g/255, b/255, THREE.SRGBColorSpace)`.
`accentRgb`/`accentRgba` yang lama (parse digit dari string oklch -> rgba(0,702,0)) dihapus karena
sudah tidak dipakai di mana pun (0 pemanggil) - HIRO tidak mau dead code.

VERIFIKASI:
- Cookie tema violet + reload (jalur asli user): garis lantai jadi (167,134,254), 291/300 pixel
  lantai paling terang violet-dominan; screenshot memperlihatkan lantai dan glow violet, tidak ada
  garis putih.
- `--ui-primary` diganti ke `oklch(0.72 0.19 150)` saat modal terbuka -> dalam 1.5 s garis jadi
  (44,192,103), 269/300 hijau-dominan (polling live + resolver oklch dua-duanya jalan).
- Cookie dikembalikan ke green default: garis hijau, tampilan konsisten. Build exit 0.
### Rim Light Putih + Grid Original Selalu Terlihat (2026-11-15)

HIRO: "efek pantulan cahaya pada posisi angled view biarkan tetap putih bro jangan ikut warna aksen.
lalu saya mau warna original floor tetap visible jangan hilangkan ketika breathe berjalan ke arah lain".

1. PANTULAN TETAP PUTIH. `rimLight` (DirectionalLight 0.6) yang tampil sebagai sheen/pantulan pada
   angled view TIDAK LAGI ikut aksen: warnanya sekarang tetap `0xdfe9ff` dan `followAccent()`-nya
   dihapus. Catatan penting: sebelum bug oklch diperbaiki, aksen tak terbaca sehingga lampu ini
   praktis putih - jadi permintaan ini mengembalikan tampilan yang dia sudah setujui, bukan ide baru.
   Glow bawah rack, aksen switch dan pinstripe pintu tetap ikut aksen.

2. GRID ORIGINAL TIDAK HILANG SAAT NAPAS. Sebelumnya garis lantai 100% warna aksen dengan alpha
   `glow`, sehingga di lembah gelombang (breathe ~0) garisnya hilang sama sekali dan lantai jadi
   polos. Sekarang dua lapisan dikomposisi terpisah:
   - lapisan dasar netral, selalu terlihat: `baseColor = mix(0x1b2739, 0x2f425e, major)` (warna
     GridHelper lama) dengan `baseAlpha = (minor*0.42 + major*0.62) * fade`;
   - lapisan aksen bernapas di atasnya: `glowAlpha = lineMask * (0.05 + breathe*0.40) * energy * fade`.
   `alpha = baseAlpha + glowAlpha` (clamp 0.85) dan `color = (baseColor*baseAlpha +
   glowColor*glowAlpha) / alpha` (premultiplied blend), jadi warna asli lantai tetap ada di semua fase.

VERIFIKASI (Angled View, drawer di-collapse): dua frame berjarak 1.6 s berbeda 11.879 px di area
lantai (napas tetap jalan); garis grid biru-baja terlihat di seluruh lantai termasuk di area paling
redup; pantulan/sheen lantai dan tepi kabinet putih, tidak hijau. Build exit 0.
### Grid Dasar Putih + Breath Lebih Terang (2026-11-15)

HIRO: "line original nya bisa buat warna putih? lalu warna breathe nya terangkan".

- `baseColor` grid istirahat sekarang PUTIH: `mix(vec3(0.34,0.35,0.37), vec3(0.70,0.72,0.75), major)`
  (sebelumnya biru-baja 0.106/0.153/0.227 -> 0.184/0.259/0.369), alpha dasar tidak berubah
  `(minor*0.40 + major*0.60) * fade`.
- Breath diperkuat: `glowColor = uAccent * (0.55 + breathe * 0.55)` (dari 0.36+0.42) dan
  `glowAlpha = lineMask * (0.08 + breathe * 0.58) * energy * fade` (dari 0.05+0.40).

VERIFIKASI (Angled View, 1400x900): dua frame berjarak 1.8 s berbeda 6.612 px di area lantai;
pixel paling terang di lantai jauh = (198,206,217) putih netral (garis dasar), pixel paling hijau di
dekat rack = (0,220,130) aksen penuh (breath). Screenshot memperlihatkan garis putih menyambung di
seluruh lantai dengan pita aksen hijau yang jelas di sekitarnya. Build exit 0.
### Redesign Lantai (opsi A): Grid Putih Statis + Satu Halo Aksen (2026-11-15)

HIRO: "hmm jelek bro ada saran yang keren?" -> memilih opsi A: "Grid putih tipis statis, aksen hanya
sebagai SATU halo lembut yang mengembang dari kaki rack (bukan menyentuh garis)".

DIAGNOSIS "jelek"-nya: dua sistem warna di elemen yang sama (garis putih + sapuan aksen pada garis
yang sama) = seperti stabilo di atas garis putih, dan napasnya hanya menyalakan potongan garis
sehingga terbaca sebagai bercak. Aturannya sekarang: SATU PERAN PER ELEMEN.

Shadem lantai ditulis ulang (fragment `gridFloor`):
- Grid: putih, statis, tanpa animasi. `lineAlpha = (minor*0.34 + major*0.58) * fade`,
  `lineColor = mix(vec3(0.36,0.37,0.39), vec3(0.82,0.84,0.87), major)`.
- Aksen hanya dua lapis lembut di lantai, TIDAK dikalikan lineMask:
  - kolam tetap di kaki rack: `pool = exp(-radius*radius*1.1) * 0.16`;
  - satu halo mengembang: `phase = fract(uTime/7.0)`, `ringRadius = phase*3.6`,
    `ringWidth = 0.30 + phase*0.75`, `ring = exp(-((radius-ringRadius)/ringWidth)^2) * (1-phase)^2 * 0.34`.
- Komposisi: putih garis DI ATAS halo (`outAlpha = lineAlpha + accentAlpha*(1-lineAlpha)`), jadi halo
  tidak pernah mewarnai garis.
- `breathe`/`energy` pada garis dihapus seluruhnya.

VERIFIKASI (Angled View 1400x900): 3 frame berjarak 2 s - profil hijau per pita jarak berubah
(95 -> 95 -> 107, 89 -> 89 -> 99) menandakan halo merambat keluar; total pixel lantai berubah 8.721
dan 100.920 px. Screenshot: grid putih bersih tanpa warna, satu lingkaran aksen lembut di kaki rack.
Build exit 0.
### Grid Putih Diredupkan Sedikit (2026-11-15)

HIRO: "ya redupkan sedikit grid putih nya".

- `lineAlpha` turun dari `(minor*0.34 + major*0.58)` -> `(minor*0.22 + major*0.42)`.
- `lineColor` turun dari `mix(0.36,0.37,0.39 -> 0.82,0.84,0.87)` -> `mix(0.30,0.31,0.33 -> 0.70,0.72,0.75)`.
- Halo aksen TIDAK disentuh (pool 0.16, ring peak 0.34) - permintaan hanya soal grid.

VERIFIKASI: screenshot angled view 1400x900 - grid putih tetap jelas terbaca tapi tidak lagi
mendominasi lantai, halo aksen di kaki rack tetap terlihat. Build exit 0.
### Screen UPS Jadi Orange Solid, Font Hitam (2026-11-16)

HIRO: "ubah tampilan screen ups jadi warna orang, font nya warna hitam" lalu "ubah warna orange solid
tanpa gradient".

- `createUpsLcdTexture` sekarang: satu `fillRect` penuh `#f97316` (tanpa `createLinearGradient`),
  bezel tipis `#c2410c`, SEMUA teks `#000000` (header, ONLINE // NORMAL, LOAD/BATT, IN/OUT).
- Kunci supaya orange-nya benar: `MeshBasicMaterial({ map: lcdTex, toneMapped: false })`. Tanpa ini
  kurva ACES tone mapping mendesaturasi orange jadi krem pucat - itu yang terjadi pada percobaan
  pertama dengan gradient.
- `matUpsBadge` (blok APC di kiri LCD) ikut jadi `0xf97316` / emissive `0x9a3412` supaya muka UPS
  tetap satu warna; sebelumnya keduanya biru.

VERIFIKASI (Bottom UPS view, 1400x900): zoom panel - bidang orange rata tanpa gradient, teks hitam
terbaca, badge orange senada. Build exit 0.
### Halo Lantai: Lebih Cepat & Radius Lebih Luas (2026-11-16)

HIRO: "animasi breathe dibawah rach percepat dong, perluas juga radiusnya".

- Siklus halo: `phase = fract(uTime / 3.5)` (dari 7.0 s) - dua kali lebih cepat.
- Jangkauan: `ringRadius = phase * 6.5` (dari 3.6 m), `ringWidth = 0.35 + phase * 1.05` (dari 0.30+0.75)
  supaya lingkarannya tetap tipis secara proporsional saat melebar.
- Kolam tetap di kaki rack juga dilebarkan: `exp(-radius*radius*0.55)` (dari 1.1), amplitudo tetap 0.16.

VERIFIKASI (Angled View 1400x900): 4 frame berjarak 0.9 s - pixel lantai berubah 22.586 / 170.387 /
144.291 px per langkah, jadi gerakan jelas terlihat dalam waktu di bawah satu detik. Screenshot:
wash aksen hijau melebar sampai menutupi sebagian besar lantai yang terlihat, grid putih tetap
terbaca. Build exit 0.
### UPS: Strip Hijau Berkedip + Wordmark APC Merah (2026-11-16)

HIRO: "strip hijau pada ups buat blinking bro. lalu square orange dipojok kiri ups ganti jadi tulisan
APC warna merah, design yang bagus".

1. STRIP HIJAU BERKEDIP. Material strip disimpan ke `upsStatusBarMat` (MeshBasicMaterial, transparent,
   toneMapped:false) dan dipulse di `animate()`: `opacity = 0.30 + 0.70*(0.5 + 0.5*sin(upsBlinkTime*3.2))`
   dengan `upsBlinkTime += delta`. Tidak pernah mati total supaya unit tetap terbaca "online".
2. BLOK ORANGE DIGANTI WORDMARK. `matUpsBadge` (box orange 0.044x0.018) dihapus seluruhnya (0 referensi)
   dan diganti plane transparan berisi teks "APC" merah `#d81f26`, font 900 Segoe UI/Arial Black,
   di-stretch 1.08x supaya stance-nya lebar seperti logo asli. Texture dibuat oleh
   `createApcBrandTexture()`, material `MeshBasicMaterial({ map, transparent:true, toneMapped:false })`
   di posisi yang sama (-0.185, totalH/2 - 0.016, 0.013).

VERIFIKASI (Bottom UPS 1400x900): 6 frame berjarak 0.18 s - intensitas hijau strip berosilasi
128.9 -> 92.6 -> 51.0 -> 50.6 -> 92.0 -> 128.9 (berkedip nyata). Zoom muka UPS: wordmark APC merah
bersih di pojok kiri tanpa blok orange, LCD orange solid, strip hijau terang di bawahnya. Build exit 0.
### Wordmark APC Ketutup: Plane Sefield dengan Kotak Louver (2026-11-16)

HIRO: "tek apc nya ketutup".

AKAR MASALAH (dari geometri, bukan dugaan): kotak intake louver kiri dibangun
`BoxGeometry(0.11, totalH*0.76, 0.016)` di `z = 0.005`, jadi muka depannya berada TEPAT di
`z = 0.013` - sama dengan bidang wordmark. Plane tidak punya tebal, sehingga kalah/berebut depth
dengan muka louver dan teksnya hilang. Badge lama lolos karena berupa BOX 0.004 tebal: mukanya di
z = 0.015, jadi menonjol di depan louver.

PERBAIKAN: `apcBadge.position.z` 0.013 -> 0.0165 (3.5 mm di depan muka louver).

VERIFIKASI (Bottom UPS 1400x900): wordmark "APC" merah terlihat utuh di pojok kiri atas muka UPS,
di atas kisi ventilasi kiri, tidak terpotong; LCD orange solid dan strip hijau di tengah tetap utuh.
Build exit 0.
### Update / Ganti Map Floor Plan (2026-11-16)

HIRO: "sekarang saya mau ada fungsi untuk update map / floor plan ada saran yang bagus?" -> memilih opsi
A: ganti gambar di tempat, marker tetap, cache di-invalidate, lalu tawaran "rapikan marker".

BACKEND (`api/Controllers/NetworkFloorMapsController.cs`): endpoint baru
`PUT /api/network/floor-maps/{id}` (Admin, [FromForm] name?, image?). Bedanya dengan POST:
- floor dicari dulu (404 kalau tidak ada); `name` opsional (kirim tanpa file = rename saja);
- gambar opsional: kalau ada, divalidasi sama seperti create (<= 8 MB, hanya PNG/JPEG/WebP lewat
  ImageType()), lalu ImageBytes/ImageContentType diganti;
- setelah SaveChanges, `imageCache.Remove(id)` HANYA kalau gambar diganti - tanpa ini endpoint GET
  image tetap menyajikan gambar lama dari memori (X-Floor-Image-Cache: HIT).
- Marker tidak disentuh sama sekali; koordinatnya fraksi kotak gambar jadi tetap relatif.

FRONTEND:
- `useApi.ts`: `apiUpdateNetworkFloor(id, name, image)` (FormData, PUT).
- `access-point.vue`: tombol ikon `i-lucide-image-up` di tiap tab lantai (kelas `ap-plan-replace`,
  right-8 top-1, sebaris dengan tombol hapus right-1 top-1; teks tab jadi `pr-16`). Modal upload jadi
  dua mode: `replacingId` null = Add, non-null = Update (judul/deskripsi/tombol berubah, nama terisi
  otomatis, gambar boleh kosong dengan catatan "Leave empty to keep the current image").
  Sukses -> `floorImages.delete(id)` (blob lama dibuang), refresh, toast "Floor plan updated" +
  deskripsi "Markers keep their relative positions - drag any marker to realign it."
- `nuxt.config.ts`: 'lucide:image-up', 'lucide:save' ditambahkan ke icon.clientBundle.icons.

VERIFIKASI RUNTIME (bukan statis):
- API: create+GET image (HIT, md5 bc749b) -> PUT gambar B -> GET image MISS md5 8a04c2 (cache benar
  terinvalidasi); rename-only 200 dan md5 gambar tidak berubah; upload file .txt -> 400.
- Marker: floor uji dengan AP-KEEP-1 (0.25,0.35) dan AP-KEEP-2 (0.70,0.60) -> setelah PUT, daftar
  marker IDENTIK (hostname,x,y sama), gambar berubah. Semua floor uji dihapus lagi.
- UI: klik ikon replace -> modal "Update floor plan" nama terisi; file di-set via CDP
  DOM.setFileInputFiles -> submit -> gambar floor itu benar-benar berganti (dicek lewat md5 API).

CATATAN IKON (menghindari salah diagnosa): Nuxt Icon di app ini merender mode CSS mask, jadi span
ikon TIDAK berisi <svg> - `querySelector('svg')` selalu kosong walau ikonnya tampil normal. Cek yang
benar: `getComputedStyle(span).maskImage` berisi `url("data:image/svg+xml,...")`.
### Tombol Update Map Dipindah ke Header (2026-11-16)

HIRO: "mana bro icon updatenya tidak ada".

PENYEBAB: tombolnya ada, tapi saya taruh sebagai ikon `size=xs` variant ghost 16px di pojok tab lantai
(156-176px, latar gelap, tanpa label) - praktis tidak terlihat, jadi wajar dianggap tidak ada. Bukan
masalah bundle ikon; Nuxt Icon di app ini render CSS mask sehingga span tidak pernah berisi <svg>.

PERBAIKAN: ikon di tab DIHAPUS, diganti tombol berlabel "Update map" (icon i-lucide-image-up,
variant soft) di baris header aksi, di kiri "Add AP"/"Add floor plan", aktif hanya kalau ada lantai
terpilih. Padding teks tab kembali `pr-10` karena hanya tombol hapus yang tersisa di tab.

VERIFIKASI: tombol "Update map" terukur di (1127,126) 110x28, enabled, ikon mask terisi; klik ->
modal "Update floor plan" dengan nama "BUILDING 1" terisi otomatis; Cancel menutup modal dan daftar
lantai tetap BUILDING 1 / BUILDING 2. Build exit 0.
### Tombol Update Map di Halaman Network Rack (2026-11-16)

HIRO: "sudah hard refresh masih belum muncul, lalu saya mau tombol updatenya ada di pojok kanan atas
section ini #dashboard-panel-network-rack ...". Tombol sebelumnya hanya ada di halaman Access Point;
halaman yang dia maksud adalah Network Rack (network-rack.vue), yang punya kartu peta sendiri.

PERUBAHAN `web/app/pages/networks/network-rack.vue`:
- Tombol "Update map" (i-lucide-image-up, variant soft) ditambahkan ke baris aksi kanan-atas kartu peta,
  berderet dengan "Add Rack" dan "Add floor plan".
- `replacingId` + `openUpload()` / `openReplace(item)`; modal upload sekarang dua mode (Add / Update):
  judul, deskripsi, ikon, catatan gambar ("Leave empty to keep the current image"), dan tombol
  ("Upload plan" -> "Save changes") ikut berubah.
- Saat replace: `floorImages.delete(id)` + `pendingFloorImages.delete(id)` SEBELUM `refresh(id)`, supaya
  loadFloor benar-benar mengambil blob baru. Tanpa ini peta tetap menampilkan gambar lama dari cache
  halaman (blob URL lama), walau server sudah punya gambar baru.
- `openReplace` menerima bentuk struktural `{ id, name }` karena `floor` bertipe FloorMapDetail,
  bukan FloorMapSummary.

VERIFIKASI RUNTIME di /networks/network-rack:
- Tombol "Update map" ada di baris aksi kanan-atas, enabled, ikon mask terisi.
- Klik -> modal "Update floor plan", nama lantai aktif ("BUILDING 1") terisi, tombol "Save changes".
- Uji penuh dengan lantai sementara + 1 rack: pilih tab, Update map, set gambar baru via CDP
  DOM.setFileInputFiles, Save -> modal tertutup, src blob <img> BERGANTI (gambar baru benar-benar
  diambil ulang), marker rack tetap di 40%/50%, md5 gambar di server == file yang diunggah.
- Lantai uji dihapus; daftar lantai kembali BUILDING 1 / BUILDING 2.
### Update Map Pindah ke Pojok Kanan Atas Kartu Peta (2026-11-16)

HIRO minta tombolnya di pojok kanan atas section `#dashboard-panel-network-rack ... >
div.rounded-lg.overflow-hidden.bg-default.ring.ring-default.divide-y.divide-default.flex...` - itu
kartu peta (UCard dengan body 'flex min-h-0 flex-1 flex-col p-2 sm:p-3'), bukan baris header panel.

PERUBAHAN: tombol "Update map" DIHAPUS dari baris aksi header (Add Rack / Add floor plan) dan dipasang
mengambang di dalam kartu peta, `absolute right-3 top-3 z-20`, dengan memakai div anchor karena base
class UButton sendiri menyetel `position: relative` sehingga class `absolute` pada UButton diabaikan
(tombol sempat melebar 1219px penuh). Body UCard diberi `relative` supaya anchor-nya benar.

VERIFIKASI: tombol 110x28 di (1353,214), offset 12px dari kanan dan atas kartu, di dalam kartu, hanya
satu instance, ikon ter-render; klik -> modal "Update floor plan" nama lantai aktif terisi, Cancel
menutup tanpa mengubah apa pun.
### Update Map: Warna Solid Biar Kebaca di Atas Denah Putih (2026-11-16)

HIRO: "redesign dong coloring nya, kurang terlihat karena map sy bewarna putih".

MASALAH: tombol memakai `variant="soft"` -> latar aksen transparan + teks aksen, jadi nyaris hilang
kalau jatuh di area denah yang putih.

PERBAIKAN: `variant="solid" color="primary"` (isi penuh warna aksen, teks kontras gelap otomatis dari
Nuxt UI) + shadow. Class Tailwind `shadow-lg` TIDAK berpengaruh pada UButton (base-nya memakai CSS
variable shadow sendiri, computed box-shadow tetap transparan), jadi bayangan dipatok di CSS scoped:
`.ap-map-update-action { box-shadow: 0 6px 16px rgb(0 0 0 / .35), 0 1px 0 rgb(255 255 255 / .18) inset }`.

VERIFIKASI: computed bg `rgb(0, 220, 130)` (aksen user), teks gelap, box-shadow nyata
`rgba(0,0,0,0.35) 0px 6px 16px`. Kebaca baik saat tombol jatuh di area gelap kartu maupun di atas
gambar denah putih.
### Kartu Floor Plan ke-3 Kepotong: Strip Jadi Selebar Header (2026-11-16)

HIRO: "ada issue lagi kalau ada lebih dari 2 floor map, card ke tiga dan seterusnya jadi tidak terlihat /
kepotong ada saran?"

AKAR MASALAH (diukur, bukan diduga): `.ap-header-row` memakai
`grid-template-columns: minmax(0,1fr) minmax(0,405px) minmax(0,1fr)` - strip tab lantai dikunci 405px
sementara 3 tab butuh 544px. Strip memang `overflow-x:auto`, TAPI scrollbar-nya disembunyikan
(`scrollbar-width:none`, `::-webkit-scrollbar{display:none}`) dan tidak ada petunjuk apa pun, jadi tab
ketiga tampak terpotong tanpa cara untuk menggeser.

PERBAIKAN (dua halaman: network-rack.vue + access-point.vue):
- `.ap-header-row` jadi 2 kolom; strip dipindah ke barisnya sendiri (`.ap-floor-strip { grid-column:1/-1;
  grid-row:2 }`) sehingga lebarnya penuh (968px di rack, 862px di access-point) dan 3-5 tab muat.
- Kalau masih lebih banyak: tombol panah bulat kiri/kanan (`.ap-floor-nav`, native button, aria-label
  "Show earlier/later floor plans") hanya muncul saat memang overflow, plus fade 44px di tepi
  (`.ap-floor-strip::before/::after`, kelas `ap-strip-fade-left/right`) supaya tab yang terpotong
  memudar di bawah panah, bukan terpotong tajam.
- `syncFloorNav()` menghitung flag dari scrollLeft/scrollWidth (dipanggil saat @scroll, watch
  floors+activeFloorId+ref, dan resize); `scrollFloors()` geser 70% lebar; `revealActiveFloor()`
  menggeser tab aktif ke dalam pandangan (tab diberi `data-active`).
- Panah TIDAK memakai UButton (base class-nya memaksa position:relative sehingga `absolute` diabaikan);
  dipakai button biasa + CSS `.ap-floor-nav`.

VERIFIKASI: 3 lantai -> semua tab utuh, tanpa panah. 7 lantai (4 lantai uji sementara) -> panah kanan
muncul; klik menggeser 312px dan lantai terakhir terlihat; panah kiri muncul; fade tepi aktif;
scrollLeft 418 terbaca setelah animasi. Lantai uji dihapus (sisa BUILDING 1-3).
### Strip Floor Plan: Kembali ke Posisi Awal, Geser dengan Drag (2026-11-16)

HIRO: "saya mau posisi strip nya tetap di posisi awal, hanya saja bisa drag untuk geser melihat card
yang lain jika penuh".

PERUBAHAN (network-rack.vue + access-point.vue):
- Layout dikembalikan: `.ap-header-row` lagi 3 kolom `minmax(0,1fr) minmax(0,405px) minmax(0,1fr)`,
  strip ada di kolom tengah seperti semula. Pembungkus `.ap-floor-strip`, tombol panah, dan fade tepi
  DIHAPUS TOTAL (tidak ada dead code tersisa; grep membuktikan 0 referensi).
- Ganti dengan pan-by-drag: `startFloorPan` (pointerdown, hanya mouse, hanya kalau memang overflow),
  `moveFloorPan` (pointermove di window, `scrollLeft = startLeft - dx`, `preventDefault()` setelah
  gerak > 3px), `endFloorPan` (lepas listener, `moved` dinolkan lewat setTimeout supaya click setelah
  pointerup tetap terdeteksi sebagai drag). Cursor `grab` → `grabbing` (`.ap-floor-dragging`).
- Klik tab dibungkus `selectFloor(id)` yang menolak klik kalau `floorPan.moved > 3`, jadi drag tidak
  ikut memilih lantai.

VERIFIKASI RUNTIME (7 lantai: 3 asli + 4 lantai uji sementara):
- network-rack: strip 405px di kolom tengah, 0 panah, cursor grab; drag -260px -> scrollLeft 0→230,
  kelas dragging lepas setelah pointerup, lantai aktif tidak berubah; klik tanpa gerak tetap memilih
  (BUILDING 2 aktif).
- access-point: sama, drag 0→230, klik memilih BUILDING 3.
- Lantai uji dihapus (sisa BUILDING 1-3). `npx nuxt build` exit 0.

CATATAN: patch pertama di access-point.vue salah sasaran dan menghapus blok refresh/loadFloor; file
dipulihkan dengan `git checkout --` lalu patch diterapkan dengan anchor yang sempit.
### Strip Floor Plan: Tiga Kartu Terlihat + Indikator Panah (2026-11-16)

HIRO: "lebarkan lagi biar cardnya terlihat 3, tapi buat indikator panah kalau ada next floor".

PERUBAHAN (network-rack.vue + access-point.vue):
- Kolom tengah header dilebarkan 405px -> 588px pada `@media (min-width:1280px)`: 3 kartu 176px +
  gap 8px = 544px, sisa 44px dipakai panah (20px) + gap sehingga panah TIDAK menutupi kartu.
- Panah indikator: `floorNav.left/right` dihitung `syncFloorNav()` dari scrollLeft/scrollWidth
  (dipanggil saat @scroll, watch floors+lantai aktif, dan resize). Tombol `.ap-floor-nav` 20x32px
  chevron di kiri/kanan wrapper `.ap-floor-strip`, hanya dirender saat memang ada lantai di luar
  layar; kliknya menggeser 70% lebar (`scrollFloors`). Inilah penanda "masih ada floor berikutnya".
- Drag-pan tetap ada (tidak diganti).

VERIFIKASI RUNTIME: 3 lantai -> 3 kartu penuh, 0 panah (tidak ada UI menganggur). 5 lantai (2 uji
sementara) -> tepat 3 kartu terlihat penuh (ARROW TEST 1, ARROW TEST 2, BUILDING 1), 2 terpotong,
panah kanan muncul di x=1128 (tepi list 1124) tanpa menimpa kartu; klik panah -> scrollLeft 348,
BUILDING 2-3 terlihat, panah kiri ikut muncul. Kolom terbaca `294.5px 588px 294.5px` di 1500px
viewport pada kedua halaman. Lantai uji dihapus. `npx nuxt build` exit 0.

CATATAN: patch pertama menaruh blok penutup + panah kanan di dalam footer dialog delete (pola
`</UButton></div></div>` juga ada di sana) sehingga template kehilangan end tag dan halaman 500.
Deteksi: `Element is missing end tag` di dev.out. Pelajaran: anchor penutup JSX harus menyertakan
konteks unik (mis. `@click.stop="deleteFloor(item)" />` atau baris `ap-header-actions` berikutnya).
### Pisahkan Floor Plan Access Point dan Network Rack (2026-11-16)

HIRO: "ketika saya hapus floor network rack, floor AP juga ikutan delete bro, saya tidak mau seperti itu.
kedua page tidak saling terhubung".

AKAR MASALAH: kedua halaman memakai tabel yang SAMA (`NetworkFloorMaps`) tanpa pembeda. DELETE
`/api/network/floor-maps/{id}` menghapus barisnya dan cascade ke marker AP DAN rack, jadi menghapus
lantai di Network Rack ikut menghapus peta di Access Point.

PERBAIKAN (kepemilikan per halaman, tanpa menghancurkan data yang masih dipakai halaman lain):
- Kolom baru `NetworkFloorMaps.Scope` nvarchar(16) NOT NULL default 'both' - migration EF
  `20261116142130_AddNetworkFloorMapScope` (bukan DDL manual; repo ini memakai `MigrateAsync`).
  Baris lama otomatis 'both' sehingga tetap tampil di kedua halaman.
- `GET /network/floor-maps?scope=ap|rack` memfilter `Scope == wanted || 'both'`.
- `POST /network/floor-maps` menerima field `scope`; lantai baru hanya muncul di halaman pembuatnya.
- `DELETE /network/floor-maps/{id}?scope=ap|rack`: kalau pemiliknya 'both', lantai hanya DILEPAS dari
  halaman pemanggil - `Scope` dipersempit ke halaman lain dan HANYA isi halaman pemanggil yang dihapus
  (rack + switch untuk rack, marker untuk ap); gambar tidak dibuang dari cache. Baris baru dihapus
  total kalau tidak ada lagi yang memakainya.
- Frontend: `apiListNetworkFloors(scope)`, `apiCreateNetworkFloor(name, file, scope)`,
  `apiDeleteNetworkFloor(id, scope)`; network-rack.vue pakai 'rack', access-point.vue pakai 'ap'.
  `FloorMapSummary.scope` ikut dikirim supaya dialog konfirmasi jujur: untuk lantai 'both' bunyinya
  "This removes the plan from Network Rack ... The Access Point page keeps the same plan and its markers."

VERIFIKASI RUNTIME:
- API: lantai 'ap' tidak muncul di list 'rack' dan sebaliknya.
- Hapus lantai rack-only dari halaman rack -> 204, list AP tidak berubah.
- Hapus lantai 'both' dari halaman rack -> hilang dari list rack, rack di dalamnya hilang, tapi
  `GET /floor-maps/{id}` 200, marker AP-SHARED-1 masih ada, gambar 200, list AP masih memuatnya.
- UI: buat "UI RACK PLAN" (rack) + "UI AP PLAN" (ap); hapus UI RACK PLAN lewat tombol trash di halaman
  rack -> hilang dari rack, "UI AP PLAN" utuh di halaman AP.
- UI skenario HIRO: "SHARED TEST" (both, 1 marker + 1 rack) dihapus dari halaman rack -> tab hilang di
  rack, di halaman AP tetap ada, marker AP-SHARED-1 masih terbaca lewat API.
- Dialog konfirmasi untuk lantai 'both' menampilkan kalimat baru (BUILDING 2, lalu Cancel - tidak
  dihapus). Data uji semua dibersihkan; sisa lantai: BUILDING 1, BUILDING 2, P.
- `npx nuxt build` exit 0; API dibangun ulang (bin/RackMap4) dan migration diterapkan saat start.

CATATAN OPERASIONAL: API dev sekarang jalan dari `api/bin/RackMap4/Api.dll` di :5099. Menghentikan
proses lama pakai PID dari `netstat -ano | grep :5099` (PowerShell `.Where()` di Get-CimInstance tidak
tersedia di mesin ini; kalau port masih dipegang proses lama, build baru diam-diam gagal bind).
### Redesign Konfirmasi Hapus Floor Plan di Access Point (2026-11-16)

HIRO: "redesign popup confirmation delete floor AP".

SEBELUM: `deleteFloor()` memakai `window.confirm()` - dialog abu-abu bawaan browser yang tidak bisa
di-style, tidak menyebut berapa marker yang ikut terhapus, dan tidak menjelaskan bahwa Network Rack
masih memakai denah yang sama.

SESUDAH (UModal, sefamili dengan dialog hapus di network-rack):
- Header: badge bulat merah (`bg-error/10`, ring error) berisi glyph trash + wash error blur di pojok,
  judul "Delete this floor plan?", deskripsi yang BERBEDA untuk lantai 'both' ("...The Network Rack page
  keeps the same plan and its racks.") dan lantai milik Access Point saja.
- Kotak detail `grid-cols-[104px_minmax(0,1fr)]`: Floor plan, Access points, plus baris "Still on:
  Network Rack" hanya untuk lantai 'both'.
- Footer: Cancel (ghost) + "Delete floor plan" (color error, `record-delete-hover` + TrashBinIcon).
- Motion: head/rows/footer naik berurutan (`ap-delete-rise` 320ms, delay 0/60/110ms), wash scale-in,
  glyph trash bergerak tiap 2,6 s; semuanya dimatikan via `prefers-reduced-motion`.
- Alur dipisah: `deleteFloor(item)` sekarang hanya membuka dialog (`deletePlan`, `showDeletePlan`);
  `apiDeleteNetworkFloor` dijalankan oleh `confirmDeleteFloor()`.

VERIFIKASI: lantai uji "DELETE UI TEST" (scope ap) -> dialog tampil dengan nama + jumlah AP 0 -> klik
"Delete floor plan" -> modal tertutup, lantai hilang, toast "Floor plan deleted". Lantai bersama
(BUILDING 1) -> deskripsi menyebut Network Rack tetap menyimpan denah, klik Cancel tidak mengubah apa
pun. `npx nuxt build` exit 0.

CATATAN: `window.confirm` yang masih tersisa di access-point.vue adalah untuk menghapus SATU marker
access point (fungsi `deletePoint`), bukan floor plan - belum diubah karena di luar permintaan.
### Tombol Update Map Access Point Dipindah ke Pojok Kartu Peta (2026-11-16)

HIRO: "tombol update map pada page accesspoint samakan posisinya dengan yang ada di network rack".

SEBELUM: di access-point.vue tombol "Update map" duduk di baris aksi header (`variant="soft"`), beda
tempat dan beda gaya dengan network-rack.vue yang menaruhnya melayang di pojok kanan atas kartu peta.

SESUDAH (disamakan persis, diukur di browser pada viewport 1500x950):
- Tombol dihapus dari `.ap-header-actions` (Add AP dan Add floor plan tetap di sana).
- `UCard` body diberi `relative`, tombol dibungkus `<div v-if="isAdmin && floor" class="absolute
  right-3 top-3 z-20">` - wrapper wajib karena base class UButton memaksa `position: relative`
  sehingga `absolute` pada UButton sendiri diabaikan.
- `variant="solid" color="primary"` + `shadow-lg shadow-black/30 ring-1 ring-black/10`, dan shadow
  sesungguhnya dipatok di CSS scoped `.ap-map-update-action` (utility shadow Tailwind diabaikan UButton).

VERIFIKASI: posisi dan gaya IDENTIK dengan network-rack - kotak 110x28 di (1353,214), offset 12px dari
kanan dan atas kartu, background `rgb(0, 220, 130)`, box-shadow `rgba(0,0,0,.35) 0 6px 16px`, hanya satu
instance. Klik membuka modal "Update floor plan". `npx nuxt build` exit 0.
### Modal Add/Edit Langsung Fokus ke Textbox Pertama (2026-11-16)

HIRO: "pada modal add cursor auto langsung aktif ke textbox dong".

SEBELUM: setelah modal add terbuka, caret masih di body - harus klik dulu ke field sebelum mengetik.

SESUDAH: helper `focusField(id)` di kedua halaman network, dipanggil dari `watch` pada flag modal:
`await nextTick()` lalu `requestAnimationFrame(() => el.focus(); setSelectionRange(end, end))`.
Kenapa rAF: UModal menarik fokus saat mount, jadi fokus kita harus diambil SETELAH frame berikutnya.
Target di access-point.vue: Add AP -> `#ap-hostname`, Add/Update floor plan -> `#floor-name`.
Target di network-rack.vue: Add floor plan -> `#floor-name`, Add/Edit rack -> `#rack-name`
(id baru ditambahkan pada UInput), Add/Edit switch -> `#switch-ip` (id baru; belum ada entry point UI
karena footer modal rack sudah dihapus).

VERIFIKASI (document.activeElement dibaca dari browser): Add AP -> activeId `ap-hostname`; Add floor
plan (AP) -> `floor-name` dan ketikan keyboard benar-benar masuk ke field itu; Add floor plan (Rack) ->
`floor-name`; Add Rack -> `rack-name`. `npx nuxt build` exit 0.
### Glow Aksen di Pojok Kanan Atas Modal (2026-11-16)

HIRO: "pastikan ada glow accessn color di pojok kanan atas modal ya".

IMPLEMENTASI: satu kelas opt-in `network-modal-glow` di `web/app/assets/css/main.css` - pseudo element
`::before` 240px, `top:-6.5rem right:-5rem`, `radial-gradient(circle, color-mix(in oklab,
var(--ui-primary) 55%, transparent), transparent 68%)`, `blur(26px)`, opacity 0.75, animasi scale-in
420ms (dimatikan pada `prefers-reduced-motion`). Dipasang lewat
`:ui="{ content: '… network-modal-glow' }"` pada SEMUA modal halaman network saja (4 di access-point,
5 di network-rack), jadi halaman lain tidak tersentuh. `color-mix` dipakai karena `--ui-primary` berupa
`oklch()` dan otomatis mengikuti accent pilihan user.

PITFALL PENTING (sempat bikin modal melayang): jangan menulis `position: relative` pada elemen content.
Elemen itu sudah `absolute` + `top-1/2 -translate-y-1/2`; memaksa `relative` membatalkan centring dan
modal lompat ke y=-286 (judul terpotong di atas layar). Cukup `overflow: hidden; isolation: isolate`,
`::before` tetap bisa absolute karena induknya sudah positioned. Komentar peringatan sudah ditulis di CSS.

Glow merah yang dulu ada di dialog delete AP (`ap-delete-wash`) DIHAPUS supaya tidak bertabrakan dengan
halo aksen; badge trash tetap merah.

VERIFIKASI: Add access point, Add/Update floor plan, Delete floor plan (AP) dan Add floor plan, Add rack
(Rack) semuanya punya `::before` (opacity .75) dan tetap tercentang di tengah layar (mis. rect y=189
h=572 pada viewport 950). Fokus otomatis ke field pertama tetap jalan. `npx nuxt build` exit 0.
### Glow Modal Network Disamakan dengan Resep "Add PC Record" (2026-11-16)

HIRO: "samakan glownya seperti add pc record".

Resep yang dipakai aplikasi ini (pcledger.vue `.pl-record-modal[data-slot='content']::after`, juga di
users.vue dan cctvacc.vue) BUKAN gradient CSS - hanya lingkaran `var(--ui-primary)` dengan blur besar:
`top:-110px; right:-90px; width/height:250px; border-radius:9999px; opacity:.14; filter:blur(60px);
pointer-events:none; z-index:0`, dan `opacity:.09` saat light mode (`:root:not(.dark)`).

Sebelumnya hallo buatan sendiri (radial-gradient 240px, blur 26px, opacity .75, ada animasi scale-in)
terlihat sebagai titik terang yang terlalu tajam. Sekarang `.network-modal-glow::before` di main.css
MEMAKAI ANGKA YANG SAMA PERSIS dengan dialog PC Ledger, animasi dihapus (resep aslinya statis).

VERIFIKASI ANGKA (computedStyle dari browser):
- Modal Add access point: top -110px, right -90px, 250px, `rgb(0, 220, 130)`, opacity .14, blur 60px.
- Modal Add Record PC Ledger: nilai identik (top -110px, right -90px, 250px, color sama, .14, blur 60px).
- Light mode: opacity turun otomatis ke .09 (diuji dengan melepas/menempel kelas `dark` pada <html>).
`npx nuxt build` exit 0.
### Glow Modal Add Floor Plan / Update Map Ikut Resep Rumah (2026-11-16)

HIRO: "add floor dan update map model juga samakan".

AKAR MASALAH: modal Add floor plan / Update map punya aturan glow SENDIRI di kedua halaman -
`.ap-upload-modal[data-slot='content']::before` dengan `radial-gradient(ellipse at top right, …17%…)`,
tinggi 170px menempel di pojok (0,0). Aturan itu lebih spesifik (`[data-slot='content']`) daripada
`.network-modal-glow::before`, jadi glow lama itulah yang terlihat - elips dengan tepi terasa, beda
dengan dialog PC Ledger. Modal ini memang satu modal dengan dua mode (`replacingId` null = Add,
tidak null = Update map), jadi membereskan satu aturan memperbaiki keduanya.

PERBAIKAN: blok `<style>` yang berisi `.ap-upload-modal[data-slot='content']::before` DIHAPUS dari
access-point.vue dan network-rack.vue. Kelas `ap-upload-modal` tetap dipasang di `:ui` (tidak ada
aturan lain yang memakainya sekarang), sehingga yang berlaku hanya resep rumah dari `.network-modal-glow`.

VERIFIKASI (computedStyle):
- Add floor plan (AP): top -110px, right -90px, 250px, `rgb(0, 220, 130)`, opacity .14, blur 60px,
  `background-image: none` (tidak ada gradient elips lagi).
- Update map (AP, mode replacingId): nilai identik.
- Add floor plan (Rack): nilai identik; fokus otomatis ke `floor-name` tetap jalan.
`npx nuxt build` exit 0.
### LED Berkedip di Marker Rack pada Floor Map (2026-11-16)

HIRO: "pada icon mark di map bisa buat animasi led blinking di icon server nya? i prefer led nya di
kotak-kotak hitam pada server, blink random biru dan kuning".

Implementasi di network-rack.vue (marker rack pada peta):
- Glyph `game-icons:server-rack` diganti SVG INLINE dengan path yang sama (silhouette tetap), karena
  mask Nuxt Icon tidak bisa diberi elemen di dalamnya.
- Tiga panel gelap (`rect` 218x20 rx=4, fill #030712) menutup baris drive bay tiap unit. Koordinatnya
  diambil dari path aslinya (baris drive pada viewBox 512 ada di y 55/175/295, tinggi 18) - panel
  ditaruh di y 54/174/294 supaya pas menutup baris itu, bukan menutupi muka unit.
- 9 LED (`circle` r=12) di atas panel: x 88/168/248, warna biru `#38bdf8` atau kuning `#facc15`,
  masing-masing punya `animationDuration` 1,4-3,6 s dan `animationDelay` negatif acak dari
  `rackLeds(id)` - pseudo-random DETERMINISTIK per id rack (Math.sin hash), jadi satu rack selalu punya
  irama sendiri dan tidak berubah tiap re-render.
- Keyframes `ap-led-blink` (opacity 1 -> .14 -> 1 dua kali per siklus) + `drop-shadow` 2,5px senada
  warnanya supaya LED terbaca di marker 48 px. `prefers-reduced-motion` mematikan animasi (opacity .62).

VERIFIKASI: 36 LED untuk 4 rack (9 per marker), 4 biru + 5 kuning pada marker pertama, opasitas 8 dari 9
LED berubah antar sampel 0,5 s (animasi jalan), zoom 8x menunjukkan panel hitam pas di baris drive bay
dengan LED di dalamnya. `npx nuxt build` exit 0.
### Presisi LED Marker: Pitch Unit Bukan 120 (2026-11-16)

HIRO: "kurang presisi lednya, khususnya pada server urutan 2 dan 3. server yang pertama(atas) sudah
pas. tolong samakan".

AKAR MASALAH: saya mengasumsikan jarak antar unit 120 satuan (25 -> 145 -> 265) lalu menaruh panel di
y 54/174/294. Ternyata path glyph-nya TIDAK memakai pitch 120: setelah di-parse ulang, baris drive bay
berada di y 55/199/343 (pitch 144), karena tiap unit diikuti shelf 30 satuan + jeda. Unit pertama
kebetulan pas, unit 2 dan 3 meleset ~25 satuan.

GEOMETRI ASLI (viewBox 512, hasil parse path):
- faceplate unit: y 25..103, 169..247, 313..391
- drive bar: y 55..73, 199..217, 343..361 (x 64..112, 144..192, 224..272)
- knob 295..313 tinggi 32, bulatan kanan x 400..432

PERBAIKAN: `const RACK_BAYS = [54, 198, 342]` (bar dikurangi 1) dengan tinggi panel 20, dan LED
`y = bay + 10` -> 64/208/352 tepat di tengah bar. Tidak ada angka lain yang berubah.

VERIFIKASI: atribut `y` panel = 54/198/342; zoom 10x menunjukkan ketiga strip hitam duduk dengan jarak
yang sama dari tepi atas tiap unit dan LED di tengah bar. `npx nuxt build` exit 0.
### LED Juga di Icon Judul Halaman Network Rack (2026-11-16)

HIRO: "aplikasikan juga led nya ke icon title page network rack".

Icon di header "Network Rack Map" (network-rack.vue baris ~619, RecordAddIcon + SVG inline berisi tiga
path `nr-rack-line`) mendapat perlakuan yang sama dengan marker peta: tiga panel drive bay gelap
(`.ap-rack-bay`, x 58 w 218 h 20) di y 54/198/342 dan 9 LED `.ap-rack-led` (r 12, x 88/168/248,
y bay+10) berkedip biru/kuning.

Seed ritme memakai id tetap `rackLeds(7)` supaya icon judul punya irama sendiri, tidak meniru rack
mana pun dan tidak berubah saat data rack berubah. Kelas CSS-nya dipakai ulang dari blok scoped yang
sudah ada, jadi tidak ada duplikasi aturan animasi.

VERIFIKASI: tile 48 px berisi 9 LED + 3 panel; 7 dari 9 LED berubah opasitas dalam 0,45 s (animasi
jalan), LED pertama `rgb(56, 189, 248)` durasi 2,51 s; zoom 10x menunjukkan strip hitam duduk di dalam
ketiga unit seperti pada marker. `npx nuxt build` exit 0.
### LED Juga di Icon Rack Details (2026-11-16)

HIRO: "pada icon rack details juga buat led nya".

Icon di header modal rack details (network-rack.vue, `[role=dialog] .ap-modal-icon`) tadinya
`<UIcon name="game-icons:server-rack" class="size-6">`. Sekarang SVG inline berisi path glyph yang SAMA
dengan marker (`RACK_GLYPH_PATH`, diekstrak jadi satu konstanta supaya tidak ada tiga salinan path
panjang) + tiga panel `.ap-rack-bay` + 9 `.ap-rack-led`.

Seed ritme memakai `rackLeds(selectedRackDetail.id)`, jadi icon modal berkedip SELARAS dengan rack itu di
peta (bukan irama acak baru) - dan berbeda antar rack.

VERIFIKASI:
- Modal rack "D-B1": 9 LED, 3 panel, path shell ada
- Posisi relatif panel identik dengan marker: 0,1055 / 0,3867 / 0,668 dari tinggi SVG; baris LED
  0,125 / 0,406 / 0,688 (icon judul berbeda angka karena ikut animasi `pc-add-tilt`, jadi bbox-nya miring)
- Opasitas 9 LED modal SAMA PERSIS dengan 9 LED marker rack itu pada saat yang sama (seed sama), dan
  berubah antar sampel 0,5 s (animasi jalan)
- `npx nuxt build` exit 0; screenshot: details_icon_leds.png
### Fiber Patch Cord: Switch Pertama SFP+ Port 1 → OTB (2026-11-16)

HIRO: "ke 3d rack. coba buat switch yang pertama, port sfp no 1 itu connect ke OTB menggunakan fiber
patch cord".

SEBELUMNYA: tiap SFP+ yang ada transceiver-nya punya "stub" tube pendek (aqua untuk port 1, orange
untuk port 2) yang berakhir begitu saja di (0,252, -0,22, -0,04) - jadi kabelnya menggantung tanpa
tujuan. Untuk switch TERATAS stub port 1 sekarang diganti kabel sungguhan ke OTB.

IMPLEMENTASI (Rack3DView.vue):
- `topSwitchU = max(sw.u)`, dan saat faceplate switch itu dibangun, posisi dunia SFP+ port 1 dicatat
  ke `otbFiberPort` (Vector3 local (sx, sy, 0,0165) + switchGroup.position).
- `buildOtbFiberCord(portWorld)` dipanggil setelah seluruh kabinet selesai (setelah loop switch),
  hanya bila `otbSlotU` ada. Kabel digambar di RUANG DUNIA (bukan lokal switch) karena harus keluar
  cage, lewat depan faceplate, naik di sisi kanan kabinet, lalu membelok masuk ke muka OTB.
- Rute: keluar port -> maju ~9 mm -> naik di railX 0,210 (z = frontRailZ + 0,044) -> naik vertikal ->
  belok kiri di bawah wordmark NETVIEL -> masuk OTB di x 0,115, sedikit di bawah garis tengah plate.
- TubeGeometry (110 segmen, radius 1,7 mm, 10 radial) material `matFiberAqua` (0x06b6d4), plus boot
  aqua di sisi switch dan konektor LC di muka OTB.
- Semua z dijaga < frontRailZ + 0,046 karena pintu kaca mulai di z = RACK_D/2 - 0,021; kalau lebih,
  kabel menembus pintu.

VERIFIKASI: Front View + zoom menunjukkan kabel aqua keluar dari blok SFP switch U41 (SW-EDGE-01),
naik di sisi kanan, dan masuk ke OTB; tidak ada ujung menggantung di port 1 lagi (stub lama hanya
tersisa untuk port 2 dan untuk switch lain). Angled View tidak menunjukkan kabel menembus faceplate
atau pintu. `npx nuxt build` exit 0.
### Kabel Fiber Dibuat Masuk ke BELAKANG OTB (2026-11-16)

HIRO: "jangan colok ke depan OTB, arah kabel nya kebelakang otb".

OTB body 150 mm dalam, mulai 1 mm di belakang origin group, jadi muka BELAKANGNYA ada di
`frontRailZ - 0.141` (= 0,191 m pada RACK_D 0,8), sementara muka depannya di `frontRailZ + 0.010`.
Kabel sebelumnya berakhir di x 0,115 pada muka DEPAN, jadi garisnya melintang di plate.

RUTE BARU (semua koordinat dunia):
- keluar port SFP+ -> maju 8 mm -> geser ke kanan melewati tepi chassis (x 0,238)
- turun/mundur ke z `frontRailZ + 0,006` lalu ke `frontRailZ - 0,070`
- naik vertikal di x 0,246, z 0,170 (celah antara tepi chassis 0,221 dan post kabinet ~0,28) -
  posisi ini DI LUAR lebar plate OTB (0,221) sehingga tidak pernah menutupi muka depannya
- di ketinggian OTB: belok ke kiri ke x 0,230 -> 0,178 -> masuk muka belakang di x 0,152, z 0,193
- konektor LC dipindah ke `otbRearZ - 0,004` (di belakang plate)

VERIFIKASI: Front View + zoom - muka depan OTB hanya menampilkan grafis oranye tercetak, tanpa diagonal
maupun konektor kabel; jalur aqua terlihat naik di sisi kanan lalu menghilang di belakang plate.
`npx nuxt build` exit 0.
### Kabel Fiber Tidak Lagi Menembus Besi Rail U (2026-11-16)

HIRO: "jangan menembus besi u nya".

Besi yang dilanggar: rail mounting 19" vertikal depan, box x 0,222..0,244 (railOffsetX 0,233, tebal
0,022) dan z frontRailZ ± 0,0125 (frontRailZ = RACK_D/2 - 0,068 = 0,332). Rute lama melintasi x 0,238
tepat di z 0,338 - yaitu DI DALAM tebal rail, jadi kabelnya menembus besi.

PERBAIKAN RUTE (koordinat dunia):
- menyeberang ke kanan hanya SELAGI di depan muka rail: z frontRailZ + 0,026 -> +0,022 -> +0,010
  (muka rail ada di +0,0125, jadi semuanya di depannya)
- jalur vertikal dipindah ke x 0,250 dan z 0,172: 6 mm di luar rail (0,244) dan 8 mm di dalam muka
  dalam post kabinet (postW 0,042, post di x 0,258..0,300)
- di ketinggian OTB tetap masuk dari belakang (x 0,234 -> 0,178 -> 0,152, z di sekitar otbRearZ)

VERIFIKASI NUMERIK (Catmull-Rom centripetal, 440 sampel sepanjang tube):
- titik yang berada di dalam box rail depan: 0
- titik yang berada di dalam brush cable bar (slot bebas di bawah tiap switch): 0
- x jalur vertikal 0,250 vs muka dalam post 0,258 -> bebas 8 mm
`npx nuxt build` exit 0.
### Baris "Position: …% across …% down" Dihapus dari Modal Add Rack (2026-11-16)

HIRO: "pada saat add rack ada teks Position: 50% across · 50% down pada modal, bisa ganti ini?
informasi ini tidak butuh".

Baris itu (`network-rack.vue` baris 765) adalah paragraf kedua di kotak ringkasan lantai pada modal
Add rack: `<p class="text-xs text-muted">Position: {{ Math.round(rackDraft.x*100) }}% across ·
{{ Math.round(rackDraft.y*100) }}% down</p>`. Dihapus; nama lantai + ikonnya tetap ada sehingga kotak
tetap terbaca dan tingginya menyusut satu baris.

Halaman Access Point MEMILIKI baris serupa di modal Add access point (access-point.vue baris 581,
variabel `draft.x/draft.y`). TIDAK diubah karena permintaan hanya menyebut add rack - tinggal bilang
kalau mau dihapus juga.

VERIFIKASI: modal Add rack dibuka di browser, `hasPosition: false`, isi kotak = ikon rack + "BUILDING 1";
screenshot addrack_header.png. `npx nuxt build` exit 0.
### LED Berkedip di Icon Modal Add Rack (2026-11-16)

HIRO: "icon server pada modal add rack kasih blinking led seperti yang lain".

`network-rack.vue` modal Add rack memakai `<UIcon name="game-icons:server-rack" class="size-5">` di tile
`ap-modal-icon size-10`. Diganti SVG inline seperti marker/icon judul/header details: `RACK_GLYPH_PATH`
+ tiga `.ap-rack-bay` + 9 `.ap-rack-led` (naik ke `size-6` supaya LED-nya terbaca di tile 40 px).

Seed ritme `rackLeds(3)` - seed tetap, terpisah dari icon judul (7) dan dari seed per-rack, jadi modal
ini punya irama sendiri dan tidak ikut berubah saat rack lain berubah.

VERIFIKASI: modal Add rack dibuka, icon berisi 9 LED + 3 panel + path shell; 4 dari 9 LED berubah
opasitas dalam 0,5 s; zoom 8x menunjukkan strip gelap dengan LED biru/kuning seperti marker.
`npx nuxt build` exit 0; screenshot addrack_icon_leds.png.
### Icon Wi-Fi di Modal Details AP Dianimasikan (2026-11-16)

HIRO: "icon wifi pada modal details AP tolong dianimasikan".

Modal details AP (`access-point.vue`, baris ~618) memakai `<UIcon name="i-lucide-wifi" class="size-6">`
- ikon statis. Diganti SVG inline yang SAMA dengan marker peta: tiga path ber-class
`ap-wifi-inner`/`ap-wifi-mid`/`ap-wifi-outer` + titik `circle`, sehingga ikut keyframes
`ap-wifi-inner/middle/outer` (2,7 s, opacity .12 -> 1) yang sudah ada di blok scoped.

Urutannya membangun dari titik: inner menyala di 20% siklus, mid 42%, outer 62%, lalu memudar kembali.
`prefers-reduced-motion` sudah mematikan animasi dan menahan opacity 1 (aturan lama).
Varian BCP (belah ketupat amber) sengaja tidak disentuh - itu bukan Wi-Fi.

VERIFIKASI: modal "Access point details" untuk Ap001 - ketiga path punya `animationName`
ap-wifi-inner/middle/outer durasi 2,7 s; sampling 6x per 0,45 s menunjukkan badannya bergerak
(outer 0,12 -> 0,44 -> 0,99 -> 0,12; mid 0,12 -> 0,88 -> 1 -> 0,19 -> 0,12) sementara inner memimpin.
Zoom 8x: busur dalam menyala terang, dua busur luar meredup - sesuai pola marker.
`npx nuxt build` exit 0; screenshot ap_details_wifi.png.
### Animasi Hover Tombol Delete di Kartu Floor (AP + Network Rack) (2026-11-16)

HIRO: "animasikan tombol delete card yang ada di page AP dan Network rack ketika di hover".

Tombol `.ap-plan-delete` (UButton xs ghost, ikon trash di pojok tiap kartu lantai) sebelumnya hanya
berganti warna + latar merah tipis saat hover - tanpa gerak. Kedua halaman (access-point.vue dan
network-rack.vue) sekarang memakai aturan yang sama, masih hover-only jadi tidak ada warna permanen:

- transisi ditambah `transform` dan `box-shadow` (180ms)
- hover: `translateY(-1px) scale(1.1)`, teks/ikon jadi `var(--ui-error)`, latar error 14%,
  ring 1px error 32% + shadow `0 4px 12px` error 30%
- glyph trash memutar mengikuti keyframes rumah `record-delete-nudge` (520ms) yang sudah dipakai
  dialog delete - animasi hanya di span `[data-slot='leadingIcon']`, tombolnya tetap
- `prefers-reduced-motion` mematikan nudge dan semua transform

VERIFIKASI (hover sungguhan lewat CDP mouse move, bukan class buatan):
- network-rack: transform `matrix(1.1, 0, 0, 1.1, 0, -1)`, warna error, 2 lapis shadow error,
  `animationName: record-delete-nudge`, durasi 0,52 s
- access-point: nilai identik
- screenshot delete_hover_rack.png / delete_hover_ap.png: pil merah dengan ring lembut, ukuran tetap
  wajar (24 px -> ~26 px). `npx nuxt build` exit 0.
### Ring/Border Hover Tombol Delete Dihilangkan (2026-11-16)

HIRO: "hilangkan bordernya" (setelah animasi hover tombol delete kartu lantai).

Yang dibuang hanya lapisan ring 1 px dari box-shadow hover:
sebelum `0 0 0 1px error/32%, 0 4px 12px error/30%` -> sekarang satu lapis
`0 4px 12px error/26%`. Sisa gerak tetap: translateY(-1px) scale(1.1), ikon jadi error, latar error 14%,
glyph trash tetap `record-delete-nudge`. Berlaku di access-point.vue dan network-rack.vue.

VERIFIKASI (hover sungguhan lewat CDP Input.dispatchMouseEvent):
`box-shadow: color(...error / 0.26) 0px 4px 12px 0px` - hanya satu lapis, tidak ada ring 1 px,
`transform: matrix(1.1, 0, 0, 1.1, 0, -1)` dan `color: oklch(0.704 0.191 22.216)`.
Catatan: screenshot hover TIDAK bisa diambil ulang karena browser harness di sesi ini timeout pada
Page.captureScreenshot; bukti di atas dari computed style elemen yang benar-benar di-hover.
`npx nuxt build` exit 0.
### Pindah Rack Details Tidak Lagi Menampilkan Rack Sebelumnya (2026-11-16)

HIRO: "pada saat pindah details rack, terkadang tampilan rack sebelumnya terlihat beberapa saat
sebelum menampilkan rack yang di klik".

AKAR MASALAH: `openRackDetails()` menyetel `showRackDetails = true` lalu memanggil `loadRackDetail()`
yang menunggu round trip ke SQL Server. Dialognya SUDAH ter-mount, dan `selectedRackDetail` masih
berisi rack sebelumnya - jadi selama request berjalan header, seed LED dan seluruh canvas 3D masih
milik rack lama. Halaman rack details memakai `:key="rack3d-{id}-{sizeU}"`, tapi key itu baru berubah
setelah data baru tiba, sehingga instance 3D lama tetap hidup dan tetap dirender.

PERBAIKAN (network-rack.vue):
- `openRackDetails` mengosongkan `selectedRackDetail` DULU, lalu set `rackDetailLoading = true`
- `loadRackDetail` memakai token `rackDetailVersion`; respons yang datang setelah rack lain dibuka
  dibuang, jadi klik beruntun tidak menimpa rack terakhir yang dipilih
- `closeRackDetails` menaikkan token dan mematikan loading
- header & body punya state loading: spinner `i-lucide-loader-circle` + "Loading rack…", tinggi body
  dipatok `h-[min(680px,calc(100dvh_-_18rem))]` supaya dialog tidak melompat saat isinya masuk

VERIFIKASI (latensi jaringan disuntik 2500 ms supaya jedanya bisa diamati):
- buka D-B1, tutup, lalu klik "C" -> pada +350 ms dialog berisi "Loading rack…" di header DAN body,
  spinner ada, `document.querySelector('[role="dialog"] canvas')` = false (canvas rack lama sudah hilang)
- setelah fetch selesai header menjadi "C / 19U / BUILDING 1 - 1.00 m cabinet"
- klik beruntun S lalu C saat latensi 2000 ms: hasil akhir tetap C (respons S yang datang belakangan
  dibuang oleh token versi)
`npx nuxt build` exit 0; screenshot rack_detail_loading.png.
### Optimasi "Loading" Rack Details (2026-11-16)

HIRO: "loading nya jadi lama ya, bisa optimize?"

PENGUKURAN DULU (bukan tebakan):
- API detail rack: 13-61 ms pada 4 rack BUILDING 1 (proxy Nuxt), jadi server BUKAN penyebabnya.
- Waktu klik -> canvas 3D pertama muncul: **1995 ms** (sebelum optimasi).
- Probe di dalam Rack3DView: handler onMounted baru mulai **~395 ms** setelah klik (mount tertunda
  oleh chunk LazyRack3DView), `document.fonts.ready` hanya **31 ms**, build equipment **103 ms**.
  Artinya biaya terbesar ada di depan komponen: chunk three.js + fetch detail tiap kali buka.

OPTIMASI (network-rack.vue):
1. `warmRack3D()` - meng-import `~/components/Rack3DView.vue` saat `requestIdleCallback` setelah daftar
   rack tampil (dan sekali lagi saat pointer masuk marker), sehingga chunk three.js sudah dievaluasi
   sebelum dialog diminta.
2. `rackDetailCache` per rack id - buka ulang rack yang sama tidak menunggu apa pun; cache diisi juga
   saat `pointerenter`/`focusin` marker. Buka rack yang sudah di-cache tidak memunculkan spinner lagi,
   dan tetap ada refresh diam-diam di belakang (versi `rackDetailVersion` menjaga klik beruntun).
3. Cache dibersihkan saat ganti lantai dan saat rack dihapus, supaya tidak menyajikan data basi.

HASIL (lingkungan dev yang sama): klik -> canvas **1995 ms menjadi ~520-660 ms** (3-4x). Sisa ~500 ms
adalah evaluasi modul three.js di Vite dev + animasi masuk UModal; di build produksi (.output) chunk itu
sudah ter-bundle sehingga jauh lebih cepat. `npx nuxt build` exit 0.

Jebakan yang ditemui: `import('../components/Rack3DView.vue')` dari `app/pages/networks/` salah path
(resolve ke app/pages/components) dan membuat seluruh halaman 500 "Failed to fetch dynamically imported
module". Path yang benar: `~/components/Rack3DView.vue`.
### Satu Saja Status Loading di Rack Details: "Initializing" (2026-11-16)

HIRO: "kenapa loading nya 2 kali, yang pertama teks loading rack, lalu muncul initializing, saya mau
satu aja initializing".

Dua status itu berasal dari dua tempat: placeholder baru di dialog ("Loading rack…" + spinner kecil) dan
overlay milik Rack3DView sendiri (`#loading-screen`: plat gelap #06090f, ring 48 px primary, caption
mono uppercase "Initializing {U}U Rack & Switch Telemetry..."). Karena detail rack datang lebih dulu
daripada scene 3D siap, keduanya muncul berurutan.

PERBAIKAN (network-rack.vue):
- `pendingRack` menyimpan ringkasan rack yang diklik, dan `headerRack = selectedRackDetail ?? pendingRack`
  dipakai header (nama, badge U, tinggi kabinet, seed LED). Header karena itu LENGKAP sejak klik pertama,
  tidak perlu status loading sendiri.
- Placeholder body diganti panel yang identik dengan `#loading-screen` milik Rack3DView (plat gelap,
  ring 48 px primary, caption "Initializing {U}U Rack & Switch Telemetry..."), jadi peralihan ke scene
  tidak terlihat sebagai status kedua.
- Tombol delete di header hanya muncul setelah detail asli ada (butuh objek detail untuk dihapus);
  tombol close tetap aktif sejak awal.

VERIFIKASI (recorder 70 ms di halaman): sepanjang transisi hanya ada satu caption INITIALIZING, tepat
1 spinner, `Loading rack` muncul 0 kali, tidak pernah ada dua caption bersamaan. Setelah scene siap
`#loading-screen` hilang (0 spinner) dan dialog menampilkan isi rack. `npx nuxt build` exit 0.
### Kenapa Buka Rack Details Terasa Lama Setelah Idle Lama (2026-11-16)

HIRO: "kenapa kalau lama idle, lalu saya buka rack detail loading nya jadi lama?"

DIAGNOSA (angka, bukan dugaan):
- TCP ke SQL Server 192.168.4.3:1433 cepat: 4-34 ms per connect (5x percobaan).
- API setelah idle 120 detik: GET /network/floor-maps/3 = **12,9 ms** (hangat 14,9 ms), jadi 2 menit idle
  BUKAN pemicunya dan frontend tidak salah.
- Tapi di `api/api4.out` ada sekumpulan request pertama tiap sesi yang makan **4,8-5,1 detik**:
  POST /auth/login 4,87 s dan 9,44 s, GET /network/floor-maps 4,84 s, GET /network/floor-maps/3 4,93 s,
  GET /network/floor-maps/5 5,12 s, GET /network/floor-maps/3/image 4,86 s. Query hangat yang sama
  hanya 4-16 ms. Tidak ada satu pun exception/timeout DB di log (hanya 1 token kedaluwarsa), jadi ini
  latency query, bukan kegagalan/retry.
- Artinya: SQL Server remote di subnet lain "dingin" setelah didiamkan lama (buffer/disk/VM), dan
  request pertama sesi membayar 5 detik. Dialog rack details menampilkan "Initializing..." selama
  request itu, jadi terasa seperti loadingnya lambat.

PERBAIKAN: `scheduleRackDetailPrefetch()` di network-rack.vue - setelah daftar rack tampil, detail
SEMUA rack di lantai itu diambil satu per satu lewat `requestIdleCallback`, jadi biaya dingin dibayar
di latar belakang sebelum klik, bukan di dalam klik (cache `rackDetailCache` yang sama dipakai dialog).

VERIFIKASI: log API menunjukkan racks 11, 12, 13, 14 diambil berurutan oleh prefetch ini, masing-masing
4-16 ms; klik rack memakai cache sehingga tidak ada status loading kedua. `npx nuxt build` exit 0.
Catatan: kalau idle-nya berjam-jam dan SQL benar-benar dingin lagi, prefetch ulang terjadi setiap kali
halaman di-reload; selama tab tidak di-reload, cache di memori tetap dipakai.
### Optimasi Loading Floor Plan Image (AP + Network Rack) (2026-11-16)

HIRO: "loading floor plan image juga kadang lambat pada page AP dan network rack".

PENGUKURAN: `GET /network/floor-maps/{id}/image` saat MISS (cache API kosong) = **5172 ms** untuk floor 31
(329 KB webp) di log API; request berikutnya untuk floor yang sama = **0,7 ms** (HIT). Jadi lambatnya
bukan transfer gambar, tapi LOB read dingin dari SQL Server remote.

PERBAIKAN (dua sisi):
1. API - `Services/FloorImageWarmup.cs` (BackgroundService terdaftar di Program.cs): saat boot, semua
   gambar floor plan dibaca sekali dan dimasukkan ke `FloorImageCache`. Baca sinkron seperti di
   controller (alasannya sama: async LOB read jauh lebih lambat di jalur SQL dev). Log boot:
   "Floor plan images warmed: 3/3 plans, 1171 KB".
2. Web - `prefetchFloorImages()` di access-point.vue dan network-rack.vue: setelah lantai aktif tampil,
   sisa floor plan di halaman itu diunduh satu per satu lewat `requestIdleCallback` dan masuk ke
   `floorImages` (cache blob yang sudah ada), jadi pindah tab tidak menunggu unduhan.
   Tambahan: atribut `decoding="async"` pada <img> peta di kedua halaman.

HASIL:
- API setelah restart: floor 31/3/5 semuanya `X-Floor-Image-Cache: HIT`, 10-58 ms (sebelumnya 5172 ms)
- Pindah tab BUILDING 1 -> BUILDING 2: gambar terpaint dalam **383 ms** tanpa request jaringan baru
- Log API menunjukkan prefetch mengambil 31, 3, 5 berurutan masing-masing <1 ms setelah warm-up
`npx nuxt build` exit 0; `dotnet build -o bin/RackMap5` 0 error; API dev sekarang jalan dari
`api/bin/RackMap5/Api.dll` (log api5.out).
### Dashboard Server Metrics: Grafik Cepat Muncul (2026-11-16)

HIRO: "pada halaman dashboard server metrics lama muncul grafiknya, bisa tolong optimasi biar cepat
muncul?"

PENYEBAB: `/api/metrics` sendiri cepat (0,45-0,5 ms per request, diukur di log API). Masalahnya kadens
di frontend: `MetricsChart` polling tiap 5 detik, dan `MetricSparkline` baru menggambar garis setelah
ada titik data. Dengan satu sampel panel masih "Waiting for data…", jadi garis baru terlihat setelah
polling kedua - sampai 10 detik.

PERBAIKAN (MetricsChart.vue): konstanta `PRIME_SAMPLES = 8` dan `PRIME_MS = 450`; `schedule()`
memakai jeda 450 ms selama sampel masih kurang dari 8, lalu kembali ke `INTERVAL_MS` (5 s). Jadi
jendela grafik terisi dalam ~3,5 detik pertama alih-alih 40 detik (8 x 5 s), tanpa mengubah akurasi
(CPU tetap dihitung dari delta nyata, jendela sampel 450 ms masih jauh di atas MinCpuWindowTicks 20 ms).

VERIFIKASI: setelah reload dashboard, log API mencatat 10 request `/api/metrics` dalam 4 detik
(steady-state sendirian hanya ~1); tiap request 0,45-0,5 ms. `npx nuxt build` exit 0.
### Favicon: carbon:kubernetes (2026-11-16)

HIRO: "favicon ubah pakai carbon:kubernetes".

Sebelumnya app tidak punya favicon sama sekali (tidak ada `public/favicon.ico`, tidak ada `rel="icon"`
di head), jadi tab browser memakai ikon default.

- `web/public/favicon.svg` - glyph `carbon:kubernetes` (roda Kubernetes) diambil dari
  `@iconify-json/carbon` yang sudah terpasang, jadi tetap offline; `viewBox="0 0 32 32"`, fill
  `#00C16A` (aksen app), 1,1 KB.
- `nuxt.config.ts` - link pertama di `app.head.link`: `{ rel: 'icon', type: 'image/svg+xml', href:
  `${BASE_URL}favicon.svg` }`. `BASE_URL` dipakai supaya di produksi (IIS, `/INFRA-CAP`) path-nya benar.
  Literal `rel`/`as`/`type` diberi `as const` karena tanpa itu TypeScript melebarkan tipe array
  preload font menjadi `string` dan nuxt.config gagal typecheck.

VERIFIKASI: `GET /favicon.svg` -> 200 `image/svg+xml`, 1153 byte; head memuat
`<link rel="icon" href="/favicon.svg">`; glyph dirender 220 px di atas latar gelap, putih, dan abu -
bentuk roda Kubernetes jelas. `npx nuxt build` exit 0 dan `.output/public/favicon.svg` ikut ter-copy.
### Favicon Ikut Accent Color (2026-11-16)

HIRO: "favicon bisa ikut accent color?"

YA. `web/app/plugins/favicon-accent.client.ts` mengganti isi `<link rel="icon">` dengan `data:` URL
dari glyph yang SAMA, diwarnai dengan nilai `--ui-primary` yang sedang aktif.

DETAIL YANG MENENTUKAN HASILNYA:
- `useHead({ link: [{ key: 'favicon', ... href }] })`, BUKAN `link.href = ...`. Percobaan pertama
  memutasi elemen `<link>` langsung dan head manager (unhead) menimpanya kembali dengan href statis
  pada patch berikutnya, jadi tab tetap hijau apa pun yang dipilih. `key: 'favicon'` juga dipasang di
  nuxt.config supaya unhead MENGGANTI link statis itu, bukan menambah link kedua.
- Warna dibaca dari `--ui-primary`, bukan `appConfig.ui.colors.primary`, karena appConfig hanya
  menyimpan NAMA palet ("violet"); nilai warnanya baru ada setelah Nuxt UI menulis CSS variable.
- Nilainya bisa `oklch(...)`, jadi dikonversi ke #rrggbb lewat canvas 1x1 (`fillStyle` menerima oklch,
  `getImageData` mengembalikan byte). Kalau nilainya tidak bisa dibaca, plugin berhenti dan favicon
  statis tetap dipakai - bukan tab hitam.
- Repaint dipicu `watch` pada pasangan primary/neutral (jalur Theme Studio maupun restore cookie) dan
  MutationObserver pada class `<html>` (mode terang/gelap bisa me-resolve token berbeda).
- `setTimeout(..., 0)`, BUKAN `requestAnimationFrame`: rAF tidak pernah jalan di tab background, dan
  versi rAF terbukti sama sekali tidak mengubah apa pun saat diuji. Ini yang paling memakan waktu.
- `public/favicon.svg` ikut disamakan ke `#00DC82` supaya sebelum JS jalan warnanya sudah benar.

VERIFIKASI (browser): accent default -> link jadi data URL dengan `fill="#00dc82"` (= `--ui-primary`
#00DC82); cookie diubah ke violet + reload -> `fill="#a684ff"` (= oklch 70.2% 0.183 293.541); jumlah
`<link rel="icon">` tetap 1. `npx nuxt build` exit 0.
### Field Description Dihapus dari Modal Add/Edit Rack (2026-11-18)

HIRO: "hapus aja deh section itu, tidak butuh, pastikan clear code nya, dah hanya pada modal ini saja
jangan malah hapus page lain".

Deskripsi rack memang tersimpan dan dikembalikan API, tetapi tidak pernah tampil di layar mana pun -
satu-satunya pemakaian yang terlihat adalah di form Edit, dan itu pun tidak terjangkau karena tombol
"Edit rack" tidak ada di UI (fungsi `openEditRack` tidak dipanggil dari template). Jadi field itu
menghasilkan input yang tidak berefek.

YANG DIHAPUS (hanya `web/app/pages/networks/network-rack.vue` + tipe payload-nya):
- `<fieldset>` "Description (optional)" beserta `UInput` rackDraft.description
- `description` dari inisialisasi `rackDraft`, dari reset `openAddRack`, dari prefill `openEditRack`,
  dan dari payload `saveRack`
- potongan `rack.description` pada `aria-label` marker peta (tidak ada lagi field untuk dibacakan)
- `NetworkRackInput` di `types/index.ts` sekarang meng-Omit `description`, karena form ini memang tidak
  membawa field itu lagi

TIDAK DISENTUH: kolom `NetworkRack.Description` di database, validasi/PUT/POST di
`NetworkRacksController`, dan halaman lain (access-point.vue, dsb). Rack lama yang sudah punya
description tetap menyimpannya di DB; halamannya saja yang tidak lagi mengirim/membacanya.

VERIFIKASI: modal Add rack hanya punya satu input (Rack name) dan `hasDescription: false`; payload
tanpa description diterima API - POST /api/network/floor-maps/3/racks mengembalikan 201 dengan
`description: ""` (row uji id 18 lalu dihapus, 204). Sisa kata "description" di file itu semuanya milik
toast/subtitle modal, bukan field rack. `npx nuxt build` exit 0.
### Struktur URL: Register PC Di Bawah /device (2026-11-18)

HIRO: "ubah struktur link. saya mau pc ledger, standby pc, factory pc, dispose ada di dalam link
/device. misal device/pcledger".

PATH BARU (Nuxt file-based route, folder `web/app/pages/device/`):
- /device/pcledger
- /device/standbypc
- /device/factorypc
- /device/dispose

YANG DIUBAH:
- Empat file dipindah dengan `git mv` dari `app/pages/*.vue` ke `app/pages/device/*.vue`. Karena
  standbypc.vue dan dispose.vue mengimpor `./pcledger.vue` secara RELATIF, pemindahan bersama membuat
  import itu tetap valid tanpa disentuh.
- `layouts/default.vue`: semua `to:` pada group Device Ledger dan pada daftar menu datar diubah ke
  `/device/...` (8 tempat), plus komentar contoh milik HIRO ikut diperbarui supaya tidak menyesatkan.

VERIFIKASI (browser): keempat URL merender judul yang benar (PC Ledger 452 records, Standby PC,
Factory PC 10 rows, Dispose), tidak ada error di halaman, dan keempat link sidebar sudah menunjuk ke
`/device/*`. `npx nuxt build` exit 0.
Catatan: URL lama (/pcledger dst) tidak lagi ada - SPA akan menampilkan halaman 404 untuk bookmark lama.
### Page UPS Register (2026-11-18)

HIRO: "buat 1 page bernama UPS. page ini berisikan list UPS yang ada. disini user bisa add, delete, edit
data ups nya. datanya ada di reff/Screenshot 2026-11-09 155526_035615.png tapi jangan includekan kolom
ups condition".

MODEL: kolom sheet = No, Brand, Model, SN, UPS Condition (Physical Condition + Lamp Indicator), Location.
Condition TIDAK dimodelkan sama sekali (bukan disembunyikan) - dia tidak ada di entity, DTO, maupun form.

BACKEND:
- `Domain/UpsUnit.cs` (Id, Brand, Model, SerialNumber, Location, CreatedAt) + DbSet `UpsUnits`
- `Controllers/UpsController.cs` di `api/ups`: GET list, GET id, POST/PUT/DELETE Admin-only. Validasi:
  keempat field wajib, panjang 60/120/60/160, dan S/N duplikat ditolak dengan kalimat ramah
  ("Serial number ... is already registered") karena S/N adalah natural key sheet.
- Migration `20261118135736_AddUpsUnits` (tabel) + `20261118140010_SeedUpsRegister` (20 baris awal dari
  screenshot, dijaga `IF NOT EXISTS (SELECT 1 FROM [UpsUnits])` supaya sekali jalan; Down menghapus
  tepat 20 S/N itu). Dua-duanya sudah di-apply ke DB dev.

FRONTEND: `pages/device/ups.vue` (UDashboardPanel + PageHeader, kartu header dengan jumlah unit, kotak
cari, tabel No/Brand/Model/SN/Location/Actions, modal Add/Edit, modal konfirmasi Delete, toast). Menu
"UPS" ditambahkan di grup Device Ledger (lucide:battery-charging, ditambahkan juga ke
icon.clientBundle karena ikon menu berasal dari data, bukan template).

VERIFIKASI: API - GET 20 baris, POST 201, S/N duplikat 400, PUT 200, DELETE 204. Browser - halaman
merender 20 baris tanpa kolom condition, Add (jadi 21), Edit (location berubah), Delete (kembali 20),
search "PowerPlus" menyaring jadi 4 baris, ikon menu & header terender. `npx nuxt build` exit 0.
CATATAN: API dev sekarang jalan dari `api/bin/RackMap6/Api.dll` (log api6.out).
### UPS Page Disamakan Dengan Page Device Lain (2026-11-18)

HIRO: "sesuaikan style modal, tombol, dan animasi seperti page device lain".

Yang dipakai sekarang SAMA PERSIS dengan PC Ledger (sumber acuannya dibaca langsung dari
`pages/device/pcledger.vue`, bukan ditebak dari kelasnya):

- SHELL: `UDashboardPanel :ui="{ body: 'p-6' }"` + kartu header `anim-fade-up rounded-lg border ...
  bg-elevated p-4`; judul `<h1 class="text-lg font-bold tracking-wide">` + subjudul `text-xs text-muted`
  dengan "· N units"; search `UInput` ber-ikon, `w-72`, `:ui="{ base: 'h-9' }"` dan tombol clear di #trailing.
- TOMBOL ADD: `color="primary" label="Add UPS" class="record-add-hover stable-hover-hitbox"` dengan
  `<ChannelAddIcon />` di #leading.
- TOMBOL CANCEL: `color="red" variant="ghost" icon="basil:cancel-outline" label="Cancel" class="cancel-hover"`.
  TOMBOL SAVE: `record-save-hover` saat edit, `channel-add-hover` saat menambah (persis pola pcledger).
  TOMBOL DELETE modal: `color="error" class="record-delete-hover trash-bin-hover"` + `TrashBinIcon`.
- AKSI BARIS: bukan UButton, tapi `<button>` native xs bergaya sama dengan pcledger (komentar pcledger:
  tiga pohon komponen reaktif per baris itu pemborosan), kelas `pencil-hover` + `PencilIcon` dan
  `trash-bin-hover` + `TrashBinIcon` supaya animasi pensil/tempat sampahnya identik.
- MODAL FORM: `#content` sendiri (bukan slot vendor): header ikon `RecordAddIcon` di plat `size-9`,
  judul `text-sm font-semibold`, subjudul `text-xs`, tombol X yang hover-nya merah; label section
  `text-[11px] uppercase tracking-wider`; footer `border-t` dengan tombol Cancel + Save.
  Glow memakai `.network-modal-glow` (resep rumah yang sama, global di main.css) karena `.pl-record-modal`
  milik pcledger ter-scope dan tidak menembus konten yang di-teleport.
- MODAL DELETE: klip `overflow-hidden rounded-xl`, wash `bg-error/20 blur-3xl` di pojok, badge trash
  `size-11 rounded-full`, kotak identitas `dl` di `bg-elevated/60 ring-default`, footer band `bg-elevated/40`.
- IKON HEADER: komponen baru `UpsIcon.vue` (SVG inline baterai + bolt) memakai kelas tilt `pc-add-tilt`
  yang sama dengan PcLedgerIcon/StandbyIcon, dengan pulse opacity lembut dan reduced-motion guard.
- TABEL: `anim-fade-up` card, sticky header uppercase, baris `hover:bg-primary/5`, dan footer band
  "Showing X of Y" seperti register device lain.

VERIFIKASI (browser 1440x900): header + ikon + tombol Add memakai kelas yang benar; 20 baris; modal
form punya `.network-modal-glow` (::before 250px, rgb(0,220,130), opacity .14, overflow hidden) dan
tombol `channel-add-hover`/`cancel-hover`; modal delete tampil seperti dialog hapus device lain
(wash + kotak identitas); Add lewat UI -> 21 baris, Delete -> kembali 20 tanpa sisa. `npx nuxt build` exit 0.
### UPS Page: Action View (2026-11-18)

HIRO: "tambah action view".

- Tombol mata (SVG eye outline + iris) sebagai aksi PERTAMA di kolom Actions, memakai bentuk tombol xs
  native yang sama dengan pencil/trash. Hover cuma menggerakkan iris (glance 820ms), tombolnya tetap
  datar - sejalan dengan aturan HIRO soal hover yang tidak boleh menggerakkan chrome tombol.
- Kolom Actions sekarang SELALU tampil (sebelumnya hanya untuk admin), karena view berguna untuk semua
  user; pencil dan trash tetap `v-if="isAdmin"`. Colspan baris loading/empty jadi tetap 6.
- Modal read-only `showView`: header ikon UpsIcon + judul "BRAND MODEL" + "S/N ... · UPS details",
  tombol X, label section UNIT DETAILS, kotak `dl` berisi Brand, Model, S/N, Location, dan Registered
  (stempel createdAt diformat "18 Nov 2026, 14:00" lewat formatStamp), footer tombol Close.
  Glow memakai `.network-modal-glow` seperti dialog lain.

VERIFIKASI (browser): tombol mata ada + SVG-nya terender; klik -> modal berisi 5 baris detail dengan
data unit yang benar; kelas `network-modal-glow` aktif di content; aturan hover terpasang di media
(hover:hover) dengan keyframes ter-scope `ups-eye-glance-f319bd3f` dan override reduced-motion;
`npx nuxt build` exit 0.
### Page User Management Lambat - Cold SQL, Bukan Halamannya (2026-11-18)

HIRO: "page user management lama load nya bro".

### Pengukuran (bukan dugaan)

- API hangat: `GET /api/users` 5-8 ms, `GET /api/users/roles` 5-8 ms.
- API setelah idle: `GET /api/users` **4798 ms**, sementara `GET /api/users/roles` yang dikirim di
  detik yang sama **12,6 ms**. Jadi yang lambat query users-nya, bukan koneksi/pool, dan bukan halamannya.
- Dev server: kunjungan PERTAMA ke page apa pun ~4 s (`/audit` 3,96 s, `/users` 4,61 s), kunjungan
  kedua 0,70 s. Ini compile-on-demand Vite, bukan berat page users.
- Build produksi (SPA `.output` disajikan + `/api` diproxy): `/users` 1,01 s pertama, 0,53 s kedua;
  `/device/ups` 0,69 s. Jadi di deployment IIS page ini setara page lain.

### Perbaikan

1. `api/Services/SqlWarmup.cs` (hosted service, didaftarkan di `Program.cs`): tiap 60 detik menjalankan
   `SELECT COUNT(*)` pada `[Users]` dan `[Roles]` - agregat termurah yang tetap menyentuh data page-nya.
   Tidak menyimpan apa pun (tidak ada cache yang bisa basi) dan kegagalan di-swallow supaya warm-up
   yang tidak bisa menghubungi SQL tidak menjatuhkan API. Log: "Reference tables kept warm (HH:mm:ss)".
2. `web/app/layouts/default.vue` - `warmAdminRegisters()`: setelah user terdeteksi admin, kedua read
   (`/api/users`, `/api/users/roles`) dikirim saat browser idle lewat `requestIdleCallback`. Tidak
   menyimpan hasil (page tetap fetch sendiri, hanya tidak menunggu koneksi dingin). Pakai `watch`
   terhadap `isAdmin`, bukan baca sekali, karena layout bisa mount sebelum session dipulihkan dari token.

### Verifikasi

- Warm-up terbukti jalan: proses QA baru di `:5101` -> log "Reference tables kept warm (16:58:00)",
  `/api/users` pertama **91 ms** (dibanding 4798 ms pada proses lama yang idle).
- Frontend: setelah login, `performance` resource timing menunjukkan 2 request `/api/users*` (4812 ms
  untuk users - inilah cold hit yang tertangkap) tanpa membuka page-nya.
- `dotnet build` 0 error, `npx nuxt build` exit 0.

### Yang masih perlu

API utama di `:5099` masih menjalankan build lama; `Stop-Process` butuh persetujuan HIRO, jadi restart
belum dijalankan. Setelah API di-restart dengan build baru, page users tidak lagi bergantung pada
lama idle mesin.

### Restart API + Dev Server (2026-11-18)

- API lama (`bin/RackMap6`, PID 31676) dan instance QA (`bin/RackMap7` di `:5101`, PID 32892) dihentikan;
  port 5099/5101 bersih. API baru jalan dari `api/bin/RackMap7/Api.dll` di `:5099` (log `api/api9.out`),
  boot normal: "Now listening on: http://localhost:5099" + "Reference tables kept warm".
- `/api/users` pada proses baru yang baru boot: **103 ms** (proses lama setelah idle: 4798 ms).
- Dev server dihidupkan ulang: `NUXT_API_PROXY_TARGET=http://localhost:5099 NUXT_IGNORE_LOCK=1 npm run dev`
  (log `web/dev.out`), `GET /api/auth/me` lewat proxy mengembalikan 401 JSON (bukan index.html).
- Verifikasi browser: page `/users` kunjungan pertama **1,15 s** dengan 4 baris (sebelumnya 4,61 s).
### Fix: Dev Server 500 - TDZ di warmAdminRegisters (2026-11-21)

HIRO: "cek dev server eror 500". Penyebabnya bug saya sendiri di perubahan sebelumnya:

```
ERROR [Unhandled rejection] ReferenceError: Cannot access 'stop' before initialization
 > watch.immediate  layouts/default.vue:304
 > warmAdminRegisters  layouts/default.vue:301
```

`const stop = watch(isAdmin, ..., { immediate: true })` - dengan `immediate: true` callback-nya jalan
SINKRON di dalam panggilan `watch()`, jadi saat callback menyentuh `stop()` variabel itu masih di
temporal dead zone (baru diassign setelah `watch()` return). Effect-nya: layout gagal mount, dev
server balas 500, dan error-nya terulang 16x per page load (29 kemunculan sebelum diperbaiki).

FIX: `stop()` dibuang dari callback. Tidak perlu - flag `warmed` sudah membuat callback idempoten,
watcher-nya biarkan hidup. Komentar di kode menjelaskan jebakan TDZ-nya supaya tidak diulang.

VERIFIKASI (dev server, 3x hard reload): jumlah "Cannot access 'stop'" tetap 29 (tidak nambah),
`GET /` `/users` `/device/ups` `/device/pcledger` `/networks/network-rack` `/networks/access-point`
semuanya **200**, 0 baris "500" di dev.out, `/api/users` tetap terkirim (200, 7,9 ms), `npx nuxt build`
exit 0.
### Redesign: Halaman Restricted Access (2026-11-21)

HIRO: "redesign page restricted access, buat yang bagus dan kreatif".

SEBELUM: `UAlert color="warning" variant="soft"` - satu baris kuning datar berisi "Restricted access" +
"Only an Admin can ...". Tidak memberi tahu apa yang ada di balik blokir, siapa yang sedang login,
atau harus apa. Terbaca seperti jalan buntu, bukan batas izin.

SESUDAH: komponen baru `web/app/components/RestrictedAccess.vue`, dipakai di `pages/audit.vue` dan
`pages/users.vue` (state-nya identik, jadi tidak boleh kembar dua versi):

- Kartu `max-w-2xl` memusat, `rounded-2xl border border-default bg-elevated/60 backdrop-blur-sm`,
  dua wash aksen (primary/15 kanan-atas, info/10 kiri-bawah) yang di-clip kartu.
- Badge kunci 80px (`size-20`) dengan satu halo pulse 3,4 s - halo adalah ring terpisah yang
  absolute, jadi mark-nya sendiri tidak pernah bergerak (tidak ada layout shift).
- Chip "ADMIN ONLY" (uppercase, 11px), judul `text-xl sm:text-2xl`, deskripsi `max-w-md`.
- Daftar isi halaman (3 baris) - ini yang mengubah "denied" jadi "ini yang kamu lewatkan".
- Baris sesi: "Signed in as QA Staff · Staff" dengan role sebagai chip warning.
- Aksi: "Back to dashboard" (primary) + "Sign out" (ghost, logout lalu navigateTo('/login')).
- Masuk dengan `ra-rise` 460ms; semua animasi mati di `prefers-reduced-motion`.

VERIFIKASI (browser, user Staff `zz-qa-staff` sementara, sudah dihapus lagi):
- `/users` dan `/audit` sama-sama menampilkan kartu; judul "User Management" / "Log Audit";
  3 baris fitur; baris sesi "Signed in as QA Staff · Staff"; aksi "Back to dashboard" + "Sign out".
- 6/6 ikon terender (mask `data:image/svg+xml`) - `i-lucide-filter` ternyata TIDAK ada di bundle
  (mask none), diganti `i-lucide-search` yang sudah terbukti ada.
- Light mode (`.dark` dilepas): card oklab(0.967/0.6), baris oklab(0.967/0.7) + border oklch(0.92) -
  baris sengaja dibuat `bg-elevated/70` (bukan `bg-default/20` yang putih-di-atas-putih).
- Mobile 390px: kartu 342px di x=24, tanpa overflow horizontal.
- `npx nuxt build` exit 0.
### Fix: restart-dev.ps1 - login gagal "Cannot reach the server" tiap restart (2026-11-21)

HIRO: "setiap saya restart selalu ada error setiap kali melakukan login. Cannot reach the server.
Check your network connection or contact the administrator."

AKAR MASALAH (bukan Nuxt, bukan halaman login): API .NET di :5099 mati. `web/dev-server.log` penuh
`ERROR http proxy error: /api/auth/login` + `AggregateError [ECONNREFUSED]` - Vite proxy tidak bisa
menghubungi target. Yang hidup cuma web (200), jadi halaman login tampil normal dan HANYA tombol login
yang gagal. Diverifikasi live saat sesi ini: `curl :5099/api/auth/me` = 000 (mati) sementara
`curl :3000/` = 200, dan login lewat proxy = **502**. Script lama hanya start ulang Nuxt, tidak pernah
menyentuh API - API mati bersama terminal yang menjalankannya, dan restart web berikutnya tidak
memperbaikinya. Pesan error di login.vue baris 30 adalah fallback "else" untuk error apa pun tanpa
status (termasuk 502 dan HTML-dari-SPA), jadi pesannya identik untuk dua sebab berbeda.

SCRIPT BARU (`web/restart-dev.ps1`), berurutan:
1. Set `NUXT_API_PROXY_TARGET=http://localhost:5099`, hapus `NUXT_APP_BASE_URL` (seperti sebelumnya).
2. **Preflight API**: probe `GET /api/auth/me`. Kalau 000 -> start API dari
   `api/bin/Debug/net10.0/Api.dll` (kalau ada; fallback `dotnet run --no-launch-profile`), lalu tunggu
   sampai 401 dengan batas 90 s. Gagal -> cetak 20 baris `api/dev-api.err` dan exit 1.
3. Kill node InternalApp, lalu TUNGGU port 3000 benar-benar bebas sebelum start. Kalau port masih
   terikat, Nuxt pindah ke 3001 diam-diam dan di browser hasilnya sama saja dengan server mati.
4. Start Nuxt dengan `NUXT_IGNORE_LOCK=1` (lock basi dari kill sebelumnya memblokir start) dan
   redirect di level `Start-Process` (`-RedirectStandardOutput/-RedirectStandardError`), BUKAN
   `> file` di dalam cmd - redirect shell cuma menutupi npm, cmd.exe tetap memegang handle stdout
   pemanggil sehingga `| tail` tidak pernah EOF dan skripnya tergantung.
5. **Gate verifikasi**: halaman harus 200 di :3000, DAN `/api/auth/me` harus 401 LEWAT proxy :3000.
   401 membuktikan request sampai ke API; 200 berisi index.html berarti `NUXT_API_PROXY_TARGET` tidak
   sampai ke dev server - itu sebab login gagal dengan pesan yang sama. Gagal -> log + exit 1.

Ada switch `-WebOnly` untuk restart Nuxt saja tanpa menyentuh API.

VERIFIKASI (dua skenario, dijalankan sungguhan):
- API hidup: API already running (401) -> kill 3 node -> 0 sisa -> page 200 -> proxy 401 -> Ready, 5 s.
- API mati (skenario yang dilaporkan): `api=000`, login via proxy 502 -> skrip: "API not answering -
  starting it" -> API ready -> page 200 -> proxy 401 -> Ready. Login di browser sungguhan lewat form
  :3000 -> Dashboard sebagai Administrator.
### Animasi: halaman Restricted Access (2026-11-21)

HIRO: "saya mau lu animasikan icon, button, label nya, buat yang kreatif dan keren".

Kunci: lock-nya diubah dari `UIcon` (CSS mask, satu span, tidak ada bagian dalam yang bisa dianimasikan)
ke **SVG inline** dengan shackle sebagai `<g>` sendiri. Dua animasi di elemen yang sama akan saling
menimpa, jadi drop dan tug dipisah ke dua `<g>` bersarang.

Yang bergerak:
- Shackle: drop sekali saat masuk (`ra-shackle-drop`, overshoot), lalu **tug** tiap 5,6 s
  (`ra-shackle-tug`) - ini yang membaca sebagai "terkunci" tanpa mengubah satu kata pun.
- Hover kartu -> padlock **rattle** sekali (`ra-rattle` 620ms), lalu kembali ke tug.
- Mark: pop-in 520ms dengan overshoot, lapisan dalam bernapas 4,6 s (scale 1 -> 1,045).
- Halo: pulse 3,4 s (halo lama dipertahankan).
- Chip "ADMIN ONLY": titik warning berdenyut 2,4 s; hover kartu -> tracking melebar 0 -> 0,12em
  (1,32px terukur), tanpa reflow.
- Baris fitur: masuk bertahap 0,14/0,21/0,28 s; hover -> bg primary/10, border primary/30, ikon geser 3px.
- Tombol: chrome TIDAK BERGESER - hanya ikon terdepan yang miring/arah (Back -> geser 3px,
  Sign out -> geser 2px + rotate -6deg). Transform, bukan margin, supaya tidak ada reflow.
- Dua wash sudut drift 20 s / 26 s (arah berlawanan) supaya glass tidak pernah benar-benar diam.
- Semua mati di `prefers-reduced-motion` (diuji: 15 selector, semua `animationName: none`,
  0 animasi aktif di dalam kartu).

CATATAN TEKNIS: aturan hover `.ra-title { transform: translateY(-1px) }` saya buang, bukan dibiarkan -
entrance fade-up memakai `fill-mode: both`, dan keyframe terakhir `transform: none` mengalahkan aturan
hover (terukur: transform tetap identity). CSS mati tidak ditinggal.

VERIFIKASI (browser, user Staff sementara, sudah dihapus): animasi terpasang dan JALAN
(`currentTime` 31.135 ms, playState running), hover kartu -> rattle + tracking 1,32px, hover baris ->
bg primary/10 + ikon matrix(...3,0), hover tombol -> ikon 3px / rotate -6deg, stroke SVG
rgb(0,220,130) (ikut accent), SVG 37px di dalam badge 80px, tanpa overflow, 0 error konsol,
`npx nuxt build` exit 0.
### Sign out jadi merah saat hover (2026-11-21)

HIRO: "tombol sign outnya jadi merah ketika di hover".

`.ra-out` adalah satu-satunya kontrol di kartu itu yang tidak memberi sinyal apa pun soal sifatnya,
padahal dia mengeluarkan user dari sesi. Sekarang hover -> teks DAN ikon merah (keduanya ikut
`currentColor`, jadi satu deklarasi warna cukup) + background error 12%. Ikon tetap membawa rotate
-6deg yang sudah ada. Dijaga di `@media (hover: hover) and (pointer: fine)` supaya tap di layar sentuh
tidak meninggalkan :hover yang nyangkut. Warna memakai `--ui-error` yang sama dengan
`.record-delete-hover`, bukan merah hard-coded.

VERIFIKASI (browser): hover -> color oklch(70.4% 0.191 22.216) = persis `--ui-error`
(oklch(0.92 0.004 286.32) saat diam), bg error/12, ikon rotate -6deg; keluar hover -> kembali netral.
`npx nuxt build` exit 0.
### Dashboard: 7 kartu modul (2026-11-21)

HIRO: "7 kartu, design yang keren, saya prefer ada animasinya".

SEBELUM: grid dashboard berisi 3 kartu - CCTV (angka asli) + DUA placeholder mati (`opacity-50`,
`pointer-events-none`, angka 0) untuk Handover Log dan Audit Log, padahal kedua halamannya sudah ada.
Angka 0 itu bukan data, cuma placeholder yang lupa dihapus.

SESUDAH: komponen baru `web/app/components/DashboardCard.vue` + grid di `pages/index.vue` diisi 7 kartu
modul, semua dengan angka ASLI dari API:
- CCTV Access Requests 13 (`cctv_log_book`), Handover Log Book 5 (`handover_log_book`),
  PC Ledger 453 (`pc_ledger`), Factory PC 10 (`factory_pc`) - semuanya dari `/entities`.
- UPS Register 20 (`/api/ups`), Network Racks 4 (`/api/network/floor-maps?scope=rack`),
  Access Points 4 (`scope=ap`).
- Kartu ke-7 (Access Points) `lg:col-span-3` karena 7 kartu tidak habis dibagi 3 kolom (3+3+1);
  dia memuat breakdown per floor (BUILDING 1 = 3, BUILDING 2 = 1) supaya baris terakhir penuh dan
  kartu lebar itu memang berguna, bukan cuma melebar.
- Audit Log + User Management TIDAK dimasukkan: itu halaman admin/system, bukan modul data, dan
  keduanya role-gated - kartunya akan jadi jalan buntu bagi non-admin.

ANIMASI (di `DashboardCard.vue`, semua di balik `@media (hover:hover) and (pointer:fine)`):
- Kartu terangkat 4px, border -> primary/40, shadow-xl.
- Glow warna modul muncul di pojok ikon (opacity 0 -> 1, 420ms), di-clip `overflow-hidden`.
- Chip ikon "mengangguk" -6deg + scale 1,05 (transform, bukan margin, jadi chrome tidak bergeser).
- Chevron geser 4px + berubah warna primary; ini satu-satunya elemen yang benar-benar berpindah,
  karena dia yang berarti "lanjut".
- Sheen sekali lewat 620ms (tidak loop).
- Semua transisi 0s di `prefers-reduced-motion`, termasuk `.dc` sendiri - transisi lift datang dari
  Tailwind di root kartu, jadi ikut di-reset eksplisit.

CATATAN TEKNIS: nama ikon di `DashboardCard` datang dari array di script, dan scanner Nuxt Icon tidak
membaca array script - jadi 6 nama ikon ditambahkan manual ke `icon.clientBundle.icons` di
`nuxt.config.ts` (kalau tidak, ikonnya render sebagai span kosong tanpa error).

VERIFIKASI (browser 1440x1000): 7 kartu dengan angka 13/5/453/10/20/4/4; baris 1-2 isi 3 kartu
@373px, baris 3 kartu lebar 1168px; chips "BUILDING 1 3 / BUILDING 2 1"; hover kartu -> translate
0 -4px, glow opacity 1, chip matrix(...)=rotate(-6)scale(1.05), chevron translate 4px + rgb(0,220,130),
sheen dc-sheen; keluar hover balik ke none; light mode chip emerald-600 di kartu putih; tanpa overflow;
`npx nuxt build` exit 0.
### Dashboard: grid 4 kolom (2026-11-21)

HIRO: "bisa buat 4 col?".

- Grid: `grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-4`. Empat kolom baru aktif di >=1280px;
  di 1024-1279 tetap 3 kolom karena kartu 4 kolom di lebar itu cuma ~237px dan labelnya jadi tidak
  enak dibaca.
- Kartu Access Points ikut disesuaikan: `lg:col-span-3` -> `lg:col-span-2`. 6 kartu normal + 1 kartu
  lebar 2 kolom = 4 + 4, jadi dua baris penuh tanpa lubang (sebelumnya di 3 kolom: 3 + 3 + 3).
- Chevron dipindah dari flex row ke `absolute right-4 top-5`. Di 4 kolom barisnya sempit dan
  "CCTV Access Requests" terpotong jadi "CCTV Access..." - chiplenya masih di alur flex, tapi panah
  tidak lagi ikut makan lebar.
- Padding kartu `p-6` -> `p-4 sm:p-5`, chip `size-11` -> `size-10 sm:size-11`, gap 4 -> 2.5/3.
- Label: `truncate` -> `line-clamp-2`. Nama modul yang terpotong lebih buruk daripada kartu yang
  sedikit lebih tinggi; baris dalam satu row tetap sama tinggi karena grid stretch.

VERIFIKASI (browser, 3 lebar):
- 1920x1080: 4 kolom, kartu 401px, kartu lebar 822px, semua label 1 baris.
- 1440x1000: 4 kolom, kartu 281px, lebar 582px, hanya "CCTV Access Requests" jadi 2 baris.
- 1280x900: 4 kolom, kartu 237px, lebar 494px, 4 label 2 baris, TIDAK ADA yang terpotong.
- Hover masih utuh: translate 0 -4px, glow 1, chevron translate 4px, sheen dc-sheen, shadow-xl;
  keluar hover balik ke none. Tanpa overflow horizontal. `npx nuxt build` exit 0.
### Dashboard: Server Metrics jadi kolom vertikal di kiri (2026-11-21)

HIRO: "bisa buat server metrics berjejer vertical di kiri? jadi card bisa disusun di kanan".

- Layout: `grid xl:grid-cols-[300px_minmax(0,1fr)]` - panel metrics kolom kiri 300px, kartu modul di kanan.
  Di bawah xl (1280) tetap menumpuk ke atas seperti semula.
- Panel metrics jadi container-aware (`@container` di UCard):
  - Tiles CPU/RAM/Disk: `grid-cols-1` + divide-y di kolom sempit, 3 sejajar hanya kalau panel >=520px.
    Sebelumnya `sm:grid-cols-3` (viewport) - di kolom 300px itu bikin 3 grafik berdesakan.
  - Subtitle "Live host load..." dan baris "N samples" disembunyikan kalau panel <520px.
  - Tinggi sparkline 72px -> 48px di kolom sempit, diukur pakai ResizeObserver pada `$el` kartu
    (bukan viewport), karena komponen yang sama dipakai di dua lebar.
  - WAJIB: `ref` pada komponen (UCard) mengembalikan INSTANCE, bukan DOM - `observe()` langsung
    melempar "parameter 1 is not of type 'Element'" dan seluruh halaman jadi 500. Harus `$el`.
  - Timestamp "Updated HH:MM:SS" tadinya `sm:inline` (viewport) - di viewport 1920 dia TETAP tampil di
    dalam kolom 300px dan bikin header wrap 2 baris. Diganti `@min-[520px]:inline`.
- Grid kartu ikut container-aware: `@min-[560px]:grid-cols-2 @min-[780px]:grid-cols-3 @min-[1060px]:grid-cols-4`,
  jadi jumlah kolom ngikut lebar area kartu, bukan lebar viewport. Kartu Access Points (wide) ikut
  container: span 2 / 3 / 2 kolom, dan 6 kartu + 1 wide selalu memenuhi baris (2, 3, atau 4 kolom).

VERIFIKASI (browser):
- 1920x1080: panel 300x518 di kiri (x=232), kartu 4 kolom @321px baris 1-2, kartu lebar 662px.
- 1440x1000: panel 300x518, kartu 3 kolom @274px, 3 baris.
- 1280x900: panel 300x518, kartu 2 kolom @334px, 4 baris.
- 700x900: panel full width 637x281 (spark 72px, 3 grafik sejajar), kartu 2 kolom @309px.
- Hover kartu tetap: translate 0 -4px, glow 1, chevron 4px. Tanpa overflow horizontal di semua lebar.
- `npx nuxt build` exit 0. 29 ERROR di dev.out semuanya bug lama `warmAdminRegisters`
  ("Cannot access 'stop' before initialization" di layouts/default.vue) - TIDAK bertambah.
### Dashboard: metrics setinggi viewport + animasi sonar (2026-11-21)

HIRO: "tinggi bagian server metrics nya buat penuh layar/responsive. ping live nya tambah animasi sonar".

TINGGI:
- `index.vue`: wrapper konten jadi `flex min-h-full flex-col gap-6`, grid dua kolom jadi `xl:flex-1`.
  Panel metrics ikut `h-full` -> tingginya mengikuti sisa ruang di bawah banner, sampai dasar viewport.
- `MetricsChart`: UCard jadi `flex flex-col`, body `flex-1`, tiles `h-full grid-rows-3` (1 baris kalau
  panel melebar), dan sparkline dapat prop `fill` (baru di `MetricSparkline`) - canvas mengikuti
  tinggi elemen (`wrapEl.clientHeight`), bukan angka `height`. Jadi 3 grafik membagi tinggi kolom,
  tidak ada pita kosong di bawah tiap grafik.
- Kartu modul: grid kanan `xl:h-full xl:auto-rows-fr`, root UCard jadi `flex flex-col`, body `flex-1`,
  dan konten kartu `flex flex-col justify-center` -> kartu ikut tinggi baris dan isinya center,
  bukan menempel ke atas. Angka `text-3xl -> @min-[1060px]:text-4xl` dan chip `size-11 -> size-12`
  supaya kartu 395px tidak terasa kosong.
- 6 kartu + 1 wide tetap memenuhi baris di 2/3/4 kolom.

SONAR:
- `.live-dot` (span 6px) dapat `::before` + `::after` sebagai cincin yang mengembang 1 -> 3.6x dan
  memudar (2600ms, delay 1300ms, jadi selalu ada satu cincin terbang). `background: inherit`
  supaya warnanya ikut status (primary/dimmed/error) tanpa menyalin palet.
- Offline: tanpa cincin (`.live-dot--offline::before/::after { animation: none }`).
- Connecting: cincin lebih lambat (3400ms).
- `prefers-reduced-motion`: semua animasi mati, cincin `opacity: 0`.
- Diukur: transform ::before 1 -> 3.08 dalam 0.5s, opacity 0.5 -> 0.12 (animasi benar-benar jalan).

VERIFIKASI (browser, tinggi panel == tinggi kolom kartu di ketiga lebar):
- 1920x1080: panel 300x810 (bottom 1056 dari viewport 1080), kartu 321x395, spark 145, chip 48, angka 36px.
- 1440x1000: panel 300x730 (bottom 976), kartu 274x230, spark 134.
- 1280x900: panel 300x630 (bottom 876), kartu 342x143, spark 134.
- 1100x900 (di bawah xl, menumpuk): panel full width 843x330, spark 121, kartu 268x93 - layout tidak
  ikut di-stretch.
- Hover kartu tetap (translate -4px, glow 1, chevron 4px, sheen). Tanpa overflow horizontal.
- `npx nuxt build` exit 0.
### Dashboard: pie chart chassis menggantikan 2 kartu (2026-11-21)

HIRO: "saya mau tambahkan pie chart untuk menggantikan card cctv access request dan handover logbook...
presentase computer chasis berdasarkan tipenya... style seperti https://vue.primeuipro.dev/charts (tab pie)".

DATA: 3 tipe chassis di pc_ledger (453 record) - Desktop 191 (42.2%), Notebook 166 (36.6%), Tablet 96 (21.2%).

ENDPOINT BARU (API): `GET /api/records/{entityId}/distribution?field=chassis`
- `DynamicRecordService.FieldDistributionAsync` - GROUP BY TextValue di SQL, soft-deleted dibuang,
  kosong dilaporkan sebagai "(kosong)" supaya total tetap sama dengan recordCount entity.
- `RecordsController.Distribution` -> `{ field, label, total, items: [{value, count}] }`.
- Field tidak ada -> 404 (NotFoundException -> handler global), bukan 500.
- ALASAN ADA: tanpa ini dashboard harus menarik 453 row lengkap (17 field) cuma untuk menghitung 3 nilai.
- CATATAN DEPLOY: endpoint ini belum ada di server kantor - API harus di-redeploy (flashdisk) bareng web.

KOMPONEN: `web/app/components/ChassisMixCard.vue`
- SVG doughnut, BUKAN canvas: tiap slice satu `<circle pathLength="100">` + dasharray, jadi hover/focus
  dan sweep-in cukup CSS, tanpa pointer maths + redraw loop, dan tajam di DPI apa pun.
- Tengah donut = total; hover slice -> readout ganti jadi persentase + nama tipe (meniru demo PrimeUI
  "slice hover updating the center readout").
- Legend = swatch + nama + jumlah + persen; hover legend row juga menyorot slice-nya (satu permukaan kontrol).
- Warna: slice 1 `var(--ui-primary)` (ikut accent theme), lalu #38BDF8, #A78BFA, dst. Track `stroke-default`.
- Animasi: sweep-in 700ms per slice, delay 90ms per slice, 0.7% celah antar slice supaya tidak menyatu.
  `prefers-reduced-motion` -> transisi mati.
- PENTING: `ready` (pemicu sweep) pakai setTimeout 60ms, BUKAN requestAnimationFrame - rAF tidak pernah
  jalan di tab yang tidak fokus, jadi dashboard yang dibuka di background tab akan menggambar donut
  collapsed "0 100" selamanya.

GRID: 2 kartu (CCTV 13, Handover 5) dihapus dari list; pie mengambil 2 kolom di posisi pertama.
Jumlah sel jadi 8 (pie 2 + pc 1 + factory 1 + ups 1 + racks 1 + AP 2) -> baris penuh di 2/3/4 kolom.

VERIFIKASI (browser):
- Legend: Desktop 191 42.2% / Notebook 166 36.6% / Tablet 96 21.2%; center 453.
- Dasharray 41.46/35.94/20.49 (total 97.9 + 3x0.7 celah) - sesuai persen.
- Hover legend Notebook: strokeWidth 18px, opacity lain 0.3, center "36.6% / NOTEBOOK"; keluar -> 14px, 453.
- 1920: pie 662x395, tiles 321 (4 kolom) / 1440: pie 559x272, tiles 269 (3 kolom) /
  1280: pie 688x272 (2 kolom) / 1100: pie 545x272 (menumpuk). Tanpa overflow.
- `npx nuxt build` exit 0.
### Dashboard: rincian register di kartu Chassis Mix (2026-11-21)

HIRO: "bisa buat lebih detail? jadi user tau berapa persen yang ada di pc ledger, standby pc, factory pc, dispose".
Data asli (bukan perkiraan): PC Ledger 447, Factory PC 10, Standby PC 3, Dispose 3 -> total 463.

STRUKTUR DATA YANG PENTING: PC Ledger / Standby PC / Dispose BUKAN entity terpisah - semuanya satu entity
`pc_ledger` (id 10) yang difilter lewat field `asset_status` (lihat pages/device/pcledger.vue):
standby = 'Standby', dispose = 'Plan Dispose', aktif = '' atau 'Active'. Factory PC entity sendiri (id 11).
Jadi pie chassis dihitung dari pc_ledger, sedangkan register diambil dari:
- `distribution?field=asset_status` -> Standby 3, Plan Dispose 3 (sisanya record tanpa nilai status = aktif)
- `countOf('factory_pc')` dari /entities -> 10
- PC Ledger sengaja dihitung sebagai SISA (453 - 3 - 3 = 447), bukan angka sendiri, supaya keempat baris
  selalu berjumlah sama dengan total record kalau nanti ada kata status baru.

KENAPA REGISTER TIDAK JADI SLICE PIE: proporsinya 96,5 / 2,2 / 0,6 / 0,6 - pie-nya jadi satu cincin penuh
tanpa informasi. (HIRO ditanya dan memilih: pie chassis tetap + 4 baris rincian register.)

KOMPONEN: ChassisMixCard.vue sekarang punya blok kedua di bawah legend chassis:
- heading "REGISTER · 463 UNIT", lalu 4 baris (NuxtLink ke /device/pcledger, /device/factorypc,
  /device/standbypc, /device/dispose) dengan nama + jumlah + persen.
- Nama kolom DIAMINKAN di x=784 sama seperti baris chassis (ps-[1.75rem] = 8px px-2 + 10px swatch + 10px gap),
  jadi 7 baris terbaca sebagai satu tabel; kolom jumlah & persen right-aligned di posisi yang sama.
- Row 28px, font 13px, tanpa wrap. Donut 160px (size-36 -> size-40 di atas 520px container).
- Kartu jadi 662x395 @1920 dan 559x331 @1440 (naik dari 272 karena 7 baris) - `auto-rows-fr` membuat
  kartu lain di baris yang sama ikut 331. Tidak ada clip (scrollHeight == clientHeight) di 1920/1600/1440/1280/1100.

FE-API: dua panggilan paralel di dalam watch yang sama (Promise.all + catch masing-masing), supaya prod
yang belum punya field asset_status tetap dapat doughnut-nya.

VERIFIKASI: legend ['PC Ledger 447 96.5%','Factory PC 10 2.2%','Standby PC 3 0.6%','Dispose 3 0.6%'],
7 baris, hover legend chassis tetap mengubah readout tengah, build exit 0.
### Dashboard: tooltip rincian register per slice (2026-11-21)

HIRO: "coba buat jadi tooltip informasi pc ledger, standby pc, factory pc, dispose. misalnya user hover ke
chart desktop, maka muncul tooltip berapa jumlah dan persennya berdasarkan kategori tersebut".

API: `FieldDistributionAsync(entityId, field, splitBy)` + `RecordsController.Distribution(... splitBy)`.
Dengan `?field=chassis&splitBy=asset_status` balikannya `{ items: [{ value, count, split: [{value,count}] }] }`.
Cara hitung: ambil record id entity (buang soft-deleted), lalu ambil RecordValues untuk 2 field, agregasi
di memori. Bukan self-join SQL - tabel terbesar di sini 453 baris.
Data asli: Desktop 191 -> PC Ledger 189 / Standby 1 / Plan Dispose 1; Notebook 166 -> 164/1/1;
Tablet 96 -> 94/1/1. Factory PC (entity 11, tanpa status): Desktop 5, Notebook 3, Tablet 2.

PERUBAHAN ANGKA PIE: pie sekarang mencakup SEMUA register (pc_ledger + factory_pc) = 463, bukan 453 lagi.
Alasannya tooltip harus konsisten: 4 kategori di tooltip harus berjumlah sama dengan total slice-nya.
Jadi Desktop 196 (42,3%), Notebook 169 (36,5%), Tablet 98 (21,2%) - header "All registers · 463 unit".
Kalau pie tetap 453, tooltip Desktop akan berisi 189+1+5+1 = 196 != 191.

Tooltip:
- Teleport ke <body>, `position: fixed`, ikut pointer, flip ke kiri/atas kalau mau keluar viewport.
  BUKAN UTooltip: tooltip harus bisa nempel di arc SVG, dan UTooltip membungkus trigger-nya dengan elemen -
  wrapper di dalam <svg> tidak dirender. Being outside the card juga membebaskan dari overflow card.
- Isi: nama tipe + persen, "196 unit · semua register", lalu 4 baris kategori (jumlah + persen dari tipe itu).
- Memicu: hover/mouseenter/move pada arc SVG DAN pada baris legend (termasuk focus keyboard, di-anchor ke
  elemen karena focus tidak punya koordinat pointer).
- Bug yang ketemu: komponen jadi 2 root (UCard + Teleport) -> class `col-span-2` dari index.vue tidak
  jatuh otomatis, pie jadi 1 kolom (269px) di 1440. Fix: `defineOptions({ inheritAttrs: false })` +
  `v-bind="$attrs"` di UCard.

VERIFIKASI: hover legend Desktop -> "Desktop | 42.3% | 196 unit · semua register | PC Ledger 189 96.4% |
Standby PC 1 0.5% | Factory PC 5 2.6% | Dispose 1 0.5%" (total 196 ✓), box 216x154 in-view; hover arc sama;
mouseleave -> hidden; 1920: 662x395, 1440: 559x331, 1280: 688x331, clipped 0.
### Dashboard: list register di kartu Chassis Mix dihapus (2026-11-21)

HIRO: "ok sekarang hapus list register yang di kolom chasis mix".

YANG DIHAPUS (code, bukan cuma disembunyikan):
- ChassisMixCard.vue: prop `registers` + `registerTotal`, fungsi `share()`, blok `<NuxtLink>` di bawah legend.
- index.vue: computed `registers`, `registerTotal`, `standbyCount`, `disposeCount`, `factoryCount`,
  `activeCount`, ref `statusDist`, dan fetch `?field=asset_status` (paralel) - semuanya jadi tak terpakai.
  Fetch yang tersisa: `chassis&splitBy=asset_status` (untuk tooltip) + `chassis` entity factory_pc.

YANG TETAP: pie chassis (196/169/98 = 463) dan tooltip rincian register per slice - tooltip tidak
terpengaruh, datanya dari `splitBy`, bukan dari list register.

Efek layout: kartu 1440/1280/1100 turun dari 331 -> 252 (7 baris jadi 3 baris); 1920 tetap 395 karena
tinggi dibagi rata oleh `xl:h-full auto-rows-fr`. Tidak ada clip, page tidak scroll.

VERIFIKASI: legend tinggal 3 baris (Desktop 196 42.3%, Notebook 169 36.5%, Tablet 98 21.2%),
0 link di dalam kartu, tooltip Notebook -> "164 PC Ledger 97.0% / 1 Standby 0.6% / 3 Factory 1.8% / 1 Dispose 0.6%" (jumlah 169).
### Dashboard: kartu Chassis Mix jadi 1 kolom (2026-11-21)

HIRO: "coba jadikan 1 col". Class kartu dari `col-span-1 @min-[560px]:col-span-2` -> `col-span-1`.

AKIBATNYA (排 celah di baris terakhir, karena total sel tidak lagi habis dibagi):
- 4 kolom (1920): baris 1 = pie+pc+factory+ups (penuh), baris 2 = racks + AP(2) -> 1 slot kosong.
- 3 kolom (1440): baris 1 penuh, baris 2 = ups+racks -> 1 slot kosong, baris 3 = AP(3) penuh.
- 2 kolom (1280/760): baris [pie+pc], [factory+ups], [racks + kosong], [AP(2)] -> 2 slot kosong.
- 3 kolom (1100): baris 1 penuh, baris 2 = 2 dari 3 -> 1 slot kosong.
Tinggi kartu 343 (1440/1280/1100) dan 395 @1920 (dibagi rata `xl:h-full auto-rows-fr`), nol clip, page tidak scroll.

Cara mengisi kalau nanti diminta: buat Network Racks ikut span 2 (4 kolom jadi 4+2+2 = penuh; 3 kolom 3+3+3; 2 kolom 2+2+2+2), atau kembalikan pie ke 2 kolom seperti sebelumnya.
### Dashboard: legenda pie dirapikan ke tengah (2026-11-21)

HIRO: "details dibawah pie chart perdekat ketengah, jarak antara chasis dan persentase jumlah nya terlalu jauh".

CAUSA: kartu 1 kolom (321px) tapi baris legend pakai `w-full` + nama `flex-1`, jadi nama di kiri dan
angka menempel ke tepi kanan kartu - jarak nama -> jumlah ~112px.

FIX: blok legend jadi `mx-auto w-fit` (220px) dan kolom nama fixed `w-20` (bukan flex-1), count `w-9`,
pct `w-12`. Hasil: jarak nama->jumlah 10px, jumlah->persen 10px, dan blok legend center persis di bawah
donut (269px card: donut center 687, legend center 687). Divider donut-legend juga dikecilin gap-5 -> gap-4.

Terverifikasi 1920 (card 321) dan 1440 (card 269): nol clip, tooltip tetap muncul & di dalam viewport.
### Dashboard: sudut slice pie dibulatkan (2026-11-21)

HIRO: "berikan sedikit radius pada sudut bar pie chart nya".

CAUSA TEKNIS: slice digambar sebagai `<circle>` + `stroke-dasharray` (butt cap). Sudut membulat tidak
bisa dari situ: `stroke-linecap="round"` menambah semicircle 7px per ujung (radius = strokeWidth/2), jadi
supaya slice tidak saling tindih gap harus dilebar ~6% per slice (3 slice = ~18-20% cincin jadi celah).
Untuk "sedikit radius" itu terlalu banyak.

GANTI: slice sekarang `<path>` annular sector (filled), ring radius 33..47 (tebal 14 unit), sudut
dibulatkan radius 3.2 unit (~4.6 CSS px pada donut 144px) - Chart.js `borderRadius` style. Tiap sudut
pakai quadratic Bézier yang lewat titik sudut tajam (bukan tangency eksak, tapi bedanya tak terlihat di
radius segini). Gap 0.7% yang lama tetap dipakai.

Konsekuensi: dash array hilang -> sweep-in diganti animasi `slice-in` (scale 0.9 -> 1 + fade, 700ms,
stagger 90ms). `both` + delay bikin slice tampil dari opacity 0; itu benar di tab aktif (verified:
animationName slice-in, currentTime 700/790/880, playState finished, opacity 1), tapi di tab yang tidak
fokus timeline CSS beku - jangan menyimpulkan bug dari opacity 0 di harness, panggil Page.bringToFront dulu.
Hover: ring berdenyut (ro 47->49, ri 33->31) + opacity g 0.3 untuk slice lain (opacity taruh di <g>,
animasi di <path>, kalau satu elemen animasi `both` akan mengalahkan dimming).

VERIFIKASI: 3 path, masing-masing 4 Q (4 sudut), bbox per slice sesuai sektor (Desktop 152°, Notebook
131°, Tablet 76°), hover -> "A49" (radius naik), opacities ['0.3','1','0.3'], tooltip utuh, card 321x395
@1920 / 269x339 @1440, nol clip.
### Dashboard: kartu Active PC + pie chart PC Ledger baru (2026-11-21)

HIRO: "pada card pc ledger ganti dengan Active PC, disini buat pie chart berdasarkan list yang ada di pc
ledger, kategorikan berdasarkan chasis juga" -> setelah salah pasang: "maksud saya buat card baru
disebelah kanannya, jangan ganggu card lain!"

REVERT: percobaan pertama (hapus tile PC Ledger, pie Chassis Mix dijadikan Active PC) di-`git checkout --`
ke d9eff09. File yang sama sekarang cuma berisi penambahan, bukan perubahan.

YANG BERUBAH:
1. Tile "PC Ledger" -> label "Active PC". Link /device/pcledger, icon i-lucide-monitor, tone violet,
   value countOf('pc_ledger') = 453 - semuanya sama seperti sebelumnya.
2. KARTU BARU di kanan Active PC: judul "PC Ledger", pie chassis list pc_ledger (453):
   Desktop 191 (42,2%) / Notebook 166 (36,6%) / Tablet 96 (21,2%), tooltip per register
   (Desktop -> PC Ledger 189 / Standby PC 1 / Dispose 1 = 191).
3. Chassis Mix (463) TIDAK disentuh - tetap 3 slice 196/169/98 + tooltip 4 kategori (Factory PC ikut).

KOMPONEN: ChassisMixCard dapat prop `title` (default 'Chassis Mix' supaya kartu lama tidak berubah) +
`to` (judul jadi NuxtLink; tanpa link, tanpa <a> pembungkus, karena baris legend berisi <button>).
Tooltip subtitle dari "semua register" -> `{{ source }}` (kartu Chassis Mix: "All registers",
kartu PC Ledger: "PC Ledger").

DATA: dua fetch terpisah di index.vue - `chassis` (fleet, mergeChassis dgn factory) dan `activeChassis`
(splitByRegister: kosong/'Active' -> PC Ledger, 'Standby', 'Plan Dispose'). Sengaja tidak digabung.

GRID: 7 kartu, 8 sel (6 single + AP double). Penuh di semua breakpoint:
1920/4kol = 4+4; 1440/1100/3kol = 3+3+AP(3); 1280/760/2kol = 2+2+2+AP(2). Nol clip, page tidak scroll.
### Dashboard: rename dua pie + hapus tile Active PC (2026-11-21)

HIRO: "title chasis mix ganti jadi All Capacitor PC's, title card PC Ledger ganti Active PC's, card
count 453 active pc hapus saja pastikan clean code dan tidak ada error".

- Kartu 1: title "Chassis Mix" -> "All Capacitor PC's" (463, isi/tooltip tidak berubah).
- Kartu 2: title "PC Ledger" -> "Active PC's" (453, isi/tooltip tidak berubah).
- Tile DashboardCard "Active PC" (453) DIHAPUS - bukan cuma disembunyikan.

CLEAN-UP yang ikut: `countOf('pc_ledger')` hilang (sekarang countOf cuma dipakai factory_pc), blok
DashboardCard-nya dibuang, komentar doc di index.vue disesuaikan (dulu menyebut "Active PC tile").
Referensi 'pcledger' yang tersisa hanya komentar penjelasan + `to="/device/pcledger"` di kartu Active PC's.

GRID sekarang 6 kartu / 7 sel (5 single + AP double): 4+3 @4kol, 3+2+1 @3kol, 2+2+1+1 @2kol -
satu slot kosong di baris kedua dari bawah. Kalau mau penuh: jadikan kartu "All Capacitor PC's" 2 kolom
(2+1+1+1+1+2 = 8 sel -> penuh di 4/3/2 kolom).

VERIFIKASI: console bersih (hook console.error/warn + window.error + unhandledrejection -> nol entri),
6 kartu urut tanpa lubang, judul benar, nol clip, page tidak scroll di 1920/1440/1280/760.
### Dashboard: pie Active PC's jadi 447 (2026-11-21)

HIRO: "kenapa totalnya 453? dapat hitungan dari mana?" -> 453 = T I K A L record entity pc_ledger
(COUNT di SQL), bukan angka aktif. Rincian: Desktop 191 + Notebook 166 + Tablet 96 = 453, dari mana
447 status kosong (aktif) + 3 Standby + 3 Plan Dispose. Halaman /device/pcledger sendiri menulis
"447 records" di header-nya.
Setelah dicek: "ya saya mau yang aktif saja sesuai table halaman pc ladger".

PERUBAHAN: kartu "Active PC's" sekarang menghitung HANYA baris aktif (asset_status kosong / 'Active'):
Desktop 189 (42,3%) / Notebook 164 (36,7%) / Tablet 94 (21,0%) = 447. Total diambil dari jumlah slice,
BUKAN dari res.total (itu 453 seluruh entity).

TANPA RINCIAN REGISTER di kartu ini: satu slice = satu register (aktif), jadi tooltip-nya cuma
"189 unit · PC Ledger". Rincian "berapa standby/dispose" tetap ada di kartu All Capacitor PC's di
sebelahnya (Desktop -> PC Ledger 189 / Standby PC 1 / Factory PC 5 / Dispose 1 = 196).

KOMPONEN: `Slice.parts` jadi opsional (`parts?`), `(it.parts ?? [])` di computed, dan blok rincian di
tooltip dapat `v-if="active.parts.length"` supaya tidak ada garis border kosong. ChassisMixCard tidak
berubah tampilannya untuk kartu All Capacitor PC's.

VERIFIKASI: console bersih, 463 (196/169/98) dan 447 (189/164/94) dua-duanya benar, nol clip,
tooltip dua kartu benar.
### Dashboard: efek glow saat hover slice pie (2026-11-21)

HIRO: "sekarang kasi sedikit efek glow pada saat user hover ke bar pie chart".

CARA: SVG filter per instance di dalam <svg> ChassisMixCard - feGaussianBlur(SourceGraphic, stdDeviation 2.2)
-> feComponentTransfer (feFuncA slope 0.55, ini yang bikin "sedikit") -> feMerge (blur + SourceGraphic).
Dipasang lewat `:filter="hovered === seg.index ? `url(#${glowId})` : undefined"` di <path>.
Warnanya ikut warna slice karena yang di-blur SourceGraphic, bukan flood satu warna.
Region filter dibuka ke x/y -45% / 190% (default -10%/120% memotong blur di tepi luar).

PENTING: id filter pakai useId() - kartu ini dirender 2x di dashboard, id tetap akan dobel dan SVG kedua
ikut merujuk filter yang pertama.

VERIFIKASI (bukan cuma "kelihatan"): screenshot glow-on vs glow-off dengan hover state identik
(filter dipaksa none lewat style.setProperty('filter','none','important')), lalu diff pixel:
halo 3-7px di luar tepi ring (r 71-78px), puncak delta 117/765 (~39 per channel), nol perubahan
di luar r<78px. Perlu hook hover identik karena sparkline Server Metrics animasi terus-menerus -
diff screenshot polos akan penuh noise di seluruh viewport.
### Dashboard: Server Metrics pindah ke kanan + halaman tanpa scrollbar (2026-11-21)

HIRO: "pindahkan server metrics jadi di sebelah kanan halaman. atur juga supaya halaman fix tanpa scroll bar".

1. METRICS KE KANAN: grid `xl:grid-cols-[minmax(0,1fr)_300px]` (dulu `[300px_minmax(0,1fr)]`) dan
   <MetricsChart /> dipindah ke posisi kedua di DOM, jadi kolom 2 = kanan. Terukur: x=1595 di 1920,
   x=1115 di 1440, jarak ke tepi kanan 25px.

2. TANPA SCROLLBAR - ada DUA penyebab, bukan satu:
   a. TILES 3 BARIS. Breakpoint kolom 1060 -> 860 (2 kolom 520, 3 kolom 700). Di 1440 lebar tiles cuma
      dapat ~864px, jadi dengan 1060 jatuh ke 3 kolom = 3 baris = 1056px, jauh melebihi viewport.
      Sekarang 4 kolom = 2 baris.
   b. METRICS CARD KE-CLIP. Body-nya flex-1 tanpa min-h-0, jadi tetap 3 x 225px = 675px dan UCard
      (overflow-hidden) memotong chart DISK di kartu yang tingginya 630. Ini bug yang baru kelihatan
      setelah tiles jadi 2 baris - sebelumnya kartu metrics ikut melar ke 1056px jadi tidak terlihat.
      Fix: `min-h-0` di body UCard + `min-h-0` di grid-nya, rows 1fr jadi menyusut.

3. CARD di-ringkas sedikit supaya 2 baris muat: donut 144 -> 128 (size-32, tetap 160 di kartu lebar),
   baris legend py-1 -> py-0.5, gap body 16 -> 12.

HASIL (diukur, bukan dilihat): 1920x1080, 1600x900, 1440x900 -> nol scrollbar, nol clip, tiga chart
CPU/MEMORY/DISK utuh, 7 kartu semua muat. 1366x768 MASIH scroll: 3 kolom x 306px = 952px sementara
viewport cuma menyediakan ~430px setelah banner - tidak mungkin muat tanpa memotong isi kartu.
### Dashboard: hapus tile Factory PC + UPS Register (2026-11-22)

HIRO: "card 10 factory pc dan 20 ups register hapus saja" (sebelum treemap baru dipasang di slot 2 kolom
kanan card Active PC's).

- Dua entri DashboardCard dibuang dari v-for di index.vue.
- Kode yang jadi mati ikut dihapus: useFetch('/ups') + `ups`, dan `countOf()` (cuma dipakai tile Factory PC).
  Grep: tidak ada sisa referensi countOf/ups di index.vue.
- Doc header diupdate. Console bersih, pageOverflow 0.

Grid sementara: 4 kartu (All Capacitor PC's, Active PC's, Network Racks, Access Points 2 kolom) -> di 4 kolom
baris 1 isi 3 + 1 slot kosong, baris 2 Access Points. Slot kosong itulah tempat treemap 2 kolom.
### Dashboard: treemap "PC per Model" 2 kolom (2026-11-22)

HIRO: "buat chart tree map seperti attachment, posisikan 2 col disebelah kanan card active pc" ->
saat ditanya datanya: "jumlah PC per model, based on active pc ya".

FILE BARU: web/app/components/TreemapCard.vue - treemap squarified tanpa library (offline).
- Layout dihitung di JS (squarify Bruls et al.) dalam SPACE PIXEL, bukan viewBox 0..100: squarify butuh
  aspect ratio nyata, kalau tidak "kotak" nya jadi gepeng. ResizeObserver -> box {w,h} -> tiles.
- Tile = div absolute (left/top/width/height px) + UTooltip, BUKAN <rect> SVG: label HTML bisa truncate
  sendiri, dan UTooltip bisa dipakai (SVG butuh tooltip custom).
- Label hanya muncul kalau tile.h >= 28 && tile.w >= 50; 6 tile kecil (2-5 unit) cuma tampil angkanya,
  detailnya di tooltip. Warna dari COLORS yang sama dengan ChassisMixCard, diindeks per rank.

DUA BUG YANG KEMARIN TERJADI (dan sebabnya):
1. `v-else-if="!tiles.length"` -> "Belum ada data model". DEADLOCK: tiles kosong sampai div treemap
   ter-mount, tapi div treemap tidak pernah ter-mount karena guard-nya. Perbaikannya: guard pakai
   `!items.length` (props), bukan `tiles.length` (turunan).
2. `onMounted` + `if (!el) return`: saat mount, state masih 'loading' jadi yang render skeleton, ref
   root masih null -> early return -> ResizeObserver tidak pernah dipasang -> box 0x0 selamanya, body
   kosong tanpa error. Perbaikannya: `watch(root, ..., { flush: 'post', immediate: true })`.

DATA: GET /api/records/10/distribution?field=computer_model&splitBy=asset_status, ambil bagian aktif.
12 model, 447 unit: OptiPlex 7010 85, ThinkCentre M70s 80, Latitude 5440 80, ProBook 440 G10 80,
Surface Go 4 80, OptiPlex 7060 19, lalu 5/5/5/4/2/2. TIDAK digabung antar ejaan ("Optiplex" vs
"OptiPlex", "Surface GO  4" vs "Surface Go 4") karena tabel PC Ledger juga tidak menggabung.

GRID: 7 sel (All 1 + Active 1 + Treemap 2 + Racks 1 + AP 2). 4 kolom: baris 1 penuh (1+1+2), baris 2
isi 3 (racks + AP) -> 1 slot kosong. 2 kolom: 2/2/1/2 -> 1 slot kosong sebelah Network Racks.
pageOverflow 0 di 1920/1440/1280, 12 tile ter-render di semuanya.
### Dashboard: treemap + daftar model (2026-11-22)

HIRO: "data sudah sy perbaiki. ada 4 bar memanjang vertikal bisa variasikan?" -> pilihan: treemap + list
di dalam card yang sama.

CAUSANYA BUKAN ALGORITMA: box treemap 640x198 (3,2:1) + 4 model terbesar yang ukurannya hampir sama
(85/84/80/80) = 4 kotak 124x198. Sudah diuji: squarify optimal (DP), binary split, dan transpose - di box
selebar itu 4 item ~19% memang tidak bisa jadi kotak; yang bisa mengubah hanya menaikkan box (card 2x2)
atau mengecilkan lebar box. Makanya box-nya dipersempit: treemap 1 kolom + list 176px di kanan.

- Treemap+list dalam satu card: box jadi 428x186 @1280 -> 164x93 / 156x93 (landscape, tak ada bar tinggi);
  404x276 @1920 -> 155x139 / 124x163.
- List 9 baris: swatch + nama + jumlah + persen, hover baris -> tile-nya menyala (satu state `hovered`).
- List DI BATASI `max-h-[172px]` + overflow-y-auto: tanpa batas, 9 baris @21px bikin min-content card
  397px, itu yang mendorong layout 1440 dari 2 baris jadi 3 baris dan memunculkan scrollbar lagi.

CATATAN HARNESS: ResizeObserver TIDAK MENYALA di tab background - `Emulation.setDeviceMetricsOverride`
mengubah layout tapi callback RO tidak jalan (rocKu 0), jadi pengukuran pertama stale (coverage 65%,
maxBottom 131). Wajib `Page.bringToFront` sebelum resize + ukur; sesudah itu coverage 100%.
Ini efek yang sama dengan animasi CSS yang beku di tab background.

SCROLLBAR: 1920x1080 dan 1440x900 bersih (nol scrollbar, nol clip). 1280x800 dan 1366x768 masih scroll
(konten 1456 vs 736) - treemap 2 kolom menambah satu baris kartu di lebar segitu.
### Data: +20 dummy PC aktif ProBook 440 G10 (2026-11-22)

HIRO: "tambah 20 dummy data pc aktif model ProBook 440 G10".

Dibuat lewat POST /api/records/10 (body {"values": {...}}) mengikuti konvensi batch dummy yang sudah ada
(batch 535720): staff_name "DUMMY Staff 0401..0420", email dummy.535721.0401..@infra.test,
gid DMY-535721-0401.., computer_sn DMY-535721-SN0401.., remark2 "Synthetic test data - batch 535721".
nomor 458..477 (lanjut dari max 457, field unik). chassis Notebook, manufacturer HP, lokasi QA Warehouse,
asset_status NULL (= aktif, sama seperti baris dummy lama).

Hasil terverifikasi di dashboard: PC per Model 461 unit, ProBook 440 G10 100 (21,7%) jadi terbesar,
Active PC's 461 unit - kedua card konsisten. pageOverflow 0.

Catatan data: ada model "G11" 1 unit - kelihatannya typo (bukan salah script ini, rows itu sudah ada
sebelum seeding; script hanya menyentuh computer_model "ProBook 440 G10").
### Dashboard: list treemap tanpa persen + scrollbar tipis (2026-11-22)

HIRO: "hapus persentase pada baris list model treemap, jadi hanya model dan jumlah saja tapi tetap
muncul ketika hover di chart treemap. lalu redesign scroll bar nya yang keren dan agak tipis".

- Kolom persen dihapus dari list; sisa swatch + nama + jumlah. Tooltip di tile treemap TIDAK diubah,
  jadi hover chart tetap menampilkan "ProBook 440 G10 · 100 unit · 21,7%". aria-label row juga masih
  memuat persen (untuk screen reader).
- Scrollbar list: 4px, rounded pill, warna accent 45% -> 80% saat hover, track transparan
  (`scrollbar-width: thin` + `scrollbar-color` untuk Firefox, `::-webkit-scrollbar*` 4px untuk Chromium).
- `space-y-px` dihapus: 10 baris x 17px + 9 gap = 179 > cap 172px -> sisa scroll 2px (scrollbar tanpa isi).
  Sekarang 10 baris pas 172px, scroll 0.

CATATAN: dengan 10 model saat ini list-nya pas, jadi scrollbar belum terlihat - gayanya baru tampil kalau
model > 10. Kalau mau scrollbar-nya kelihatan sekarang, turunkan max-h list (mis. 148px).
### Dashboard: tinggi list treemap ikut tinggi card (2026-11-22)

HIRO: "ok bagus, balikan lagi. pastikan scroll ini muncul jika list melebihi tinggi card ya".

- Preview 118px (commit bc018b2, TEMPORARY) sudah dicabut. Sebelumnya 172px, sekarang TIDAK ada angka
  hardcode lagi: `@min-[420px]:max-h-full @min-[420px]:min-h-0 ... overflow-y-auto`.
- Efeknya: list setinggi body card (276px @1920x1080, 186px @1440x900 / 307px card) dan menggulung
  tepat saat barisnya tidak lagi muat. `min-h-0` yang menjaga list tidak menyumbang min-content card
  (tanpa itu 9 baris pernah bikin card 397px dan layout 1440 jadi 3 baris).
- Terukur: 10 baris = 165px, body 336px -> scroll 0. Dipaksa 120px -> scroll 45px dan
  scrollTop jalan (dulu `scroll-behavior: smooth` bikin scrollTop 0 saat dites; properti itu dibuang,
  smooth scroll pada list 176px tidak ada gunanya dan bikin scroll "loncat").
### Dashboard: subtitle card Registered PC (2026-11-22)

HIRO: "Ganti subtitle Registered PC card jadi Overall PC · By Form Factor".

- Card pertama: `label="Overall PC"` + `source="By Form Factor"` -> header card menampilkan
  "Overall PC · By Form Factor" (digabung middot di ChassisMixCard).
- `chassisLabel` ref + assignment `chassisLabel.value = mix.label` DIHAPUS (jadi dead code begitu label
  di-hardcode; grep 0 sisa). Nilai dari API (`mix.label` = "Computer Chassis") tidak dipakai lagi di card ini.
- Card Active PC tidak disentuh: masih "By Chassis · PC Ledger".

CATATAN FILE: index.vue pakai CRLF - patch yang mencakup newline harus pakai \r\n (kalau \n saja, matcher gagal padahal teksnya kelihatan sama).
### Dashboard: title + subtitle card Active PC (2026-11-22)

HIRO: "Ganti title active pc jadi Active Domain Devices, subtitle nya Assigned to users · By form factor".

- title="Active Domain Devices", label="Assigned to users", source="By form factor".
  Sebelumnya title="Active PC" + source="PC Ledger" (label default "By Chassis").
- `to="/device/pcledger"` TETAP - judul card masih diklik ke PC Ledger.
- Card Registered PC tidak disentuh (subtitle-nya "Overall PC · By form factor"; huruf kecil di "form factor"
  sudah ada di file sebelum perubahan ini).
### Dashboard: title + subtitle card treemap (2026-11-22)

HIRO: "Ganti title active pc per model jadi Model Treemap. subtitle nya Active fleet · By form factor".

- TreemapCard: title="Model Treemap", label="Active fleet", source="By form factor".
- Default prop di TreemapCard ikut diselaraskan ('Model Treemap' / 'Active fleet' / 'By form factor') supaya
  tidak ada nilai lama yang terbaca sebagai default.
- Card lain tidak disentuh. Catatan: title card kedua sekarang "Domain-Joined PC" - itu editan HIRO
  sendiri di file (sebelumnya "Active Domain Devices").
### Dashboard: subtitle Model Treemap (2026-11-22)

HIRO: "Model Treemap subtitle nya Domain-Joined PC · By brand/model".

- label="Domain-Joined PC" + source="By brand/model" (dulu "Active fleet" / "By form factor").
- Default prop TreemapCard ikut diselaraskan.
- CATATAN: teks subtitle ini sekarang sama dengan TITLE card di sebelah kirinya ("Domain-Joined PC").
  Kalau memang niatnya menunjuk populasi yang sama, tidak masalah; kalau bukan, tinggal bilang.
### Dashboard: icon beranimasi gantikan teks total (2026-11-22)

HIRO: "pada card registered pc, domain-joined pc, model treemap, ada teks total count di pojok kanan atas,
bisa ubah ini jadi sebuah icon yang merepresentasikan masing-masing card? buat yang kreatif dan beranimasi".

- Komponen BARU `web/app/components/CardMetricIcon.vue`, prop `kind`: 'fleet' | 'domain' | 'treemap'.
  Angka total PINDAH ke tooltip + aria-label, jadi tidak hilang (hover badge -> "477 unit").
- Icon digambar INLINE SVG, bukan <UIcon name>: Nuxt Icon di app ini provider 'none' + fallbackToApi
  false, jadi nama yang tidak ada di clientBundle = span KOSONG tanpa error sama sekali.
- Animasi per icon (semua berhenti di prefers-reduced-motion):
  fleet = monitor + notebook yang meluncur halus (ico-nudge), domain = centang yang menggambar dirinya
  (stroke-dashoffset, ico-draw), treemap = 4 tile yang "bernapas" bergiliran (ico-breathe).
  Semua dapat cincin accent yang mengembang sekali tiap 3.8s (ico-ring) + hover: naik 1px & scale 1.06.
- Header card diubah `items-baseline` -> `items-center` (badge 34px tidak enak kalau ikut baseline).
- ChassisMixCard dapat prop `icon` (default 'fleet'); TreemapCard memakai 'treemap' langsung.

TERUKUR: 3 badge 34x34 di dalam header 36px, pageOverflow 0 @1280 dan 1440; coverage SVG 25/26/34%
(bukan kosong), tooltip "477 unit" muncul saat hover.
### Dashboard: badge icon tanpa box (2026-11-22)

HIRO: "iconya tidak usah pakai box".

- Plate 34px (bg accent 12% + inset ring + cincin berdenyut) DIHAPUS. Sekarang glyphnya langsung di atas
  card: box hover 30x30 (padding untuk target hover), glyph 21x21 (naik dari 18px), background transparan,
  box-shadow none, `::after` ring + keyframes ico-ring dibuang.
- Animasi glyph TETAP: fleet (notebook nudge), domain (centang menggambar), treemap (4 petak breathe).
- Header tetap `items-center`, badge 30x30 di dalam header 36px, pageOverflow 0 @1920.
### Dashboard: badge icon diperbesar (2026-11-22)

HIRO: "perbesar ikon nya dong".

- Glyph 1.3rem (21px) -> 1.62rem (26px); hover area 1.9rem (30px) -> 2.2rem (35px).
- Header TIDAK ikut naik: teks (h2 + subtitle) 36px > badge 35px, jadi `items-center` tetap 36px dan card
  tidak berubah tinggi. pageOverflow 0 @1920 dan @1280.
### Dashboard: celah doughnut hitam di tema terang (2026-11-22)

HIRO: "pada pie chart, gap antara bar nya ada object bewarna lain? kalau saya ganti thema terang misalnya
carbon, gap tersebut terlihat warna hitam nya. tolong perbaiki agar visualnya bagus".

AKAR MASALAH: track doughnut memakai `class="stroke-default"` = `var(--ui-border)`. Preset `carbon`
(app/assets/theme/reference.json) mendefinisikan `"--ui-border": { "light": 950, "dark": 600 }`, dan shade
950 carbon = `oklch(14.1% 0.005 285.805)` = HAMPIR HITAM. Jadi di tema terang carbon, celah antar-slice
(juga sudut membulat) tampak garis hitam di atas card putih.

FIX: track tidak lagi pakai token border, tapi warna turunan surface card sendiri:
`style="stroke: color-mix(in oklab, var(--ui-bg) 88%, var(--ui-text) 12%)"`.
Tetap terlihat sebagai garis halus di dark (oklab 0.294 vs bg 0.208) dan abu lembut di light
(rgb 223,219,208 vs card 255,255,255).

VERIFIKASI (bukan cuma computed style): token carbon dipasang manual ke documentElement, screenshot
doughnut diambil, lalu histogram band ring-nya - tidak ada lagi pixel gelap (paling gelap = hijau slice,
lum 125), warna celah (223,219,208) lum 219. Sebelum fix, band itu berisi oklch(0.274)/hitam.

CATATAN: preset lain bisa saja punya tokenShades aneh (border-inverted, bg-accented, dst). Kalau nanti ada
laporan serupa di objek lain, cari token yang dipakai objek itu, jangan tebak.
### Dashboard: cincin doughnut jadi per-slice (2026-11-22)

HIRO: "bisa buat cincin itu mengikuti bentuk perubahan masing masing slice nya?" -> dipilih: cincin per-slice
(bukan satu lingkaran), tiap slice punya seam sendiri yang geometri + animasinya sama dengan slice-nya.

- Track bundar `<circle r=40 stroke-width=14>` DIHAPUS. Gantinya tiap slice punya `seamD` = sektor penuh
  slice itu (slice + sliver 0.7% yang ditinggalkan), digambar sebelum path slice di dalam `<g>` yang sama,
  pakai class animasi & `animationDelay` yang sama, `pointer-events: none`.
- Sudut tajam (r=0) disengaja: seam membulat akan meninggalkan lubang lensa di tengah tiap celah.
- Efeknya: hover slice membengkak 2 unit -> seam ikut membengkak (slice 60x105 -> 63x110, seam 60x108 ->
  63x113), dan saat animasi masuk keduanya tumbuh bareng.

BUG YANG SEMPAT LOLOS (dicatat, bukan fatal tapi bikin salah): `acc += pct` jalan sebelum seamD dihitung,
jadi tiap seam tergeser satu slice ke depan dan menimpa tetangganya. Caranya ketemu: histogram band ring
dari screenshot - seam 21,5% dari band (harusnya ~1,6% = celah + sudut). Jangan percaya "kelihatan oke".

VERIFIKASI: dark mode seam 1,6% band, warna (44,44,47) rata (tidak ada bercak putih); light carbon token
dipasang manual -> celah (223,219,208) lum 219, nol pixel gelap (paling gelap = hijau slice lum 125).
### Dashboard: gap antar slice transparan (2026-11-22)

HIRO: "saya mau tiap gap antar slice transparant bro".

- Semua track di belakang slice DIHAPUS: `seamD`, path `.slice-seam`, CSS-nya, dan variabel `start` yang
  cuma dipakai seam. Grep: 0 sisa.
- Celah = background card (SVG transparan), bukan warna grey/cream. Sudut membulat slice jadi benar-benar
  potongan, bukan "notch yang diisi warna lain".
- Ini penutup dari tiga iterasi: (1) circle track -> celah hitam di tema terang carbon, (2) seam per-slice
  -> celah jadi grey yang tetap terbaca sebagai "object", (3) tanpa track -> celah = card.

VERIFIKASI (screenshot + histogram band ring 0.33w..0.47w, scale 3):
- Dark: 3 warna slice = 97,1% band, sisanya (24,24,27) = warna card, 849 px. Tidak ada warna seam.
- Light carbon (token preset dipasang manual): celah (255,250,238) = bg card, nol pixel gelap
  (paling gelap = hijau slice, lum 125).
- Elemen di SVG: 6 path.slice, 0 .slice-seam, 0 circle.
### Dashboard: kartu UPS menggantikan tile Network Racks (2026-11-22)

HIRO: "sekarang card 4 network rack, ganti dengan chart UPS. lu design chart yang keren dan sesuai untuk
section ini. pastikan informatif untuk user".

KOMPONEN BARU: web/app/components/UpsFleetCard.vue (1 kolom, shell sama seperti ChassisMixCard).
- Ribbon 10px = split brand (APC 16 / 80% · PowerPlus 4 / 20%) + legend chip (dot + merek + jumlah + %).
- Di bawahnya 4 bar model ter-ranking, warna bar = warna brand-nya, jadi ribbon-cum-legend menjelaskan bar.
- Hover baris model: tooltip "9 unit · 45% · APC · N lokasi" + baris lain dim 0.35. Hover chip brand:
  tooltip berisi daftar model brand itu + bar/brand lain diredupkan.
- Footer: "Tersebar di 16 lokasi · 4 model".
- Badge kanan atas: kind 'ups' baru di CardMetricIcon.vue (battery + bolt yang pulse).

KENAPA BUKAN DONUT: 16/4 = 80/20, pie-nya tidak informatif (dua donut sudah ada di page ini). Ribbon 10px
menyampaikan split-nya, ruang tinggi dipakai untuk 4 model yang bervariasi.

DATA: GET /ups (20 baris, pihak API sudah flat: Brand/Model/SerialNumber/Location/CreatedAt) -> agregasi
di page (upsModels/upsTotal/upsLocations). Brand diturunkan di dalam card dari rows yang sama, supaya
ribbon dan bar tidak bisa beda sumber.

DEAD CODE YANG IKUT DIHAPUS: tile Network Racks hilang -> rackCount, rackFloorCount, rackFloors + useFetch
`scope=rack` (0 referensi). v-for satu item untuk Access Points juga dijadikan elemen langsung.
Catatan: page /networks/network-rack tetap ada di sidebar (app/layouts/default.vue), jadi tidak ada page
yang jadi dead end.

BUG YANG KETAHUAN SAAT UKUR (bukan saat lihat):
1. Card 306px di dalam card 397px -> 91px dead space di bawah (grid stretch, body UCard tidak flex-1).
   Fix: `:ui="{ body: 'p-0 sm:p-0 flex-1' }"` + `h-full` di div dalam.
2. Di 1600x900 card bikin page 851>836 (15px overflow). Dipangkas: gap-3.5->gap-3, mt-1->mt-0.5,
   gap-2->gap-1.5 -> 307px, page 900/900 lagi.
3. Di 1440 (card 204px) "Smart-UPS SMT3000RMI2UC" terpotong (butuh 154px, dapat 116px). Fix: container
   query `@max-[230px]` -> font 10px + sembunyikan "· pct" (pct tetap di tooltip). Sekarang 0 label
   terpotong di 1440/1600/1920.

VERIFIKASI: animasi scaleX 0.09->1 terukur (delay ribbon vs bar beda); hover model & brand + dimansi benar;
page 1920x1080 / 1600x900 / 1440x900 semuanya 0 scrollbar, 0 console error.
### Dashboard: UPS card, warna per model (2026-11-22)

HIRO: "saya mau tiap model berbeda warna".

- Warna tidak lagi per brand, tapi PER MODEL: 4 baris = primary (green), sky, violet, amber - palet yang
  sama dengan dua doughnut di page ini, jadi satu set.
- Ribbon 100% ikut warna model (bukan warna brand lagi), urutan sama dengan bar. Jadi satu bahasa warna
  di seluruh card; brand pindah ke tooltip ("4 unit · PowerPlus").
- Legenda chip brand DIHAPUS (ribbon + baris berlabel sudah jadi legenda). `brands`, `colorOf`,
  `activeBrand`, `brandModels`, `brandDim` ikut hilang - tidak ada sisa.
- Hover ribbon = hover baris (tooltip yang sama), dan sebaliknya.

BUG BARU YANG KETAHUAN: hover row -> opacity ribbon TIDAK berubah (semua tetap 1). Penyebab:
`.ribbon-seg` punya `animation: bar-grow ... both` yang menahan `opacity: 1` di akhir animasi, jadi
`:style="{ opacity }` di element yang sama kalah. Fix: opacity + width dipindah ke span pembungkus,
animasi di span dalam. Ini varian dari pitfall "keep the dim and the entrance on separate elements".

Verifikasi: 4 warna di ribbon == 4 warna di bar (urutan sama); hover 2200AP -> ribbon [0.3,0.3,1,0.3],
baris [0.35,0.35,1,0.35]; tooltip "2200AP 20.0% 4 unit · PowerPlus Dipasang di 2 lokasi"; 0 label
terpotong di 1920/1600/1440; page 1080/900/900 px tanpa scrollbar; 0 console error; light carbon: 4 warna
tetap kebaca di atas track abu muda.
### Access Point: field Brand/Model + smart-fill (2026-11-22)

HIRO: "pada saat register/add access point saya mau ada kolom Brand/Model, posisikan text box sebagai yang
pertama di isi oleh user. pastikan bisa smartfill berdasar record yang sebelumnya pernah di isi user".

DB: kolom baru `NetworkAccessPoints.BrandModel` nvarchar(120) NOT NULL default '' + migration
`20261122101723_AddApBrandModel` (Data/Migrations). Sudah di-apply ke DB dev (dotnet ef database update);
API apply otomatis lewat MigrateAsync saat boot.

API (NetworkFloorMapsController):
- `AccessPointInput` + `BrandModel`, `Copy`, `ToDto`, `Get` projection ikut.
- Validate: Brand/Model WAJIB diisi (maks 120). Sengaja required - kalau opsional, field-nya cuma hiasan.
- Endpoint baru `GET /api/network/floor-maps/access-points/values` -> `[{value, count}]` distinct Brand/Model
  seluruh register, terbanyak dulu. Sengaja server-side: page cuma pegang AP satu floor, sedangkan kolam
  saran yang berguna = semua AP yang pernah dibuat. 0 dependency ke record EAV.

Web:
- `types/index.ts` AccessPoint += brandModel (AccessPointInput ikut karena Omit).
- `useApi.ts`: `apiAccessPointValues()`.
- `pages/networks/access-point.vue`: draft.brandModel; field Brand/Model pakai SuggestInput (suggestion
  dari endpoint, meta "used N times", chip "Selected from existing records") ditaruh PALING ATAS di dialog
  (di atas radio type), draft prefill saat edit, payload + validasi client, pool di-refresh setelah save.
- Focus: SuggestInput menyimpan <input> di dalam root-nya sendiri, jadi id di komponen mendarat di wrapper
  -> helper baru `focusSuggest(id)` yang query `#id input`. Watch showEditor sekarang fokus ke #ap-brand.
- Modal details: baris Brand/Model.

VERIFIKASI (browser, AP di BUILDING 1):
- Dialog add: urutan label = Brand/Model, Access point type, Hostname, IP address, Position; caret sudah di
  field Brand/Model (placeholder "e.g. Aruba AP-515") saat dialog dibuka.
- Isi "Aruba AP-515" + hostname + IP -> save -> "Access point added", API balik brandModel "Aruba AP-515".
- Tambah AP kedua, ketik "Aru" -> saran "Aruba AP-515 used once" muncul; /values balik
  [{"value":"Aruba AP-515","count":1}].
- Modal details AP lama -> baris "Brand/Model = —" (record lama memang kosong).
- Test AP (AP-TEST-01) sudah DIHAPUS lagi: register balik 4 AP / 5 marker. 0 console error.

CATATAN: 4 AP yang sudah ada (Ap001, AP002, Wwww, 1 lagi) brand-nya masih kosong. Karena field-nya
required, AP lama harus diedit sekali dan diisi - setelah itu nilainya masuk kolam saran.
### Access Point: form Brand/Model dipindah ke bawah type, 2x2 (2026-11-22)

HIRO: "posisinya posisi formnya dibawah access point type / Brand/Model  Hostname / IP Address  Position/Location".

- Field Brand/Model dipindah dari paling atas ke BAWAH fieldset "Access point type".
- 4 field sekarang satu grid 2 kolom (`sm:grid-cols-2 items-start`):
  baris 1 = Brand/Model | Hostname, baris 2 = IP address | Position / location.
- `items-start` supaya sel brand (tinggi 86px karena baris hint 20px yang memang direservasi
  SuggestInput) tidak menarik sel Hostname ikut melar.

VERIFIKASI (1440x900): legend type y=198; Brand/Model (146,302,221x86) + Hostname (383,328,221x32);
IP address (146,430) + Position (383,430); grid 220.5px x2; urutan label = Access point type, Primary, BCP,
Brand/Model, Hostname, IP address, Position / location. Caret tetap otomatis ke #ap-brand saat dialog buka.
Di 1024x800 dialog 512px -> 2 kolom 228px, tanpa overflow horizontal. 0 console error.
### Access Point: kotak Brand/Model merah saat save (2026-11-22)

HIRO: "kenapa box brand/model merah ketika saya save change edit bcp AP".

INI BUG SAYA. `:invalid="busy"` - artinya kotak itu merah SELAMA request save jalan, bukan karena
datanya salah. Di SQL remote yang cold, satu request bisa 5 detik -> merah 5 detik di field yang
sebenarnya valid, dan itu kebaca sebagai error validasi.

FIX: flag `brandInvalid` sendiri.
- `:invalid="brandInvalid"` (bukan busy).
- Set kalau guard client kena (brand kosong) ATAU server balas pesan yang menyebut Brand/Model.
- Clear otomatis begitu user menulis nilai (watch draft.brandModel), dan reset setiap dialog dibuka.
- Guard client sekarang juga mengembalikan caret ke #ap-brand + pesan "Brand/Model is required - pick
  one from the list or type a new one."

BUG KEDUA yang ketemu sambil jalan: `openAdd()` tidak me-reset `brandModel`, jadi Add AP berikutnya
mewarisi brand AP sebelumnya. Sekarang Object.assign-nya mengosongkan brandModel.

VERIFIKASI (browser):
- Edit AP BCP (Wwww, brand "Ubiquiti UniFi") -> Save -> "Access point updated", TIDAK ada ring-error.
- Edit Ap001 (brand kosong) -> Save -> dialog tetap terbuka, input punya ring-error, caret balik ke
  #ap-brand, alert "Brand/Model is required - pick one from the list or type a new one."
- Ketik nilai -> ring-error langsung hilang. Cancel -> tertutup, 0 console error.
- Data tidak berubah: Ap001 dibiarkan kosong, Wwww tetap "Ubiquiti UniFi".
### Rack details: tombol Add Cisco 1U Switch dipindah ke atas (2026-11-22)

HIRO: "sekarang ke modal rack details, tolong pindahkan tombol + Add Cisco 1U switch ke atas section
switch asset".

- Blok `<!-- Add Switch Action -->` (wrapper div + `#btn-add-switch`) dipindah dari BAWAH
  `#switch-editor-card` ke ATAS card itu, jadi urutan di `#view-hardware`:
  Add Cisco 1U Switch -> Switch Asset (editor) -> Bottom UPS.
- Aman: semua kontrol panel ini di-wire lewat `getElementById` (btn-add-switch, switch-editor-card, dst),
  dan tidak ada `nextElementSibling`/`children[n]` di kolom itu (satu-satunya `children[0]` milik
  THREE.Group). Jadi memindah markup tidak bisa memutus listener.

VERIFIKASI (modal D-B1 di /networks/network-rack):
- Urutan terukur: Add Cisco 1U Switch (y=309, 277x34) -> switch-editor-card (y=355, 228) ->
  Bottom UPS (y=595, 186). Tombol terlihat (height>0, visibility visible).
- Klik tombol -> benar-benar nambah switch: toast "Adding SW-EDGE-13 (10.10.10.23) at U17...",
  free 28U -> 27U. Lalu dihapus lagi lewat konfirmasi "Delete this switch?" -> free balik 28U,
  editor balik U41, API: D-B1 punya 12 switch (SW-EDGE-01..12), tidak ada SW-EDGE-13.
- Data BRO TIDAK berubah.
### Rack details: title "Rack UPS" + badge 1 baris (2026-11-22)

HIRO: "title bottom UPS ganti jadi Rack UPS. atur label sebelah kanan nya jadi 1 line saja".

- Title card UPS: "Bottom UPS (APC Smart-UPS)" -> "Rack UPS" (icon lightning tetap).
- Badge `#ups-slot-badge` (U01-U02 / "U01-U02 (2U)" / "Not Installed") dapat `shrink-0 whitespace-nowrap`.
  Sebelumnya teks membungkus jadi 2 baris di panel 320px.

VERIFIKASI (modal D-B1): title "Rack UPS"; badge U01-U02 (2U) = 86x21 (1 baris, tidak terpotong). Tiga varian
teks diukur: "U01-U03 (3U)" 86x21, "Not Installed" 92x21, "U01-U02 (2U)" 86x21 - semua 1 baris, tidak
melewati tepi card.

CATATAN: tombol preset camera di dock bawah masih bernama "Bottom UPS" (data-cam="ups", bukan title).
### Rack details: hover UPS - buang LOAD + status, title & SN center (2026-11-22)

HIRO: "ketika hover ups, hapus informasi load, dan status dibawah SN juga hapus. title dan sn nya buat center".

Tooltip hover (#hover-tooltip) sebelumnya untuk UPS menampilkan 4 baris:
`U01-U02 | LOAD 92% | ONLINE` / `APC Smart-UPS 3000VA (2U)` / `S/N: AS2408190442` /
`Battery 100% • 230V Pure Sinewave • ~20 min runtime`.

- `LOAD 92%` (dipasang di slot `ip` userData) DIHAPUS - field `ip` tidak lagi dikirim untuk UPS.
- baris status `Battery 100% • 230V ...` (di bawah SN) DIHAPUS - field `meta` tidak lagi dikirim.
- Title + SN di-center lewat class `tt-ups` di root tooltip:
  `#hover-tooltip.tt-ups #tt-name { text-align: center }`,
  `#hover-tooltip.tt-ups #tt-sn-row { justify-content: center }`. SN row dapat id `tt-sn-row`.
- Tooltip switch TIDAK diubah: `isUps` false -> `hidden` dilepas, name/SN rata kiri seperti semula.
- `loadPct` & `runtimeMins` TETAP dipakai (texture LCD di 3D), jadi bukan dead code.

VERIFIKASI (hover di canvas, D-B1):
- UPS: tt-ip display none, tt-meta display none, tt-name text-align center, tt-sn-row justify center,
  tinggi tooltip 265x100 (sebelumnya 4 baris), pasangan "S/N: xxx" center 389 == center box 389.
- Switch (SW-EDGE-03): ip "10.10.10.13" TAMPIL, meta TAMPIL, name align start, tanpa class tt-ups.
### Rack details: hover UPS - lebar kartu dikecilin (2026-11-22)

HIRO: "lebar nya kecilin lagi terlalu banyak space kosong di kanan kiri".

Penyebab: `.glass-panel` di #hover-tooltip punya `min-w-[265px]` - floor itu ada untuk switch inspector
(baris meta "48x RJ45 PoE+ | 4x 10G SFP+ | Click to Edit"). Kartu UPS tidak punya baris itu, jadi 265px
tinggal jadi padding.

Fix (CSS, hanya untuk UPS): `#hover-tooltip.tt-ups > .glass-panel { min-width: 0; width: auto; }` -> kartu
mengecil ke lebar kontennya.

VERIFIKASI (hover UPS, D-B1): 265x100 -> **202x88**, padding 15px tiap sisi, nama 1 baris, SN tetap center.
Switch TIDAK berubah: 265px, minW 265px, meta 1 baris (nama 1 baris) - floor 265 sengaja dipertahankan
supaya meta switch yang panjang tidak membungkus jadi 2 baris.
### Switch: kolom Brand/Model (required) + smart-fill (2026-11-22)

HIRO: "sekarang bagaimana cara saya add atau rename brand/model switch nya? ada saran?" -> "kerjakan required".

SEBELUMNYA: switch TIDAK punya brand/model sama sekali. `NetworkSwitch` (api/Domain/NetworkRack.cs) cuma
IpAddress/Hostname/Position/CreatedAt. Model di layar adalah string HARDCODED: 'Catalyst 9300' untuk row
register (seedSwitches) dan 'Catalyst 9300-48P' untuk switch baru dari tombol Add. Tooltip = `${hostname} — ${model}`.
Jadi "rename" dulu = edit kode.

DB: kolom `NetworkSwitches.Model` nvarchar(120) NOT NULL default '' + migration `20261122114524_AddSwitchModel`,
SUDAH di-apply ke DB dev (dotnet ef database update -> "Applying migration ... Done.").

API (NetworkRacksController):
- `RackSwitchInput(..., string? Model = null)`; Add/Update nulis Model; `ValidateSwitch` mewajibkan Model
  (kosong -> 400 "Brand/Model is required - pick one from the list or type a new one.", maks 120).
- `ToSwitchDto` + KEDUA projection switch (list `Get` dan detail `Get{id}`) ikut `s.Model`. Sempat lupa yang
  projection -> GET detail tidak mengembalikan model; ketahuan waktu verifikasi.
- Endpoint baru `GET /api/network/floor-maps/switch-values` (route absolut `~/`, Authorize) -> distinct Model
  + count, terbanyak dulu. Sengaja server-side: dialog rack cuma pegang 1 rack, kolam saran = seluruh register.

Web:
- `types`: NetworkSwitch.model (NetworkSwitchInput ikut karena Omit).
- `useApi`: `apiSwitchValues()`.
- `network-rack.vue`: `switchModels` + `loadSwitchModels()` (dipanggil saat mount, setelah save 3D, dan setelah
  save dialog), `:model-suggestions` ke Rack3DView, body save ikut `model`, guard + `switchInvalid` + fokus
  `#switch-model` (focusSuggest: id di wrapper, `#id input`).
- `Rack3DView.vue`: prop `modelSuggestions`; field Brand/Model PALING ATAS di Switch Asset card (SuggestInput +
  note "Required - pick one from the list or type a new one."); `seedSwitches` pakai `sw.model` (bukan
  'Catalyst 9300'); tooltip/label 3D: `cfg.model ? hostname — model : hostname` (tidak mengarang);
  `persistSwitch` menolak kirim kalau model kosong; tombol Add bikin switch lokal DULU (id negatif) dan
  row-nya baru dikirim ke register begitu Brand/Model diisi.

BUG YANG KETAHUAN: watcher `switchModel` awalnya saya taruh di top-level setup, padahal `persistSwitch` dan
`updateSingleSwitch3DLabel` dideklarasikan di DALAM onMounted -> watcher melempar ReferenceError tiap ketikan
(kelihatan seperti "field tidak bereaksi", ring merah tidak hilang, tanpa error di console). Watcher dipindah
ke dalam onMounted.

VERIFIKASI (browser + API, rack D-B1 floor 3 / rack 11):
- Urutan field di card: BRAND/MODEL -> SWITCH HOSTNAME -> Management IP / Rack Slot -> S/N.
- Guard: switch lama (model '') diedit hostname -> TIDAK tersimpan (API tetap SW-EDGE-01), ring merah +
  note muncul.
- Add switch: SW-EDGE-14 muncul dengan toast "pick a Brand/Model to save it", belum ada row di DB; setelah
  model diisi -> POST -> row 75 SW-EDGE-14 U13 model 'Catalyst 9300-48P'. Tooltip: "SW-EDGE-14 — Catalyst
  9300-48P". Edit model -> PUT -> row 75 model 'Catalyst 9300'. `/switch-values` -> [{"value":"Catalyst 9300","count":1}].
- Test switch (75 dan 76) SUDAH DIHAPUS: rack balik 13 switch, tidak ada yang punya model, pool balik [].
  Data HIRO tidak berubah.

CATATAN: dialog "Add switch"/"Edit switch" di page (openAddSwitch/openEditSwitch) TIDAK punya pemanggil -
dead code yang sudah ada sebelum ini. Field-nya tetap saya isi biar konsisten, tapi tidak dipakai.

BUILD: web `npx nuxt build` 0 error; api `dotnet build` 0 error. API dev jalan dari build terisolasi
(C:/Users/HIRO/AppData/Local/Temp/apirun/Api.dll) di :5099.
### Switch Brand/Model: popup smart-fill, letak note, notif jadi toast (2026-11-22)

HIRO: "pop up smartfill nya kosong bro. lalu label smartfill yang dibawah textbox pindahkan ke atas
posisinya di sebelah kanan title brand/model. lalu ubah posisi notif ketika tambah switch, buat jadi
toast aja jangan di form"

1. POPUP KOSONG. `network-rack.vue` mengirim `{ value, count }` mentah ke Rack3DView, dan Rack3DView
   meneruskan prop itu apa adanya ke `:suggestions`. SuggestInput menggambar baris dari `label` + `meta`,
   jadi yang dirender hanya tanda "-": popup terbuka tapi isinya kosong. Sekarang dipetakan lewat computed
   `modelOptions` -> `{ value, label, meta: 'used once' | 'used N times', hint: 'Selected from existing records' }`,
   sama seperti access-point.vue. Terverifikasi: 2-3 baris berisi teks, klik baris mengisi field + chip
   "Selected from existing records".

2. NOTE REQUIRED PINDAH KE JUDUL. "Required - pick one from the list or type a new one." tidak lagi di bawah
   textbox (satu baris terpisah yang mendorong form); sekarang sebaris di kanan label Brand/Model.
   Terukur: label x=81 y=273, note x=168 y=274 (sebaris, di kanan), keduanya di atas input y=303.

3. NOTIF TAMBAH SWITCH JADI TOAST. Banner amber `#hud-toast` di dalam form DIHAPUS (0 referensi).
   Percobaan pertama pakai toast bawaan app (`useToast`) GAGAL: toast ada di DOM tapi tertutup backdrop
   modal - `elementFromPoint` mengembalikan dismissable layer, jadi pesan tidak terlihat. Sekarang toast
   sendiri: Teleport ke body, `fixed bottom-5 right-5 z-[999]`, auto-hilang 5s, pointer-events-none.
   Terverifikasi elemen toast yang teratas di koordinatnya (456,372,288,37 pada viewport 764x429) dan
   tidak lagi bagian dari layout form.

Ikut: switch baru dari tombol Add tidak lagi membawa model hardcoded 'Catalyst 9300-48P'.

DATA: ditemukan nilai sampah 'Cat' (SW-EDGE-01) dan 'C' (SW-EDGE-10) - efek autosave yang menyimpan tiap
jeda ketikan. Dibersihkan jadi '' lewat update langsung DB (console kecil di %TEMP%\sqlfix, Api.csproj
sebagai ProjectReference). SW-EDGE-01 kemudian diisi HIRO sendiri 'Catalyst 9200L'. Row uji SW-EDGE-15
(id 80) sudah dihapus: rack balik 14 switch, pool "Catalyst 9200L" x4.

CATATAN TERBUKA: autosave field Brand/Model masih menyimpan tiap jeda ketikan, jadi mengetik "Cat" sebentar
tersimpan sebagai "Cat". Kalau mau diubah jadi simpan saat blur/Enter/pilih saran, itu perubahan terpisah.
### Switch Brand/Model: note required dihapus, chip smart-fill pindah ke title (2026-11-22)

HIRO: "hapus saja notif required nya, box bewarna merah sudah cukup memberitahu user. lalu pindahkan
label note 'Selected from existing records' ke posisi note required (samping kkanan title brand/model)"

1. NOTE "Required - pick one from the list or type a new one." DIHAPUS dari card. State invalid tetap ada:
   `:invalid="modelInvalid"` -> `ring-2 ring-error` pada input. Tidak ada teks peringatan lagi di form.

2. TRACE "Selected from existing records" PINDAH KE TITLE ROW. SuggestInput merender chip itu sendiri di
   bawah box (dipakai 6 halaman lain: factorypc, pcledger, issuedform, cctvacc, handover) - jadi TIDAK
   diubah perilakunya. Ditambah prop opt-in `hideHint` (default false, jadi halaman lain tidak terpengaruh)
   dan Rack3DView merender chip sendiri di kanan label Brand/Model, diisi dari `@fill` (Suggestion.hint)
   dan dikosongkan oleh `@update:source-hint` (SuggestInput mengirim '' setiap ketikan).
   PENTING: trace awalnya selalu hilang - pick membuat row register, page refetch, editor di-seed ulang,
   dan `syncHudUI` mengosongkan modelHint. Sekarang hanya dikosongkan kalau switch yang dibuka BERBEDA
   (`hintSwitchId`), bukan setiap re-seed.

VERIFIKASI (browser, rack D-B1):
- Add switch: red ring muncul, TIDAK ada teks "Required", tidak ada chip di bawah box.
- Ketik -> popup 2 baris ("C used once", "Catalyst 9200L used 5 times") -> klik baris kedua ->
  model='Catalyst 9200L', title row "BRAND/MODEL  Selected from existing records",
  chip di kanan label (chipRight=true, sameRow=true), chip di bawah box kosong.
- Build web 0 error.

DATA: row uji 82 (SW-EDGE-11 U21) dan 83 (SW-EDGE-12 U19) SUDAH DIHAPUS (createdAt 2026-11-22 13:11 & 13:13,
dibandingkan 2026-11-16 untuk row asli). Rack balik 10 switch, 4 di antaranya 'Catalyst 9200L',
pool "Catalyst 9200L" x4. (SW-EDGE-13/14 yang sempat ada sudah dihapus HIRO sendiri.)
### Switch Asset: warna textbox Brand/Model disamakan dengan textbox lain (2026-11-22)

HIRO: "WARNA TEXTBOX BRAND MODEL SAMAKAN DENGAN TEXBOX SWITCH ASSET LAINNYA"

Brand/Model satu-satunya field di card yang BUKAN `<input>` handmade - dia SuggestInput (UInput) karena harus
membawa daftar smart-fill. Dibiarkan sendiri, dia digambar pakai surface tema app: bg okoklch(0.21 ...),
border 0, radius 6px, 16px Inter, tinggi 36px - terlihat beda di sebelah Hostname/IP/SN.

Diperbaiki lewat CSS scoped `#input-model :deep(input)` supaya nilainya sama dengan hasil computed
textbox tetangga: bg slate-950/90 (rgb(2 6 23 / .9)), border 1px slate-700/90 (rgb(51 65 85 / .9)),
radius 8px, 12px JetBrains Mono, tinggi 30px, teks putih, placeholder slate-500.
`:focus` = border primary saja (textbox lain juga cuma ganti warna border) - ring inset 2px bawaan UInput
dimatikan supaya box fokus tidak lebih berat dari tetangganya. State invalid TETAP: ring error 2px inset
muncul saat tidak fokus (terverifikasi oklch(0.704 0.191 22.216) 0 0 0 2px inset).

VERIFIKASI (browser, D-B1): idle -> height 30px = hostname, radius 8px = hostname, fontSize 12px = hostname,
bg rgba(2,6,23,0.9), border rgba(51,65,85,0.9); fokus -> border rgb(0,220,130) shadow none; invalid+blur ->
ring merah 2px inset. Build web 0 error.
### Panel "Controls & telemetry": scrollbar dihilangkan (2026-11-22)

HIRO: "saya tidak mau ada scrollbar di bagian controls & telemetry. lu atur yang bagus"

Panel kanan dialog rack (judul "Controls & telemetry", tab Hardware + Telemetry) isinya 497px sedangkan
tinggi pane 458px pada viewport 900 -> selalu ada scrollbar 39px di sebelah field.

Dua hal dilakukan:
1. KONTEN DIPADATKAN supaya benar-benar pas, bukan cuma disembunyikan:
   -ritme panel `space-y-3` -> `space-y-1.5`, Add button `py-2` -> `py-1.5`
   -switch card `p-3.5` -> `p-2.5`, `space-y-2.5` -> `space-y-1.5`, grid `gap-2` -> `gap-1.5`
   -label field `mb-1` -> `mb-0.5`
   - Hostname + Rack Slot SATU BARIS (col-span-2 + 1), Management IP pindah ke baris penuh sendiri
     -> satu baris (44px) hilang
   -UPS card `p-3.5` -> `p-2.5`, `space-y-2.5` -> `space-y-1.5`, tombol model `py-1.5` -> `py-1`
   Hasil: 497 -> 435px. Di 1600x1000 (526/526) dan 1440x900 (458/458) TIDAK ada overflow sama sekali.
2. SCROLLBAR PANE TIDAK DIGAMBAR (overflow tetap ada, tetap bisa di-scroll pakai wheel):
   `#view-hardware, #view-rack { scrollbar-width: none }` + `::-webkit-scrollbar { display: none }`.
   Perlu karena di window pendek (1280x800 -> pane 358px) isinya masih 435px; tanpa ini bar-nya muncul lagi.

Terverifikasi: 1600x1000 over=0 barPx=0; 1440x900 over=0 barPx=0 (Hardware & Telemetry); 1280x800 over=77
tapi barPx=0 (tidak ada bar, konten masih tergulir). Add switch + toast masih normal (card 259px).
### Panel "Controls & telemetry": sisa space bawah dipakai, konten fit (2026-11-22)

HIRO: "buat fit dong yang sekarang masih ada space sedikit dibawah"

Setelah dipadatkan, isi panel 435px sedangkan pane 458px (1440x900) -> sisa ~23px kosong di bawah.
Sekarang pane jadi flex column dan blok terakhir menempel ke dasar:
- `#view-hardware` -> `flex flex-col gap-1.5` (space-y diganti gap)
- switch card -> `grow shrink-0 flex flex-col`, grid field-nya `flex-1 flex flex-col justify-between`
  (field mengikuti tinggi card, jadi sisa space terbagi rata ke jarak antar field, bukan menggantung di bawah)
- UPS card -> `mt-auto` (tetap jadi blok paling bawah walau belum ada switch dipilih)

`shrink-0` WAJIB: dengan `flex-1` saja card ikut menyusut di window pendek (1280x800 -> card 181px)
dan field-nya terpotong oleh overflow-hidden, padahal pane melaporkan over=0. Sekarang card tidak pernah
lebih kecil dari isinya, pane menggulung kalau memang tidak cukup.

TERUKUR: 1440x900 -> pane 458, over=0, barPx=0, card 281 (dari 259), UPS menempel dasar (gap 0).
1600x1000 -> over=0, card 349, gap 0. 1280x800 -> over=77 (menggulung), card 259, semua field terlihat,
barPx=0 (tidak ada bar).
### Switch: Serial Number jadi field nyata + semua switch diisi (2026-11-22)

HIRO: "ok fill semua switch rand dengan Catalyst 9200L, SN nya juga fill semua random"

Masalahnya: SN belum pernah ada di database. `NetworkSwitch` tidak punya kolom serial, `ToSwitchDto`
tidak mengirimnya, dan `persistSwitch` tidak pernah menulisnya - jadi kotak S/N di card hanya
中转 (中转 = transien) di browser, selalu "N/A" setiap modal dibuka ulang. Jadi SN diisi tapi dulu
tidak akan pernah kelihatan.

Backend:
- `NetworkSwitch.SerialNumber` (nvarchar(32) NOT NULL default '') + migration `20261122142722_AddSwitchSerialNumber`
  (sudah di-apply ke DB dev)
- `RackSwitchInput.SerialNumber` + `NormalizeSerial()` (trim, uppercase, maks 32)
- DTO: `ToSwitchDto` DAN dua projection switch di list/detail rack (dua-duanya harus, kalau cuma ToSwitchDto
  response GET rack detail tidak membawa serialNumber)
- Add/Update switch ikut menulis serial

Web:
- type `NetworkSwitch.serialNumber`, `seedSwitches` membaca `sw.serialNumber`, payload `save-switch`
  + `saveSwitchFromRack3D` mengirim `serialNumber`, switchDraft ikut membawa serial
- DUA bug yang muncul saat verifikasi:
  1. `sn` dobel di object literal seedSwitches - baris `sn: ''` yang lama berada SETELAH baris baru,
     jadi yang kosong yang menang dan kartu selalu N/A. Baris lama dihapus.
  2. `watch(switchModel)` ikut menyala saat seeding model dari register, dan saat itu `sw.sn` masih
     kosong -> PUT balik SN kosong -> SN tersimpan (mis. #54) terhapus sendiri. Sekarang watcher
     berhenti kalau nilai model sama dengan yang sudah ada (perubahan dari user saja yang di-save).

Data (dev, 15 switch di 4 rack floor 3):
- model = `Catalyst 9200L` untuk semua, SN random 11 char gaya Cisco (FCW####? + 3 alnum), unik
- IP / hostname / posisi U tidak diubah; script `fillswitches.py` idempoten (bisa dijalankan ulang)

VERIFIKASI: API `GET /api/network/floor-maps/3/racks/11` -> 8/8 switch punya serialNumber;
rack 12 (3), 13 (2), 14 (2) juga penuh. UI: kartu menampilkan S/N (mis. FCW9666LBUN) dan inventory
list "S/N: FCW..." bukan N/A. Build web 0 error, API 0 error.
### Dashboard: card Rack Capacity (combo) menggantikan card Access Points (2026-11-22)

HIRO: "ok buat combo dengan u. hapus card 4 access point dan ganti dengan grafik combo ini. design yang keren"

Card Access Points (satu angka + chips per lantai) dihapus dari dashboard; card itu sudah dihapus, tidak
cuma di-hide. Gantinya `RackCapacityCard.vue`: satu baris per rack, batang = jumlah switch, track kedua =
persentase U terpakai, diurutkan dari switch terbanyak.

Kenapa dua track, bukan satu: "8 switch" dan "24% U" beda satuan (buah vs slot). Kalau dipaksa satu lebar,
"8" dan "24%" berdiri di skala yang sama dan diam-diam bohong. Jadi masing-masing punya track + warna
sendiri (primary untuk switch, sky untuk U), dan legenda di atas daftar menyebut keduanya.

Desain: mengikuti pola card lain di dashboard (UCard, CardMetricIcon, hover tooltip teleport) supaya
setumpuk card terbaca sebagai satu set. CardMetricIcon dapat `kind="rack"` baru (kabinet + LED berkedip).
Batang tumbuh dari kiri dengan stagger, hover menyorot bar, baris lain diredupkan.

API BARU: `GET /api/network/racks/summary` -> satu baris per rack lintas lantai:
`rackId, rackName, floorId, floorName, sizeU, switchCount, usedU`.
- usedU = gabungan U yang dipakai switch (posisi "U41" atau "U41-U42", bisa en dash) + reservasi UPS
  (3000VA -> U01..U02, 5000VA -> U01..U03, dibaca dari hudSettings). Tanpa UPS, rack yang isinya cuma UPS
  akan tergambar 0%.
- Satu call untuk seluruh gedung; kalau per lantai, dashboard harus request per lantai.

PITFALL yang kena: dimming hover awalnya dipasang sebagai `opacity-40` di `.rack-bar`, tapi `.rack-bar`
punya `animation: rack-grow ... both` yang menahan opacity:1 di akhir animasi - nilai animasi mengalahkan
class. Class-nya benar-benar menempel (dicek di DOM) tapi computed opacity tetap 1. Diperbaiki dengan
meredupkan BARIS (li), bukan batangnya, seperti UpsFleetCard.

VERIFIKASI: card muncul dengan data nyata (D-B1 8 switch 10/42U, C 3 3/19U, S 2 4/19U, B 2 2/19U,
footer "4 rack · 15 switch · 19% U terisi"); lebar batang proporsional (236/88/59/59 dari track 236px);
tooltip 210x87 muncul di dalam viewport dengan rincian U terpakai/bebas; hover meredupkan baris lain
(1 / 0.4 / 0.4 / 0.4). Build web 0 error.
### Revisi: track U dihapus dari card dashboard (2026-11-22)

HIRO: "hapus saja grafik u nya pada dashboard jadi fokus ke jumlah switch per rack. refine teks nya agar sesuai."

Card dashboard sekarang fokus satu metrik: jumlah switch per rack. Track U (fill persen + teks "10/42U")
dihapus dari baris, legend "U terpakai" dan total U dihapus, footer tidak lagi menyebut persen U terisi.

Perubahan teks:
- Judul card: "Rack Capacity" -> "Switch per Rack" (kapasitas = urusan halaman rack, bukan card ini)
- Subjudul: "Switch per rack · Titik = utilisasi U" -> "Jumlah switch · Urut terbanyak"
- Tooltip: dari "10 U terpakai · 32 U bebas · 24%" -> "Peringkat 2 dari 6 rack"
- Footer: "6 rack · 20 switch · rata-rata 3.3 per rack" (dulu ada "19% U terisi")
- CardMetricIcon dapat prop `unit` (default 'unit'); badge card ini menulis "20 switch", bukan "20 unit"

Kenapa track U memang lemah di card ini: 3 switch di rack 42U menghasilkan bar pendek di sebelah track yang
hampir kosong - terbaca "kosong", padahal artinya "masih banyak ruang". Dua satuan (buah vs slot) dalam satu
baris memaksa pembaca membandingkan yang tidak sebanding. Endpoint /api/network/racks/summary tetap
mengembalikan sizeU & usedU (dipakai halaman rack), card-nya saja yang berhenti menggambarnya.

VERIFIKASI: 6 rack (D-B1 8, B-B2 3, C 3, B 2, C-B2 2, S 2), bar proporsional 306/115/115/77/77/77 dari
track 306px, tidak ada `.u-bar` tersisa (0), tidak ada teks "U terpakai/utilisasi", footer "6 rack · 20
switch · rata-rata 3.3 per rack", tooltip 200x87 "B-B2 · BUILDING 2 · Peringkat 2 dari 6 rack", hover
meredupkan baris lain (1 vs 0.4), badge "20 switch". 1600x1000: 4 kolom, semua card 407px, page tidak
scroll (docScroll == docClient == 1000). Build web 0 error.
### Card switch: 4 rack per row, dibagi section (2026-11-22)

HIRO: "kalau rack bertambah, user jadi harus scroll page untuk melihat kebawah. bisa bagi jadi 2 section? masing-masing row max 4 rack"

Card switch tidak lagi memakai satu baris penuh per rack. Rack dibagi jadi section berisi 4 cell, tiap cell =
nama rack + jumlah switch + bar tipis, dengan nama floor di bawahnya. Section kedua dapat gap lebih besar,
jadi 5-8 rack terbaca sebagai dua blok, bukan satu daftar yang membungkus.

Kenapa 4 per row: versi satu baris per rack membuat tinggi card ikut jumlah rack - 6 rack sudah mendorong
card melewati tetangganya, dan rack berikutnya membuat page scroll. Dengan 4 cell per row, 10 rack = 3
section (4+4+2) dan card turun dari 449px ke 357px; di 1600x1000 area scroll jadi 936/936 (tidak scroll).

Breakpoint ditulis tangan di scoped CSS, bukan variant Tailwind:
`.rack-band { grid-template-columns: repeat(2, minmax(0,1fr)) }` + `@container (min-width: 460px) { ... repeat(4 ...) }`.
Alasannya: class variant hanya ada di CSS kalau scanner menemukan string itu di source. `@min-[430px]:grid-cols-4`
dan `md:grid-cols-4` dua-duanya TIDAK pernah muncul di CSSOM (dicek: hanya `@min-[860px]:grid-cols-4` dari
index.vue yang ada), jadi card diam-diam tetap 2 kolom. Variant yang cuma dipakai di satu komponen adalah
variant yang paling gampang kena. Catatan: `@container` butuh card sebagai container - sudah ada
(`container-type: inline-size` dari class `@container` di UCard), dan query mengukur card (496px), bukan grid.

Tinggi cell 58px, lebar 111px pada card 496px; nama dan floor tidak terpotong (dicek scrollWidth vs clientWidth).
Verifikasi lain: 10 rack -> 3 band (4/4/2), bar proporsional 95/60/48/36/24x6 dari track 95px, hover meredupkan
9 cell lain ke 0.4, tooltip "E1 | 4 | BUILDING 2 | Peringkat 3 dari 10 rack" (200x87). Build web 0 error.
### Card switch: 4x2 per halaman + swipe (2026-11-22)

HIRO: "buat 4x2 dan card bisa di swipe untuk menampilkan sisanya"

Card switch sekarang fixed 4 kolom x 2 baris per halaman. Kalau rack lebih dari 8, sisanya jadi halaman
berikutnya dan card digeser horizontal (swipe di touch, trackpad, shift+wheel, tombol panah, atau drag
pakai mouse). Tinggi card jadi konstan - jumlah rack tidak bisa lagi menambah tinggi card atau bikin page
scroll.

Kenapa dipaginasi, bukan satu strip panjang: CSS grid dengan 2 baris dan tanpa jumlah kolom eksplisit
hanya bisa mengisi kolom demi kolom - jadi satu strip panjang akan membaca 1,2 menurun di kolom pertama
dan 3,4 di kolom kedua, urutan yang salah untuk ranking. Dengan data dipecah per 8 (4x2) lalu page-nya
disejajarkan dalam flex row, urutan baca tetap baris demi baris dan snap point-nya jatuh di batas page.

Yang dikerjakan:
- `.rack-strip` = flex row, `overflow-x auto`, `scroll-snap-type: x mandatory`, scrollbar DISEMBUNYIKAN
  (bukan di-style tipis - bar 6px melintang di bawah cell malah terbaca sebagai garis pembatas).
- `.rack-page` = grid 4 kolom x 2 baris, `flex: 0 0 100%`, `scroll-snap-align: start`.
- Panah di header (bukan mengapung di atas strip - kontrol yang menutupi cell menyembunyikan data yang
  sedang dituju). Hanya muncul kalau page > 1, jadi card dengan <= 8 rack tidak punya tombol mati.
  Indikator "1/2" di antara panah.
- Drag pakai mouse: threshold 6px supaya klik di cell tidak berubah jadi drag; setelah dilepas snap ke
  page terdekat.
- Chevron pakai inline SVG, BUKAN UIcon: build ini jalan dengan provider 'none' + tanpa API fallback, dan
  'lucide:chevron-left' tidak ada di clientBundle nuxt.config (yang ada 'lucide:chevron-right') - bentuk
  icon akan jadi span kosong tanpa error sama sekali.
- Cell center vertikal: strip 2x tinggi isi cell, kalau di-align atas akan ada dead band di bawah tiap bar.
- `@container` di root card dihapus (sudah tidak ada container query di komponen ini); col-span dari
  index.vue tetap resolve ke container dashboard.

VERIFIKASI (1600x1000, data live 10 rack): 2 page (8 + 2 cell), tiap page 4 kolom x 111px, tinggi cell
113px, tinggi strip 232px, strip scrollWidth 939 vs clientWidth 464 (bisa digeser), indikator "1/2",
2 tombol panah. Klik panah kanan -> indikator "2/2", scrollLeft 475 (464 + gap 12), panah kiri aktif,
panah kanan disabled, page kedua menampilkan Mez + S. Drag 260px -> midScroll 475 lalu snap ke 2/2,
tanpa text selection. Card 357px, page tidak scroll (936/936), card tetap span 2 kolom. Build web 0 error.
### Card switch: layout diubah ke 2x4 (2026-11-22)

HIRO: "buat 2x4"

Dari 4 kolom x 2 baris jadi 2 kolom x 4 baris per halaman, tetap 8 rack per page. Efeknya: cell jadi
jauh lebih lebar (229px vs 111px) tanpa menaikkan tinggi card - strip tetap 232px, 4 baris `auto`
membagi tinggi strip (53px per baris).

Yang berubah:
- `.rack-page`: `grid-template-columns: repeat(2, minmax(0,1fr))`, `grid-template-rows: repeat(4, auto)`.
- PER_ROW 2, PER_ROW_COUNT 4, PER_PAGE tetap 8.
- Padding cell `py-2` -> `py-1.5`, margin bar `mt-1.5` -> `mt-1`: 4 baris berbagi tinggi strip, jadi cell
  harus lebih pendek dari sebelumnya supaya tidak menyembul keluar strip.
- Skeleton mengikuti bentuk baru (2 kolom x 4 baris).

PITFALL yang dicek: `overflow-x: auto` membuat `overflow-y` ikut jadi `auto` menurut spec, jadi kalau
page butuh tinggi lebih dari strip, strip akan scroll VERTIKAL tanpa bar yang kelihatan. Diukur:
strip scrollHeight 232 == clientHeight 232, jadi tidak terjadi. Ini wajib dicek setiap kali jumlah baris
per page diubah - bukan cukup memastikan tidak ada scrollbar horizontal.

VERIFIKASI (1600x1000, 10 rack): 2 page (8 + 2), kolom 228.75px x 2, baris 53.375px x 4, cell 229x53,
strip 232px (scrollHeight == clientHeight, scrollWidth 939 vs clientWidth 464), indikator "1/2", 2 panah,
bar 213/133/106/80/53x4 dari track 213px (proporsional 8/5/4/3/2). Panah kanan -> "2/2", scrollLeft 475,
panah kanan disabled, page 2 = Mez + S. Card 357px, page tidak scroll (936/936). Build web 0 error.
### Fix: scrollbar page muncul gara-gara card 2x4 (2026-11-22)

HIRO: "jadi muncul scroll bar page"

Penyebabnya: page 2x4 butuh strip lebih tinggi daripada page 4x2 (4 baris vs 2 baris), dan itu membuat card
switch jadi 350px - TERTINGGI di row-nya (card lain 332px). Akibatnya row grid ikut naik 350px dan dashboard
lewat 11px dari viewport 1500x950 -> scrollbar page muncul.

Cara saya buktikan (bukan tebakan): `git checkout HEAD~1 -- RackCapacityCard.vue` (versi 4x2) lalu ukur di
1500x950 -> card 332px, scrollArea 886/886, TIDAK scroll. Versi 2x4 (HEAD) -> card 350px, 897/886, scroll 11px.
Jadi memang perubahan 2x4 yang memicu, bukan hal lain.

Perbaikan: rapatkan page 4 baris supaya tingginya tidak melebihi page 2 baris.
- padding cell `py-1.5` -> `py-1` (4px lebih pendek per baris, 16px total)
- margin bar `mt-1` -> `mt-0.5` (2px per baris, 8px total)
- gap baris page `0.375rem` -> `0.25rem` (6px total)

Hasil di 1500x950: card 332px (sama dengan versi 4x2), strip 207px, cell 49px, scrollArea 886/886 -> tidak scroll.
Di 1600x1000: card 357px, 936/936 -> tidak scroll.

Catatan: di 1440x900 dan 1280x800 page memang masih scroll, tapi itu karena grid dashboard turun ke 3 atau 2
kolom (7 card jadi 3-4 baris) - bukan karena card switch. Di 1440 card switch cuma 320px.

VERIFIKASI lain: strip scrollHeight == clientHeight (207) jadi page 4 baris tidak menyembul keluar strip
(kalau menyembul, `overflow-x: auto` bikin strip scroll vertikal tanpa bar yang kelihatan). Build web 0 error.
### Card switch: semua teks jadi bahasa Inggris (2026-11-22)

HIRO: "pkai bhs ingris teks nya"

Teks card switch diubah ke bahasa Inggris, mengikuti pola card lain di dashboard (Registered PC / Domain-Joined
PC / Model Treemap / UPS Fleet semuanya Inggris):
- Subjudul: "Jumlah switch · Urut terbanyak" -> "Switch count · By rack" (pola sama dengan "Registered units · By model")
- Footer: "10 rack · 32 switch · rata-rata 3.2 per rack" -> "10 racks · 32 switches · avg 3.2 per rack"
- Tooltip: "Peringkat 2 dari 10 rack" -> "Rank 2 of 10 racks"
- State kosong/gagal: "Belum ada rack." -> "No racks yet." / "Data rack tidak bisa dimuat." -> "Rack data could not be loaded."
- aria-label: "Rack sebelumnya"/"Rack berikutnya" -> "Previous page"/"Next page"; "Rack per halaman N" -> "Racks page N"

Terverifikasi di browser: title "Switch per Rack", subtitle "Switch count · By rack", footer "10 racks · 32 switches ·
avg 3.2 per rack", tooltip "C-B2 · 5 · BUILDING 2 · Rank 2 of 10 racks", aria "Previous page"/"Next page"/"Racks page 1".
Tinggi card tetap 332px (tidak ada scrollbar page di 1500x950). Build web 0 error.
### Card switch: drag swipe beneran (2026-11-22)

HIRO: "buat bisa drag swipe juga"

Drag dengan mouse sudah ada sebelumnya, tapi ada dua hal yang membuatnya tidak terasa drag:

1. `scroll-snap-type: x mandatory` masih aktif saat drag. Setiap `scrollLeft = ...` di-snap ulang oleh browser
   sebelum frame berikutnya, jadi strip melompat antar batas page dan tidak mengikuti pointer - terasa "macet".
   Efek yang sama juga bikin cursor di area cell `default` (class `cursor-default` di cell menimpa
   `cursor-grab` dari strip), jadi tidak ada petunjuk visual bahwa area itu bisa digeser.

Perbaikan:
- State `dragging` -> class `rack-strip--dragging` -> `scroll-snap-type: none` + `user-select: none` selama
  drag. Snap dinyalakan lagi saat pointer dilepas, lalu `goToPage()` -> mendarat di page terdekat.
- `cursor-default` di cell dihapus, jadi cursor `grab` dari strip diwarisi ke seluruh area (termasuk cell).
- Threshold 6px tetap: klik di cell tidak berubah jadi drag.

VERIFIKASI pakai CDP Input.dispatchMouseEvent (event mouse ASLI, bukan PointerEvent sintetis - sintetis
tidak membawa `buttons` sehingga handler `e.buttons === 0` langsung return dan hasilnya seolah drag mati):
- Drag 150px: scrollLeft 0 -> 50 -> 75 -> 100 -> 125 -> 150 (mengikuti pointer 1:1), class
  `rack-strip--dragging` aktif, dilepas -> snap balik ke 0 (1/2) karena 150 < setengah page.
- Drag 330px: during 330, dilepas -> 425 (2/2), page 2 = Mez + S.
- Drag balik 330px -> 0 (1/2).
- Cursor cell = "grab", strip = "grab". Build web 0 error.
### Card switch: avg per rack dihapus + dead code dibersihkan (2026-11-22)

HIRO: "hapus avg per rack. hapus dead code"

Footer jadi "10 racks · 32 switches" saja - "avg 3.2 per rack" dibuang.

Dead code yang ikut dihapus (bukan cuma teksnya):
1. `const avgSwitches = computed(...)` - tidak ada lagi yang memanggilnya setelah teks footer hilang.
2. `floorId` di type `RackRow` milik komponen - cuma 1 kemunculan (deklarasi type), tidak pernah dibaca:
   tooltip memakai `floorName`, bukan id. Field-nya tetap dikirim API dan tetap ada di type `RackRow`
   milik index.vue (di sana yang mendeskripsikan bentuk response GET /api/network/racks/summary), tapi
   komponen card tidak butuh.

Verifikasi: grep `avgSwitches|floorId|avg ` di RackCapacityCard.vue -> 0 hasil. Build web 0 error. Di browser
footer "10 racks · 32 switches", tidak ada kata "avg" di seluruh card, tinggi card tetap 332px, 2 page.
### Card switch: enhance UI/UX (2026-11-22)

HIRO: "enhance ui/ux nya"

Yang diperbaiki, semuanya ada bukti terukurnya:

1. Drag tidak lagi mati kalau mouse keluar dari area strip.
   Penyebab: handler `pointerleave` di strip mengakhiri drag begitu pointer melewati batas strip - sweep cepat
   yang melewati tepi langsung berhenti. "Diperbaiki" dengan setPointerCapture malah lebih buruk: Chrome
   menembakkan `pointerleave` di detik yang sama saat capture dipasang (setelah pointerdown, koordinat sama),
   jadi drag tamat sebelum bergerak. Solusi: listener `pointermove`/`pointerup`/`pointercancel` dipasang di
   WINDOW selama drag, dilepas saat selesai; `blur` window (alt-tab) juga mengakhiri drag.
2. Tooltip tidak muncul selama drag. Sebelumnya sapuan mouse di atas cell memunculkan tooltip untuk setiap
   cell yang dilewati - itu noise. `enterRow`/`moveTip` sekarang no-op saat `dragging`.
3. Drag tidak lagi menyeleksi teks (preventDefault saat drag mulai + `user-select: none`).
4. Page bisa diganti dengan keyboard: ArrowRight/ArrowLeft saat cell di dalam strip punya fokus.
5. Focus ring kelihatan: cell dapat `focus-visible:ring-2 ring-primary` (terukur box-shadow rgb(0,220,130) 2px).
6. `prefers-reduced-motion` dihormati: `goToPage` pakai behavior 'auto' kalau user minta reduce motion.
7. Jumlah switch jadi badge (bg-elevated/80, rounded, px-1.5) supaya angka tidak terbaca sebagai bagian nama.
8. `aria-live="polite"` + sr-only: "Page 1 of 2" diumumkan ke screen reader setiap page ganti.

VERIFIKASI (1500x950, 10 rack):
- Drag 360px melewati tepi kiri strip: scrollLeft 0/90/135/180/225/270/315/360 (1:1), class `dragging` aktif,
  tooltip TIDAK muncul, tidak ada text selection; dilepas -> 425 (2/2).
- Hover normal (bukan drag): tooltip "C-B2 · 5 · BUILDING 2 · Rank 2 of 10 racks" muncul, cell lain 0.4.
- Focus cell -> ArrowRight -> 2/2 + aria-live "Page 2 of 2"; ArrowLeft -> 1/2.
- Focus ring: box-shadow `rgb(0, 220, 130) 0 0 0 2px`.
- Badge: text "8", radius 4px, padding 0 6px.
- Footer "10 racks · 32 switches", card 332px, page tidak scroll. Build web 0 error.

CATATAN: hover tooltip harus diuji dengan DUA kali mouseMoved (dari luar lalu ke dalam cell). Satu gerakan
langsung ke titik cell kadang tidak memicu mouseenter di harness ini, dan hasilnya tampak seperti fitur rusak.
### Card switch: prefix "Rack" di tiap nama (2026-11-22)

HIRO: "beri teks Rack didepan tiap nama rack"

Nama rack di data masih polos ("C-B2", "Mez"), jadi card yang menuliskan kata "Rack" di depannya:
- Cell: "Rack D-B1", "Rack C-B2", dst.
- Tooltip ikut (nama yang sama tampil di dua tempat, tidak boleh beda): "Rack C-B2 | 5 | BUILDING 2 | Rank 2 of 10 racks"

Pakai satu helper `rackLabel(name)` supaya cell dan tooltip tidak bisa berbeda, dengan guard
`/^rack\b/i` supaya tidak jadi "Rack Rack C-B2" kalau sumber data nanti sudah mengirim prefix.

Verifikasi di browser: 10 nama tampil "Rack D-B1 / Rack C-B2 / Rack E1 / Rack C / Rack B / Rack B-B2 / Rack F /
Rack G / Rack Mez / Rack S"; tooltip "Rack C-B2 | 5 | BUILDING 2 | Rank 2 of 10 racks" (200x87px, tidak terpotong).
Build web 0 error.
### Card switch: title diganti (2026-11-22)

HIRO: "ganti title nya yang bagus"

Title: "Switch per Rack" -> "Switches per Rack". Dua alasan objektif:
1. Grammar - "Switch" itu singular, padahal yang dihitung banyak switch dan pembacaannya plural ("switches" sudah
   dipakai di footer dan tooltip).
2. Subjudul lama "Switch count · By rack" mengulang kata yang sama dengan title - title dan subjudul jadi
   mengatakan hal yang sama dua kali.

Subjudul ikut disesuaikan jadi "Installed · Ranked by count": menyebut apa yang ditampilkan (installed) dan
bagaimana urutannya (ranked by count, list memang diurutkan dari terbanyak), mengikuti pola card lain
("Overall PC · By form factor", "Registered units · By model") tanpa mengulang kata "switch".

Terverifikasi: title "Switches per Rack", subjudul "Installed · Ranked by count", tidak terpotong di 1500x950
(149px dalam card 454px) maupun 1280x800 (card 688px), header tidak overflow. Build web 0 error.

Kalau yang dimaksud cuma title-nya saja dan subjudul mau dikembalikan, subjudul lama adalah "Switch count ·
By rack".
### Card baru: Access Points (grafik per floor) di slot terakhir (2026-11-22)

HIRO: "ok card terakhir disamping switces per rack buat grafik untuk page access point, design yang kreatif dan menarik dan keren boi"

Slot terakhir itu memang kosong: row 2 grid berisi UPS (1 kolom) + Switches per Rack (2 kolom) = 3 dari 4 kolom.
Card baru mengisinya, jadi grid sekarang 4+4 (8 sel), bukan 4+3.

Komponen baru `web/app/components/AccessPointCard.vue`:
- Kolom vertikal per floor, urut dari terbanyak. Tinggi kolom = porsi terhadap floor tersibuk, angka di atas
  kolom = nilainya. Floor dengan 0 AP tetap dapat kolom ( Track kosong + angka 0 ) karena "floor ini tidak
  punya AP" itu jawaban, bukan celah.
- SENGAJA kolom, bukan bar horizontal: semua card lain di row itu horizontal (ribbon UPS, bar rack), jadi
  kolom adalah satu-satunya bentuk yang membaca "per floor" tanpa mengulang bar chart rack.
- Fill `bg-primary/75` + cap 2px (garis terang di puncak fill) - bukan slab solid, supaya tidak berat; warna
  angka: floor tersibuk `text-primary`, floor 0 `text-muted`.
- Columns `flex-1` tanpa max-width (di 3 kolom card 219px -> tiap kolom 54px, proporsi 1:3.2; kalau dibatasi
  36px hasilnya seperti tabung).
- Hover column: yang lain 0.4, tooltip berisi "3 access points · 75% of all" + "4 racks on this floor".
  Floor 0 AP: "No access points on this floor" (bukan "0 access points · 0% of all" yang terbaca seperti
  error pembulatan).
- Cap 6 kolom: kalau floor lebih dari 6, kolom setelah itu tidak digambar dan footer menyebut "top 6 of N".
- Entrance: fill tumbuh dari baseline (scaleY, 640ms, stagger 70ms), `prefers-reduced-motion` -> none.
- Keyboard: tiap kolom tabindex + focus ring 2px accent. Tooltip di-teleport (fixed) supaya tidak terpotong.

Perubahan pendukung:
1. `CardMetricIcon`: kind baru `ap` (glyph wifi: dot + 3 arc, tiap arc menyala berurutan). Prop baru
   `unitPlural` + computed `label` - tooltip sebelumnya selalu "4 access point"/"32 switch". Sekarang AP
   badge "4 access points", switch badge "32 switches", card lain ("477 unit") tidak berubah.
2. `index.vue`: fetch `GET /api/network/floor-maps` (satu call; payload-nya sudah membawa AccessPointCount +
   RackCount per floor, jadi card tidak perlu jalan floor-per-floor). `apState` memakai `pending` dari
   useFetch, BUKAN panjang array: kalau pakai array, load pertama tampil "No access points yet." sepersekian
   detik (dan kalau user benar-benar punya 0 AP, skeleton-nya tidak akan pernah selesai).

VERIFIKASI (1500x950, data 3 floor: BUILDING 1=3 AP, BUILDING 2=1, P=0):
- Card 219x332 (sama tinggi dengan card lain -> page tidak scroll, scrollArea 886/886), kolom 54x175,
  fill 175/58/0 px, cap 2px, nama tidak terpotong.
- Tooltip "BUILDING 1 | 3 | 3 access points · 75% of all | 4 racks on this floor" (200x87, masih di dalam layar),
  opacity kolom lain 0.4.
- Badge "4 access points", glyph 3 arc dengan stroke rgb(0,220,130).
- 1600x1000: card 244x357, nama tidak terpotong. 1440x900: 272x320, tidak terpotong.
- Animasi `ap-rise` 640ms origin bottom terkonfirmasi jalan; focus ring rgb(0,220,130) 2px.
- Build web 0 error.

CATATAN: tidak ada model vision di provider ini (vision_analyze -> 404 "No endpoints found that support image
input"), jadi tampilan TIDAK bisa dilihat langsung - semua verifikasi di atas lewat pengukuran DOM/computed style.
### Access Points card: split Primary vs BCP (2026-11-22)

HIRO: "saya mau tampilanya memberitahu user berapa jumlah main ap dan bcp ap"

Card sekarang menjawab dua hal, bukan satu: sebaran per floor DAN jumlah main vs BCP.

API (perubahan yang diperlukan): `GET /api/network/floor-maps` sebelumnya cuma memproyeksikan AccessPointCount +
RackCount. Sekarang ikut memproyeksikan `PrimaryAccessPointCount` (ApType != "bcp") dan `BcpAccessPointCount`
(ApType == "bcp") per floor. alasannya: split ini yang ditanyakan card, dan alternatifnya (jalan floor-per-floor
di browser) adalah N request untuk dua angka. Satu call tetap cukup. API sudah di-build (0 error) dan di-restart
di :5099 dari build baru; response terverifikasi: BUILDING 1 = 4 (3 primary + 1 bcp), BUILDING 2 = 5 (4 + 1).

Kenapa BCP dipisah, bukan cuma bagian dari total: unit BCP itu kapasitas standby/failover (diamond amber di floor
plan), jadi angka total yang menggabungkannya akan berbeda dengan page yang dituju card ini.

Card:
- Legend di bawah header: "Primary 7" dan "BCP 2" (swatch warna sama dengan kolom). Ini yang menjawab pertanyaan
  HIRO secara eksplisit - angkanya dicetak, tidak disuruh mengukur band.
- Kolom jadi STACKED: bagian bawah accent (main), band amber di atas (BCP). Tinggi band = porsi terhadap
  kolomnya sendiri (bukan terhadap kolom tertinggi), karena band digambar DI DALAM fill.
- Tooltip per floor: "4 primary · 1 BCP · 56% of all" + "6 racks on this floor". Floor 0 AP tetap "No access
  points on this floor".
- `columns` mem-clamp bagian supaya tidak pernah melebihi total (payload buruk tidak boleh mendorong band keluar).
- index.vue: `main: f.primaryAccessPointCount ?? f.accessPointCount ?? 0` - fallback ke total kalau API lama
  (SPA dan API deploy sebagai dua IIS application terpisah; tanpa fallback, card akan bilang "0 primary" seolah
  semua AP hilang).

VERIFIKASI (1500x950, data live: BUILDING 2 = 5 AP, BUILDING 1 = 4 AP):
- Legend "Primary 7 BCP 2", 179x10px, tidak terpotong, masih di dalam card.
- Kolom: BUILDING 2 fill 153px dengan band 31px (20% = 1/5), BUILDING 1 fill 122px band 31px (25% = 1/4).
- Tooltip "BUILDING 2 | 5 | 4 primary · 1 BCP · 56% of all | 6 racks on this floor" (208x87, di dalam layar).
- Footer "2 floors · 9 access points", card 219x332 (tidak berubah), page tidak scroll (886/886).
- Build web 0 error.

CATATAN TEST: `node --test tests/*.test.mjs` -> 74 pass, 1 fail. Yang gagal `tests/recordSnapshot.test.mjs`,
karena file itu membaca `app/pages/pcledger.vue` yang sudah tidak ada (page-nya sekarang
`app/pages/device/pcledger.vue`). Ini bug test lama, bukan dari perubahan ini - path-nya belum ikut diperbaiki
waktu page dipindah.
### Access Points card: 2 bar per gedung (2026-11-22)

HIRO: "bagi jadi 2 bar per gedung"

Card tidak lagi memakai satu kolom per gedung dengan band BCP di dalamnya. Sekarang tiap gedung punya DUA bar
mendampingi (grouped bar): bar Primary (accent) dan bar BCP (amber), satu skala.

Detail:
- Skala = bar TERTINGGI TUNGGAL di seluruh card, bukan total tertinggi. Gedung yang AP-nya semua BCP tetap bisa
  menggambar bar penuh (kalau skala pakai total, gedung 1+4 akan membuat gedung 4+0 terlihat pendek).
- Angka di atas tiap bar (nama serinya di legenda): 4 / 1 untuk BUILDING 2, 3 / 1 untuk BUILDING 1.
- `showValues` = jumlah gedung <= 4. Di atas itu group jadi <40px dan angka 2 digit tidak muat, jadi angka
  dipindah ke tooltip (masih satu hover). `columns` juga mem-clamp nilai negatif ke 0.
- Warna TIDAK lagi diset di `.ap-fill` - tiap seri mengirim `bg-*` sendiri (bg-primary/75 vs bg-amber-400/80),
  supaya dua class bg tidak berebut di elemen yang sama.
- Legenda tetap "Primary 7 · BCP 2" (sekarang jadi kunci seri, bukan cuma total), tooltip per gedung tidak berubah.

VERIFIKASI (1500x950, BUILDING 2 = 4 primary + 1 bcp, BUILDING 1 = 3 + 1):
- BUILDING 2: bar 154px (100%) + 39px (25%); BUILDING 1: 116px (75%) + 39px (25%). Track dua-duanya 154px,
  bar 41px. build 0 error, tidak ada page scroll (886/886).
- Tooltip "BUILDING 1 | 4 | 3 primary · 1 BCP · 44% of all | 4 racks on this floor" (208x87, di dalam layar),
  opacity gedung lain 0.4.
- 1600x1000 (card 244, bar 47px) dan 1440x900 (card 272, bar 54px): tidak ada label terpotong.
- Page Access Point (/BFCP Access Point Map) masih normal setelah API diubah: H1 "Access Point", H2
  "BTCAP Access Point Map", 1 gambar plan, tanpa error alert.
### Card Switches per Rack: warna bar divariasikan (2026-11-22)

HIRO: "variasikan warna bar switch per rack"

Bar yang tadinya seragam accent sekarang satu warna per rack.

Caranya: `COLORS` (7 warna standar dashboard - dipakai ChassisMixCard/TreemapCard/UpsFleetCard - ditambah 3 lagi
supaya 10 rack masih 10 warna berbeda), lalu tiap row menyimpan `color` di computed `rows`, dan `barStyle(row)`
mengirimnya sebagai custom property `--bar`. CSS `.rack-bar` memakai `var(--bar, var(--ui-primary))`, jadi
GRADIENT dan hairline ring yang sudah ada tetap sama - hanya hue-nya yang pindah. Bukan ganti ke warna flat:
treatment-nya tidak berubah, jadi card tetap satu bahasa dengan card lain.

Kenapa warna ikut RANK (bukan id): kalau warna terikat urutan render, rack yang tergeser ke page 2 tetap punya
warna yang sama. Kalau terikat id, warnanya bisa pindah tempat setiap kali ada rack baru.

Catatan: warna di sini tidak mengkodekan apa pun (nama rack + jumlah ada di row yang sama), jadi kalau rack
lebih dari 10 warnanya berulang - itu tetap terbaca "rak lain", bukan "rak yang sama".

VERIFIKASI (1500x950, 10 rack):
- 10 bar, 10 warna berbeda: D-B1 primary, C-B2 #38BDF8, E1 #A78BFA, C #F59E0B, B #F472B6, B-B2 #2DD4BF,
  F #F87171, G #818CF8, Mez #4ADE80, S #E879F9. Gradient ter-render per warna (oklab + rgb endpoint).
- Ring inset ikut warna row (`oklab(... / 0.45) 0 0 0 1px inset`).
- Hover: row hovered opacity 1 + filter brightness(1.15), row lain 0.4, tooltip "Rack E1 | 4 | BUILDING 2 | Rank 3
  of 10 racks" - tidak ada yang berubah selain warna.
- Card tetap 332px, page tidak scroll (886/886). Build web 0 error.

### Optimasi page load dashboard + animasi tiap grafik (2026-11-22)

HIRO: "optimasi page load dasboard, kadang lama loadnya. berikan juga smooth animation pada tiap grafik saat page load"

## Penyebab utama: satu endpoint 11.4 detik (diukur, bukan ditebak)

Saya ukur dulu semua endpoint yang dipakai dashboard, dua putaran berturut-turut:

    /api/network/racks/summary                 11.405 s   (putaran 1)
    /api/network/racks/summary                 11.404 s   (putaran 2)  <- identik, tidak ada yang "warming up"
    /api/network/floor-maps                     0.017 s
    /api/ups                                    0.014 s
    /api/records/10/distribution?...            0.138 s
    /api/records/10/distribution?...computer_model 0.235 s
    /api/entities                               0.025 s

Angka yang berulang PERSIS menunjukkan ini bukan cold-SQL (yang memang ada di project ini, ~5s sekali) -
ini kerjaan endpoint itu sendiri. Penyebabnya: Summary() memakai Include(FloorMap) + Include(Switches),
yaitu menarik SELURUH kolom setiap rack dan setiap switch (hostname, model, serial, catatan) hanya untuk
MENGHITUNG. Response-nya cuma 1 KB.

Perbaikan: diubah jadi projection - hanya kolom yang benar-benar dibutuhkan (Id, Name, FloorMapId,
FloorMap.Name, SizeU, HudSettings, Switches.Count, dan Positions = daftar Position saja, karena hitungan
usedU butuh itu). Hasil:

    11.405 s  ->  0.144 s (request pertama setelah API restart)  ->  0.017 s (warm)

Response tetap IDENTIK: 1044 byte, 10 row, 7 key yang sama (floorId, floorName, rackId, rackName, sizeU,
switchCount, usedU), total 32 switch. Jadi tidak ada perubahan kontrak.

## Optimasi kedua: 4 request dashboard tidak lagi berurutan

index.vue memakai await useFetch(...) empat kali berurutan (entities -> racks -> ups -> floor-maps), jadi
request kedua baru mulai setelah yang pertama selesai. useFetch sudah mengirim request saat dipanggil;
await-nya cuma menunggu. Sekarang keempatnya langsung jalan bersama - tidak ada nilai yang dibutuhkan saat
setup, semua cuma dipakai di template dan watcher.

## Animasi grafik saat page load

Yang sudah ada sebelumnya: card masuk bertahap (.anim-stagger 60ms/card), doughnut (slice-in 700ms),
bar UPS (bar-grow), bar rack (rack-grow), kolom AP (ap-rise 640ms).

Yang belum ada / ditambah:
1. Treemap - TIDAK punya animasi sama sekali (chart-nya muncul begitu saja). Sekarang tiap tile
   tm-tile-in (scale 0.94 -> 1 + fade, 420ms, stagger 40ms per rank).
   PENTING: animasi dipasang di wrapper (posisi absolute) dan hover-dim tetap di div dalamnya. Kalau
   digabung di satu elemen, fill-mode: both menahan opacity:1 di akhir animasi dan hover-dim (opacity
   inline) akan mati - ini jebakan yang sudah pernah kena di ChassisMixCard.
2. Legend ChassisMix - row-nya muncul mendadak. Sekarang legend-row-in (translateY 4px + fade, 320ms,
   delay 120ms + 60ms per row, menyusul slice-nya).
   Semua tetap patuh prefers-reduced-motion (animation: none).

## VERIFIKASI

- API: 11.405s -> 0.144s (cold, request pertama setelah restart) -> 0.017s (warm). Response 1044B, 10 row,
  32 switch, key sama. Build API 0 error.
- Browser: setelah Page.navigate, semua chart punya data dalam 0.56s (bar UPS, bar rack, kolom AP) dan
  0.81s (treemap, doughnut) - sebelumnya card rack sendirian menunggu 11.4s.
- Animasi terukur: .tm-tile -> tm-tile-in (opacity 0.47 -> 0.98 -> 1.00), .legend-row -> legend-row-in
  (0.00 -> 0.89 -> 1.00), .slice -> slice-in, .rack-bar -> rack-grow, .ap-fill -> ap-rise 0.64s.
- Hover treemap tetap normal: opacity 0.35 di tile lain, 1.0 di tile hovered - animasi tidak menimpa dim.
- Test web: 74 pass, 1 fail (recordSnapshot.test.mjs, path lama app/pages/pcledger.vue - sudah ada sebelum
  perubahan ini).

CATATAN LINGKUNGAN: API sekarang dijalankan dari build terisolasi scratch/apibuild/Api.dll (port 5099),
karena bin/Debug terkunci oleh proses yang jalan. Kalau API direstart, pakai dotnet run seperti biasa
(akan build ke bin/Debug sendiri).

### Grafik masih lama: tabel dashboard ikut di-warm (2026-11-22)

HIRO: "barusan saya refresh page tapi load grafik nya tetal lama"

## Diukur dulu di browser (bukan menebak)

Saya pasang PerformanceObserver SEBELUM app boot, lalu navigate + ukur kapan tiap chart punya data:

    load   marks: shell 513ms, bar UPS 562ms, bar rack 562ms, treemap 780ms, doughnut 780ms, AP 5282ms
           api   : ... /api/network/floor-maps  4832ms   <- ini yang bikin card AP telat 4.5s

Jadi bukan "semua grafik lambat" - SATU card (Access Points) yang telat, karena satu endpoint
`/api/network/floor-maps` kena 4.8s. Itu pola cold-read SQL yang sudah ada di project ini
(dev SQL remote 192.168.4.3), tapi tabelnya BEDA: yang di-warm oleh `SqlWarmup` cuma [Users] dan [Roles].

## Perbaikan: SqlWarmup sekarang menghangatkan tabel dashboard juga

`api/Services/SqlWarmup.cs` (jalan tiap 60s, fail-soft, tidak menyimpan apa pun) sekarang ikut menyentuh:

    NetworkFloorMaps, NetworkAccessPoints, NetworkRacks, NetworkSwitches, UpsUnits,
    Records, RecordValues

Caranya sama seperti yang sudah ada: `SELECT COUNT(*) AS Value FROM [tabel]` - "the lightest shape that
still touches the tables' data pages", bukan cache, jadi tidak ada data basi.

## VERIFIKASI (API restart bersih, warmup sudah jalan, lalu dua kali refresh)

    load A: shell 429ms, UPS 476ms, rack 476ms, AP 476ms, treemap 678ms, doughnut 678ms
    load B: shell 456ms, UPS 526ms, rack 526ms, AP 526ms, treemap 729ms, doughnut 729ms

Tidak ada request >1.2s di dua load itu. Sebelum perubahan, load yang sama menaruh card AP di 5282ms.
Endpoint langsung dari san (curl, 2 putaran): racks/summary 0.097s -> 0.018s, floor-maps 0.052s -> 0.016s.

## Catatan jujur: sisa "kadang lama" itu dev SQL, bukan code

Saya sampling 30x / 2 detik (60 detik penuh) ke floor-maps + users + metrics: 12-156ms, TIDAK ada spike.
Tapi ada momen di mana 3 request bersamaan (users, users/roles, auth/me) semuanya stuck ~4.8-5.2s lalu
selesai BARENG - itu bukan query yang lambat, itu server/link dev yang stall sesaat dan menahan semua
request yang sedang jalan. Di production SQL Server-nya LOKAL di Windows Server 10.89.6.237, jadi stall
remote seperti ini tidak terjadi di sana.

## CATATAN LINGKUNGAN

API sekarang jalan dari `scratch/apibuild2/Api.dll` (port 5099) - build terisolasi, karena bin/Debug
terkunci. Perubahan SqlWarmup ada di source; `dotnet run` biasa akan build sendiri.

### 3D rack view: "tergeser ke atas tiap pindah switch" (2026-11-22)

HIRO: "setelah saya zoom/geser view lau pindah pindahkan switch ke U lain, 3d view tergeser ke atas tiap pindah switch"

## Penyebab

`Rack3DView.vue` -> `applySwitches()` (dipanggil SETIAP kali `props.switches` berubah, termasuk saat switch
dipindah U) memanggil `applyViewport()`. Fungsi itu menghitung ulang `camera.setViewOffset(...)` memakai
kamera POSISI SEKARANG (hasil zoom/geser user), jadi rack selalu di-centre ulang -> view "melompat".
`rebuildRackEquipment()` sendiri TIDAK menggeser kamera; yang menggeser cuma fit itu.

Kenapa hanya terasa setelah zoom/geser: kalau kamera masih di posisi default, hasil fit identik dengan
offset yang sudah ada, jadi tidak ada yang bergerak. Begitu user zoom/pan, fit menghasilkan offset yang
berbeda -> lompatan.

## Perbaikan

`applyViewport()` dihapus dari `applySwitches()`, diganti komentar yang menjelaskan kenapa. Re-fit itu untuk
viewport yang BERUBAH, bukan untuk data yang berubah. Yang masih boleh re-fit:
- ResizeObserver di `container` (2590) - dipakai saat canvas benar-benar berubah ukuran
- init (2592) dan setelah scene dibangun (2688)
- watcher collapse panel kiri/kanan (baris 97) - area bebasnya memang berubah

## VERIFIKASI (probe sementara `window.__r3d` = camera + controls + applyViewport, dihapus lagi setelah ukur)

1. Zoom pakai WheelEvent di canvas: posisi kamera (2.396,1.899,3.221) -> (2.923,1.404,2.114), target ikut
   bergeser (0.75,0.845,-0.57). view.offsetY masih 42.
2. `applyViewport()` (persis panggilan lama di applySwitches): offsetY 42 -> **25**. Itu lompatan 17px -
   inilah yang dilihat user.
3. Dengan perbaikan: zoom lagi (deltaY -900), lalu pindahkan switch U14 -> U25 lewat #select-slot + event
   change (jalur UI asli, tersimpan ke DB + refetch):

       before: pos [2.619,1.049,1.532]  target [0.75,0.605,-0.75]  view {ox:-16, oy:25}
       after : pos [2.619,1.049,1.532]  target [0.75,0.605,-0.75]  view {ox:-16, oy:25}
       yang berubah: hanya title (SWITCH ASSET U14 -> U25)

4. Dikembalikan lagi U25 -> U14: view tetap oy 25, tidak ada lompatan kedua.
5. Switch dikembalikan ke posisi semula (U14) - rack persis seperti sebelum tes.

Build `npx nuxt build` rc=0, 0 ERROR. Probe `__r3d` sudah dihapus (grep = 0).

### Animasi dashboard dibuat lebih smooth (2026-11-22)

HIRO: "animasi page dashboard sepertinya terlalu cepat, buat lebih smooth lagi animasi grafiknya"

## Diagnosis: masalahnya KURVA, bukan cuma durasi

Semua animasi pakai `cubic-bezier(0.22, 1, 0.36, 1)`. Saya hitung profilnya dulu:

    10% durasi  -> 40% selesai
    30% durasi  -> 83% selesai
    50% durasi  -> 96% selesai

Jadi dari animasi 700ms, 90% gerakan sudah lewat di ~230ms pertama, sisanya hampir tak terlihat. Itu
sebabnya terasa "cepat" padahal durasinya sudah 0.7s - yang kelihatan cuma seperempat pertama.

## Perubahan

Semua kurva diganti `cubic-bezier(0.4, 0, 0.2, 1)` (Material standard): mulai dari kecepatan ~0,
puncak di tengah, lalu melambat halus sampai berhenti - profil S yang benar-benar rata.

    card / animasi         durasi lama -> baru    stagger lama -> baru
    card masuk (grid)      340ms   -> 900ms        60ms  -> 90ms per card
    doughnut slice         700ms   -> 1200ms       90ms  -> 110ms
    legend chassis         320ms   -> 600ms        60ms  -> 80ms (delay 120 -> 400ms, menyusul slice)
    bar UPS (bar-grow)     720ms   -> 1150ms       90ms  -> 110ms
    bar rack (rack-grow)   680ms   -> 1050ms       70ms  -> 90ms
    kolom AP (ap-rise)     640ms   -> 1050ms       70ms  -> 90ms
    treemap tile           420ms   -> 850ms        40ms  -> 55ms

## Kenapa stagger card ditaruh di index.vue, bukan di main.css

`.anim-stagger` adalah utility bersama di `app/assets/css/main.css` yang dipakai TIGA halaman: index.vue
(dashboard), logbook/cctvacc.vue, dan logbook/handover.vue. Kalau utility-nya diubah, dua halaman logbook
ikut jadi lambat - itu perubahan yang tidak diminta. Jadi dashboard dapat class sendiri `.dash-grid`
(atau `<style scoped>` di index.vue) dengan 900ms + 90ms, dan utility lama TIDAK disentuh.

## VERIFIKASI (diukur, bukan dikira)

Cara ukur: setInterval 24ms di halaman, baca `getBoundingClientRect()` tiap bar (rasio terhadap track),
lalu normalkan ke 100%. Profil "ms:persen".

Sebelum (rack-grow 680ms + delay 60ms):
    0:2  194:27  290:69  434:93  649:100      -> 50% di ~34% durasi, 90% di ~55%

Sesudah (1050ms + delay 80ms):
    0:2  237:8  310:17  381:35  452:52  572:73  789:92  933:98  1004:99  1148:100
    -> 50% di ~39%, 73% di ~50%, 92% di ~69%   (buntut jauh lebih panjang & terlihat)

Bar UPS (1150ms): 52% di 43%, 83% di 60%, 97% di 82%.
Kolom AP (1050ms): 43% di 41%, 87% di 63%, 99% di 88%.
Card grid: start card 1..6 di 961/1069/1141/1230/1323/1411ms -> langkah ~90ms, tiap card ~780-880ms
(Benar: 90ms per card, bukan 60ms).

Build `npx nuxt build` rc=0, 0 ERROR.

### PC Ledger: animasi boot untuk icon title (2026-11-22)

HIRO: "sekarang ke page pc ledger, tolong buat animasi icon title yang keren dan bagus"

## Yang ditambah

Plate 48px di sheet header PC Ledger (`.pc-ledger-title-icon`, sebelah h1 "Domain Joined PC Ledger")
sekarang punya urutan BOOT sekali jalan saat halaman dibuka - bukan loop, bukan hover:

1. Plate masuk dengan spring: scale 0.9 -> 1.045 -> 0.992 -> 1, translateY -5px -> 0, opacity 0 -> 1
   (720ms, `cubic-bezier(0.34, 1.42, 0.64, 1)` - overshoot memang benar di sini: 48px, elemen dekoratif,
   tidak ada lain yang bergerak. Beda dengan dialog yang butuh easing monoton.)
2. `::before` - satu ring accent memancar keluar lalu hilang (scale 1 -> 1.22, opacity 0.85 -> 0).
   Sengaja berakhir invisible supaya tidak meninggalkan glow permanen di plate.
3. `::after` - satu scanline 2px melintasi plate dari atas ke bawah (translateY 0 -> 32px), 760ms.
4. `:deep(.pc-ledger-glyph)` - "ignite" layar: brightness 2.6 -> 1.55 -> 1 dan opacity 0.25 -> 1 (620ms),
   jadi ikonnya menyala, bukan langsung muncul.

Semua warna dari `var(--ui-primary)` (gradient + box-shadow pakai color-mix), jadi ikut accent picker.

## Kenapa berlapis, bukan satu elemen

Satu elemen tidak bisa punya dua animasi `transform` - deklarasi `animation` kedua menang dan yang pertama
tidak pernah jalan (tanpa error). Jadi: plate untuk pop, `::before` untuk ping, `::after` untuk scanline,
dan glyph untuk ignite (opacity + filter saja). Loop idle glyph yang sudah ada (`.pc-trace` ->
`pc-line-travel` 6.4s, `.pc-scan`, `.pc-vent`, `.pc-power`) TIDAK disentuh - aturan ignite ada di elemen
`.pc-ledger-glyph` sedangkan loop-nya di anak-anaknya.

`.pc-ledger-title-icon` juga TIDAK diikat ke flag `loading` - kalau diikat, animasi boot akan mengulang
setiap kali user simpan/hapus row.

## VERIFIKASI

- Transform plate (sampling 35ms, dinormalkan): 0.9/-5px/opacity 0 -> 1.052/+1.29px -> 1.0076 -> 0.9979 -> 1
  (720ms, overshoot nyata 1.052 lalu balik).
- `::after` (scanline): translateY 0 -> 25.3 -> 32px ✓ bergerak.
- `::before` (ping): scale 1 -> 1.2165 -> 1.22, opacity 0.85 -> 0.01 -> 0 ✓ memudar habis.
- Freeze test ignite: currentTime 40ms -> brightness(2.6)/opacity 0.25 ; currentTime 400ms ->
  brightness(1.469)/opacity 1 ; duration 620ms ✓ keyframe benar-benar menganimasi filter (bukan cuma nama).
- Loop lama masih hidup: `.pc-trace` -> `pc-line-travel-d609eca0` ✓ (21 elemen anak di dalam glyph).
- `animationName`: plate `pl-title-boot-f70d3803`, before `pl-title-ping-f70d3803`, after
  `pl-title-scan-f70d3803`, glyph `pl-title-ignite-f70d3803` (suffix hash dari scoped CSS - normal).
- Ukuran plate 48x48 tetap (animasi transform-only, tidak ada layout shift).
- Reduced motion (`Emulation.setEmulatedMedia` reduce): plate/pseudos/glyph semua `animationName: none`,
  plate opacity 1 + transform none, pseudo opacity 0, glyph filter none ✓ (tidak ada frame beku yang
  tertinggal). Mediaorestore -> mq false ✓.
- Build `npx nuxt build` rc=0, 0 ERROR.

### Standby PC + Dispose: boot yang sama, dan perbaikan regresi sway (2026-11-22)

HIRO: "ok implementn juga ke icon title standby pc"

## Yang ternyata sudah jalan vs yang belum

Standby PC (`/device/standbypc`) adalah `pcledger.vue` yang sama dengan prop `ledger-view="standby"`
(standbypc.vue cuma wrapper). Jadi plate, ping, dan scanline SUDAH jalan di sana - yang belum cuma
ignite glyph, karena selectornya `:deep(.pc-ledger-glyph)` sedangkan StandbyIcon memakai class
`.standby-glyph`. Dispose (`/device/dispose`) punya masalah yang sama.

## Sekaligus menemukan regresi dari perubahan sebelumnya

Ignite tadi dipasang di elemen SVG (`.pc-ledger-glyph`). Di situ sudah ada `pc-add-tilt` dari
RecordAddIcon yang memakai `animation: pc-add-sway 3.6s infinite`. Dua deklarasi `animation` di satu
elemen TIDAK digabung - shorthand yang menang, yang lain tidak pernah jalan. Efeknya: sway 3.6s yang
sudah disetujui HIRO (dipakai CCTV Access, Handover, PC Ledger) MATI di icon PC Ledger tanpa error.

Perbaikan: ignite dipindah ke `<span class="pl-title-glyph">` yang membungkus ketiga komponen icon di
slot RecordAddIcon. Sekarang:
- plate        -> pl-title-boot (spring pop)
- ::before     -> pl-title-ping (ring memancar)
- ::after      -> pl-title-scan (scanline)
- .pl-title-glyph -> pl-title-ignite (opacity + brightness)
- svg          -> pc-add-sway (sway 3.6s, PULIH)
- anak svg     -> loop masing-masing (pc-line-travel / st-line-travel / dispose-line-travel)

Satu wrapper untuk tiga view, jadi Standby PC dan Dispose ikut boot persis sama seperti PC Ledger -
ini komponen yang sama, bukan halaman lain.

## VERIFIKASI (tiga route, probe yang sama)

    pcledger   : plate pl-title-boot | wrap pl-title-ignite | glyph pc-add-sway | loop pc-line-travel
    standbypc  : plate pl-title-boot | wrap pl-title-ignite | glyph pc-add-sway | loop st-line-travel
    dispose    : plate pl-title-boot | wrap pl-title-ignite | glyph pc-add-sway | loop dispose-line-travel

- Freeze test ignite (currentTime 40ms vs 400ms): brightness(2.6)/opacity 0.25 -> brightness(1.469)/1.00
  di ketiga route (duration 620ms) - keyframe benar-benar menganimasi filter.
- Sway PULIH: glyph sekarang `pc-add-sway-62bb9124` di ketiga view (sebelumnya tertimpa pl-title-ignite).
- Plate 48x48 di ketiga view, dan centreDelta glyph terhadap plate = [0, 0] -> wrapper tidak menggeser
  posisi icon (inline-flex, trayek grid plate tetap center).
- Reduced motion (standbypc): plate/wrap/glyph `animationName: none`, plate opacity 1, wrap filter none,
  pseudo opacity 0/0, mq restore -> false ✓.
- Build `npx nuxt build` rc=0, 0 ERROR.

### Boot icon title: Factory PC, Dispose, UPS - satu definisi bersama (2026-11-22)

HIRO: "ok implementn juga ke icon title factory pc, dispose, ups"

## Status sebelum ini

- Dispose (`/device/dispose`) SUDAH ikut boot sejak perubahan sebelumnya - dia `pcledger.vue` yang sama
  dengan prop `ledger-view="dispose"`, dan wrapper `.pl-title-glyph` ada di komponen itu. Sudah saya
  verifikasi ulang: plate/wrap/glyph semua aktif.
- Factory PC (`factorypc.vue`) dan UPS (`ups.vue`) adalah halaman SENDIRI, jadi belum dapat apa-apa.

## Yang saya ubah: dari 3 salinan CSS jadi 1 definisi bersama

Kalau boot-nya dicopy ke factorypc.vue dan ups.vue, hasilnya tiga salinan ~97 baris yang akan drift
sendiri saat ada perubahan nanti. Jadi:

- CSS boot dipindah ke `app/assets/css/main.css` sebagai `.title-boot` + `.pl-title-glyph`
  (+ keyframe `title-boot-in` / `-ping` / `-scan` / `-ignite`, + blok reduced-motion).
- `pcledger.vue` memakai class itu dan blok lokalnya (97 baris) DIHAPUS - tidak ada perubahan visual,
  animationName-nya identik dengan sebelumnya (sudah diverifikasi).
- `factorypc.vue` dan `ups.vue`: tambah class `title-boot` di plate + bungkus icon-nya dengan
  `<span class="pl-title-glyph">` (sama seperti pcledger - supaya ignite tidak menimpa sway 3.6s).

Satu class, lima pemakai: PC Ledger, Standby PC, Dispose, Factory PC, UPS.

## VERIFIKASI (lima route, probe sama)

    pcledger   : plate title-boot-in | before -ping | after -scan | wrap -ignite | glyph pc-add-sway | loop pc-line-travel
    standbypc  : plate title-boot-in | before -ping | after -scan | wrap -ignite | glyph pc-add-sway | loop st-line-travel
    dispose    : plate title-boot-in | before -ping | after -scan | wrap -ignite | glyph pc-add-sway | loop dispose-line-travel
    factorypc  : plate title-boot-in | before -ping | after -scan | wrap -ignite | glyph pc-add-sway | loop factory-spin/factory-sweep/factory-gear-wave
    ups        : plate title-boot-in | before -ping | after -scan | wrap -ignite | glyph pc-add-sway | loop ups-charge

- Plate 48x48 di kelima route. centreDelta glyph terhadap plate = [0, 0] di factorypc & ups -> wrapper
  tidak menggeser posisi icon.
- Loop internal tiap glyph masih hidup (factory-spin, factory-sweep, factory-gear-wave, ups-charge) ->
  ignite di wrapper tidak mengganggu animasi anak.
- Sway 3.6s (`pc-add-sway`) masih jalan di kelima glyph - ini yang sempat mati kalau ignite dipasang di SVG.
- Reduced motion (ups): plate/wrap/glyph `animationName: none`, plate opacity 1, pseudo opacity 0/0.
- Build `npx nuxt build` rc=0, 0 ERROR. File berubah: main.css, pcledger.vue, factorypc.vue, ups.vue.

### Access Point: boot icon title + animasi Wi-Fi yang baru (2026-11-22)

HIRO: "ok implementn juga ke icon title access point, tapi perbaiki animasi wifinya yang kreatif dan keren"

## 1. Boot icon title

Plate judul Access Point sekarang pakai class `title-boot` yang sama (dari main.css) + wrapper
`.pl-title-glyph`, jadi ikut boot: plate spring, ring ping, scanline, dan glyph ignite - sway 3.6s
(`pc-add-tilt`) tetap jalan karena ignite ada di wrapper, bukan di SVG.

## 2. Animasi Wi-Fi: dari "level meter" jadi ripple emission

Yang lama: tiga arc fade-in berurutan (inner 20%, mid 42%, outer 62%) lalu fade balik - bentuknya
seperti bar signal strength, bukan seperti gelombang.

Yang baru:
- Tiap arc TUMBUH dari titik dot (transform-origin `12px 19px` di viewBox 24) - scale 0.62 -> 1,
  tahan di penuh, lalu turun lagi. Jadi kelihatan seperti gelombang yang memancar keluar.
- Delay 0 / 0.26s / 0.52s -> inner dulu, lalu mid, lalu outer (satu keyframe bersama + delay,
  jadi ketiga fase tidak bisa drift sendiri-sendiri).
- Dot jadi transmitter: pulse scale 1 -> 1.9 + opacity 0.6 -> 1, puncaknya pas arc inner mendarat.
- Arc TIDAK pernah turun di bawah opacity 0.45, dot minimal 0.6 - jadi mark masih terbaca sebagai
  Wi-Fi di antara gelombang, tidak berkedip hilang. Penekanan dari scale, bukan dari menghilang.

## Dua hal yang ketemu saat implementasi

1. Arc ketiga di icon header (`<path d="M8.5 15.2a5 5 0 0 1 7 0" />`) TIDAK punya class - jadi
   selama ini cuma 2 arc yang animasi di header (di modal & marker sudah ada class-nya). Sekarang
   `.ap-wifi-inner` -> ketiga arc animasi.
2. `animation-delay` positif + fill-mode default (none) = arc tampil dengan style NORMAL selama masa
   tunggunya. Efeknya: saat page load, seluruh mark sempat muncul penuh dulu (~0.5s) sebelum ripple
   mulai - kebalikan dari yang dimau. Diperbaiki dengan `animation-fill-mode: backwards` supaya arc
   menahan frame 0% (opacity .45 / scale .62) selama delay.

## VERIFIKASI

- Boot AP: plate `title-boot-in`, ::before `title-boot-ping`, ::after `title-boot-scan`, wrap
  `title-boot-ignite`, glyph `pc-add-sway-62bb9124`, plate 48x48.
- Ripple (pause semua animasi, currentTime=0, play, sampling 35ms selama 3.9s):
  - t=0 ketiga arc = opacity 0.45 + matrix(0.62) -> TIDAK ada flash penuh ✓
  - opacity tiap arc 0.45..1.00, scale 0.620..1.000
  - first-full: 293ms / 530ms / 780ms -> jarak ~250ms, sesuai delay 0.26s ✓ (inner -> mid -> outer)
  - dot: opacity 0.60..1.00, scale 1.000..1.900
- Jumlah arc beranimasi: 12 (header + 3 varian modal) - sebelumnya 8 (arc ketiga header mati).
- Reduced motion (AP): plate/wrap/glyph `animationName: none`, arcs `none` + opacity 1, dot `none` +
  opacity 1, plate opacity 1 ✓.
- Build `npx nuxt build` rc=0, 0 ERROR.

### Network Rack: boot icon title (2026-11-22)

HIRO: "ok implementn juga ke icon title network rack"

Plate judul Network Rack (`/networks/network-rack`) sekarang pakai class `title-boot` + wrapper
`.pl-title-glyph` yang sama, jadi ikut boot: plate spring, ring ping, scanline, glyph ignite.

SVG-nya (viewBox 512, `fill="currentColor"`) berisi tiga lapis animasi sendiri yang semuanya tetap jalan:
- `.nr-rack-line-1/2/3` -> animasi 2.7s (bay panel menyala berurutan)
- `.ap-rack-led` -> `ap-led-blink` (LED dirender dari rackLeds(7), seed tetap)
- `.pc-add-tilt` -> sway 3.6s dari RecordAddIcon

Wrapper `.pl-title-glyph` yang membungkus SVG, jadi ignite (opacity + brightness) tidak menimpa sway di
elemen SVG - kalau dipasang langsung di SVG, deklarasi `animation` ignite akan menang dan sway mati
(sudah pernah kejadian di PC Ledger).

## VERIFIKASI

- Boot: plate `title-boot-in`, ::before `title-boot-ping`, ::after `title-boot-scan`, wrap
  `title-boot-ignite`, glyph `pc-add-sway-62bb9124`, plate 48x48.
- Animasi bawaan glyph masih hidup: rackLines = `nr-rack-line-1-ce057709` / `-2` / `-3`,
  LED = `ap-led-blink-ce057709` (bay = none, memang statis).
- centreDelta glyph terhadap plate = [0, -1] -> 1px hanya pembulatan (posisi plate pecah), bukan
  pergeseran; ukuran plate tetap 48x48.
- Reduced motion: plate/wrap/glyph `animationName: none`, plate opacity 1, pseudo 0/0, ketiga
  nr-rack-line `none`, LED `none` ✓.
- Build `npx nuxt build` rc=0, 0 ERROR. File berubah: network-rack.vue (satu file, CSS sudah global).

Catatan: ini caller ketujuh `title-boot` (PC Ledger, Standby PC, Dispose, Factory PC, UPS, Access
Point, Network Rack).

### CCTV Access, Handover, Issued Form, NOA: boot icon title (2026-11-22)

HIRO: "ok implementn juga ke icon title cctv access,hanover, issued form,noa"

Keempat halaman pakai class `title-boot` di plate + wrapper `.pl-title-glyph` di dalam slot
RecordAddIcon. CSS-nya sudah global (main.css), jadi tidak ada CSS baru - cuma 1 class + 1 wrapper per
halaman.

## Catatan: animasi lokal yang TIDAK saya hapus

`.cctv-title-icon-in` dan `.handover-title-icon-in` (320ms, translateY -6px) itu dipakai di
`.cctv-modal-icon` / `.handover-modal-icon` - yaitu icon di header DIALOG, bukan plate halaman. Jadi
tidak konflik dengan `title-boot` dan tidak saya sentuh (beda permukaan, beda animasi).

## VERIFIKASI (empat route)

    /logbook/cctvacc   : plate title-boot-in | wrap title-boot-ignite | glyph pc-add-sway | box 48x48
                         loop glyph: cctv-lens-echo, cctv-line-travel, cctv-screen-scan, cctv-beam-load
    /logbook/handover  : plate title-boot-in | wrap title-boot-ignite | glyph pc-add-sway | box 48x48
                         loop glyph: handover-line-travel, handover-clip-lift, handover-board-scan,
                                     handover-row-load
    /form/issuedform   : plate title-boot-in | wrap title-boot-ignite | glyph pc-add-sway | box 48x48
                         (glyph statis - memang tidak punya animasi internal)
    /form/noa          : plate title-boot-in | wrap title-boot-ignite | glyph pc-add-sway | box 48x48
                         (glyph statis)

- centreDelta glyph terhadap plate: [0, 0] untuk cctvacc; [0, -1] untuk tiga lainnya (pembulatan posisi
  plate pecah, bukan pergeseran - ukuran plate tetap 48x48).
- Reduced motion (noa + handover): plate/wrap/glyph `animationName: none`, plate opacity 1, pseudo 0/0 ✓.
- Build `npx nuxt build` rc=0, 0 ERROR.

Caller `title-boot` sekarang 11: PC Ledger, Standby PC, Dispose, Factory PC, UPS, Access Point, Network
Rack, CCTV Access, Handover, Issued Form, NOA.

### UPS: field Asset Type (Fixed / Non Fixed) + redesign form (2026-11-22)

HIRO memilih: "Tambahkan section Fixed Asset / Non Fixed Asset ke form UPS (butuh kolom baru di DB +
migration) lalu redesign formnya"

## 1. Database + API

- `api/Domain/UpsUnit.cs`: properti baru `AssetType` (string, `[MaxLength(40)]`, default "Fixed Asset").
- Migration `20261124124822_AddUpsAssetType`: `AssetType` nvarchar(40) NOT NULL **defaultValue "Fixed
  Asset"** -> 20 baris lama langsung terisi "Fixed Asset" (tanpa backfill manual).
- `UpsController`: `UpsInput` + `AssetType`; List/Get/ToDto ikut mengirim `assetType`; `Validate()`
  menolak nilai selain dua itu ("Asset type must be either "Fixed Asset" or "Non Fixed Asset".");
  `NormalizeAssetType()` -> kosong = "Fixed Asset", nilai valid dinormalkan (case/ spasi).
- Migration sudah di-apply ke DB dev (`dotnet ef database update`, env Development).

Catatan proses: `ef migrations remove` sempat gagal ("AddSwitchSerialNumber has already been
applied") dan model sempat punya pending changes karena EF TIDAK membaca C# property initializer
sebagai default kolom - jadi `.HasDefaultValue(...)` di snapshot saya hapus (default tetap ada di
migration). `migrations has-pending-model-changes` sekarang bersih.

## 2. Form (redesign)

Sebelum: Brand | Model (2 kolom), lalu S/N full width, lalu Location full width -> 4 baris input.

Sesudah:
- **Asset classification** di paling atas, dua kartu radio (idiom yang sama dengan "Access point type"
  di form AP): ikon + label + hint ("Capitalised and tracked in the asset register" / "Expensed or
  consumed, not capitalised"). Input radio asli (sr-only) di dalam label -> navigasi panah + focus ring
  gratis. Default terpilih Fixed Asset.
- **Unit details** jadi 2x2: Brand | Model, S/N | Location (S/N & Location nilainya pendek, jadi
  dialog tidak perlu 4 baris).
- Error line tetap reserved (`min-h-5`) -> dialog tidak berubah ukuran saat error muncul.
- Details dialog (read-only) dapat baris "Asset type" dengan badge (primary untuk Fixed, amber untuk
  Non Fixed).
- Search ikut mencocokkan asset type.
- Ikon `lucide:landmark`, `lucide:receipt`, `lucide:tag` didaftarkan di nuxt.config clientBundle
  (dipakai lewat `:name` dinamis -> scanner template tidak menemukannya).

## VERIFIKASI

API:
- List: 20 row, semua `assetType: "Fixed Asset"` (backfill migration ✓), key `assetType` ada.
- POST "Non Fixed Asset" -> tersimpan ✓; POST tanpa assetType -> "Fixed Asset" ✓;
  POST "Leased" -> ditolak dengan pesan ✓.
- PUT (edit) -> assetType ikut berubah ✓.

Browser (1440x900):
- Dialog 672x486, top 207 (muat), 2 radio: Fixed Asset / Non Fixed Asset, terpilih Fixed Asset.
- 5 ikon ter-render (mask data URL) - landmark, receipt, tag, battery-charging, dll.
- Klik "Non Fixed Asset" -> highlight pindah (Fixed idle, Non Fixed ACTIVE) ✓.
- Submit kosong -> "Brand is required." dan tinggi dialog TETAP 486 (reserved space bekerja) ✓.
- Isi + Add UPS -> dialog tertutup, row masuk (21 -> ...), API balik `assetType: "Non Fixed Asset"` ✓.
- Details dialog: "Asset type = Non Fixed Asset" ✓.
- Edit -> radio terbaca "Non Fixed Asset" ✓, ganti ke Fixed Asset + Save -> API "Fixed Asset" ✓.
- Row QA (id 26) sudah dihapus: 20 row, tidak ada sisa QA ✓.
- Build web rc=0 0 ERROR, build API 0 error.

Catatan: production pakai `db.Database.MigrateAsync()` saat start, jadi migration ikut jalan sendiri
saat deploy - tidak perlu langkah manual di server.

### UPS: kolom Asset type di tabel register (2026-11-22)

HIRO: "di tabelnya tambah kolom nya juga"

- Header baru "Asset type" (`w-32`) antara Location dan Actions, colspan baris loading/kosong 6 -> 7.
- Isi sel: badge yang sama dengan details dialog - primary untuk Fixed Asset, amber untuk Non Fixed
  Asset - `text-[11px]`, tinggi 20px, tidak wrap.
- Komentar di kode menyebut kenapa badge-nya sama dengan dialog (biar warna tidak drift) dan kenapa
  kolomnya dikasih lebar tetap ("Non Fixed Asset" adalah nilai terlebar; kalau wrap, semua baris jadi
  lebih tinggi cuma untuk satu nilai).

## VERIFIKASI

- Header: NO | BRAND | MODEL | SN | LOCATION | ASSET TYPE | ACTIONS (7 kolom); 21 baris semuanya
  punya 7 `<td>`.
- Lebar: 1440x900 -> tabel 1166px, wrapper scrollWidth == clientWidth (tidak ada scroll), halaman
  1440 == 1440. 1280x720 -> 991 == 991, tidak ada scroll.
- 1024x768 -> wrapper scroll 880 vs 735 (overflowX auto). Ini BUKAN dari kolom baru: tabelnya
  `min-w-[880px]`, dan A/B hide kolom Asset type tetap 880px -> register memang sudah scroll di 1024
  sebelum perubahan ini.
- Badge: baris QA (Non Fixed Asset) = amber `oklch(0.769 0.188 70.08)` tinggi 20px; baris lain (Fixed
  Asset) = primary `rgb(0, 220, 130)` tinggi 20px; tinggi baris 43px seragam (tidak ada yang wrap).
- Baris QA (id 27) dihapus lagi: 20 row, tidak ada sisa data QA.

Build web rc=0, 0 ERROR.

### UPS <-> Network Rack: SN rack otomatis mengisi Location UPS (2026-11-22)

HIRO: "sya mau page ups list serialnumber nya nge link dengan rack network yang ada. jadi jika ada
rack UPS SN nya ada di dalam ups record, otomatis update location ups list sesuai nama rack nya"

## Cara kerja

Rack adalah sumber kebenaran. Panel 3D rack sudah menyimpan UPS yang terpasang di dalamnya
(`hudSettings` JSON: `upsModel` + `upsSerial`). Jadi begitu sebuah rack menyimpan settings-nya dengan
serial yang ada di register UPS, baris UPS dengan serial itu otomatis pindah location-nya ke nama rack.

- `api/Services/UpsRackSync.cs` (baru): `SerialOf(hudSettings)` (parse `upsSerial`, tahan JSON rusak
  seperti `UpsUnits()`), `LocationFor(floorName, rackName)` -> `"{floor} - Rack {name}"`, dan
  `SyncAsync(db, serial, location, ct)` yang mencari baris `UpsUnits` dengan SN sama (case-insensitive,
  karena SN diketik tangan di dua panel berbeda) lalu menimpa Location-nya.
- `NetworkRacksController.SaveHudSettings`: sekarang `Include(x => x.FloorMap)`, membaca serial LAMA
  sebelum ditimpa, simpan, lalu sync HANYA kalau serial-nya berubah.

Kenapa hanya kalau serial berubah: panel 3D menyimpan seluruh blob settings-nya tiap kali ada perubahan
(debounce 400ms). Kalau sync jalan di setiap save, location yang sudah dikoreksi manual di register
akan terus ditimpa tiap kali user menggeser view. Dengan syarat "serial berubah", koreksi manual
selamat - sudah diuji.

## Keputusan: satu arah

Rack -> register saja. Tidak ada yang menulis balik ke rack, jadi mengedit register tidak bisa
memindahkan unit keluar dari rack tempat ia digambar. Serial yang dirujuk rack tapi belum ada di
register bukan error - unit bisa dipasang sebelum dicatat.

Sync TIDAK dipasang di jalur create/update UPS. Jadi kalau user mengetik location manual di form UPS,
nilai itu dipakai; yang menimpa hanya perubahan serial di panel rack.

## VERIFIKASI (live, API :5099)

1. Rack 11 (D-B1, BUILDING 1) di-mount QA-LINK-1 -> location QA-LINK-1 jadi
   `BUILDING 1 - Rack D-B1` ✓
2. Location QA-LINK-1 dikoreksi manual jadi "Manual QA Room", lalu hud rack yang SAMA disimpan lagi ->
   location tetap "Manual QA Room" ✓ (tidak ditimpa)
3. Serial rack diganti QA-LINK-2 -> QA-LINK-2 yang pindah, QA-LINK-1 tetap ✓
4. Serial ditulis huruf kecil `qa-link-1` -> tetap match (case-insensitive) ✓
5. Rack 11 dikembalikan ke hud aslinya, 2 record QA dihapus -> 20 row, tidak ada sisa QA ✓

## DUA HAL YANG PERLU DIKETAHUI

1. Saat test, saya sempat menimpa `hudSettings` rack 11 dengan `""` dan mengembalikannya lagi ke nilai
   asli. Sudah dipulihkan PERSIS: `{"upsModel":"3000","upsSerial":"AS2420144435","doorOpen":true,
   "sidesVisible":false,"traffic":true,"autoRotate":false,"intensity":75}` ✓
2. Efek samping yang BENAR sesuai fitur: UPS id 5 (SN `AS2420144435`, sebelumnya location
   "CAP Prod B2 - Rack C") sekarang jadi **"BUILDING 1 - Rack D-B1"**, karena rack D-B1 mendeklarasikan
   SN itu. Kalau bukan itu yang dimaksud, tinggal bilang - saya kembalikan.

## BELUM

- Kolom/sn di tabel belum jadi link yang bisa diklik ke halaman rack: page network-rack belum punya
  deep-link (tidak ada `route.query`), jadi link-nya belum bisa mendarat tepat di rack-nya.
- Format location masih `{floor} - Rack {nama}`. Kalau mau nama rack saja ("C"), bilang.

### UPS <-> Rack: pelepasan (none / hapus SN) tidak meninggalkan nama rack (2026-11-22)

HIRO: "saya pilih none ups atau hapus sn, tapi record lama masih tetap namanya tolong atur bagaimana
bagusnya"

Ini benar: rilis belum ada. Rack hanya bisa MENEMPEL (claim), tidak bisa MELEPAS. Jadi begitu panel
dipilih none atau SN dihapus, baris register tetap memakai nama rack - register-nya bohong.

## Aturan yang saya pilih (dan alasannya)

Rack mengingat location yang dia tukar, lalu mengembalikannya saat melepas.

1. Kolom baru `NetworkRack.UpsPrevLocation` (nvarchar(max), nullable) + migration
   `20261124142718_AddRackUpsPrevLocation`.
   Kenapa bukan disimpan di `HudSettings`: panel 3D menulis ULANG seluruh blob itu dari state-nya
   sendiri tiap save, jadi apa pun yang kita titipkan di sana akan terhapus pada save berikutnya.
2. `UpsRackSync.SerialOf()` sekarang mengembalikan null kalau `upsModel == "none"` ATAU `upsSerial`
   kosong. Dua-duanya adalah cara melepas, jadi dua-duanya harus membaca "tidak ada serial" -
   kalau tidak, ganti 3000 -> none dengan serial lama masih di kotak akan terlihat seperti tidak ada
   perubahan dan register tetap menahan nama rack.
3. `MoveAsync()`: melepas serial lama + mengklaim serial baru.
   - Yang dilepas: hanya baris yang location-nya MASIH alamat rack ini (artinya belum dikoreksi
     manual) -> dikembalikan ke `UpsPrevLocation`, atau `Unassigned` kalau tidak ada yang tersimpan.
   - Yang diklaim: location baris itu disimpan dulu ke `UpsPrevLocation`, lalu ditimpa alamat rack.
4. Kenapa "Unassigned" dan bukan dikosongkan: sel kosong di tabel terbaca seperti bug render, dan
   field Location wajib diisi. Jadi keadaan tidak-dicatat-kan dapat kata sendiri. Kalau mau kosong,
   bilang - satu baris.

## VERIFIKASI (live, siklus penuh di rack 11 / BUILDING 1 / UPS id 5)

    a. UPS5 dikembalikan ke nilai ketiknya  -> "CAP Prod B2 - Rack C"
    b. serial rack -> QA-NONE (rilis)       -> UPS5 TIDAK disentuh (location-nya bukan alamat rack)
       serial rack -> AS2420144435 (klaim)  -> "BUILDING 1 - Rack D-B1"
    c. pilih NONE (model none, SN tetap)    -> "CAP Prod B2 - Rack C"   <-- kasus HIRO #1
    d. klaim lagi (3000)                    -> "BUILDING 1 - Rack D-B1"
    e. hapus SN (model 3000, SN "")         -> "CAP Prod B2 - Rack C"   <-- kasus HIRO #2
    f. restore                              -> "BUILDING 1 - Rack D-B1"
    g. baris yang tidak punya pendahuluan (location-nya sudah alamat rack) -> dilepas jadi
       "Unassigned"

Data akhir: rack 11 dikembalikan PERSIS ke setting HIRO sebelum test
(`{"upsModel":"none","upsSerial":"AS242014443","doorOpen":true,...}`), UPS5 = "CAP Prod B2 - Rack C",
20 row, tidak ada sisa QA.

## DUA TEMUAN SISI LAIN

1. Serial di panel rack 11 terbaca `AS242014443` - 11 karakter, kurang angka 5 terakhir
   (yang benar `AS2420144435`). Karena model-nya sekarang "none", nilai itu tidak dipakai, tapi
   kalau nanti dikembalikan ke 3000 dia tidak akan mengklaim apa pun. Mau saya betulkan?
2. Panel menyimpan serial setiap 400ms setelah ada perubahan, jadi menghapus kolom lalu mengetik
   ulang akan menyimpan serial separuh dulu (mis. "A"). Dengan aturan sekarang itu aman (tidak akan
   match siapa pun), cuma bikin location berkedip dua kali saat ganti unit.

### Modal Add/Edit UPS: smart-fill (SuggestInput) di Brand + Model (2026-11-22)

HIRO: "OK SEKARANG PADA MODAL ADD UPS BUAT SMARTFILL PADA TEXTBOX BRAND,MODEL"

Brand dan Model sekarang pakai `SuggestInput` - komponen yang sama dengan form Access Point
("Brand/Model already in the register") - jadi pilih ejaan yang sudah ada, bukan ketik ulang.

- `brandSuggestions`: brand unik dari 20 unit, terbanyak dulu, meta "used 17 times".
- `modelSuggestions`: model unik, terbanyak dulu. Begitu brand diisi, daftar model MENYEMPIT ke brand
  itu saja (model brand lain cuma jadi noise); meta-nya ganti jadi jumlah pemakaian. Kalau brand masih
  kosong, meta-nya "APC · 4×" (brand + jumlah).
- `modelHeader` / `modelPlaceholder` ikut brand: header jadi "APC models already in the register",
  placeholder jadi model pertama milik brand itu.
- Select/Enter/click semua jalan (SuggestInput sudah handle) + chip "Selected from existing records"
  di bawah box (bahasa yang sama dengan filter badge, dan ruangnya sudah di-reserve).

## Dua hal yang disesuaikan supaya rapi

1. Tinggi input: SuggestInput memakai `h-9` (36px) sedangkan UInput default 32px. Di grid 2x2 itu bikin
   baris Brand/Model 4px lebih tinggi dari baris S/N + Location. S/N + Location saya samakan ke `h-9`
   (cuma di dialog ini), jadi keempatnya rata 36px.
2. Dialog jadi 486 -> 518px (tinggi tetap, tidak melebar): +24px dari baris chip yang di-reserve
   (memang harus, biar tidak loncat saat chip muncul) + 8px dari input yang lebih tinggi.

## VERIFIKASI (browser, 1440x900 dan 1280x720)

- Dialog 672x518, scrollH == clientH (tidak ada scroll internal); di 1280x720 top=101, sisa 619 < 720 ✓.
- Brand: ketik "a" -> dropdown "BRAND ALREADY IN THE REGISTER" + "APC used 17 times" -> klik -> nilai
  "APC" + chip "Selected from existing records" muncul.
- Model: header "APC MODELS ALREADY IN THE REGISTER", isinya 4 model APC saja (Smart-UPS
  SMT3000RMI2UC used 5x, Smart-UPS SRT 5000VA used 2x, SRT used once, Back UPS Pro 1500 used 9x) -
  model PowerPlus tidak muncul ✓ (filter brand bekerja).
- Tinggi keempat input 36px seragam ✓.
- Simpan masih jalan: isi 4 field -> Add UPS -> dialog tertutup, row masuk ✓ (row QA sudah dihapus).
- Build `npx nuxt build` rc=0, 0 ERROR.

Catatan: waktu pembersihan, ada 1 row milik lu sendiri di register (id 31: APC / SRT / SN "1" /
"BUILDING 1 - Rack S") - itu hasil tes lu, tidak saya hapus.

### 3D Rack: kotak Brand/Model stuck merah setelah add lalu delete switch (2026-11-22)

HIRO: "pada 3d view rack, ketika saya add switch baru dan langsung delete kembali, kotak brand/model
stuck bewarna merah, tolong perbaiki UI nya"

## Penyebab

`modelInvalid` (ref yang menggerakkan `ring-2 ring-error` di SuggestInput) hanya pernah di-set di tiga
tempat: `true` saat switch baru dibuat (memang perlu - register wajib Brand/Model), `false` saat user
mengetik model, dan `true` saat save gagal karena model kosong. TIDAK ADA yang mereset saat switch
yang bersangkutan hilang.

Jadi: add switch (id < 0, model kosong) -> `modelInvalid = true` -> delete switch itu -> selection
pindah ke switch lain yang modelnya sudah ada -> kartu menampilkan switch baru itu, tapi cincin merah
dari switch yang sudah dihapus masih nempel. Persis "stuck".

## Perbaikan

Satu baris di blok "Sync Selected Switch Editor" (`syncHudUI()` dalam `rebuildRackEquipment()`):

    modelInvalid.value = !String(selected.model ?? '').trim()

Cincinnya sekarang TURunan dari switch yang sedang di kartu, bukan sisa switch sebelumnya. Ini menutup
add, delete, dan sekadar pindah pilihan dalam satu tempat - tidak perlu reset manual di tiap handler.
Add tetap merah (memang belum ada model ✓) karena baris `modelInvalid = true` setelah add masih ada
dan dieksekusi SETELAH rebuild.

## VERIFIKASI (browser, modal 3D rack D-B1)

- Sebelum add: "SWITCH ASSET (U41)" = "Catalyst 9200L", ring 1px (normal).
- Klik "Add Cisco 1U Switch": kartu pindah ke U25, value kosong, ring jadi **2px inset** (error) ✓ -
  memang harus merah karena model belum diisi.
- Klik "Remove" (delete switch yang baru itu): kartu balik ke U41 "Catalyst 9200L", ring **1px normal**
  ✓ - tidak stuck merah lagi. Jumlah row kembali 8 (switch baru hilang ✓).
- Build `npx nuxt build` rc=0, 0 ERROR.

### Log Audit: tombol View di kolom Detail (2026-11-22)

HIRO: "ok sekarang ke log audit, saya mau kolom detail ada tombol view yang berguna untuk melihat lebih
detail tentang perubahan yang dilakukan user. design ui/ux yang kreatif"

## Yang dikerjakan

1. API: `AuditDto` dapat `DetailsJson` (isi `AuditEntry.DetailsJson` apa adanya) - sebelumnya kolom itu
   ada di DB tapi tidak pernah dikirim ke UI, jadi tidak ada yang bisa ditampilkan.
2. `audit.vue`: kolom Detail sekarang = summary (1 baris, truncated) + tombol **View** (eye + label,
   ring 1px, hover baru menyala).
3. Modal "event detail":
   - Header: ikon + warna mengikuti action (user-cog info, file-minus-2 error, dst) + label action +
     target · #id + pill "Rejected" kalau `success=false` + tombol X.
   - Strip meta: User (avatar inisial + nama), When (timestamp lengkap + detik, tabel cuma relative),
     Source (IP), Event (#id).
   - **What changed**: `DetailsJson` di-flatten jadi spec sheet - key di kiri (huruf kecil, uppercase),
     value di kanan; array jadi chip, boolean jadi pill Yes/No, object bersarang jadi baris grup +
     anaknya menjorok 12px, null jadi "—". Kalau tidak ada details: "No extra detail was recorded for
     this event."
   - Catatan kecil: "The trail records which fields and flags were touched, never their values."
   - Footer: Copy JSON (ghost) + Close.
4. `humanizeKey()`: camelCase API -> label yang dibaca orang ("sourceEntityId" -> "Source entity id").
5. Copy JSON: clipboard API, fallback textarea untuk http (server kantor bukan secure context).
   Toast HANYA bilang berhasil kalau memang berhasil - kalau gagal: "Could not copy - select the
   details by hand" (error). Awalnya toast selalu bilang sukses; itu saya perbaiki.

## VERIFIKASI (browser, 1600x1000)

- 25 baris, semua punya tombol View (55px), ikon eye ter-render (mask data URL), kolom Detail 404px,
  tidak ada overflow tabel (1292 == 1292).
- Modal 512x365. `record_create`/`record_update` -> baris FIELDS dengan 17 chip ✓.
- `user_update` -> "CHANGED = GROUP" + anak Email/Full Name/Is Active/Password/Roles pada
  paddingLeft 12px ✓ (object bersarang ✓).
- `login_failed` -> "REASON = no_such_user" + pill REJECTED di header ✓ (success=false ✓).
- `record_delete` -> baris kosong -> empty state ✓.
- Copy JSON di harness headless: clipboard diblokir -> toast error "Could not copy..." ✓ (benar,
  tidak mengaku sukses). Di browser asli (localhost = secure context) jalur clipboard yang dipakai;
  di server kantor (http) jalur textarea fallback.

## Catatan

- API dev saya restart dari build baru (PID 1900 -> apibuild6). Instance lama jalan dari bin/Debug
  (itu sebabnya `dotnet build` biasa gagal MSB3027 - file lock).
- Build web rc=0 0 ERROR, build API 0 error.

### Log Audit: "What changed" dibuat lebih informatif (2026-11-22)

HIRO: "what changed nya bisa buat lebih informatif?"

Masalahnya: `DetailsJson` isinya nama field mentah ("staff_name gid os_arch") dan boolean
Yes/No yang tidak menjelaskan apa-apa. Empat perbaikan di `audit.vue` (tanpa ubah API):

1. **Nama field dibaca manusia**: nilai array (daftar field) lewat `humanizeKey()` yang sama dengan
   key-nya - "staff_name" -> "Staff name", "os_arch" -> "OS arch", "gid" -> "GID" (daftar akronim:
   gid, os, sn, ip, id, url, ap, ups, cctv, noa, pc, uuid, api, json, mac, vlan).
2. **Jumlah di sebelah key**: baris dengan banyak nilai dapat badge angka ("Fields 17").
3. **Boolean yang punya arti**: di bawah grup "Changed", nilainya jadi **Changed / Unchanged**
   (bukan Yes/No) + titik berwarna (green = changed, abu = unchanged).
4. **Baris grup menyebut isinya**: "Changed -> 5 keys", bukan cuma "—".

## VERIFIKASI (browser)

- record_update: `FIELDS 17 -> Nomor, Staff name, Email, GID, Japan hostname, Computer model,
  Computer SN, Tanggal, Chassis, Manufacturer, OS name, OS arch, Lokasi, ...` ✓
- user_update: `CHANGED -> 5 KEYS`, lalu `EMAIL -> Changed`, `FULL NAME -> Changed`,
  `IS ACTIVE -> Changed`, `PASSWORD -> Unchanged`, `ROLES -> Changed` ✓
- Dialog 512px, tinggi ikut isi (user_update 582px, masih muat) ✓
- Build web rc=0 0 ERROR.

## Batas yang perlu diketahui

Audit sengaja TIDAK menyimpan nilai field (cuma nama field + flag) - itu keputusan desain lama supaya
trail tidak jadi salinan data sensitif. Jadi "lebih informatif" berhenti di STRUKTUR: field mana,
flag apa, id mana. Kalau lu mau nilai lama/baru ikut tampil, itu berarti mulai menyimpan nilai di
tabel audit - bilang saja, saya jelaskan konsekuensinya dulu sebelum dikerjakan.

### Log Audit: detail record yang dihapus di section "What changed" (2026-11-30)

HIRO: "saya mau detail ini ditampilkan ketika tombol view detail log audit record deleted di klik.
letakkan di section what changed. design ui/ux yang bagus"

Konteks: audit sengaja cuma nyimpen NAMA field (DetailsJson null untuk record_delete), tapi
sistem ini soft delete - `DynamicRecordService.DeleteAsync` cuma set `IsDeleted = true`, baris
RecordValue tidak disentuh. Jadi datanya masih ada, cuma tidak ada pintunya.

## API

- `GET /api/audit/{id}/deleted-record` -> `DeletedRecordDto?` (null kalau: bukan record_delete,
  TargetId kosong, entity tidak ketemu, atau baris record sudah benar-benar hilang).
- `DynamicRecordService.GetDeletedAsync(entityId, recordId)` - satu-satunya read path yang TIDAK
  memfilter `!IsDeleted`, dan hanya bisa dipanggil dengan id yang sudah diketahui (dari trail),
  bukan lewat pencarian.
- Entity di-resolve dari `Target` (nama, mis. "PC Ledger") atau slug.
- `DeletedFieldDto { name, label, type, value }` - value sudah diformat server (date ISO supaya
  client yang lokalisasi, boolean true/false, number invariant).

## Web

- `apiGetDeletedRecord()` di `composables/useApi.ts` (pakai `request()` yang menempelkan token).
  Percobaan pertama pakai `$fetch` mentah -> 401 -> kartu kosong senyap; ketangkap di browser.
- Dialog: kalau `action === 'record_delete'`, section What changed menampilkan kartu:
  header (ikon trash merah, "PC Ledger · #278", "Deleted 30 Nov 2026 11:29:52 · admin", badge
  DELETED) + daftar field 2 kolom (label uppercase abu / value mono) dalam area scroll
  `max-h-56`, value kosong jadi "—", hover row, catatan kaki "Read from the record itself...".
  Ada skeleton loading, dan fallback "This record is no longer in the database" kalau barisnya
  sudah tidak ada.
- Copy JSON: di baris delete yang dikopi adalah record-nya (bukan DetailsJson kosong).
  `:disabled` tadinya masih `!detailTarget.detailsJson` -> tombol mati; diperbaiki jadi
  `!detailTarget.detailsJson && !deleted`.

## VERIFIKASI (browser, 1600x1000)

- Audit #14265 (PC Ledger #278): 17 field, `COMPUTER MODEL = OptiPlex 7060`,
  `COMPUTER S/N = BPQBBS22`, `DATE = 23 Jun 2020`, `LOCATION = Rack PC Ghatering - Server Room`,
  dst. Dialog 512x365, area field 600px di dalam 224px (scroll) ✓
- Audit #14266 (PC Ledger #1855, baris sudah tidak ada): fallback "no longer in the database" ✓
- Baris non-delete (Record updated) tidak berubah: tetap chip FIELDS 17 ✓
- Copy JSON menghasilkan JSON record (record/id/deletedAt/deletedBy/fields) ✓
- Build web rc=0 0 ERROR, build API 0 error.

Catatan: API dev di-restart dari build baru (apibuild7) dengan izin HIRO.

### Log Audit: kartu delete dibatasi 5 field + animasi modal (2026-11-30)

HIRO: "saya mau yang tampil hanya staff name, comp model, serial number, location, remark1.
animasikan yang keren modal detailsnya"

## 1. Kartu delete: 5 field saja

`KEY_FIELDS = ['staff_name','computer_model','computer_sn','lokasi','remark2']` (remark2 = label
"Remark1" di data). `deletedFields` = hasil filter; kalau entity-nya tidak punya satu pun dari
5 field itu (Factory PC, UPS, rack), jatuh ke daftar penuh supaya kartunya tidak kosong.

Verifikasi: PC Ledger #278 -> 5 baris (Staff Name, Computer Model, Computer S/N, Location,
Remark1) ✓. Factory PC #2264 -> 10 baris (fallback) ✓.

## 2. Animasi modal

Satu set keyframe di scoped CSS audit.vue (semua `animation: ... both`, hormat
`prefers-reduced-motion`):
- `.audit-modal-panel` -> `audit-modal-in` 240ms cubic-bezier(0.34,1.42,0.64,1): opacity 0->1 +
  translateY(10px) scale(0.97) -> none.
- `.audit-modal-sweep` -> hairline 1px di bawah header, `scaleX(0)->1` 320ms delay 60ms,
  transform-origin left.
- `.audit-modal-tile` -> ikon action `rotate(-10deg) scale(0.82)` -> none, 340ms delay 40ms.
- `.audit-modal-row` -> tiap baris field `translateX(-7px)` + fade, 220ms,
  delay `120ms + i*18ms` (stagger).

PENTING: Tailwind v4 memancarkan `-translate-x-1/2` sebagai properti `translate` berdiri sendiri,
bukan `transform`. Karena itu keyframe `transform` di atas KOMPOSISI dengan `translate` - modal
tetap di tengah. Kalau centring-nya pakai `transform`, animasi ini akan melempar modal ke pojok.

Verifikasi (browser 1600x1000, Page.bringToFront dulu):
- panel: animationName `audit-modal-in`, `translate: -50% -50%`, centre (800,500) di awal dan akhir
  (early cy 505 karena masih mid-animation, settle 500) - tidak ada lompatan.
- stagger: opacity baris saat 260ms = 0.156 / 0.048 / 0.005 / 0 / 0 (masih fade-in bertahap) ✓
- reduced motion (Emulation.setEmulatedMedia reduce): panel/row/sweep/tile semua `animationName:
  none`, opacity 1 ✓
- dialog 512x560, 5 baris, tidak ada overflow.

Build web rc=0 0 ERROR.

### Log Audit: ikon modal ikut dianimasikan (2026-11-30)

HIRO: "icon nya juga animasikan"

Sebelumnya tile header animasi masuk tapi glyph di dalamnya diam (Nuxt Icon render mode CSS mask,
jadi yang dianimasikan adalah span ber-mask itu, bukan svg).

- `.audit-modal-glyph` (ikon action di tile) -> `audit-glyph-in` 420ms
  cubic-bezier(0.34,1.42,0.64,1) delay 120ms: opacity 0->1 + rotate(-18deg) scale(0.6) -> none.
  Jadi tile mendarat dulu, ikonnya "menyala" di dalamnya.
- `.audit-modal-tile` sekarang punya DUA animasi: `audit-tile-in` 340ms + `audit-tile-pulse`
  760ms delay 300ms - ring box-shadow dari `color-mix(--ui-primary 45%)` menyebar 9px lalu
  transparan (sekali saja, bukan loop).
- `.audit-card-icon` (ikon trash di kartu deleted record) -> `audit-card-icon-in` 360ms
  delay 180ms: translateY(-5px) scale(0.7) -> none.
- Semua masuk daftar `prefers-reduced-motion: reduce` -> animation: none.

Verifikasi (browser 1600x1000):
- mid-animation (200ms): glyph transform matrix(0.69, -0.16, ...) opacity 0.27; tile
  matrix(0.978, -0.02, ...) + box-shadow oklab primary / 0.4 (pulse jalan) ✓
- akhir: glyph & card transform identity, opacity 1 ✓
- animationName: `audit-glyph-in`, `audit-tile-in, audit-tile-pulse`, `audit-card-icon-in` ✓
- reduced motion: panel/glyph/tile/card semua `none`, opacity 1 ✓
- Build web rc=0 0 ERROR.

### Log Audit: kartu record yang sama untuk created & updated (2026-11-30)

HIRO: "implement details yang sama ke log created dan updated"

## API

- Endpoint digeneralisasi: `GET /api/audit/{id}/deleted-record` -> `GET /api/audit/{id}/record`,
  melayani `record_create`, `record_update`, `record_delete`. Return null (bukan 404) kalau bukan
  salah satu dari tiga action itu, TargetId kosong, entity tidak ketemu, atau barisnya sudah dipurge.
- DTO rename: `DeletedRecordDto`/`DeletedFieldDto` -> `AuditRecordDto`/`AuditFieldDto`, plus
  `createdAt/createdBy` dan `updatedAt/updatedBy` (sebelumnya cuma deletedAt/deletedBy).
- Service: `GetDeletedAsync` -> `GetRecordAsync` (logika sama, satu-satunya read path tanpa filter
  `!IsDeleted`).

## Web

- `apiGetDeletedRecord` -> `apiGetAuditRecord`.
- Kartu yang sama dipakai tiga action; `cardMeta` menurunkan ikon + warna tile + badge + kata kerja
  dari action: create = primary + file-plus-2 + "Created", update = info + file-pen-line +
  "Updated", delete = error + trash-2 + "Deleted". Jadi tidak ada tiga salinan markup.
- `cardStamp` memakai **timestamp audit entry** (createdAt + username), BUKAN `UpdatedAt` record:
  kalau record diedit 3x lagi (atau dihapus belakangan), UpdatedAt akan menampilkan momen yang
  salah seolah-olah itu perubahan ini. Bug ini sempat ada di versi pertama dan ketangkap saat
  verifikasi (#278 tampil "Updated 30 Nov 11:29:52" = waktu delete, padahal entry-nya 28 Nov 16:00).
- `isRecordAction` menggantikan cek `=== 'record_delete'`; action lain (login, user_create) tetap
  pakai daftar DetailsJson lama.
- Copy JSON ikut perubahan (payload = record + action).

## VERIFIKASI (browser 1600x1000)

- Record updated -> "PC Ledger · #278 | Updated 28 Nov 2026, 16:00:08 · admin | UPDATED" + 5 field ✓
- Record created -> "PC Ledger · #2292 | Created 28 Nov 2026, 16:01:54 · admin | CREATED" +
  Staff Name PUTRI AMIR, Computer Model Surface GO 3, S/N 345435, Location Office, Remark1 — ✓
- Record deleted -> "PC Ledger · #1855 | Deleted 30 Nov 2026, 11:40:16 · admin | DELETED" + 5 field ✓
  (catatan: dugaanku sebelumnya #1855 "sudah hilang" itu salah - itu efek bug 401 $fetch, bukan
  baris hilang; fallbacknya sendiri belum pernah benar-benar terpicu)
- Glyph ikon ter-render (mask data URL) untuk ketiga badge ✓
- Build web rc=0 0 ERROR, build API 0 error.

Skill `hidden-data-recovery` (reference schema-and-readonly-sql.md) sudah diperbarui: endpoint baru,
Aturan timestamp audit, dan varian kartu tiga action.

### Log Audit: tanda "changed" + "Also changed" untuk record updated (2026-11-30)

HIRO: "pada record updated bagusnya tamplkan apa untuk details nya?" -> "gas"

## Yang ditampilkan sekarang (record_update)

- 5 field kunci tetap tampil; field yang ikut berubah dapat **titik primary** di sebelah label +
  baris `bg-primary/5`. Sumbernya `DetailsJson.fields` (nama field yang disentuh) - data yang sudah
  ada di trail, bukan nilai.
- Baris **"Also changed"** untuk field yang tersentuh tapi tidak tampil di 5 kartu:
  `Also changed  [Nomor] [Email] [GID]  +9` (3 chip + sisa). Tanpa ini kartu menyembunyikan
  sebagian perubahan (update #278 menyentuh 17 field, 5 yang tampil).
- Catatan kaki menyesuaikan: "A dot marks the fields this update touched." hanya muncul kalau ada
  yang ditandai.
- Create/delete tidak berubah (tanpa titik, tanpa Also changed).

## Bug yang ketangkap saat verifikasi

Field signature (REQUESTOR SIGN / ISD SIGN) menyimpan data URL base64. Di kartu CCTV Log Book itu
membanjiri dialog (ribuan karakter) dan mendorong field asli keluar layar. Sekarang:
- value yang berupa `data:...;base64,` ditampilkan "Embedded image"
- value > 200 karakter dipotong + "…"
Dialog CCTV turun dari ribuan karakter jadi 633.

## VERIFIKASI (browser 1600x1000)

- Update #278 (28 Nov 16:00:08): 5 baris semua bertitik `*`, "Also changed Nomor Email GID +9",
  catatan kaki "A dot marks the fields this update touched." ✓
- Update #175 CCTV Log Book: "REQUESTOR SIGN Embedded image", "ISD SIGN Embedded image",
  total teks dialog 633 karakter ✓
- Create (PC #2292) tetap tanpa titik / tanpa Also changed ✓
- Delete tetap 5 field tanpa titik ✓
- Build web rc=0 0 ERROR.

### Log Audit: indikator "Changed" dibuat eksplisit (2026-11-30)

HIRO: "← changed gak ada indikator ini?"

Titik primary + tint `bg-primary/5` terlalu halus untuk dibaca sebagai penanda (pola yang sama
pernah kejadian: "tidak ada" biasanya berarti ada tapi kurang kontras). Diganti:
- Badge **CHANGED** (uppercase 10px, `bg-primary/10 text-primary ring-primary/25`) di kanan baris,
  sejajar value - di tempat mata sudah berada.
- Titik dihapus (redundan), tint baris `bg-primary/5` tetap.
- Catatan kaki: "Marked rows are the fields this update touched."

Verifikasi (browser 1600x1000): update #278 -> kelima baris punya chip CHANGED
(STAFF NAME / COMPUTER MODEL / COMPUTER S/N / LOCATION / REMARK1), dialog 512x605, build rc=0.

### Log Audit: record updated hanya menampilkan field yang berubah (2026-11-30)

HIRO: "ok gini aja saya mau yang tampil di details update hanya item yang berubah saja, bisa?"

`recordFields` untuk `record_update` sekarang = field yang namanya ada di `DetailsJson.fields`
(ditarik dari recordFields asli, urut SortOrder). Kalau daftar itu kosong / tidak ada yang cocok,
jatuh ke shortlist 5 seperti sebelumnya (jadi kartu tidak pernah kosong).

Konsekuensinya markup dirapikan - bukan ditumpuk:
- Badge CHANGED + tint `bg-primary/5` DIHAPUS (semua baris sudah pasti berubah, penandanya jadi
  kebisingan).
- Baris "Also changed" DIHAPUS (tidak ada lagi yang disembunyikan).
- Helper `isChanged()` DIHAPUS (dead code, grep 0).
- Catatan kaki: "Only the fields this update touched are listed."
- Create & delete tetap shortlist 5 field.

Verifikasi (browser 1600x1000):
- Update #278 -> 17 baris (NO, Staff Name, Email, GID, JAPAN Hostname, Computer Model, S/N, Date,
  Chassis, Manufacturer, O/S Name, O/S Arch, Location, Remark1, Remark2, Department, Status) ✓
- Delete #278 -> 5 baris ✓
- Build web rc=0 0 ERROR.

### Log Audit: record_update hanya mencatat field yang benar-benar berubah (2026-11-30)

HIRO: "saya update record #279 kok tetap tampil semua detailsnya?"

## Akar masalah

`RecordsController.Update` menulis `details: new { fields = dto.Values.Keys }` - yaitu SEMUA field,
karena form mengirim seluruh record saat save. Jadi setiap update terlihat seperti menulis ulang
semuanya. Bukan bug frontend; datanya memang salah sejak dari API.

## Perbaikan (API)

- `DynamicRecordService.UpdateAsync` sekarang mengembalikan `(RecordDto Dto, List<string> ChangedFields)`.
- Diff dilakukan pada **DTO sebelum vs sesudah** (bukan kolom mentah): lookup yang sudah jadi label,
  blank yang jadi null, dan tanggal yang sama tidak dihitung berubah. Ini penting - diff kolom mentah
  melaporkan 4 field palsu (tanggal, remark3, departemen, asset_status) pada PUT nilai yang identik,
  karena round-trip GET->PUT mengirim label lookup, bukan id.
- `before` diambil dari record yang masih utuh sebelum loop overwrite.
- `RecordsController.Update` -> `fields = changed.ToArray()`.
- `DeviceDispositionService` (2 call site) ikut disesuaikan `.Dto`.

## Web

- Kalau `fields` kosong di entry update -> kartu menampilkan "This update changed no field values."
  (bukan daftar kosong), dan catatan kaki "Only the fields..." disembunyikan.
- Entry update LAMA (mis. #14286 punya 17 field) tetap menampilkan semuanya - itu memang isi
  trail-nya, bukan yang baru.

## VERIFIKASI (API + browser)

- PUT #279 dengan nilai identik (no-op) -> `{"fields":[]}` ✓ (sebelum perbaikan: 4 field palsu)
- PUT #279 remark2 = "AUDIT-DIFF-TEST" -> `{"fields":["remark2"]}` ✓
- PUT balik ke nilai asli -> `{"fields":["remark2"]}` ✓, nilai akhir #279 kembali
  'Tracebility Blasting #1' (data tidak berubah) ✓
- UI: dua entry update itu menampilkan 1 baris REMARK1 saja ✓; entry no-op menampilkan
  "This update changed no field values." ✓
- Build API 0 error, web rc=0 0 ERROR.

Catatan: 3 entry audit baru (#14295-14297) lahir dari tes ini di DB dev.

### Log Audit: record transfer - ikon + animasi + details informatif (2026-11-30)

HIRO: "sekarang ke log record transfer berikan icon yang bagus dan animasikan. details nya juga buat
yang informatif"

## Ikon

- `record_transfer` sebelumnya TIDAK ada di ACTIONS, jadi jatuh ke fallback: ikon `i-lucide-dot` +
  label "record transfer". Sekarang: `i-lucide-arrow-right-left`, tone **warning** (amber), label
  "Record transferred" - satu warna per makna, dan transfer memang bukan delete (merah) juga bukan
  create (hijau).
- Dua ikon ditambahkan ke `nuxt.config.ts` clientBundle (arrow-right-left, arrow-right) + dev server
  di-restart. Bundle: 434 ikon / 130.36KB.

## Details

- API: `DeviceDispositionService` (2 call site) sekarang menulis **nama** entity, bukan cuma id:
  `{sourceEntity, sourceEntityId, sourceRecordId, targetEntity, targetEntityId, targetRecordId,
  destinationStatus}`. Convert-to-factory juga mengisi `destinationStatus = "Factory PC"`.
- UI: kartu rute FROM -> TO (dua kotak + panah animasi), pill "Status in target", dan catatan
  "source row diarsipkan + row baru dibuat di logbook tujuan, jadi aturan serial number cuma
  melihat satu device hidup".
- Fallback untuk entry lama (tanpa nama): "Entity #11" / "Entity #10".

## Animasi

- `.audit-route-from` slide dari kiri (340ms, delay 80ms), `.audit-route-to` slide dari kanan
  (340ms, delay 200ms), `.audit-route-arrow` menggambar dari kiri + overshoot sekali
  (460ms, delay 300ms, cubic-bezier(0.34,1.42,0.64,1)).
- Masuk daftar `prefers-reduced-motion: reduce` (semua animasi mati).
- Tile header tetap pakai audit-tile-in + audit-tile-pulse; glyph pakai audit-glyph-in.

## VERIFIKASI (browser 1600x1000, API asli)

- Transfer asli dibuat lewat API: PC #2295 -> Factory PC #2296 (entry audit #14306).
  Kartu: "FROM PC Ledger Record #2295" -> "TO Factory PC Record #2296" ✓
- Entry lama #14301 (tanpa nama): "Entity #11 -> Entity #10", status PLAN DISPOSE ✓
- Animasi terbaca di computed style: animationName `audit-route-from-in` / `audit-route-arrow-in`,
  glyph mask data URL (ikon render) ✓
- Chip filter "Record transferred" muncul di action bar ✓
- Bersih-bersih: #2295 & #2296 sudah soft-deleted, hilang dari list (Factory 9 row, PC 466 row).
- Build web rc=0 0 ERROR, API 0 error.

### Log Audit: animasi ikon transfer + detail SN (2026-11-30)

HIRO: "animasikan icon nya bro, lalu kasi juga detail SN nya"

## Animasi ikon

- Ikon di BARIS tabel sudah punya animasi per-action (5.6s loop) tapi `record_transfer` belum punya
  rule -> ikonnya diam. Ditambah `audit-action-transfer`: geser kiri (-2.5px) -> kanan (+2.5px) ->
  balik (-1px) -> diam, 12%-46% dari siklus. Delay negatif per baris tetap jalan.
- Ikon di modal header dapat `audit-glyph-swap`: masuk dengan audit-glyph-in, lalu loop geser
  ±1.5px tiap 2.8s (bukan spin - ikonnya memang "tukar").
- Dua-duanya masuk blok `prefers-reduced-motion` (row pakai !important, glyph `animation: none`).

## Detail SN

- `GET /api/audit/{id}/record` sekarang juga melayani `record_transfer`: TargetId menunjuk record
  yang diarsipkan, dan di situlah model + SN device masih ada.
- `RECORD_READ_ACTIONS` (create/update/delete + transfer) dipakai loadRecord; `isRecordAction`
  tetap 3 action -> kartu transfer tetap rute, bukan daftar field.
- Kartu transfer dapat strip **Device**: model di kiri, SN mono di kanan, hanya muncul kalau ada
  nilainya.

## VERIFIKASI (browser 1600x1000)

- Entry #14306: "FROM PC Ledger Record #2295 -> TO Factory PC Record #2296",
  "DEVICE TestModel 1 AUDITTEST001", "STATUS IN TARGET FACTORY PC" ✓
- Ikon baris: animationName `audit-action-transfer`, transform berubah -2.03 -> +1.84 -> -0.99 -> 0 ✓
- Ikon modal: animationName `audit-glyph-in, audit-glyph-swap`, translateX bergerak 0.42 -> 1.45 -> -0.48 ✓
- Reduced motion: baris & glyph `animationName: none`, transform none ✓
- Build web rc=0 0 ERROR, API 0 error. API dev di-restart (apibuild12).

### Log Audit: Source "—" (2026-11-30)

HIRO: "kenapa Source - ?"

## Sebab

Kolom Source = `AuditEntry.IpAddress`. Cuma `AuthController` (login) yang mengirim `ip:`; 8 call site
lain (record create/update/delete, transfer x2, user create/update/delete) tidak mengirim apa-apa,
jadi null -> UI menampilkan "—". Bukan bug tampilan.

## Perbaikan (API)

- `AuditService` sekarang menerima `IHttpContextAccessor` dan memakai
  `ip ?? _http.HttpContext?.Connection.RemoteIpAddress?.ToString()`. Satu tempat, semua call site
  ikut terisi tanpa diubah satu-satu (auth tetap kirim ip eksplisit, tidak berubah).
- `AddHttpContextAccessor()` didaftarkan di Program.cs.

## VERIFIKASI

- Entry baru #14315 (record_create): `ipAddress = "::1"`, UI "Source ::1" ✓
- Entry lama #14313 (transfer) tetap `None` -> "—" (memang belum tercatat, tidak dikarang) ✓
- Record tes #2298 sudah di-soft-delete (PC 465 row).
- Build API 0 error, API dev di-restart (apibuild13).

Catatan: `::1` itu localhost IPv6. Di produksi (IIS) nilainya IP klien, KECUALI lewat reverse proxy
(ARR) - kalau di belakang proxy, RemoteIpAddress bisa jadi IP server. Perlu forwarded headers kalau
itu terjadi.

### Log Audit: SN ikut tampil pada entry record updated (2026-11-30)

HIRO: "ketika saya update status item di pc ledger menjadi stanby pc, pada log audit infokan juga SN nya"

Masalahnya: update yang cuma menyentuh `asset_status` hanya menampilkan satu baris "STATUS Standby" -
tidak ada satu pun identitas, padahal ada 465 PC di ledger.

- `recordSerial` computed: untuk `record_update` saja, ambil `computer_sn` (fallback `sn`) dari record
  yang dibaca saat dialog dibuka.
- Strip "SERIAL NUMBER <mono>" disisipkan di bawah header kartu, di atas daftar field - bukan sebagai
  baris field, supaya tidak dicampur dengan field yang memang berubah.
- Catatan kaki menyesuaikan: "Only the fields this update touched are listed, with the serial number
  for reference."
- Create/delete tidak berubah (delete sudah punya SN di 5 field kunci, create juga).

## VERIFIKASI (browser 1600x1000)

- PUT #279 asset_status = "Standby" -> entry #14329 `{"fields":["asset_status"]}`.
  Kartu: rows ["STATUS Standby"], sn "2NCD8143M" ✓
- Revert ke '' -> entry #14326/#14330, rows ["STATUS —"] (nilai sekarang memang kosong) ✓
- Delete card: tidak ada strip SERIAL NUMBER, 5 rows ✓
- Build web rc=0 0 ERROR.

Catatan yang perlu diketahui: kartu membaca record pada saat dialog dibuka, jadi nilainya adalah
nilai SEKARANG, bukan nilai saat kejadian. Kalau status diubah lagi (mis. Standby -> kosong), entry
lama akan menampilkan "STATUS —". Nilai historis tidak bisa ditampilkan selama trail tidak menyimpan
nilai.

### Log Audit: aktivitas UPS masuk trail (2026-11-30)

HIRO: "aktifitas pada page ups juga masukkan log audit. design yang kreatif ui/ux buat informatif"

## API

- Tiga action baru: `ups_create`, `ups_update`, `ups_delete` (UPS tabel sendiri, bukan dynamic entity).
- `UpsController` sekarang menyuntik `AuditService` + `Username` (claim yang sama dengan endpoint record).
- DetailsJson berisi **identitas unit** (brand, model, serialNumber, location, assetType) - bukan nama field.
  Alasannya: UPS di-hard-delete (`db.UpsUnits.Remove`), jadi setelah baris hilang tidak ada apa pun yang bisa
  dibaca. Trail harus memuat identitasnya sendiri.
- Update: diff sebelum vs sesudah -> `changed: [...]` (form UPS selalu kirim seluruh unit, jadi tanpa diff
  tiap edit terlihat seperti menulis ulang semuanya - sama seperti record).

## Web

- Tiga chip filter baru di action bar: "UPS added / UPS updated / UPS removed".
- Ikon: `i-lucide-battery-charging` untuk ketiganya, tone primary/info/error; animasi ikon baris ikut
  rule create/update/delete yang sudah ada.
- Kartu unit di modal: header = brand + model, baris kedua S/N mono, badge ADDED/UPDATED/REMOVED,
  lalu LOCATION + ASSET TYPE (yang berubah ditandai chip CHANGED), dan catatan bahwa baris register
  dihapus permanen sehingga entry ini satu-satunya catatan unit tersebut.
- Copy JSON ikut payload DetailsJson (tombol aktif karena detailsJson ada).

## VERIFIKASI (API + browser 1600x1000)

- POST /api/ups -> entry #14337 `ups_create` details lengkap ✓
- PUT (location + assetType) -> #14338 `ups_update` `changed:["location","assetType"]` ✓
- DELETE -> #14339 `ups_delete` identitas tetap ada ✓
- UI: ketiga kartu tampil (removed/updated/added), dua baris update bertanda CHANGED, S/N UPSAUDIT9,
  animasi tile `audit-tile-in, audit-tile-pulse`, glyph mask data URL, ikon baris `audit-action-delete` ✓
- UPS tes #33 sudah dihapus permanen (register bersih).
- Build web rc=0 0 ERROR, API 0 error. API dev di-restart (apibuild14).

### Floor plan & AP marker: soft delete + Restore + audit trail (2026-12-04)

HIRO: "kalau dimasa depan saya salah delete lagi bagaimana cara mengembalikanya?" -> "gas"

Masalahnya: delete floor plan itu hard delete. Row + gambar + marker AP hilang permanen, dan
kejadian BUILDING 2 tadi (5 marker AP hilang) tidak bisa dibalikin.

## DB

- Migration `20261204144333_AddNetworkSoftDelete`: `NetworkFloorMaps.IsDeleted/DeletedAt` dan
  `NetworkAccessPoints.IsDeleted/DeletedAt`. Sudah di-apply ke dev.
- Delete sekarang = sembunyi, bukan hapus. Restore = balikin.

## API (NetworkFloorMapsController)

- List/Get/Image/AccessPointValues: filter `!IsDeleted` (hitungan AP juga cuma yang hidup).
- `DELETE /{id}` : plan + marker di-soft-delete, image cache di-invalidate, audit `ap_floor_delete`
  dengan daftar AP yang dibawa (diambil SEBELUM marker ditandai - kalau sesudah, summary-nya kosong).
- `DELETE /{id}/access-points/{pointId}` : soft delete + audit `ap_point_delete`.
- Baru: `GET /deleted` (plan terhapus + jumlah AP), `POST /{id}/restore`,
  `GET /{id}/access-points/deleted`, `POST /{id}/access-points/{pointId}/restore`.
- Audit baru: `ap_floor_delete`, `ap_floor_restore`, `ap_point_add`, `ap_point_update`,
  `ap_point_delete`, `ap_point_restore`.
- Detach dari page AP (plan tipe `both`) juga tidak lagi memusnahkan marker - cuma ditandai.

## Web

- Tombol **Deleted (N)** di header action (admin) + modal: tiap plan terhapus tampil nama, jumlah AP
  yang ikut, dan waktu hapus, plus tombol **Restore** per baris. Restore -> refresh strip + toast.
- Halaman audit: 6 chip filter baru, ikon `archive-restore` / `wifi` / `trash-2`, animasi ikon baris
  (delete/restore/create/update), `lucide:archive-restore` + `lucide:rotate-ccw` ditambah ke
  clientBundle icons (kalau tidak, span kosong).

## VERIFIKASI

- API: create floor -> add AP -> delete -> `GET /deleted` menampilkan `accessPointCount: 1` ->
  restore -> `{"restored":true,"accessPoints":1}` -> AP kembali (hostname + IP utuh).
- UI: modal "Deleted floor plans" tampil 1 row "ZZ Audit2 / 1 AP went with it / Restore";
  klik Restore -> row hilang, modal tertutup, toast "Restored 1 access point(s)", segmen
  "04 ZZ Audit2 1" balik di strip.
- Audit: chip "Floor plan deleted/restored", "Access point added/updated/removed/restored" muncul;
  ikon `ap_floor_restore` mask data URL + animasi `audit-action-create`.
- Data tes (ZZ Test Plan / ZZ Audit Plan / ZZ Audit2) sudah dihapus dari DB. Sisa plan: BUILDING 1
  dan BUILDING 2 saja. Entri audit dari sesi tes masih ada di trail (memang tidak dihapus).
- Build web rc=0 0 ERROR, API 0 error. API dev di-restart (apibuild16).

### Detached plan juga bisa di-restore dari dialog Deleted (2026-12-04)

HIRO delete BUILDING 2 lagi dari page AP. Kasus ini BUKAN delete: plan tipe `both` cuma di-detach
(scope jadi `rack`), jadi tidak muncul di `GET /deleted` dan tidak ada jalan balik dari UI.

- `GET /deleted?scope=ap` sekarang juga mengembalikan plan yang tidak terlihat di page itu
  (`IsDeleted` ATAU `Scope != both && Scope != wanted`), dengan flag `detached`.
- `POST /{id}/restore` juga menyetel `Scope = "both"` dan menghidupkan marker yang ikut di-soft-delete.
- BUILDING 2 (id 5) sudah dikembalikan ke `both` langsung di DB (scope + marker), terverifikasi di
  browser: segmen "02 BUILDING 2 0" balik, tombol Deleted tanpa badge.
- Build API rc=0. CATATAN: instance dev masih jalan dari apibuild16 - perubahan ini baru aktif setelah
  API di-restart (butuh approval taskkill).

### API dev di-restart + label detached di dialog Deleted (2026-12-04)

- API dev jalan dari apibuild17 (PID 29048, log api/api29.out). Login HTTP 200, page AP normal.
- Verifikasi jalur detached: floor 3 di-set scope=rack -> `GET /deleted?scope=ap` mengembalikan
  `[{id:3,name:"BUILDING 1",detached:true,scope:"rack"}]` -> `POST /3/restore` -> `{"restored":true}`
  -> scope balik `both`. BUILDING 1 & 2 keduanya `both`, AP page: "01 BUILDING 1 4", "02 BUILDING 2 0".
- UI: `DeletedFloorSummary.detached`, baris dialog menampilkan "Detached from this page · N AP hidden"
  untuk plan yang cuma dilepas, dan "N AP went with it · deleted <waktu>" untuk yang benar-benar dihapus.
  Deskripsi modal menyebut plan shared yang detached juga terdaftar.
- Build web rc=0 0 ERROR.

### UX restore: popover + Undo di toast + fix tombol delete tak terlihat (2026-12-04)

HIRO: "jelek ux nya" -> "yoo" (approved).

- **Bug**: tombol X hapus plan di segmen non-aktif memakai `opacity-0` TANPA `pointer-events-none`,
  jadi tetap bisa diklik walau tak terlihat (ini yang membuat BUILDING 2 ke-detach dua kali saat
  probing). Sekarang `pointer-events-none opacity-0` + `group-hover:pointer-events-auto` /
  `focus-visible:pointer-events-auto`.
- **Modal -> popover**: `UPopover` 300px (align end, p-0) nempel di tombol Deleted; satu baris per
  plan: ikon (unplug bila detached / floor-plan), nama, status ("Detached from this page" atau
  "N AP deleted"), tombol restore ikon. Tanpa header/footer.
- **Undo di toast**: setelah delete, toast `Deleted <nama>` membawa action **Undo** yang langsung
  memanggil restoreFloor - jalan balik tersedia detik itu juga (dan toast gagal simpan
  `plan.name` sudah diperbaiki).
- **Scope**: `apiListDeletedFloors(scope)` -> `GET /deleted?scope=ap` dipakai page AP, jadi plan
  shared yang cuma ke-detach ikut tampil.
- Teks dialog konfirmasi hapus tidak lagi bilang "cannot be undone from the UI".

VERIFIED (browser 1600x1000, admin): popover menampilkan "BUILDING 2 / Detached from this page" ->
Restore -> BUILDING 2 balik ke strip + toast "Restored 0 access point(s)"; delete -> toast
"Deleted ZZ Undo Test [Undo]" -> Undo -> segmen balik; X non-aktif `pointer-events:none`,
X aktif `auto`; dokumen tidak scroll (doc 1000 = vh 1000). Build web rc=0, 0 ERROR.
Data tes (ZZ Undo Test) sudah dihapus dari DB: sisa BUILDING 1 (4 AP) dan BUILDING 2 (0 AP).

### Redesign UX "Deleted floor plans": popover -> slideover (2026-12-07)

HIRO: "redesign UX nya agar bagus saat menghandle deleted floor plan. saya mau field map tetap sebesar sekarang."

- Popover 300px diganti **slideover 360px melayang di kanan** (`USlideover`, body p-0):
  header "Recoverable plans" + kalimat penjelasan, daftar dikelompokkan **Deleted n** /
  **Detached from this page n**, tiap baris = glyph (floor-plan / unplug), nama, satu baris meta
  (deleted: `1 AP · waktu`, detached: `Still on Network Rack`), tombol **Restore** berlabel,
  empty state "Nothing to recover".
- **Map tidak berubah ukuran** (ini syarat HIRO): 1600x1000 map 1319x654 sebelum & sesudah panel;
  764px map 207x103 -> 207x103. Panel `h-auto` (269px utk 1 baris, 344px utk 2 grup) dan
  `max-h-[calc(100vh-24px)]` lalu scroll internal.
- GOTCHA: panel di-teleport keluar komponen sehingga **tidak membawa atribut data-v** - CSS
  `<style scoped>` tidak berlaku. `bottom-auto h-auto max-h-*` HARUS utility class di `:ui`,
  bukan blok scoped (percobaan pertama panel jadi 988px setinggi layar).
- Endpoint gambar sempat dibuat bisa melayani plan terhapus untuk thumbnail, lalu DI-REVERT -
  desain final tidak memakai thumbnail.
- Verifikasi: 2 plan tes (1 dihapus + 1 AP, 1 `both` dilepas) -> panel menampilkan
  `DELETED 1` + `DETACHED FROM THIS PAGE 1` dengan glyph benar -> Restore -> baris hilang,
  toast "Restored 1 access point(s)", segmen balik ke strip. Build rc=0, 0 ERROR.
- Data tes dibersihkan: sisa BUILDING 1 (4 AP) dan BUILDING 2 (0 AP).

### Toast delete/restore floor plan didesain ulang (2026-12-07)

HIRO: "perbaiki UI toast deleted redesign yang bagus".

- **Toast delete**: ikon trash (primary), title "Floor plan deleted", description `<nama> · N access point`,
  tombol **Undo** (solid primary + ikon rotate-ccw) di baris sendiri di bawah teks, durasi 9000ms,
  root `rounded-xl`, gradient tipis `from-primary/12`, shadow-xl.
- **Toast restore**: ikon archive-restore, "Floor plan restored", `<nama> · N access point back`
  (atau "markers intact" kalau 0), tanpa action.
- Root cause tampilan lama: `actions` Nuxt UI default berada di kolom horizontal bersama close,
  jadi tombol Undo berdesakan dengan teks pada toast 384px. Solusinya `ui.actions: 'mt-3'` +
  `orientation` tetap vertical, tombolnya turun ke baris bawah (terukur: actions y=946 sementara
  title y=894, lebar tombol 65x24 penuh di baris sendiri).
- VERIFIED via computed style: root 384x104, radius 12px, padding 14px, background-image
  linear-gradient(oklab accent), icon 18px, Undo bg rgb(0,220,130) teks gelap.
  Restore toast 384x68.
- Data tes (ZZ Toast *) sudah dihapus. Sisa plan: BUILDING 1, BUILDING 2, dan "Cccccc" milik HIRO
  (dibuat lewat UI, scope rack - JANGAN dihapus).

### Toast "Access point added" tidak hilang - root cause + toast seragam (2026-12-07)

HIRO: "toast accesspoint added tidak hilang? perbaiki ui/ux nya".

**ROOT CAUSE (bukan bug kita, tapi perilaku reka-ui):** `ToastViewport` memasang `pointermove`
-> pause dan `pointerleave` -> resume. Area toast di kanan-bawah (x 1200-1584, y 880-984) menutupi
pojok kanan bawah MAP, tempat user klik Add AP. Selama pointer masih di area itu, timer toast
di-pause dan toast TIDAK PERNAH habis. Dibuktikan: tanpa pointermove toast hilang ~5s; dengan
`pointermove` tiap 0.6s masih ada di 7s; dengan pointer DIAM diatas toast, hilang di ~4.9s
(resume baru terjadi setelah pointerleave).

**FIX:** helper `notify()` di access-point.vue - `toast.add()` lalu `setTimeout(() => toast.remove(id), duration)`.
`remove` mengabaikan pause. Semua toast page ini sekarang lewat helper:
- tambah/update floor plan (ikon floor-plan, description nama plan)
- tambah/update access point (ikon router/pencil, description `hostname · ip · floor`)
- delete access point (neutral + trash, description hostname · ip)
- delete floor plan (Undo, 9s), restore floor plan, error restore
Semua memakai `toastSkin` yang sama: root rounded-xl + gradient accent, ikon 18px, title 13px semibold,
description 11px, actions mt-3.

VERIFIED: dengan pointermove terus-menerus di area toast, toast hilang pada detik ~4.5 (sebelumnya
tidak hilang sama sekali). Tampilan: 384x68, radius 12px, gradien accent, ikon 18px warna primary,
description "ZZAP-FIX2 · 10.1.1.91 · BUILDING 1". Build rc=0, 0 ERROR. 6 AP tes (ZZAP-*) dibersihkan.

### Modal konfirmasi delete access point (2026-12-07)

HIRO: "redesign ui/ux modal confirm delete access point".

- Sebelumnya pakai `window.confirm()` bawaan browser (dialog abu-abu tanpa konteks).
- Sekarang `UModal` dengan bentuk yang SAMA dengan konfirmasi delete floor plan:
  ikon Wi-Fi dalam lingkaran error, judul "Delete this access point?", paragraf penjelasan,
  kartu dl berisi Hostname / IP address / Type / Brand/Model, footer Cancel + tombol
  "Delete access point" (color error, ikon trash).
- Data diambil dari marker yang dipilih (bukan dari record yang mungkin sudah berubah).
- VERIFIED (browser 1600x1000): modal 448x309 di tengah, radius 8px, Cancel 65x32 transparan,
  tombol hapus 170x32 warna error; setelah konfirmasi modal & panel detail tertutup, marker
  hilang dari peta, toast "Access point deleted · ZZAP-DELME · 10.1.1.200". Build rc=0, 0 ERROR.
- Marker tes ZZAP-DELME sudah dihapus dari DB.

### Animasi modal delete access point (2026-12-07)

HIRO: "push github lalu enchance animasi nya".

- Ikon Wi-Fi kini **kehilangan sinyal satu per satu**: arc luar -> tengah -> dalam padam berurutan
  (delay 300/380/460ms), lalu titik menyala redup, lalu semuanya kembali. Bingkai error berdenyut
  sekali saat masuk (scale .72 -> 1.08 -> 1).
- Baris fakta masuk sebagai LIST, bukan satu lempeng: tiap pasangan dt/dd naik bergiliran
  (delay 90/140/190/240ms).
- Head/rows/footer tetap memakai stagger lama (60/110ms).
- Semua animasi baru di-scope ke `.ap-delete-ap`, jadi dialog delete FLOOR PLAN tidak berubah
  (`fpGlyphHasSignal: false`, ikonnya tetap animasi lid lama).
- VERIFIED: computed animation-name + delay per elemen; sampling 54 frame @40ms menunjukkan ketiga
  arc padam bergiliran (opacity 0.42 / 0.60 / 0.99 pada frame yang sama) dan 16 state berbeda -
  bukan serentak. Ukuran modal stabil 448x309 dan icon box 44x44 sebelum/sesudah reopen (tidak ada
  pergeseran layout). `prefers-reduced-motion` mematikan semua animasi baru. Build rc=0, 0 ERROR.

### Toast timer bar mengikuti accent (2026-12-07)

HIRO: "loading/timer bar toast sesuaikan dengan warna accent".

- UProgress di dalam toast mewarnai indikator dari prop `color` toast (`bg-<color>`; `neutral` -> `bg-inverted`
  putih). Jadi toast sukses hijau, toast netral (delete) putih — timer-nya tidak seragam.
- Fix satu rule global di `web/app/assets/css/main.css` (bukan per-page, karena semua toast kena):
  `[data-slot="progress"] [data-slot="indicator"] { background-color: var(--ui-primary) !important; }`
  dan track-nya `color-mix(in oklab, var(--ui-primary) 20%, transparent)`.
  Selector awal `[data-slot="root"] ...` TIDAK match (root toast di DOM adalah `li[data-slot=base]`,
  bukan `root`) — terdeteksi via `el.matches()`, diperbaiki ke selector progress saja.
- VERIFIED: toast netral "Access point deleted" — indicator sebelumnya rgb(255,255,255), sekarang
  mengikuti --ui-primary; diuji juga dengan accent violet: indicator oklch(0.702 0.183 293.541) =
  --ui-primary violet, track accent 20%. Build rc=0, 0 ERROR.
- CATATAN kebersihan data saat testing: klik berulang pada marker pertama sempat soft-delete marker
  asli HIRO (Ap001, AP002, Bwerr, Wwww, Fffffffff). Semua sudah di-restore; dua baris sampah yang ikut
  ter-restore oleh blanket UPDATE (Werwer id=33 & id=46, terbukti dari audit memang dihapus HIRO)
  sudah di-delete ulang. Marker tes ZZAP-BAR1 sudah dihapus permanen.

### Sidebar Deleted dipoles + API dev basi ketahuan (2026-12-08)

HIRO: "sidebar ketika tombol delete di klik, tolong perbaiki ui/ux nya yang keren".

**TEMUAN PENTING:** endpoint `GET /api/network/floor-maps/deleted` mengembalikan 404 di dev.
Route ada di source (`NetworkFloorMapsController.cs:74`), tapi Api.dll yang jalan di :5099
adalah build **2026-12-04 21:44**, sedangkan controller terakhir diubah **2026-12-07 19:54**.
Artinya panel Deleted di dev diam-diam selalu kosong ("Nothing to recover") sejak perubahan
7 Des — persis yang HIRO keluhkan sebagai UX jelek. Fix: `dotnet build -o scratch/apibuild-trash`,
kill PID lama (3520), jalankan Api.dll baru di :5099 (PID 21912). Endpoint langsung 200 dan
mengembalikan 3 item (1 deleted + 2 detached).

**Polish sidebar Deleted** (scoped ke kelas `.ap-trash-*`, tidak menyentuh halaman lain):
- Baris masuk bergiliran (stagger `calc(70ms + var(--i)*55ms)`, `--i` per grup dari v-for index)
- Header dapat garis accent yang menggambar dirinya sendiri (`::after` scaleX), chip jumlah item
- Hover baris: bar accent 3px muncul di kiri (scaleY), glyph tile terangkat + ring accent
- Tombol Restore dapat ikon rotate-ccw, hover lift + shadow, active press
- Baris yang sedang direstore meredup/mengecil (`.is-leaving` dari `restoringId`)
- Tombol close berputar 90deg saat hover; empty-state icon melayang pelan
- Semua animasi dimatikan di `prefers-reduced-motion`

VERIFIED (browser 1600x1000): delays 0.07s/0.125s antar baris, opacity settle ke 1; hover glyph
matrix scale 1.07 translateY -1 + inset ring accent, ::before bar matrix scaleY 1 warna accent;
Restore pada plan tes "ZZ Trash Test" → baris hilang dari panel, toast "Floor plan restored".
Plan+AP tes sudah dihapus permanen dari DB. Build rc=0, 0 ERROR.

### Dua tombol X di panel Deleted (2026-12-08)

HIRO: "ada dua tombol x ?" — benar. USlideover punya tombol close bawaan (32x32 di pojok kanan atas
panel) DAN tombol custom `.ap-trash-close` yang memang sudah ada sejak panel dibuat. Yang saya
tambahkan kemarin hanya animasi putar 90deg pada tombol custom — tombol gandanya sudah ada dari awal.

Fix: `:close="false"` pada USlideover di access-point.vue, sisakan tombol custom saja.
VERIFIED: panel sekarang punya tepat 1 tombol Close (custom, di x=1532 y=46), klik tetap menutup
panel. Build rc=0, 0 ERROR.

### Style access-point-rev.vue diterapkan ke halaman Access Point (2026-12-08)

HIRO: "coba implement style ini access-point-rev.vue pada halaman access point. pastikan tidak
merusak fungsi2 yang sudah works".

Pendekatan: rev di-diff per bagian (script/template/style). Rev ternyata berbasis versi terbaru
(sudah termasuk poles slideover Deleted, animasi modal delete AP, :close=false), dan superset
secara fungsi — tidak ada nama fungsi current yang hilang. Yang di-port:
- Header command bar 3 zona (brand | floor switcher | controls), ikon judul lebih kecil, badge "Editing"
- Aksi floor plan dipindah ke dropdown "Floor Plans" (Add new / Replace map image / Deleted plans (N) /
  Delete <plan aktif>); tombol trash per-tab DIHAPUS dari strip
- Mode View/Edit Layout: toggle di header, toolbar melayang di peta saat edit, ring accent di card,
  legenda Primary/BCP di pojok kiri bawah peta, cursor+title marker berubah per mode
- Empty state dapat tombol "Upload First Floor Plan"
- Style: grid header tengah 588->620px, floor-nav 20->22px, CSS tombol lama (.ap-map-update-action,
  .ap-floor-add-action, .ap-plan-delete) dibuang karena elemennya sudah tidak ada

Penyesuaian keamanan (satu-satunya penyimpangan dari rev): `editMode` default ON untuk admin
(`watch(isAdmin, v => editMode.value = v, {immediate:true})`) supaya alur lama tetap jalan tanpa
klik ekstra: klik peta langsung tambah AP, drag marker langsung bisa. Toggle ke View mengunci
keduanya. Refresh-else rev (editMode=false saat floors kosong) TIDAK di-port.

VERIFIED runtime (browser, semua lewat UI asli):
- Load: badge Editing tampil, toggle "Done Editing", dropdown "Floor Plans 1", legend tampil, trash per-tab 0
- Klik peta (edit mode) -> dialog Add AP terbuka; simpan ZZREV-1 -> marker muncul + toast
- Drag marker -> pointermove handler menggerakkan ke 44.07%/40.66%, pointerup tersimpan API (x=0.441 y=0.407).
  Catatan: drag via CDP Input murni gagal karena Chrome headless melepaskan pointer capture pada
  event sintetis (lostpointercapture sebelum move pertama) — artefak harness, bukan kode aplikasi
  (capture terbukti held setelah press; handler+save terbukti jalan via PointerEvent terdispatched).
- View mode: klik peta tidak membuka apa pun (0 dialog)
- Dropdown: 4 item benar; "Deleted plans" membuka slideover (tepat 1 tombol Close); Delete "Asdf"
  membuka modal konfirmasi, Cancel menutup bersih
- Hapus ZZREV-1 lewat modal details -> confirm berfungsi, marker hilang; baris tes dihapus permanen dari DB
- Header @1280px: 3 zona berdampingan tanpa overlap (x 249 / 434 w620 / 1070)
Build rc=0, 0 ERROR. Commit hanya access-point.vue + PROJECT-SUMMARY.

CATATAN: `access-point-rev.vue` masih untracked di pages/ — Nuxt menjadikannya route hidup
/networks/access-point-rev. Sebaiknya dipindah keluar pages/ atau dihapus sekarang karena sudah
diimplementasikan; tidak ikut di-commit.

### Default mode halaman Access Point = View (2026-12-08)

HIRO menghapus access-point-rev.vue sendiri (route /access-point-rev hilang) lalu minta:
"tolong untuk mode nya default view saja".

- `editMode` sekarang mulai false untuk semua orang; watch hanya memaksa false untuk non-admin.
  Default-ON-untuk-admin dari commit sebelumnya dicabut.
- VERIFIED: load halaman -> tidak ada badge Editing, toggle terbaca "Edit Layout", klik peta tidak
  membuka dialog; setelah toggle, klik peta membuka editor seperti biasa. Build rc=0, 0 ERROR.

### Animasi hover Edit Layout + permanent delete plan (2026-12-08)

HIRO: "animasikan hover tombol edit layout dan beri icon yang sesuai. lalu pada deleted plan
tambah tombol delete untuk permanent delete".

**1. Toggle Edit Layout**
- Ikon View: `sliders-horizontal` (tidak jelas) -> `pencil-ruler`; Done Editing tetap `check`.
- Hover (media hover:hover): tombol naik 1px, ikon pencil melakukan scribble (rotate -11deg -> 5deg,
  560ms). Reduced-motion mematikan keduanya.
- JEBOLAN KETAHUAN: `lucide:pencil-ruler` ada di koleksi tapi TIDAK masuk client bundle -> span kosong
  (mask 'none'). Fix: tambah `'lucide:pencil-ruler'` ke daftar eksplisit clientBundle di nuxt.config.ts,
  restart dev via restart-dev.ps1 -WebOnly (bundle 330->331 ikon). VERIFIED mask data-URI + animasi jalan.

**2. Permanent delete di panel Deleted**
- Backend baru: `DELETE /api/network/floor-maps/{id}/permanent` (Admin). Hard-delete plan + semua AP,
  audit `ap_floor_purge`. DITOLAK 409 bila plan masih memegang rack (pesan jelas), supaya plan
  Network Rack tidak ikut roboh dari halaman AP.
- Frontend: tombol trash merah di tiap baris Deleted (di samping Restore) -> modal konfirmasi
  "Delete this plan permanently?" (tanpa Undo, copy berbeda untuk detached vs deleted) ->
  baris meredup saat request (is-leaving) -> hilang dari list + toast; error 409 tampil sebagai toast
  dan modal tetap terbuka.
- API dev direstart dari build isolasi baru `scratch/apibuild-purge` (folder lama terkunci MSB3027).

VERIFIED browser: hover toggle (translateY -1 + ap-edit-scribble); purge "ZZ Purge Test" sukses
(toast "Floor plan permanently deleted · ZZ Purge Test · 1 access point", baris hilang);
purge "ZZ Purge Rack" (memegang 1 rack) ditolak dengan toast pesan 409 dari server. Kedua plan tes
sudah dibersihkan dari DB. Build API+web rc=0, 0 error.

### Floor plan AP dan Network Rack dipisah total - tidak ada lagi scope 'both' (2026-12-08)

HIRO: "page access point ini floor plan nya terkoneksi dengan page network rack? sepertinya dulu
sudah pernah saya perintahkan agar tidak saling terhubung" -> "gas, semua data masih dummy dari
saya dan belum deploy ke prod jadi aman".

**Data (backup dulu ke scratch/backup-both-plans.json):** 3 plan legacy scope='both' dipecah
jadi dua baris per plan dalam satu transaksi: BUILDING 1 -> ap#61 (5 AP) + rack#62 (4 rack);
BUILDING 2 -> ap#63 (0 AP) + rack#64 (6 rack); Cccccc -> ap#65 + rack#66 (keduanya kosong).
Gambar disalin ke kedua baris; AP pindah ke baris ap, rack ke baris rack; baris asli dihapus.

**Kode - semua semantik 'both' dibuang:**
- List: filter `Scope == wanted` saja (tidak ada lagi OR both).
- Deleted: detached = plan hidup milik halaman lain (`Scope != wanted`).
- Restore: terima `?scope=`; plan hidup milik halaman lain pindah scope ke pemanggil (attach);
  plan terhapus mempertahankan scopenya sendiri (kembali ke halamannya).
- Delete: cabang detach dihapus; delete = soft-delete biasa. Parameter scope dibuang dari
  controller, helper useApi, dan kedua call site.
- Create: fallback scope `?? "both"` -> `?? "ap"` (kedua halaman selalu mengirim scope).
- Frontend: dialog hapus plan di kedua halaman kehilangan cabang "shared"/baris "Still on".

VERIFIED: API ?scope=ap -> BUILDING 1 (4 AP hidup), 2, Cccccc tanpa rack; ?scope=rack ->
BUILDING 1 (4 rack), 2 (6 rack), Cccccc tanpa AP; deleted?scope=ap memuat plan terhapus +
ketiga versi rack sebagai detached. Browser: tab AP = BUILDING 1/2/Cccccc versi ap; halaman
rack menampilkan ketiga versi rack; 0 ERROR di dev log. Build API+web rc=0.

### UI halaman Network Rack disamakan dengan Access Point + panel per halaman (2026-12-08)

HIRO: "buat fully terpisah dong page AP map dan network rack map" -> klarifikasi:
"implement style ui AP ke network map juga pastikan fungsi berjalan".

**Halaman rack sekarang memakai kerangka AP persis:**
- Command bar 3 zona: brand (glyph rack dipertahankan, menyusut ke tile 40px) + badge Editing +
  subtitle per mode | pill floor switcher bernomor dengan chip jumlah rack (trash per-tab DIHAPUS) |
  toggle Edit Layout (pencil-ruler + animasi scribble) + dropdown Floor Plans
  (Add new / Replace map image / Deleted plans (N) / Delete plan aktif)
- Resource lama di header (Add Rack, Add floor plan) pindah: Add floor plan ke dropdown,
  Add Rack ke floating edit toolbar (chip Add Rack + Replace Image, hanya saat edit mode)
- Empty state dapat tombol Upload First Floor Plan; card peta ber-ring accent saat edit mode;
  cursor peta/marker mengikuti mode; drag & klik-tambah rack hanya di Edit Layout (default View)

**Panel Deleted kini per halaman, benar-benar terpisah:**
- Halaman rack PUNYA panel Deleted sendiri (sebelumnya tidak ada - plan rack terhapus hanya bisa
  dipulihkan dari panel AP): grup Deleted berisi plan rack terhapus saja, Restore + permanent
  delete (tetap ditolak 409 bila masih memegang rack). DTO Deleted ditambah rackCount.
- Panel AP: grup "Detached from this page" dan semua cabang detached DIHAPUS; hanya plan ap
  terhapus yang tampil. Server tetap menghitung detached, frontend menyaring scope sendiri.

VERIFIED browser dengan API baru yang benar-benar jalan (apibuild-rackui):
- Rack: toggle "Edit Layout", dropdown, 0 trash per-tab, tab pill "01 BUILDING 1 4" dst;
  View mengunci klik peta; Edit -> badge + toolbar muncul, klik peta membuka editor Add Rack
- Panel rack menampilkan "ZZ Rack Deleted2 · 1 rack · <tanggal>"; Restore -> tab muncul,
  scope API tetap 'rack', tidak muncul di list ap
- Panel AP hanya berisi Dddddddddddddddd + Asdf (grup DELETED 2), tanpa plan rack
- Kedua plan tes ZZ dibersihkan dari DB (0 ZZ tersisa, 0 scope 'both')

CATATAN: uji restore pertama kemarin ternyata mengenai binary API lama (apibuild-purge,
PID 20940) yang belum mati - Restore lama menyetel scope='both'. Sudah diperbaiki: proses
ditulis ulang dari apibuild-rackui (PID 21548) dan jalur restore diuji ulang dengan binary
yang benar (scope tetap 'rack').

### Sub-page baru: SATO Printer register di bawah UPS (2026-12-08)

HIRO: "buat 1 sub-page device ledger bernama SATO Printer urutan nya dibawah page ups. page ini
berisikan Sato printer ledger, datanya seperti ini IMG_20261207_160417.jpg".

**Sumber data:** foto ledger Excel HIRO, kolom Model | SN | Location | PIC, 16 printer.
Diverifikasi dua kali (baca penuh + crop zoom baris packing) supaya model/SN tidak salah baca:
CL4NX 305dpi x9, CL4NX Plus 305dpi x4, CT4-LX 203dpi x2, CL4NX 203dpi x1.

**Backend (meniru register UPS persis):**
- Domain SatoPrinter (Model, SerialNumber unik, Location, Pic, CreatedAt) + DbSet di AppDbContext
- SatoPrintersController (api/sato-printers): list/get/create/update/delete, admin untuk tulis,
  validasi panjang + duplikat S/N ditolak dengan pesan ramah, audit sato_printer_create/update/delete
- Migrasi AddSatoPrinters (tabel) + SeedSatoPrinterRegister (16 baris dari foto, guard
  IF NOT EXISTS seperti SeedUpsRegister) - sudah diterapkan ke DB dev

**Frontend (meniru device/ups.vue):**
- pages/device/satoprinter.vue: tabel No/Model/SN/Location/PIC/Actions, search, footer hitungan;
  form modal 2x2 dengan SuggestInput untuk Model/Location/PIC (ejaan dari register sendiri);
  modal details + delete berjenjang sama seperti UPS; ikon judul SatoPrinterIcon.vue baru
  (glyph printer stroke + animasi garis print)
- Sidebar: entri "SATO Printer" (i-lucide-printer) tepat di bawah UPS, grup Device Ledger
- Bundle ikon offline: tambah 'lucide:printer' eksplisit ke nuxt.config (pelajaran pencil-ruler),
  dev direstart via restart-dev.ps1 -WebOnly

VERIFIED: API GET /api/sato-printers = 16 baris persis foto; browser menampilkan 16 baris +
ikon sidebar render (mask SVG); tambah ZZTEST01 lewat UI berhasil (17 baris); POST duplikat S/N
ditolak 400 "already registered"; hapus ZZ lewat modal UI kembali ke 16. Build API+web rc=0,
0 ERROR. API dev kini dari scratch/apibuild-sato (PID 20712).

### Ikon SATO Printer di sidebar dikecilkan sedikit (2026-12-08)

HIRO: "kecilkan sedikit icon printer di sidebar nya". Semua ikon sidebar 20px (size-5), glyph
printer terbaca lebih besar secara optik karena badannya solid. Item SATO diberi class
`sato-nav-sm` dan satu rule plain di blok <style> layout: 20px -> 17px. Blok style default.vue
ternyata `<style>` polos (bukan scoped), jadi selector :deep()/:global() tidak ditransform dan
menjadi CSS invalid yang dibuang diam-diam - selector polos lewat kelas unik yang benar.

VERIFIED browser: SATO Printer 17x17, PC Ledger/Factory PC/UPS tetap 20x20.

### Sato Printer maintenance checklist diperbaiki (2026-12-10)

Sesi sebelumnya meninggalkan page 500: blok maintenance ter-inject 3x ke satoprinter.vue
(`showMaintenanceChecklist` declared 2x, open/saveMaintenanceChecklist dobel function-vs-const)
sambil menghapus deklarasi asli showView/viewTarget/showDelete/deleteTarget.
Root cause di web/dev-server.err: "[vue/compiler-sfc] Identifier 'showMaintenanceChecklist'
has already been declared".

Perbaikan:
- Tinggalkan SATU blok maintenance (yang typed, pakai apiUpdateSatoPrinter dari useApi);
  kembalikan deklarasi showView/showDelete yang terhapus; reset checklist saat modal dibuka.
- Controller: List/Get/ToDto sekarang memproyeksikan Last/NextMaintenanceDate (sebelumnya tidak
  pernah terkirim ke frontend, status selalu "Not Maintained"); Update hanya menimpa tanggal
  kalau dikirim (form edit biasa tidak mengirimnya, tidak lagi meng-null-kan riwayat).
- Types: SatoPrinterInput dibuat dengan last/nextMaintenanceDate OPSIONAL.
- Migrasi hand-made dibuang (Designer-nya dari model lama yang salah total: AccessPoint/FloorMap/
  Switch, snapshot tidak ter-update) dan di-regenerate pakai `dotnet ef migrations add
  AddMaintenanceColumnsToSatoPrinters` (20261210102350): snapshot hanya +6 baris.
- File backup satoprinter.vue.backup(.temp) dihapus.

VERIFIED: modul satoprinter.vue ter-transform HTTP 200 dari Vite dev (127KB, berisi kode
maintenance), 0 error vue/compiler-sfc di dev-server.err fresh; Nuxt :3000 menjawab 200.
UPDATE (2026-12-10 lanjut): SQL ternyata hidup; yang putus adalah routing PC ini - dua default
gateway (WiFi 10.71.103.220 metric 45 menang atas LAN rumah 192.168.2.1 metric 281) membuat
traffic ke 192.168.4.3 salah belok lewat WiFi. Dipasang host-route persisten-sampai-reboot
192.168.4.3/32 via 192.168.2.1 (UAC, dipilih HIRO) dan SQL :1433 langsung tembus.
`dotnet ef database update` menerapkan 20261210102350_AddMaintenanceColumnsToSatoPrinters;
restart stack penuh bersih (API ready, page 200, proxy 401). VERIFIED end-to-end via API dengan
printer temp ZZTESTMAINT01 (lalu dihapus, register kembali 16): PUT checklist menyimpan
last/next (2026-12-10 -> 2027-06-10), edit biasa TANPA tanggal mempertahankan keduanya di GET,
List memuat field maintenance, modul Vue ter-transform 200, 0 error compiler di log fresh.

### Checklist maintenance Sato Printer persisten (2026-12-10 lanjut)

HIRO: setelah update, checklist dibuka lagi semua box reset. Penyebab: yang disimpan hanya
tanggal maintenance; state centang tidak pernah disimpan dan openMaintenanceChecklist me-reset
semua task ke false. Perbaikan: kolom baru MaintenanceChecklistJson (nvarchar(max), isi array
id task selesai mis. "[1,3,6]", migrasi 20261210112304_AddSatoPrinterMaintenanceChecklist
sudah ter-apply). Modal restore centangan dari JSON tersimpan saat dibuka (parse aman, JSON
rusak -> semua unchecked) dan mengirim centangan sekarang saat disimpan; controller menerapkan
field hanya kalau dikirim (form edit biasa tidak menghapusnya, "[]" = uncheck semua), divalidasi
maks 500 char. VERIFIED via API printer temp (dihapus lagi, register 16): PUT [1,3,6] -> GET
balik [1,3,6]; edit biasa mempertahankan checklist + tanggal; uncheck-all menyimpan "[]";
modul Vue 200 berisi logic JSON.parse + maintenanceChecklistJson, log Vite 0 error compiler.
Catatan perilaku yang TIDAK diubah: menekan tombol simpan tetap memperbarui tanggal
last/next maintenance walau hanya sebagian box tercentang - centang = catatan task apa yang
dikerjakan pada maintenance itu.

### Redesign kolom Maintenance Status + untick semua = Not Maintained (2026-12-10 lanjut)

Kolom status di tabel Sato Printer didesain ulang: teks polos text-green-500/text-red-500
diganti pill tematik (dot + label, bg/ring primary untuk Maintained, error untuk Not Maintained,
mengikuti accent aplikasi) + hitungan task "N/6" muted di sebelahnya bila checklist pernah
tercatat; tombol kalender detail menjadi native button SVG inline gaya row-action lain.
Status sekarang diturunkan dari centangan tersimpan (isMaintained): checklist tercatat dan
isinya kosong = Not Maintained; belum pernah tercatat = fallback ke tanggal (row legacy).
Backend selaras: PUT dengan MaintenanceChecklistJson "[]" membersihkan Last/NextMaintenanceDate
juga, dan JSON checklist divalidasi harus array (invalid -> 400). Toast simpan membedakan
"Maintenance completed" vs "Maintenance checklist cleared".
VERIFIED API printer temp (dihapus lagi, register 16): [1,3]+tanggal -> Maintained; edit biasa
mempertahankan centangan; "notjson" -> 400; "[]"+tanggal -> json [] dan kedua tanggal null ->
Not Maintained. Modul Vue 200 berisi pill + isMaintained, log Vite 0 error compiler.

### Animasi modal + tombol maintenance (2026-12-10 lanjut)

HIRO: "animasikan modal dan tombolnya yang keren". Semua page-local di satoprinter.vue
(scoped style, tidak menyentuh halaman lain): entrance modal fade+rise+scale 340ms dengan
glyph header pop (460ms spring), baris checklist masuk stagger 45ms/baris, hover glyph tombol
checklist baris membesar+mirring dan tombol kalender terangkat (motion hanya di glyph, chrome
tombol tetap flat seperti pola sato-eye), ikon X modal berputar 90deg saat hover, tombol
simpan modal memakai record-save-hover global (sheen + ikon confirm) dengan SaveIcon.
Semua dimatikan untuk prefers-reduced-motion.
VERIFIED di browser sungguhan (login via vault, Page.bringToFront): getAnimations subtree
modal = 8 animasi (entrance+glyph+6 row), modal 397px scroll==client (footer tidak terpotong,
klaim clipping di screenshot = tepi viewport harness 764x429), hover mouse asli pada X ->
computed transform rotate(90deg); screenshot: 6/6 task tercentang restored, pill status
terlihat di tabel).

### Enhance UI/UX Log Audit entry Sato Printer (2026-12-10 lanjut)

HIRO: "enhance ui ux log audit sato printer". Temuan awal: entry sato_printer_* tidak ada di
katalog aksi audit.vue (label mentah "sato printer update", tidak ada chip filter), dan lebih
buruk summary/details update hanya membandingkan 4 field identitas - simpan checklist tercatat
sebagai "Updated ... in the register" dengan changed [] persis seperti edit kosong.
Perbaikan backend (SatoPrintersController): Identity ikut memuat last/nextMaintenanceDate +
maintenanceChecklistJson; details update menambah tanggal, JSON checklist, maintenanceTasksDone;
summary dibedakan - "Recorded maintenance for ..." / "Cleared maintenance for ..." / edit biasa
tetap "Updated ... in the register".
Perbaikan frontend (audit.vue, pola kartu UPS yang sudah ada): tambah 3 chip kategori
Printer added/updated/removed (ikon lucide:printer sudah di clientBundle); dialog detail dapat
kartu khusus Sato (model, S/N, location, PIC, last/next maintenance terformat, "N of 6 tasks
done", tag Changed per field yang bergerak, badge "Maintenance recorded"/"Maintenance cleared"
khusus entry maintenance). Entry lama tanpa kunci maintenance tetap terbaca via fallback.
VERIFIED: API printer temp - recorded (tasksDone 2, changed berisi 3 kunci maintenance),
edit biasa (changed hanya location), cleared (tasksDone 0) - lalu dihapus, entry auditnya
tetap ada sebagai bahan demo; browser sungguhan: chip "Printer updated" memfilter, dialog
entry Recorded maintenance menampilkan kartu lengkap dengan badge dan tag CHANGED benar.

### Export Excel Sato Printer (2026-12-10 lanjut)

HIRO: "buat fitur export excel, design yang keren dan kreatif ui/ux nya". Halaman Sato Printer
belum punya export sama sekali (PC Ledger/Factory PC/CCTV/Handover sudah punya, pola tombol
soft "Excel" + ToolbarStrokeIcon + loading). Ditambahkan tombol Excel di toolbar yang sama
(visible untuk semua role yang bisa melihat page, sebelum Add printer), mengexport daftar
YANG TERLIHAT (visible = hasil search, nama file + suffix _filtered bila sedang filter).
Sheet design (ExcelJS dynamic import, mengikuti bahasa visual register lain): title band
gelap SATO PRINTER REGISTER, baris konteks (tanggal export, jumlah, filter aktif), summary
strip rich-text berwarna Maintained/Not maintained/Overdue, header uppercase freeze pane +
autoFilter, baris banded dengan border tipis, sel status ditint seperti pill di layar,
Tasks Done N/6, tanggal Excel asli (dd-mmm-yyyy, bisa di-sort), daftar task selesai dieja
per printer, penanda amber khusus di Next Maintenance bila overdue, footer total, print
setup landscape A4 fit-to-width + footer halaman. Toast "Export ready" seperti register lain.
VERIFIED live: klik tombol di browser -> toast "16 printers written"; file di Downloads
dibedah (sharedStrings/sheet XML): title, summary, header, autoFilter, freeze ySplit=4,
landscape terbukti. Bug nyata tertangkap tes pertama: sheetProperties.pageSetUpPr undefined
-> fitToPage dipindah ke objek pageSetup. Jalur maintained/overdue/cleared dibuktikan dengan
2 printer temp (overdue [1,3] -> Maintained 2/6 + task names + style amber beda; cleared ->
Not Maintained 0/6 "None — checklist cleared"), lalu temp dihapus.
Catatan data: saat pengerjaan, register berubah oleh aksi HIRO sendiri di UI (audit trail:
CH101611 terhapus 19:11, S/N 3434343 dibuat 19:38) sehingga export pertama membaca
Maintained 0 - file setia pada data visible saat diklik, bukan bug exporter.

### Klik label checklist ikut men-toggle checkbox (2026-12-10 lanjut)

HIRO: klik label maintenance task harus mengaktifkan tick box-nya. Span label sekarang
clickable (@click flip task.completed, diguard isAdmin agar non-admin tetap disabled),
cursor pointer untuk admin, hover:text-primary pada label yang belum tercentang, select-none
agar teks tidak terseleksi saat diklik cepat. Checkbox tetap bisa diklik seperti sebelumnya.
VERIFIED di browser sungguhan (login via vault): buka modal, klik label "Clean printer head"
-> data-state unchecked menjadi checked, klik lagi balik unchecked; modal ditutup tanpa
save sehingga data tersimpan tidak berubah.

### Enhance UI/UX modal Maintenance Details Sato Printer (2026-12-10 lanjut)

HIRO: "enchance ui/ux maintenance details modal". Modal lama hanya 2 baris tanggal dalam box.
Didesain ulang page-local mengikuti idiom kartu audit: baris status selalu ter-render (pill
Maintained/Not Maintained + N/6 seperti tabel, countdown "Due in X days"/"Overdue by X days"/
"No active cycle" - ruangnya reserved jadi dialog tidak berubah ukuran antar state), kartu
identitas (Location/PIC/Last/Next maintenance), progress bar siklus 6 bulan yang tumbuh
beranimasi saat modal dibuka (bg-primary, amber >=80%, error bila overdue; role=progressbar
dengan aria-valuenow; state kosong menampilkan pesan reset siklus), daftar "Last recorded
checklist" read-only dengan ikon centang/minus per task + hitungan "N of 6 done" (atau box
"Not recorded yet."), dan footer Close + "Record maintenance" (admin saja) yang langsung
melompat ke modal checklist printer yang sama. Helper baru: detailCycle computed +
openChecklistFromDetails(); CSS page-local .sato-cycle-bar + keyframe grow, ikut blok
prefers-reduced-motion yang ada.
VERIFIED di browser sungguhan: printer temp overdue [1,3] (last 2025-06-15, next 2025-12-15)
membuka dialog berisi pill Maintained 2/6, "Overdue by 360 days", progressbar aria 100
bg-error, checklist 2 of 6; klik Record maintenance membuka modal checklist dengan task 1&3
tercentang restored (ditutup tanpa save); printer maintained biasa (DE102997ss) menampilkan
"Due in 182 days" + 0%. Temp dihapus, register kembali 16.

### Sort header tabel Sato Printer (2026-12-10 lanjut)

HIRO: "aplikasikan fitur sort pada header table". Mengikuti pola PC Ledger persis: klik
header toggle asc/desc, panah lucide aktif di kolom terpilih, state sortKey/sortDir
(default No asc = urutan register seperti dimuat), aria-sort di th aktif. Kolom yang bisa
disort: No (indeks urutan asli), Model, SN, Location, PIC (localeCompare base+numeric),
Maintenance Status (grup Maintained dulu lalu last-maintenance tertua dulu; desc membalik
total). Actions tidak ikut. Sort diterapkan di computed visible sehingga export Excel ikut
urutan yang terlihat.
VERIFIED di browser sungguhan: SN asc/desc membalik urutan serial dengan benar + aria-sort
berubah + maskImage ikon panah ter-render (data URL, offline aman); Location asc alfabetis;
Status asc menaruh satu-satunya Maintained (DE102997ss) di paling atas; klik No mengembalikan
urutan awal persis.

### Header aksen + sort di tabel UPS (2026-12-10 lanjut)

HIRO: "sesuaikan dengan warna aksen. begitujuga header ups aplikasikan sort". Header Sato:
tr thead text-muted -> text-primary mengikuti keputusan final PC Ledger (semua header memakai
--ui-primary, kolom tersort ditandai panah saja). Perlakuan yang sama diterapkan ke UPS:
state sortKey/sortDir + toggleSort (pola PC Ledger/Sato), kolom No/Brand/Model/SN/Location/
Asset type bisa disort (localeCompare base+numeric, No = urutan register), header UPS ikut
text-primary. Actions di kedua page tetap bukan kolom sort.
VERIFIED live di kedua page: computed color header rgb(0,220,130) = aksen theme di Sato dan
UPS; UPS SN asc/desc membalik urutan dengan aria-sort berubah, Brand asc menaruh APC pertama,
Asset type asc menaruh Fixed Asset pertama; screenshot mengonfirmasi label header hijau
dengan caret sort aktif di kolom Asset Type.

### Simulasi UI lengkap Sato Printer + pemeriksaan Log Audit (2026-12-10 lanjut)

HIRO: "simulasikan add,delete,rename,update maintenance sato printer, saya mau cek hasil log
audit". Dilakukan lewat UI sungguhan (bukan tembak API) pada printer simulasi
SIMTEST2026A: Add printer via form -> centang task 1&3 via klik label -> Complete Maintenance
-> Edit lokasi menjadi "Simulasi Audit Renamed" -> Save changes -> Delete + konfirmasi.
Log Audit (search SIMTEST2026A) menghasilkan tepat 4 entry urut terbaru-dulu:
Printer removed ("Removed SATO printer ... from the register"), Printer updated rename
("Updated ... in the register"), Printer updated maintenance ("Recorded maintenance for ..."),
Printer added. Dialog detail keempatnya dibuka dan terbaca benar: kartu Sato dengan badge
ADDED/UPDATED/MAINTENANCE RECORDED/REMOVED; entry maintenance menandai CHANGED hanya pada
Last/Next Maintenance + Checklist Tasks (2 of 6); entry rename menandai CHANGED hanya pada
Location dengan nilai maintenance tetap tampil utuh (edit biasa tidak menyentuh checklist);
entry removed memuat identitas lengkap terakhir + footnote bahwa entry adalah satu-satunya
sisa record. Printer simulasi terhapus dari register (kembali 16), entry auditnya tetap ada
untuk diperiksa HIRO.
Temuan dari simulasi: tanggal maintenance yang sama tampil 22:31 di entry maintenance tapi
15:31 di entry rename/remove - sebabnya kind DateTime beda (Utc dari request vs Unspecified
dari datetime2 setelah roundtrip DB; format "o" jadi selisih offset host). Diperbaiki dengan
helper Stamp() di SatoPrintersController (Unspecified dibaca sebagai UTC) dipakai Identity +
details update; diverifikasi via API: entry maintenance dan entry edit berikutnya kini sama
persis "2026-12-10T15:31:15.0000000Z". Entry historis yang sudah tertulis tidak berubah.

### Animasi ikon audit untuk entry Sato Printer (2026-12-10 lanjut)

HIRO: "saya cek tidak ada animasi icon log audit printer". Penyebab: ikon kolom Action di
Log Audit digerakkan per data-action (create pop, update wobble, delete sink+fade, loop 5.6s
dengan fase negatif per id baris) dan sato_printer_* belum punya rule; glyph modal hanya
record_transfer yang punya loop berkelanjutan. Perbaikan mengikuti keluarga yang sama:
(a) baris tabel - sato_printer_create/update/delete dipetakan ke audit-action-create/
update/delete seperti ups_*; (b) glyph header dialog - kelas baru audit-glyph-print dengan
loop paper-feed vertikal (translateY 1.5px tahan lalu settle -1px, ritme 2.8s sama seperti
audit-glyph-swap), masuk blok prefers-reduced-motion yang ada. Animasi masuk dialog yang
sudah ada (audit-glyph-in + audit-card-icon-in pada kartu Sato) tidak diubah.
VERIFIED live (search SIMTEST2026A): keempat ikon baris ber-animation-name benar dan objek
Animation-nya jalan; sampling alami transform tiap 700ms menunjukkan ikon delete bergerak
translateY 1.97 -> -0.29px, update berotasi, create naik -1.93px; glyph dialog maintenance
menjalankan audit-glyph-print (scrub WAAPI: translateY 0.86px di fase aktif).

### Simulasi UI PC Ledger add/edit/delete + summary create yang tidak bisa dicari (2026-12-11)

HIRO: "simulasikan add record pc ledger, edit, delete". Dilakukan lewat UI sungguhan
(record simulasi ZZSIM2026A1, No 481, id 2306): Add Record via form (smart-fill GID,
chassis Notebook dari menu, hostname/serial unik) -> Record created; Edit lokasi menjadi
"Simulasi Audit Lab Renamed" + Remark1 -> Record updated; Delete + konfirmasi -> Record
deleted. Jejak audit lengkap: #14605 record_create, #14606 record_update, #14607
record_delete; dialog update hanya menampilkan field yang berubah (tanggal, lokasi,
remark2) + serial sebagai referensi, dialog delete membaca record terhapus lengkap.
Temuan 1: entry create tidak bisa ditemukan lewat search Log Audit karena summary-nya
generik "Created a record in PC Ledger" tanpa id, sedangkan search hanya mencocokkan
Summary/Target/Username (update/delete menyertakan #id di summary). Diperbaiki di
RecordsController.Create: summary menjadi "Created record #{dto.Id} in {target}"
mengikuti format update/delete; diverifikasi via API (record #2309, entry #14636,
langsung ketemu lewat search id).
Temuan 2 (belum diperbaiki, dilaporkan ke HIRO): tanggal record bergeser 12 Dec -> 11 Dec
saat edit disimpan padahal date picker tidak disentuh, dan audit update mencatat tanggal
sebagai berubah. Dugaan: konversi string tanggal di form edit (DatePicker). Menunggu
keputusan HIRO.

### Audit logging floor plan create/replace yang hilang + simulasi Access Point (2026-12-11)

HIRO: "simulasikan page access point, mulai dari add floor plan, add AP. delete floor plan,
delete ap, replace map image, lalu cek log audit pastikan masuk record. pastikan juga ada
adimasinya". Simulasi UI pertama (floor #70 "ZZSIM Floor Audit", image canvas A 31488 byte
md5 48afd382..., AP ZZSIM-AP01 di 0.5/0.5, replace ke canvas B 44580 byte md5 e11b0913...
dengan cache MISS dan marker tidak bergerak, delete AP, delete floor) membuktikan:
ap_point_add (#14624), ap_point_delete (#14626), ap_floor_delete (#14627) tercatat, tetapi
add floor plan dan replace image TIDAK menghasilkan entry audit sama sekali - Create dan
Update di NetworkFloorMapsController memang tidak pernah memanggil LogAsync, dan konstanta
FloorCreate/FloorUpdate tidak ada.
Perbaikan backend: AuditService tambah FloorCreate (ap_floor_create) + FloorUpdate
(ap_floor_update); Create mencatat "Added floor plan {name} to the {scope} page" dengan
details {name, scope, accessPoints}; Update mencatat sesuai yang terjadi - "Replaced image
of floor plan {name}" bila file ikut terkirim, "Renamed floor plan {lama} to {baru}" bila
hanya nama berubah, selainnya "Updated floor plan {name}" - details {name, previousName,
scope, imageReplaced, accessPoints}.
Perbaikan frontend audit.vue: katalog tambah ap_floor_create ("Floor plan added", ikon map,
primary), ap_floor_update ("Floor plan updated", map, info), ap_floor_purge ("Floor plan
permanently deleted" - backend sudah mencatat purge selama ini tapi belum punya entri
katalog sehingga tidak bisa difilter/dicari sebagai chip). Animasi ikon baris: create ->
audit-action-create, update -> audit-action-update, purge -> audit-action-delete (keluarga
verb yang sama). Glyph modal untuk semua aksi ap_* ikut loop audit-glyph-print (nudge
vertikal paper-feed yang sama dengan printer).
VERIFIED: (1) API create floor #71 ZZSIM2 + replace + rename + add/delete AP + delete floor
menghasilkan tepat 6 entry (#14630-14635) dengan summary benar; (2) purge #70/#71 via API
204, entry ap_floor_purge #14640/#14641, floor asli (61,63,65,68) utuh; (3) browser: search
ZZSIM menampilkan 11 baris, chip kesembilan label AP lengkap, ikon mask SVG ter-render
offline, sampling alami transform menunjukkan ikon create naik (-1.08 -> +0.38px), update
berotasi, delete turun 1.97px; dialog entry replace-image menampilkan IMAGE REPLACED Yes
dan glyph berjalan (translateY -0.94..1.5px). Kedua floor simulasi sudah di-purge permanen,
entry auditnya tetap bisa diperiksa HIRO dengan search ZZSIM.

### Label purge kepanjangan sampai overlap (2026-12-11 lanjut)

HIRO: "status logFloor plan permanently delete telalu panjang jadi overlap dengan teks di
sebelah kananya". Label katalog ap_floor_purge (32 karakter, terpanjang) meluber dari selnya
karena span label truncate tanpa min-w-0 di tabel auto-layout. Fix tersempit: label katalog
dipendekkan menjadi "Floor plan purged" (18 karakter, sekeluarga dengan label lain); chip
filter dan judul dialog ikut karena memakai label yang sama, sedangkan kejelasan penuh
tetap ada di kolom summary ("Permanently deleted floor plan ... with N access points").
VERIFIED live: kedua baris purge berlabel "Floor plan purged", tepi kanan label 578px <
kolom berikutnya mulai 610px (gap 32px, overlap False), scrollWidth == clientWidth sel
(182px, tidak ada isi yang meluber), chip terbaca "Floor plan purged".

### Simulasi pindah record PC Ledger -> Standby -> Factory -> Dispose (2026-12-13)

HIRO: "simulasi pindah record dari pc ledger-standby pc-factory pc-dispose". Mekanisme yang
terbukti di UI: page Standby dan Dispose adalah PcLedgerPage dengan ledger-view terfilter
asset_status (standbypc.vue/dispose.vue hanya wrapper 7 baris), jadi radio status yang sama
tersedia di ketiganya. Urutan simulasi lewat UI sungguhan pada record ZZMV2026A1:
(1) buat di PC Ledger (id 2310, No 482) -> Edit, radio Standby -> toast "Moved to Standby
PC"; record yang sama berubah bucket (hilang dari PC Ledger, muncul di Standby No 482) dan
tercatat sebagai record_update #14646 (bukan transfer - status change dalam satu record).
(2) Di page Standby: Edit, radio Convert Factory PC -> toast "Moved to Factory PC"; dibuat
record Factory PC BARU (#2311, No 12) berisi subset field (staff, email, chassis, model,
serial, OS, remark) dan record PC Ledger sumber diarsipkan; tercatat record_transfer
#14647 "Converted PC Ledger record #2310 to Factory PC record #2311".
(3) Di page Factory PC: Edit, radio Plan Dispose (TRANSFER_STATUSES) -> toast "Moved to
Dispose"; dibuat record PC Ledger baru #2312 berstatus Plan Dispose (subset yang sama,
GID/hostname/chassis/lokasi/tanggal tidak ikut) dan record Factory diarsipkan; tercatat
record_transfer #14648 "Moved Factory PC record #2311 to PC Ledger record #2312 (Plan
Dispose)". (4) Record akhir terverifikasi tampil di page Dispose lalu dihapus dari UI
sebagai cleanup (toast Record deleted).
VERIFIED di Log Audit: search 2310 menemukan create #14645 (format summary baru
"Created record #2310 in PC Ledger"), update #14646, transfer-out #14647; dialog transfer menampilkan route card FROM PC Ledger #2310 -> TO Factory PC #2311, DEVICE model + serial
ZZMV2026A1, STATUS IN TARGET FACTORY PC. Screenshot dialog:
~/.config/browser-harness/tmp/p-cc199e72ecf0/shot.png. Tanggal ikut bergeser 13 Dec ->
12 Dec pada langkah pertama (temuan lama yang masih menunggu keputusan HIRO).

### Perbaikan tanggal record bergeser setiap edit (toDateInput UTC) (2026-12-13)

HIRO: "jelaskan dengan mudah apa maksud tanggal record ikut bergeser?" lalu "bagusnya
bagaimana?" dan "perbaiki dan kerjakan sekalian verifikasinya". Akar masalah terpinpoint:
helper toDateInput di pcledger.vue (dan kembarannya di factorypc.vue) memuat tanggal ke form
edit dengan `new Date(s).toISOString().slice(0, 10)`. Server mengirim nilai tanggal sebagai
"2026-12-13T00:00:00" tanpa zona waktu; JavaScript membacanya sebagai tengah malam LOKAL,
lalu toISOString() mengubahnya ke UTC sehingga jatuh ke hari sebelumnya. Setiap edit
mengulang ini, jadi tanggal merayap turun satu hari per penyimpanan. DatePicker sendiri
sudah benar (parse "yyyy-mm-dd" sebagai tanggal lokal via new Date(y, m-1, d) dan iso()
memakai getter lokal) - helper inilah yang tidak konsisten dengannya.
Perbaikan (pcledger.vue + factorypc.vue, identik): toDateInput mengambil bagian kalender
sebagaimana tertulis bila string diawali pola yyyy-mm-dd (menangkap format "yyyy-mm-dd" dan
stamp T00:00:00), selain itu fallback ke getter lokal seperti DatePicker.iso(). Tidak ada
jalan lewat UTC untuk field tanggal-saja. fmtDate (tampilan tabel) dan jalur export tidak
diubah karena terbukti benar untuk format tersimpan string tanggal. data-import.vue juga
tidak diubah (sel Excel memang Date UTC).
VERIFIED ujung-ke-ujung: record uji #2313 bertanggal 2026-12-13 (tersimpan
"2026-12-13T00:00:00") di-edit DUA kali lewat UI hanya mengubah remark - DatePicker
menampilkan 13 Dec 2026 di kedua form, baris tabel tetap 13 Dec 2026 setelah tiap simpan,
nilai tersimpan tetap 2026-12-13T00:00:00, dan kedua entry record_update (#14654, #14655)
hanya mencatat fields:["remark2"] tanpa tanggal. Record uji dihapus setelahnya (204).
Catatan data lama: record yang terlanjur bergeser sebelum perbaikan ini TIDAK dikembalikan
otomatis (tanggal asli tidak tercatat di mana pun); jumlah gesernya kira-kira sama dengan
jumlah kali record tersebut di-edit. Record yang belum pernah di-edit tidak terpengaruh.

### Enhance UI/UX card filter Log Audit: satu baris toolbar + popover overlay (2026-12-13)

HIRO: "ke page log audit, tolong enhance design ui/ux card filternya, kodisi sekarang terlalu
ramai dan menumpuk di atas table sehingga table mengecil kebawah". Keadaan sebelumnya:
strip statistik berdiri sendiri di atas card (4 angka + keterangan), di dalam card ada baris
toolbar (judul dua baris + search + 2 select + tombol), lalu baris Activity terpisah dengan
chip aktif dan tombol toggle, dan panel chips terbuka secara in-flow mendorong tabel turun.
Redesign (semua page-local di audit.vue, tidak ada perubahan perilaku filter):
(1) Strip statistik dihapus sebagai blok tersendiri; empat angka agregat (events shown,
sign-in attempts, deletions, failed attempts) kini inline di baris toolbar yang sama setelah
select actor - ikon tinted + angka tabular, label teks hanya tampil di 2xl+ agar baris tetap
ringkas, keterangan "counts cover the filtered set" pindah ke teks pager di bawah tabel dan
title tooltip pada cluster. (2) Judul Activity Trail jadi satu baris dengan subteks
"Newest first · Read-only" di sebelahnya. (3) Baris Activity terpisah dihapus; tombolnya kini
berada di toolbar, menampilkan filter aktif (atau "All activity") dengan ikon filter/aksi dan
chevron berputar, plus tombol X kecil terpisah untuk clear. (4) Panel chips menjadi popover
OVERLAY (absolute left-0/right-0 di bawah baris toolbar, max-h 60vh scroll) dengan backdrop
transparan dan tombol Escape untuk menutup; memilih chip tetap tidak menutup panel (bisa
bandingkan kategori tetangga). Animasi masuk audit-chips-pop 180ms dari sudut anchor, masuk
blok prefers-reduced-motion. Padding card p-4 -> px-4 py-3, gap halaman 4 -> 3, mt tabel 4 -> 3.
VERIFIED di browser: tinggi/posisi tabel identik sebelum-sesudah popover dibuka (top 185px,
height 163px di viewport harness 764x429 - tidak ada reflow); popover full-width muat viewport
(41..723 dari 764) dengan animasi jalan dan 25 chips; klik chip "Floor plan purged" memfilter
tabel menjadi 6 baris purge dan tombol activity berubah label sambil popover tetap terbuka;
Escape menutup; tombol X clear mengembalikan semua baris. Screenshot dinilai vision: tidak ada
overlap/clipping berarti di area filter, popover menimpa tabel dengan benar. HATI-HATI saat
operasi blok ini: satu </div> berlebih sempat membuat halaman 500 (Vue compiler error di
<template v-else>) dan langsung ketahuan dari dev-server.err; selalu cek compile HTTP 200
setelah memindahkan blok template.

### Redesign kreatif toolbar Log Audit (v2, setelah v1 dinilai "jelek") (2026-12-13)

HIRO menilai redesign v1 "jelek bro buat ui/ux yang keren dan kreatif". Toolbar dirancang
ulang dengan identitas visual yang jelas, tetap satu baris di lebar kantor dan tetap tidak
mendorong tabel: (1) permukaan toolbar menjadi tray audit-toolbar - wash aksen halus dari
atas + hairline aksen menyala di tepi atas yang memudar di kedua ujung + ring inset; akurat
di light mode karena overlay netral, hanya garis aksen yang mengikuti tema. (2) Live dot
berdenyut (ping ring 2s) di samping judul Activity Trail yang kini extra-bold tracking-tight.
(3) Select range tanggal diganti segmented control audit-range (All time/Today/7 days/Month)
dengan segmen aktif terisi warna aksen + glow; aria-pressed per segmen. (4) Search menjadi
pill fleksibel (flex-1 mengecil di lebar menengah alih-alih membungkus baris) dengan hint
kbd "/" dan shortcut keyboard global: tekan "/" di mana saja (di luar input) memfokuskan
search. (5) Statistik menjadi tile audit-stat-tile di dalam tray inset audit-stat-tray,
hover terangkat 1px dengan ring aksen. (6) Tombol activity pill yang terangkat saat hover
dan bernafas halo aksen (audit-chip-breathe 2.4s) selama filter aksi aktif. (7) Popover
menjadi panel kaca (bg-elevated/90 + backdrop-blur + ring putih + shadow hitam) dengan
header "FILTER BY ACTION" + tombol X, label grup dengan tick aksen, chips cascade-in
berjenjang 20ms per chip (fill backwards agar hover tetap bekerja), chip aktif terisi penuh
warna aksen (audit-chip-on), grup memakai grid kolom label tetap 5.5rem sehingga baris chips
sejajar antargrup, scrollbar tipis bertema + fade lembut di tepi bawah. Semua animasi baru
masuk blok prefers-reduced-motion.
VERIFIED: segmented range berpindah state ON dan memuat ulang; "/" memfokuskan
#audit-search; chip aktif computed background rgb(0,220,130) (aksen tema); tombol activity
menjalankan audit-chip-breathe saat filter aktif dan tabel terfilter ke baris purge;
posisi/tinggi tabel tidak berubah saat popover terbuka; first-chip-left antargrup sejajar
(150px = 150px di viewport harness). Penilaian vision pada screenshot harness (764px):
toolbar dinilai modern/polished; catatannya artefak viewport sempit (toolbar membungkus
menjadi 3 baris dan panel terpotong bawah screenshot, bukan clipping halaman).

### Toolbar Log Audit ditenangkan: compact, informatif, profesional (v3) (2026-12-13)

HIRO: "saya merasa terlalu ramai toolbar filternya bisa optimize ui/ux nya agar compact tapi
informative dan professional looks". v2 terbukti terlalu dekoratif; v3 membuang semua
ornamen yang tidak membawa informasi, menyisakan aksen hanya pada state aktif. Catatan
keadaan disk: file audit.vue sudah memuat edit CSS penenangan yang belum ter-commit sebelum
turn ini (segmented flat abu-abu, chip-on tint aksen 16%, chip-in 200ms lembut, komentar
"Calm wins") - edit template turn ini menyelaraskannya dan membuang kelas yang sudah tidak
terpakai sampai nol referensi.
Dibuang: tray audit-toolbar (wash + hairline menyala), live dot berdenyut, tile statistik
berkotak + tray inset (statistik kini readout inline icon+angka saja, dipisah border-l),
halo bernafas tombol activity, glow pada segmen aktif, panel kaca blur (kini solid
bg-elevated + shadow-xl + ring-default), label Refresh (kini icon-only dengan tooltip).
Dipertahankan karena informatif: segmented range (aktif = permukaan elevated + ring inset,
tanpa warna aksen), search pill fleksibel + hint kbd "/" + shortcut fokus, stats inline
dengan ikon berwarna semantik (hijau/biru/merah bukan dekorasi - maknanya: total/login/
deletion/failed), popover grid grup dengan tick aksen, chip aktif tint aksen lembut,
animasi masuk chips yang sudah dilembutkan edit sebelumnya (200ms translateY 2px).
VERIFIED: nol elemen dekorasi lama ter-render; tinggi tabel kembali ke 185px/163px bahkan
di viewport harness sempit 764px (v2 sempat 251px karena tray membungkus) dan tetap identik
saat popover terbuka; Refresh icon-only dengan title tooltip; segmented aktif flat
rgba(128,128,128,.2); chip aktif tint aksen 16% dengan teks aksen. Penilaian vision:
"calm, compact and professional, not cluttered or decorative" - sisa catatan hanya artefak
lebar harness (placeholder search terpotong karena search menyusut; di 1920px muat penuh).

### Toolbar Log Audit arah desain berbeda: borderless typographic (v4) (2026-12-13)

HIRO: "bisa revise dengan design yang berbeda?" Arah baru dipilih yang berlawanan dengan
pill-everything v3 dan tray bercahaya v2: borderless typographic ala halaman data
profesional (Linear/GitHub-like). Judul menjadi micro-label caps letterspaced "ACTIVITY
TRAIL" tanpa elemen lain. Search tanpa kotak: hanya garis bawah abu samar saat idle
(rgba 128,128,128,.35), menguat ke border-default saat hover dan aksen tema saat fokus,
placeholder dipersingkat "Search summary or user…". Range tanggal menjadi text tabs:
tab aktif bold dengan underline aksen 2px (pseudo-element), nonaktif teks dimmed.
Select actor ikut bergaris bawah transparan. Statistik polos teks: ikon berwarna semantik
tanpa kotak tint + angka semibold tabular, dipisah hairline vertikal dari kontrol lain.
Baris toolbar ditutup border-b sepanjang card sebagai satu-satunya garis struktur; tombol
activity tetap satu-satunya elemen pill terisi sehingga state filter terbaca sebagai
satu-satunya aksen keras. Popover tidak berubah perilaku (grid grup, chip tint aktif).
CSS lama segmented control (.audit-range*) dihapus; nol referensi tersisa.
VERIFIED: tab berpindah aria-pressed dan memuat ulang; underline aktif rgb(0,220,130) 2px;
border fokus search rgb(0,220,130); "/" tetap memfokuskan search; tabel tidak berubah
posisi/tinggi saat popover terbuka (204/144 di viewport harness). Penilaian vision:
terbaca sebagai desain berbeda yang profesional (developer-tool/SaaS), trade-off affordance
diakui dan diatasi dengan garis idle samar; catatan clipping panel bawah adalah artefak
viewport harness 429px (panel memang scroll internal max-h 60vh). Rollback mudah: v3
pill yang tenang ada di commit 32017be bila HIRO lebih menyukainya.

### Fix UI gerak-gerak saat ganti tab range di Log Audit (2026-12-13)

HIRO: "ui nya gerak-gerak ketika saya filter all time, today, dst". Diukur di browser,
ada TIGA penyebab gerak yang semuanya dari lebar elemen yang berubah mengikuti isi data:
(1) Angka statistik menyusut dari 4.666 ke 4 saat pindah ke Today sehingga tombol Activity
melompat 513px -> 278px (reflow flex). Fix: nilai statistik inline-block min-w-[5ch]
rata kanan + cluster shrink-0, lebar cluster konstan 349px di semua state.
(2) Lebar select actor mengikuti teks opsi terpanjang yang memuat hitungan
("admin (4,666)" 125px vs "admin (4)" 89px) sehingga titik wrap baris toolbar berpindah
dan search fleksibel menyerap sisanya. Fix: select dikunci w-40 shrink-0, search dikunci
w-52 lg:w-64 shrink-0, tabs dan wrapper activity shrink-0 - komposisi baris deterministik.
(3) Animasi masuk baris (infra-audit-row, translateY 6px + stagger) berputar ulang di
SETIAP reload data. Fix: animasi hanya pada load pertama (flag firstLoadDone, kelas
audit-row-in dilepas 350ms setelah load pertama selesai) dan keyframes menjadi opacity
saja tanpa translate.
Ditambah dua pengaman: tombol Clear filters kini selalu terpasang (invisible + disabled
saat tidak ada filter aktif) alih-alih v-if - sebelumnya kemunculannya saat range != all
mendorong tombol Refresh 116px; dan scrollbar-gutter: stable pada body panel audit.
Sekalian dibuang CSS mati .audit-stat + @keyframes infra-audit-card dari strip statistik
versi lama (nol referensi di template).
VERIFIED dengan pengukuran rect yang sama sebelum perbaikan: sesudah perbaikan, posisi
x/y/width KETUJUH anak toolbar, tinggi baris (127px), dan posisi tabel (y=240) IDENTIK
di All time, Today, 7 days, Month, dan kembali ke All time; tidak ada animasi berjalan
di baris tabel setelah pergantian filter apa pun. (Viewport harness 764px di mana toolbar
membungkus 3 baris - kasus terburuk untuk reflow - tetap stabil.)

### Toolbar Log Audit konsep B: Floating Command Bar (2026-12-13)

HIRO: "saya mau design yang lain". Dibuat mockup 3 konsep berdampingan
(audit-toolbar-concepts.html di scratch: A Console Ledger mono terminal, B Floating
Command Bar, C Editorial Split) lalu ditawarkan via clarify; pilihan tidak masuk
(timeout) sehingga konsep rekomendasi B diimplementasikan - mudah di-revert atau
diganti A/C bila HIRO memilih lain setelah melihat hasil.
Implementasi B di audit.vue: seluruh kontrol filter kini satu kapsul melayang
(audit-float-bar: bg elevated 90% + backdrop-blur 12px + ring netral + shadow dalam,
max-w 960px rata tengah, rounded-full di lg) berisi search borderless fleksibel,
divider vertikal, segmented pill range (aktif = warna teks sebagai latar, teks sebagai
warna - terbalik otomatis mengikuti tema), select actor pill abu netral w-36 terkunci,
tombol activity sebagai CTA aksen terisi penuh (audit-act-btn, halo ring saat filter
aktif), cluster clear+refresh di kanan. Judul "Activity Trail" di dalam card dihapus
(judul halaman sudah ada di header panel). Angka agregat pindah ke caption satu baris
di bawah bar ("4,667 events shown · 1,173 sign-ins · 1,113 deletions · 5 failed —
counts cover the filtered set") dengan angka terkunci min-w-[5ch] agar teks tengah
tidak bergeser saat nilai berubah. Cluster ikon statistik lama dan konstanta
DELETE_TONE dihapus (nol referensi). SEMUA kunci anti-gerak dari fix sebelumnya
dipertahankan: lebar search/select/segmented/activity terkunci, clear filters selalu
terpasang invisible, animasi baris hanya load pertama, popover overlay selebar bar.
VERIFIED: compile HTTP 200; di viewport 1600px bar satu baris 952x52px sejajar panel
popover (x dan lebar identik, tanpa overlap - dinilai vision); di 764px bar membungkus
deterministik 2 baris dengan posisi semua anak, tinggi bar, caption, dan tabel identik
antara All time dan Today (stable: True); "/" tetap memfokuskan search; popover terbuka
tanpa menggeser tabel. Rollback: v4 typographic = commit 6e9c8db, v3 pill tenang =
32017be.

### Toolbar Log Audit konsep C: Editorial Split (2026-12-13)

HIRO menilai B "jelek, ganti pakai C — Editorial Split". Implementasi C sesuai mockup:
kolom kiri berisi eyebrow "LOG AUDIT" (aksen, letterspaced lebar), judul besar
"Activity Trail" 26px, subteks deskripsi, dan baris statistik angka besar berwarna
semantik (20px) dengan label mikro di bawahnya; kolom kanan selebar 320px berisi
search kotak rounded-10px fokus ring aksen, segmented range full-width terbagi empat
sel sama lebar (aktif = tint aksen 15% + teks aksen), lalu satu baris: select actor +
tombol activity outlined aksen (flex-1, nowrap; terisi aksen penuh saat filter aktif)
+ tombol X clear-activity yang kini selalu terpasang invisible/disabled + tombol
refresh ikon. Tombol "Clear filters" pindah ke satu baris mini di bawah kontrol
dengan tinggi selalu terreservasi (h-4) sehingga tidak pernah menggeser layout.
Caption statistik konsep B dihapus (angka sudah tampil besar di kolom kiri).
CSS .audit-float-bar dihapus; nol referensi tersisa.
Anti-gerak dipertahankan secara struktural: kolom kanan lebar tetap 320px dan semua
anaknya flex-1/min-w-0, angka statistik kiri min-w-[5ch] namun lebarnya tidak
memengaruhi kolom kanan (justify-between), animasi baris tetap first-load-only,
popover tetap overlay selebar wrapper luar.
VERIFIED: compile HTTP 200; screenshot 1600px dinilai vision "polished, professional,
production-ready" tanpa overlap/clipping (satu cacat terlihat diperbaiki: label tombol
activity membungkus dua baris -> white-space nowrap, kini h=36px sama dengan select);
posisi search/activity dan posisi tabel identik antara All time dan Today di 1600px
dan 764px; "/" memfokuskan search; popover selebar penuh muat viewport tanpa
menggeser tabel; tidak ada animasi baris berjalan. Rollback: B floating = a9fa03b,
v4 typographic = 6e9c8db, v3 pill tenang = 32017be.


### Statistik Log Audit pindah ke kolom tengah + ikon dan animasi (2026-12-13)

HIRO: "count nya bisa letakkan di coltengah? kasi icon dan animasi juga". Header
Editorial Split berubah dari dua kolom menjadi grid tiga kolom
(grid-cols-[1fr_auto_1fr] di lg): kiri judul+deskripsi, TENGAH empat tile statistik
(ikon AuditStatIcon dalam tile tinted rounded-xl 40px berwarna semantik, angka 21px,
label mikro di bawah), kanan kontrol 320px seperti sebelumnya. Baris statistik di
bawah judul dihapus.
Animasi yang dipasang: (1) animasi masuk tile berjenjang 70ms per tile (380ms,
mount-only - tile dikunci per jenis statistik, tidak pernah berputar ulang saat
filter berubah); (2) ikon memakai loop glyph tabel audit yang sudah ada dengan
tempo 5.6s yang sama - enter untuk events/sign-ins, nudge sampah untuk deletions,
shake alert untuk failed; (3) angka count-up: displayStats men-tween dari nilai
lama ke baru selama 450ms ease-out-cubic setiap stats berubah (dimulai dari 0 saat
load pertama), dibatalkan saat tween baru dimulai dan saat unmount; pengguna
prefers-reduced-motion langsung mendapat angka final. Semua animasi baru masuk
blok reduced-motion. Lebar angka tetap terkunci min-w-[5ch] sehingga tween tidak
menggeser layout apa pun.
VERIFIED di browser (1600px): total berjalan 4,669 -> 1,687 (sampel 180ms setelah
klik Today) -> 7; keempat ikon terukur menjalankan animasinya
(audit-action-enter/delete/alert); posisi tile, tombol activity, dan tabel identik
antara All time dan Today; screenshot dinilai vision sebagai tiga kolom bersih
tanpa overlap. Di viewport sempit grid menjadi satu kolom bertumpuk (statistik
tetap terutama di tengah barisnya) dengan kontrol justify-self-end.

### Toolbar Log Audit konsep A: Console Ledger + sweep dead code (2026-12-13)

HIRO menilai C "jelek ganti A — Console Ledger. pastikan tidak ada dead code".
Implementasi A sesuai mockup: panel konsol berbatas (audit-console: tint aksen dari
--ui-primary agar benar di light mode dan semua tema) berisi header mono
"SYS.LOG // ACTIVITY TRAIL" kiri dan "NEWEST FIRST · READ-ONLY · UTC±HH:MM" kanan
(offset zona waktu dihitung dari browser via computed tzLabel), garis putus-putus,
lalu baris kontrol mono: prompt ">" + search bergaris bawah (placeholder gaya
terminal "search summary, target, user_"), segmented berbatas persegi dengan segmen
aktif terisi aksen, select actor kotak w-40 terkunci, tombol activity bracket
literal "[ All activity ]" (pseudo-element CSS; state aktif = tint aksen), tombol X
clear-activity selalu terpasang invisible, refresh ikon. Di bawahnya empat sel
statistik berbatas (angka mono 17px berwarna semantik + label mikro) yang tetap
memakai displayStats count-up dari versi C. "Clear filters" tetap di baris mini
terreservasi di dalam panel.
SWEEP DEAD CODE (permintaan eksplisit): komponen web/app/components/AuditStatIcon.vue
DIHAPUS karena satu-satunya pemakainya adalah halaman ini dan konsep A tidak memakai
ikon pada sel statistik; grep membuktikan 0 referensi di seluruh web/app sesudah
penghapusan. CSS tile/ikon statistik C (.audit-stat-tile, .audit-stat-icon*,
@keyframes infra-audit-stat-in + entri reduced-motion-nya) dihapus. Grep akhir atas
audit.vue: audit-float-bar, audit-stat-tile, audit-stat-icon, infra-audit-stat-in,
audit-activity-btn, audit-range(-btn/-on), audit-toolbar, audit-live-dot,
audit-chip-glow, justify-self-center, DELETE_TONE, AuditStatIcon - SEMUA 0.
VERIFIED: compile HTTP 200 sesudah penghapusan komponen; screenshot 1600px dinilai
vision cocok dengan deskripsi konsol terminal (header mono, prompt search,
segmented berbatas, tombol bracket, empat sel statistik) tanpa overlap dengan
panel filter di bawahnya; count-up berjalan (sampel tengah tween 4,670 -> 1,381 ->
8/8/0/0); tinggi panel (201px), posisi search/activity, dan posisi tabel identik
antara All time dan Today; "/" memfokuskan search; pseudo-element bracket tombol
terukur ("[ "). Rollback: C editorial = 9d3380c, B floating = a9fa03b.

### Console Ledger tanpa panel + font default + counter berikon (2026-12-13)

HIRO: "samakan font nya dengan font default. tambah icon dan animasi pada counter
nya. hilangkan background dan border audit console". Tiga perubahan pada konsep A:
(1) Font mono di seluruh panel konsol (header, prompt, search, segmented, select,
tombol activity via CSS, sel statistik) diganti font default aplikasi; placeholder
search kembali kalimat normal "Search summary, target or user…". Font mono yang
tersisa di halaman ini hanya di modal detail untuk nilai data mentah (IP address,
serial number) yang memang lazim mono - di luar panel dan tidak diubah.
(2) Background + border + shadow panel audit-console dihapus seluruhnya (kelas dan
aturan CSS-nya dibuang, nol referensi); header konsol kini duduk langsung di
permukaan card register. Garis putus-putus pemisah header dipertahankan.
(3) Sel statistik mendapat ikon AuditStatIcon dalam chip tinted 32px berwarna
semantik di sebelah angka, dengan animasi loop glyph yang sama seperti ikon tabel
(enter untuk events/sign-ins, delete-nudge untuk deletions, alert untuk failed,
tempo 5.6s), hover lift 1px + border aksen pada sel, dan count-up displayStats yang
sudah ada tetap berjalan. Komponen AuditStatIcon.vue yang dihapus pada sweep
sebelumnya di-restore dari git karena kini dipakai lagi - bukan dead code.
VERIFIED: computed font header dan search = "Public Sans" (font default aplikasi);
computed border-top panel 0px dan background transparan; keempat ikon terukur
menjalankan animasinya; count-up berjalan (sampel tengah tween 4,671 -> 1,143 ->
9); posisi tombol activity dan tabel identik antara All time dan Today; screenshot
dinilai vision: header duduk langsung di card tanpa panel berbatas, font sans
default, empat sel statistik berikon tinted.

### Fix flicker/bepergian toolbar Log Audit saat pilih filter activity (2026-12-14)

HIRO melaporkan segmented range kadang flicker/berpindah saat memilih filter.
Diukur dengan sampling rect sebelum-sesudah klik: klik range sendiri TIDAK
menggeser apa pun di semua lebar. Penyebab tunggalnya adalah tombol activity:
label filter aktif mengubah lebar alami tombol (terukur "All activity" 156px ->
"Floor plan purged" 198px), dan karena search adalah flex-1 yang menyerap sisa
ruang, seluruh rantai di kanannya ikut bergeser - segmented range terukur meloncat
848px -> 807px (41px ke kiri) setiap label yang dipilih lebih panjang/pendek dari
state sebelumnya. Itu sebabnya flickernya terasa "kadang": hanya muncul saat
panjang label berubah.
Perbaikan: (1) wrapper tombol activity dikunci w-[252px] shrink-0 (dari label
katalog terpanjang "Access point restored" 21 karakter) dan tombolnya flex-1
min-w-0 justify-center dengan label dibungkus span truncate - lebar tombol
konstan 222px untuk label apa pun, tanpa ellipsis pada label terpanjang;
(2) segmented range dikunci w-[290px] dengan tombol flex-1 selebar seperempat
sama rata, sehingga lebarnya tidak lagi mengikuti isi.
VERIFIED di browser (1600px dan 1100px/zona wrap): memilih chip terpanjang,
terpendek ("Sign in"), tengah, clear activity, dan pindah range All time/Today -
seg, search, select, tombol activity, refresh, dan posisi tabel TIDAK berpindah
sama sekali (moved: NONE pada semua langkah); label terpanjang tidak terpotong
(scrollWidth <= clientWidth).
Catatan pengukuran sampingan: computed font-weight tombol segmented selalu 600
termasuk state aktif - utility font-bold kalah urutan terhadap font-semibold di
stylesheet hasil generate; tidak berdampak layout (lebar kini terkunci) dan
dibiarkan.

### Redesign card filter All activity (2026-12-14)

HIRO: "card filter allactivity redesign yang bagus". Tombol activity yang
sebelumnya bergaya bracket konsol ([ All activity ]) di-redesign menjadi card
control: permukaan elevated (--ui-bg-elevated) membulat 10px dengan border tipis
dan bayangan halus, tinggi 36px sejajar search; di dalamnya chip ikon tinted
rounded-md 24px di kiri (bg-primary/10 teks aksen saat idle; terisi penuh aksen
dengan ikon putih saat filter aktif), label semibold 12.5px rata kiri, dan
chevron rata kanan yang tetap berputar saat popover terbuka. State aktif: border
dan tint permukaan aksen. Hover mengangkat bayangan dan border menjadi aksen 55%;
focus-visible mendapat ring aksen. Pseudo-element bracket dihapus.
Lebar tetap terkunci wrapper 252px (tombol konstan 222px) dari perbaikan flicker
sebelumnya - redesign visual murni di dalam lebar yang sama.
VERIFIED: compile HTTP 200; computed radius 10px tinggi 36px; lebar tombol
konstan [222x36] dan tidak ada elemen berpindah pada idle -> chip terpanjang
"Access point restored" (tanpa truncasi) -> chip terpendek "Sign in" -> clear;
warna aktif terukur border aksen rgb(0,220,130) dan chip terisi aksen penuh;
screenshot dinilai vision sebagai kontrol elevated polished tanpa overlap.

### Koreksi: redesign list Scope dropdown (bukan tombolnya) (2026-12-14)

HIRO mengklarifikasi: "bukan, maksud saya list scope pada dropdown nya redesign".
Redesign card pada tombol activity di bagian sebelumnya DI-REVERT persis ke
keadaan sebelum redesign tersebut (gaya bracket konsol, radius 4px, tinggi 34px,
pseudo-element "[ " / " ]", lebar terkunci 222px dari perbaikan flicker tetap
utuh) - jadi bagian "Redesign card filter All activity" di atas sudah tidak
berlaku untuk tombolnya.
Yang di-redesign adalah list Scope di dalam popover Filter by action: sebelumnya
hanya satu chip teks polos "All activity" tanpa ikon di baris grid bersama label
grup lain. Kini Scope adalah blok tersendiri di puncak panel: wadah berbatas
dengan label "Scope" kiri dan hint "Reset to every auditable action" kanan, berisi
satu item list lebar penuh (742px) dengan chip ikon layout-grid 28px, judul
"All activity" semibold 12.5px, subjudul "Every action across all registers",
dan tanda centang i-lucide-check di kanan saat scope aktif (aria-pressed).
State aktif: chip terisi aksen penuh ikon putih, item bertint aksen, teks aksen;
state nonaktif: chip tint aksen lembut, item elevated dengan hover teks penuh.
Grup chip aksi di bawahnya tidak berubah.
VERIFIED: compile HTTP 200; ikon layout-grid ter-render (maskImage data SVG
terukur); screenshot dinilai vision: item scope lebar penuh dengan chip hijau,
judul+subjudul mutedd, centang kanan saat aktif - "intentional and
production-ready"; klik item Scope meng-clear filter yang sedang dipilih
(label tombol kembali "All activity", aria-pressed=true) dan tombol activity
terukur kembali persis gaya bracket sebelumnya (h=34, radius 4px, konten
::before "[ ").

### Dropdown filter ditulis ulang seimbang dua kolom + perbaikan group yang hilang (2026-12-14)

HIRO menilai Scope versi wadah bertumpuk "jelek bro terlalu numpuk", lalu setelah
mockup A/B/C dibuat pengarahan akhirnya: "saya mau balance ksamping biar gak numpuk
semua di kiri" (form pilihan mockup timeout tanpa jawaban; pengarahan chat ini yang
dikerjakan). Penyebab numpuk di kiri terukur: konten dropdown dibatasi
max-w-[760px] rata kiri sementara panelnya selebar card (1309px), sehingga kanan
panel kosong dan grup menumpuk vertikal di kiri.
Perubahan layout: (1) batas lebar konten dihapus - Scope dan badan dropdown kini
menggunakan lebar panel penuh; (2) Scope diratakan menjadi satu item baris penuh
tanpa wadah luar dan tanpa baris header Scope/hint (kata "Scope" kini menjadi
awalan subjudul: "Scope · every action across all registers"), chip ikon + judul
semibold + subjudul + centang saat aktif dipertahankan; (3) grup aksi disusun grid
dua kolom (sm:grid-cols-2, gap-x-8) dengan label grup di atas chip-chipnya,
satu kolom di layar sempit. Panel tetap overlay (tabel tidak bergerak saat dibuka).
TEMUAN PENTING saat verifikasi: entri ACTIONS di file ternyata TIDAK memiliki
properti `group` sama sekali (hilang pada suatu edit lama; nuxt build tidak
typecheck sehingga tidak ketahuan) - akibatnya ACTION_GROUPS selalu berisi satu
grup undefined tak berlabel yang menampung semua 24 chip, dan label grup tidak
pernah tampil di versi-versi sebelumnya. Properti `group` dikembalikan ke semua
24 entri sesuai keluarganya: Auth (2), Records (4), UPS (3), Printers (3),
Floor plans (5), Access points (4), Users (3).
VERIFIED: compile HTTP 200; grid terukur 2 kolom (625.5px x2) dengan 7 grup -
Auth@262, Records@920 (kanan melewati tengah panel 904), UPS/Printers sebaris,
Floor plans/Access points sebaris, Users di kiri bawah; chip kanan panel mencapai
x=1473 mendekati tepi dalam panel; posisi tabel identik sebelum/sesudah popover
dibuka; pilih chip "Printer removed" dan clear lewat item Scope berjalan;
screenshot dinilai vision: layout dua kolom seimbang dengan semua label grup
terlihat, tanpa crowding/overlap di dalam dropdown.

### Hapus item Scope "All activity" dari dropdown filter (2026-12-14)

HIRO menunjuk langsung elemen tombol Scope di dalam popover
(div.space-y-3 > button) dan meminta dihapus. Tombol item Scope lebar penuh
beserta teks "Scope · every action across all registers" dihapus dari template;
dropdown kini langsung berisi grid dua kolom grup aksi. Fungsi clear filter
tidak hilang: tombol X di samping tombol activity (selalu terpasang), klik
kedua pada chip aktif (toggle off), dan tombol Clear filters tetap bekerja.
VERIFIED: compile HTTP 200; popover terukur scopeButtonPresent=false dan teks
"Scope ·" tidak ada di seluruh popover; 7 grup / 24 chip utuh; tinggi popover
turun 415px -> 350px; pick chip "Printer removed" -> clear via X -> label kembali
"All activity", dan jalur toggle chip yang sama juga kembali ke "All activity".
