# 📝 Changelog (版本變更紀錄)

本文件記錄 **AuthProxy** 的重要版本變更內容，遵循 [Semantic Versioning](https://semver.org/) 與 [Keep a Changelog](https://keepachangelog.com/) 原則。

---

## [v1.3.0] - 2026-12-31

### 🔄 變更 (Changed)
- **目標平台改為 `AnyCPU`**：將 `src/AuthProxy/AuthProxy.csproj` 的 `<PlatformTarget>` 從 `x86` 改為 `AnyCPU`，正式同時支援發布原生 `win-x64` 與 `win-x86` 自包含單一執行檔。

### 📚 文件更新 (Documentation)
- 新增 `docs/upstream-proxy-auth.md`：上層 Proxy 認證機制與密碼特殊符號說明。
- 新增 `docs/windows-ai-cli-proxy-setup.md`：Windows AI 開發工具（含 Skills、Plugins、MCP）透過 AuthProxy 設定指南。
- 更新 `README.md` 與 `src/AuthProxy/README.md` 的 `AnyCPU` 說明、`win-x64` / `win-x86` 發布指令與 `v1.3.0` 下載連結。

### 📦 發布檔案
- **`win-x64`（原生 64 位元）**：`AuthProxy-v1.3.0-win-x64.zip`（`34 MB`）
  - SHA-256 (ZIP)：`D98604814170D286EA35F47427106B66724E0DC9C51052F6241AED62503205D3`
  - SHA-256 (`AuthProxy.exe`)：`56931240C4EF4B484AA5EC19E44D48FED2FE49F9AFA92A7E247712E56DB2B62D`
- **`win-x86`（32 位元）**：`AuthProxy-v1.3.0-win-x86.zip`（`31.69 MB`）
  - SHA-256 (ZIP)：`27FD8124879DDAE1E3E1FB6C3827E45FEF9D94D2F81682FD139FDF5807282C7D`
  - SHA-256 (`AuthProxy.exe`)：`8532590C72876947BD2AC373429BCE38C7436F6ACFE0ED8394DDFD4D8F49C0FF`

---

## [v1.2.0] - 2026-12-29

### ✨ 新增功能 (Added)
- **啟動前上游代理憑證驗證**：新增 `ProxyServer.VerifyUpstreamAuthAsync`（透過 `HTTP CONNECT` 探針與 5 秒逾時驗證 `200` / `407` / 無法連線狀態）。
- **互動式驗證失敗重試與啟動確認**：
  - 帳號或密碼無效（`407`）時，提示是否重新輸入（輸入 `Y` 會忽略環境變數與 `credentials.json`，強制重新輸入）。
  - 無法連線上游代理或回應非 `200` 時，提示是否仍要繼續啟動。
- **驗證成功後再詢問加密儲存**：`CredentialProvider.GetCredentials` 改為回傳 `FromUserInput` 旗標，並將儲存提示拆出為 `PromptSaveEncrypted`，避免將驗證失敗的帳密寫入 `credentials.json`。

### 📚 文件更新 (Documentation)
- 新增 `credentials.json` Windows DPAPI 加密操作教學（含 PowerShell 手動加密範例）。
- 全面將專案與文件參考名稱自 `AutoProxy` 更名為 `AuthProxy`。
- 更新 `README.md` 最新版本下載連結至 `v1.2.0`。

### 📦 發布檔案
- 壓縮檔：`AuthProxy-v1.2.0-win-x86.zip`（`31.69 MB`）
- SHA-256 (ZIP)：`E27395ABA3B4C641B43161F85CAA2D17AD2C3C94EECFB8E3A0E96563332319D4`
- SHA-256 (`AuthProxy.exe`)：`15A13DFB6068C8306BA897F5A57C9B3CCE43A4B7CAB87A94732167FC9C63E849`

---

## [v1.1.0] - 2026-12-29

### 🔄 變更與重構 (Changed)
- 升級目標框架至 **.NET 11 (`net11.0`)** 與 **C# 15**。
- 現代化程式碼結構（top-level statements、primary constructor、`System.Threading.Lock`、list patterns、collection expressions）。
- 補齊 `README.md` 與 `src/AuthProxy/README.md` 說明。

---

## [v1.0.0] - 2026-12-29

### 🎉 首次發布 (Initial Release)
- 初始化 AuthProxy 原始碼，支援本機代理轉發（`127.0.0.1:3128` -> 上游 `192.168.1.2:80`）。
- 支援環境變數、`credentials.json`（Windows DPAPI 加密）與不回顯互動式密碼輸入。
- 支援 `ArrayPool<byte>.Shared` 串流搬運、64 KB 標頭上限與即時流量統計。
