const express = require("express");
const cors = require("cors");
const db = require("./database"); // <--- 1. TAMBAHAN: Impor koneksi database SQLite

const app = express();
const PORT = process.env.PORT || 5000;
const activeSessions = new Set();

// Middleware
app.use(cors()); // Menerima request dari client Unity
app.use(express.json()); // Menerima payload format JSON

// Endpoint Health Check (Pengujian Awal)
app.get("/api/health", (req, res) => {
  res.status(200).json({
    status: "success",
    message: "Game Backend Server is running successfully!",
    serverTime: new Date().toISOString(),
  });
});

// --- 2. TAMBAHAN: ENDPOINT MODUL 11 ---

// ENDPOINT 1: SIMPAN SKOR PERTANDINGAN
app.post("/api/score/save", (req, res) => {
  const { userId, score } = req.body;
  if (userId === undefined || score === undefined) {
    return res
      .status(400)
      .json({ status: "error", message: "userId dan score wajib diisi!" });
  }

  const sql = `INSERT INTO scores (user_id, score) VALUES (?, ?)`;
  db.run(sql, [userId, score], function (err) {
    if (err) {
      console.error("Gagal menyimpan skor:", err.message);
      return res.status(500).json({
        status: "error",
        message: "Gagal menyimpan skor ke database.",
      });
    }
    console.log(`[SCORE SAVED] UserID: ${userId}, Score: ${score}`);
    res.status(201).json({
      status: "success",
      message: "Skor berhasil disimpan!",
      scoreId: this.lastID,
    });
  });
});

// ENDPOINT 2: AMBIL SKOR TERTINGGI PEMAIN (PERSONAL HIGH SCORE)
app.get("/api/score/highscore/:userId", (req, res) => {
  const userId = req.params.userId;
  const sql = `SELECT MAX(score) AS highScore FROM scores WHERE user_id = ?`;

  db.get(sql, [userId], (err, row) => {
    if (err) {
      console.error("Gagal mengambil high score:", err.message);
      return res.status(500).json({
        status: "error",
        message: "Gagal mengambil data dari database.",
      });
    }

    const personalHighScore = row && row.highScore !== null ? row.highScore : 0;
    console.log(
      `[HIGH SCORE FETCH] UserID: ${userId}, HighScore: ${personalHighScore}`,
    );
    res.status(200).json({
      status: "success",
      userId: parseInt(userId),
      highScore: personalHighScore,
    });
  });
});

// ENDPOINT REGISTER
app.post("/api/register", (req, res) => {
  const { username, password } = req.body; // Pastikan baris ini ada di paling atas

  if (!username || !password) {
    return res
      .status(400)
      .json({ status: "error", message: "Username dan Password wajib diisi!" });
  }

  const sql = `INSERT INTO users (username, password_hash) VALUES (?, ?)`;

  db.run(sql, [username, password], function (err) {
    if (err) {
      return res.status(400).json({
        status: "error",
        message: "Username tersebut sudah terpakai.",
      });
    }

    console.log(
      `[REGISTER SUCCESS] User baru terdaftar: ${username} (ID: ${this.lastID})`,
    );

    res
      .status(200)
      .json({ status: "success", userId: this.lastID, username: username });
  });
});

// ENDPOINT LOGIN
app.post("/api/login", (req, res) => {
  const { username, password } = req.body;

  const sql = `SELECT id, username FROM users WHERE username = ? AND password_hash = ?`;

  db.get(sql, [username, password], (err, row) => {
    if (err) {
      return res
        .status(500)
        .json({ status: "error", message: "Terjadi kesalahan server." });
    }
    if (row) {
      if (activeSessions.has(row.id)) {
        return res.status(403).json({
          status: "error",
          message: "Akun ini sedang digunakan di perangkat lain!",
        });
      }
      activeSessions.add(row.id);
      console.log(`[LOGIN SUCCESS] User login: ${username} (ID: ${row.id})`);
      res
        .status(200)
        .json({ status: "success", userId: row.id, username: row.username });
    } else {
      // Login gagal (username atau password salah)
      res
        .status(401)
        .json({ status: "error", message: "Username atau Password salah!" });
    }
  });
});

// ENDPOINT GET LEADERBOARD (TOP 10 HIGH SCORES)
app.get("/api/leaderboard", (req, res) => {
  // 1. Log ini muncul seketika saat Unity memanggil API
  console.log("-----------------------------------------");
  console.log("[API REQUEST] Seseorang meminta data Leaderboard...");

  const sql = `
        SELECT u.username, MAX(s.score) AS highScore
        FROM scores s
        JOIN users u ON s.user_id = u.id
        GROUP BY s.user_id
        ORDER BY highScore DESC
        LIMIT 10
    `;

  db.all(sql, [], (err, rows) => {
    if (err) {
      console.error("[API ERROR] Gagal mengambil leaderboard:", err.message);
      return res
        .status(500)
        .json({ status: "error", message: "Gagal mengambil data" });
    }

    // 2. Log ini muncul saat database selesai dibaca dan server memberikan respons ke Unity
    console.log(
      `[API RESPONSE] Sukses! Mengirim ${rows.length} data pemain kembali ke Unity.`,
    );
    console.log("-----------------------------------------");

    res.status(200).json({ status: "success", data: rows });
  });
});

// Jalankan Server
app.listen(PORT, () => {
  console.log(`=================================`);
  console.log(` Server Game Backend Berjalan!`);
  console.log(` URL: http://localhost:${PORT}`);
  console.log(`=================================`);
});
