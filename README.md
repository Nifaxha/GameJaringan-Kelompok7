# Runtime Error — 2D Asymmetric Co-op Multiplayer Game

**Mata Kuliah:** Pemrograman Game Jaringan  
**Kelompok:** Kelompok 07  
**Judul Video Demo:** `[NetworkGame_FINAL] - Kelompok 07 - Runtime Error`  
**Link Video Demo Final Project:** 👉 **[Tonton Video Demo Final Project di Sini] https://drive.google.com/file/d/1AY96Aa8X5V0AJ7ICqR8gfZfRyfKkWZrk/view?usp=sharing**

---

## 👥 Anggota Tim & Pembagian Tugas

| Nama Lengkap                    | NRP          | Peran & Tanggung Jawab                                                                                                                                                                                      |
| :------------------------------ | :----------- | :---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| **Dwi Haris Riza Darmawan**     | `5224600086` | **UI & System Integrator** — Merancang antarmuka pengguna (_Login_, _Main Menu_, _Game Over_, _Leaderboard_), _prefab_ papan peringkat, serta manajemen alur perpindahan antar-_scene_.                     |
| **Nixon Grady Tinambunan**      | `5224600080` | **Networking & Gameplay Lead** — Mengimplementasikan sinkronisasi _multiplayer real-time_ (UDP), isolasi kontrol (`IsOwner`), serta mekanik asimetris menggunakan Unity Netcode for GameObjects (NGO).      |
| **Adriel Cornelius Sosa Salle** | `5224600065` | **Backend API & Database Developer** — Mengembangkan _Backend REST API_ menggunakan Node.js dan Express, merancang skema _database_ SQLite, serta mengintegrasikan autentikasi dan manajemen skor ke Unity. |

---

## 🎮 Deskripsi Permainan

**Runtime Error** adalah game _2D asymmetric co-op multiplayer puzzle sidescroller_ untuk dua pemain yang harus bekerja sama menembus fasilitas digital sebelum **System Overload Timer** (300 detik / 5 menit) habis:

- **The Operator (Host):** Mengendalikan layar terminal bergaya CMD untuk memantau posisi jebakan tersembunyi (_laser_ dan _gate_) serta mengetikkan perintah peretasan untuk membantu rekan satu tim:
  - `erase the laser` — Menghapus rintangan laser berbahaya di jalur _Runner_.
  - `open gate` — Membuka gerbang besi yang menghalangi jalan.
  - `spawn platform` — Memunculkan pijakan hologram pada jurang di zona aktif _Runner_.
- **The Runner (Client):** Bergerak melintasi rintangan menuju titik **Mainframe** di setiap level dengan panduan informasi dan bantuan akses dari _Operator_.

---

## 🏗️ Arsitektur Komunikasi Dual-Channel

Game ini menerapkan dua jalur komunikasi terpisah agar sesi permainan tetap responsif sekaligus menjamin penyimpanan data yang aman dan permanen:

1. **Real-Time Gameplay Channel (UDP — Unity Netcode for GameObjects):**
   - Menangani sinkronisasi posisi pemain (`NetworkTransform`), hitungan mundur waktu dan status _platform_ (`NetworkVariable`), serta eksekusi perintah terminal dan efek audio (`ServerRpc` & `ClientRpc`).
2. **Persistent Data Channel (HTTP/REST API — Node.js + Express + SQLite):**
   - Menangani registrasi dan autentikasi akun (`POST /api/register`, `POST /api/login`), penyimpanan skor akhir pertandingan (`POST /api/score/save`), pengambilan rekor tertinggi pribadi (`GET /api/score/highscore/:userId`), serta peringkat global (`GET /api/leaderboard`).

---

## 📂 Struktur Direktori Repositori

```text
GameJaringan-Kelompok7/
├── Assets/
│   └── Game Beneran/
│       ├── Animations/          # Animator & klip animasi Player, Laser, dan Gate
│       ├── Asset/               # Aset visual 2D & UI
│       ├── Prefab/              # Player.prefab & LeaderboardItemPrefab.prefab
│       ├── SFX/                 # Efek suara langkah, lompat, ketikan, dan terminal
│       ├── Scenes/              # Login, Main Menu, Gameplay, Gameplay_Level2, Gameplay_Level3
│       └── Scripts/
│           ├── Auth/            # AuthManager.cs
│           ├── Backend/         # AuthDTO, ScoreDTO.cs, LeaderboardDTO.cs
│           ├── Camera/          # CameraFollow.cs
│           ├── Game/            # TermiinalManager.cs, TerminalScanner.cs, HologramPlatform.cs, Mainframe.cs, AsymmetricObstacle.cs
│           ├── Game Manager/    # GameManager.cs, GameOverUI.cs, ScoreManager.cs, LeaderboardManager.cs
│           ├── Movement/        # PlayerController.cs
│           └── Network/         # NetworkManagerUI.cs
├── Backend/
│   ├── database.js              # Inisialisasi koneksi & skema tabel SQLite (users & scores)
│   ├── server.js                # REST API server (Express.js) di port 5000
│   └── package.json             # Konfigurasi dependensi Node.js
├── Packages/                    # Dependensi Unity (Netcode for GameObjects, TextMeshPro, dll.)
├── ProjectSettings/             # Konfigurasi proyek & Build Settings Unity
└── README.md
```

