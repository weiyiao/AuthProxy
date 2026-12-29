# 🛠️ AutoProxy

專案包含代理伺服器相關工具程式 `AuthProxy.exe` 與封裝套件 `AuthProxy.zip` 之分析、維護與輔助工具庫。

---

## 📌 目錄索引 (Table of Contents)

1. [專案概覽](#專案概覽)
2. [檔案結構說明](#檔案結構說明)
3. [開發與分析指引](#開發與分析指引)
4. [工程規範遵循](#工程規範遵循)

---

## 專案概覽

- **專案名稱**：AutoProxy
- **主要標的**：`AuthProxy.exe`、`AuthProxy.zip`
- **主要功能**：代理伺服器認證、自動代理派送與連線中繼工具

---

## 檔案結構說明

| 檔案 / 目錄 | 說明 | 備註 |
| :--- | :--- | :--- |
| `AuthProxy.exe` | 主執行檔（二進位檔案） | Git LFS 追蹤列管 |
| `AuthProxy.zip` | 壓縮封裝包或相依資源包 | Git LFS 追蹤列管 |
| `AGENTS.md` | Antigravity 全域與專案核心開發規範 | 核心規範文件 |
| `.agents/COMMAND_HISTORY.md` | 專案專屬終端指令稽核紀錄表 | 記錄 AI 執行之所有指令 |
| `.agents/experiments/` | 結構化實驗、排查診斷腳本與執行日誌 | Lab Notebook SOP |
| `.agents/scratch/` | 短期暫存除錯碎屑存放區 | 忽略版控留存 |

---

## 開發與分析指引

- 所有診斷與分析腳本皆放置於 `.agents/experiments/<Date>_<Topic>/scripts/` 實體檔案化管理。
- 遵循 Windows PowerShell 5 開發規範，檔案採用 UTF-8 with BOM 編碼。
- 每次實驗與分析日誌完整收錄於 `logs/` 與 `EXPERIMENT.md`。

---

## 工程規範遵循

本專案全面遵循 [AGENTS.md](./AGENTS.md) 規範，包含：
- 🛡️ YOLO Mode 自主推進與建置安全防護
- 🔒 專案外系統設定與環境異動事前確認
- 📝 三位一體實驗筆記本紀錄 SOP (Lab Notebook Mode)
- 📊 模型用量與重設時間監控指引