---

## 🚀 Panduan Instalasi & Cara Menjalankan

### Prasyarat Sistem

- **Node.js** (v18 atau lebih baru) & **npm**
- **Unity Editor** (Versi `6000.3.11f1` / Unity 6)
- **ParrelSync** (sudah terpasang di folder `Assets/Plugins/ParrelSync`) atau **Build `.exe`** untuk menjalankan 2 jendela game secara bersamaan.

---

### Langkah 1: Menjalankan Backend Server (Node.js + SQLite)

1. Buka terminal (VS Code Terminal / Command Prompt / PowerShell) dan masuk ke folder `Backend`:
   ```bash
   cd Backend
   ```
2. Instal seluruh dependensi yang dibutuhkan (`express`, `cors`, `sqlite3`, `nodemon`):
   ```bash
   npm install
   ```
3. Jalankan server backend:
   ```bash
   npm run dev
   ```
4. Pastikan muncul pesan konfirmasi di terminal bahwa server aktif dan terhubung ke database SQLite (`game_data.db`):
   ```text
   =================================
    Server Game Backend Berjalan!
    URL: http://localhost:5000
   =================================
   ```
   > **Catatan:** Biarkan terminal backend ini tetap berjalan selama game dimainkan.

---

### Langkah 2: Menjalankan Unity Client (2 Instance: Host & Client)

1. Buka proyek utama di **Unity Hub / Unity Editor**.
2. Untuk menguji mode _multiplayer_ 2 pemain di satu PC, buka menu bar atas Unity: **`ParrelSync > Clones Manager`**, lalu klik **`Open in New Editor`** untuk membuka jendela Unity kedua (atau gunakan hasil _Build_ aplikasi).
3. Pada jendela utama Unity, buka _scene_ awal di:
   ```text
   Assets/Game Beneran/Scenes/Login.unity
   ```
4. Pastikan urutan _scene_ di **File > Build Settings** sudah sesuai:
   - `0`: `Login`
   - `1`: `Main Menu`
   - `2`: `Gameplay` (Level 1)
   - `3`: `Gameplay_Level2` (Level 2)
   - `4`: `Gameplay_Level3` (Level 3)
5. Tekan tombol **Play** pada kedua jendela Unity.

---

### Langkah 3: Alur Bermain (End-to-End Flow)

1. **Autentikasi:**
   - Pada Window 1, isi _Username_ dan _Password_ baru lalu klik **Register** (atau langsung **Login** dengan akun terdaftar).
   - Pada Window 2, lakukan **Login** menggunakan akun kedua yang berbeda agar skor masing-masing pemain tercatat terpisah di _Leaderboard_.
2. **Mulai Pertandingan Co-op:**
   - Pada Window 1, klik **Play as Operator** untuk menginisialisasi _Host_ dan membuka layar Terminal CMD.
   - Pada Window 2, klik **Play as Runner** untuk bergabung sebagai _Client_.
3. **Selesaikan Level 1 – Level 3:**
   - _Runner_ bergerak menuju kotak **Mainframe** di ujung setiap level, sementara _Operator_ membantu menyingkirkan rintangan menggunakan perintah CMD (`erase the laser`, `open gate`, `spawn platform`).
4. **Game Over & Global Leaderboard:**
   - Setelah menyentuh **Mainframe** di Level 3, layar **Game Over** akan menampilkan _Match Score_ dan _Personal High Score_ secara otomatis.
   - Klik **Main Menu**, lalu buka tombol **Leaderboard** untuk melihat peringkat skor tertinggi dari database SQLite.

---

## 📌 Catatan Finalisasi Repositori (`.gitignore`)

Sebelum melakukan _push_ ke GitHub, pastikan file `.gitignore` di _root_ repositori sudah mengabaikan folder dan file sementara berikut:

```gitignore
# Unity generated folders
[Ll]ibrary/
[Tt]emp/
[Oo]bj/
[Bb]uild/
[Bb]uilds/
[Ll]ogs/
[Uu]ser[Ss]ettings/

# Backend dependencies & local database
Backend/node_modules/
Backend/game_data.db
```

_(Catatan: Jika `Backend/game_data.db` sudah terlanjur ter-track oleh Git sebelumnya, jalankan `git rm --cached Backend/game_data.db` sebelum melakukan commit)._
