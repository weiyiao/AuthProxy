# 🖥️ Windows AI 開發工具透過 AuthProxy 設定指南

本文件說明如何在 Windows 環境中，設定 **Claude Code**、**GitHub Copilot（VS Code & CLI）**、**OpenAI Codex CLI** 與 **Antigravity CLI（`agy`）** 等 AI 開發工具透過本機 **AuthProxy** 連線。

---

## 📌 目錄索引

1. [前置條件：啟動 AuthProxy](#前置條件啟動-authproxy)
2. [Windows 共用環境變數設定](#windows-共用環境變數設定)
3. [各工具專屬設定](#各工具專屬設定)
4. [企業 SSL 憑證檢測處理](#企業-ssl-憑證檢測處理)
5. [連線驗證與常見排查](#連線驗證與常見排查)
6. [相關文件](#相關文件)

---

## 🚀 前置條件：啟動 AuthProxy

AuthProxy 啟動後會在本機監聽 **`http://127.0.0.1:3128`**，並自動補上 HTTP Basic 認證標頭後轉發至上游代理（`192.168.1.2:80`）。

1. 執行 `AuthProxy.exe`（可至 GitHub Releases 下載或自行建置）。
2. 確認啟動前上游驗證成功，並**保持該視窗開啟**。
3. 確認以下兩個基本參數：

| 參數 | 設定值 | 說明 |
| :--- | :--- | :--- |
| **本機代理位址** | `http://127.0.0.1:3128` | **不需要**帶帳號密碼；請一律使用 `http://`（勿填 `https://`）。 |
| **略過清單（`NO_PROXY`）** | `localhost,127.0.0.1,::1` | 可依環境補上內網網域，例如 `.company.local,192.168.1.2`。 |

> [!NOTE]
> AuthProxy 支援 HTTP 與 HTTPS `CONNECT` 隧道，不支援 SOCKS5。

---

## 🌐 Windows 共用環境變數設定

多數 AI CLI 工具底層混用 Node.js、Rust、Go 或 Python，**同時設定大寫與小寫**環境變數能避免子行程漏接 Proxy。

### 方式 A：暫時設定（僅限目前 PowerShell 視窗）

```powershell
$env:HTTP_PROXY  = "http://127.0.0.1:3128"
$env:HTTPS_PROXY = "http://127.0.0.1:3128"
$env:http_proxy  = "http://127.0.0.1:3128"
$env:https_proxy = "http://127.0.0.1:3128"
$env:NO_PROXY    = "localhost,127.0.0.1,::1"
$env:no_proxy    = "localhost,127.0.0.1,::1"
```

### 方式 B：永久設定（Windows 使用者環境變數）

1. 按 `Win + R`，輸入 `sysdm.cpl` 後按 Enter。
2. 切換至「**進階**」→ 點選「**環境變數**」。
3. 在「**使用者變數**」新增以下 6 組變數：

| 變數名稱 | 變數值 |
| :--- | :--- |
| `HTTP_PROXY` | `http://127.0.0.1:3128` |
| `HTTPS_PROXY` | `http://127.0.0.1:3128` |
| `http_proxy` | `http://127.0.0.1:3128` |
| `https_proxy` | `http://127.0.0.1:3128` |
| `NO_PROXY` | `localhost,127.0.0.1,::1` |
| `no_proxy` | `localhost,127.0.0.1,::1` |

4. **重新開啟**所有終端機與編輯器（VS Code 等）以套用新變數。

> [!TIP]
> 若不希望所有終端機程式都預設走 Proxy，可跳過永久變數，改用下方「各工具專屬設定」。

---

## 🛠️ 各工具專屬設定

| 工具 | 建議設定位置 | 重點說明 |
| :--- | :--- | :--- |
| **Claude Code** | `%USERPROFILE%\.claude\settings.json` | 支援背景 Agent，不依賴啟動時的 Shell 環境。 |
| **GitHub Copilot** | VS Code `settings.json` + 環境變數 | CLI 依序讀取 `HTTPS_PROXY` → `https_proxy` → `HTTP_PROXY` → `http_proxy`。 |
| **OpenAI Codex CLI** | `%USERPROFILE%\.codex\.env` | 建議大小寫並存，避免子行程或 WSL 漏讀。 |
| **Antigravity CLI (`agy`)** | 環境變數 + `%USERPROFILE%\.gemini\antigravity-cli\settings.json` | 啟用 Terminal Sandbox 時需另設 `sandboxProxy`。 |

---

### 1️⃣ Claude Code

編輯或新增 `%USERPROFILE%\.claude\settings.json`：

```json
{
  "env": {
    "HTTP_PROXY": "http://127.0.0.1:3128",
    "HTTPS_PROXY": "http://127.0.0.1:3128",
    "NO_PROXY": "localhost,127.0.0.1,::1"
  }
}
```

啟動 Claude Code 後，可輸入 `/status` 確認連線狀態。

---

### 2️⃣ GitHub Copilot（VS Code & Copilot CLI）

- **Copilot CLI**：直接沿用共用環境變數（`HTTP_PROXY` / `HTTPS_PROXY` / `NO_PROXY`）。
- **VS Code 延伸模組**：按 `Ctrl + Shift + P` → 執行 `Preferences: Open User Settings (JSON)`，加入：

```json
{
  "http.proxy": "http://127.0.0.1:3128",
  "http.proxySupport": "override",
  "http.systemCertificates": true
}
```

---

### 3️⃣ OpenAI Codex CLI

編輯或新增 `%USERPROFILE%\.codex\.env`：

```env
HTTP_PROXY=http://127.0.0.1:3128
HTTPS_PROXY=http://127.0.0.1:3128
http_proxy=http://127.0.0.1:3128
https_proxy=http://127.0.0.1:3128
NO_PROXY=localhost,127.0.0.1,::1
```

> 若同時使用 Codex Desktop 與 WSL，同時寫入大小寫可避免部分子行程漏接 Proxy 設定。

---

### 4️⃣ Antigravity CLI (`agy`) & IDE

- **`agy` CLI 與背景服務**：直接沿用共用環境變數（`HTTP_PROXY`、`HTTPS_PROXY`、`NO_PROXY`）。本機 loopback 位址會自動略過，不會影響內部 RPC 連線。
- **CLI Terminal Sandbox**（若有啟用沙盒模式）：編輯 `%USERPROFILE%\.gemini\antigravity-cli\settings.json`：

```json
{
  "sandboxProxy": {
    "http": {
      "address": "127.0.0.1:3128",
      "certFile": "C:\\path\\to\\corp-root-ca.pem"
    }
  }
}
```

> [!IMPORTANT]
> 設定 `sandboxProxy` 時，`address` 與 `certFile` 兩者都必須填寫，否則 CLI 會忽略整個區塊。

- **Antigravity VS Code 延伸模組**：未設定環境變數時，會自動繼承 VS Code 的 `http.proxy` 與 `http.noProxy`。

---

## 🔒 企業 SSL 憑證檢測處理

若公司網路啟用 TLS/HTTPS 攔截檢測（如 Zscaler、Netskope 或企業自簽 Root CA），工具可能會出現 `UNABLE_TO_GET_ISSUER_CERT_LOCALLY` 或憑證驗證失敗：

1. 向 IT 取得或從 Windows 憑證存放區匯出公司 Root CA（`.pem` 格式）。
2. 依工具類型指定憑證路徑：

| 工具類型 | 設定方式 |
| :--- | :--- |
| **Node.js 系工具**（Claude Code、Copilot CLI、Codex） | 設定環境變數或寫入 `.env` / `settings.json`：`NODE_EXTRA_CA_CERTS=C:\path\to\corp-root-ca.pem` |
| **Antigravity VS Code 延伸模組** | 在 VS Code `settings.json` 加入：`"antigravity.caCertificates": "C:\\path\\to\\corp-root-ca.pem"` |

---

## ✅ 連線驗證與常見排查

### 1. 快速測試本機代理轉發

在 PowerShell 使用內建的 **`curl.exe`**（勿用 PowerShell 別名 `curl`）：

```powershell
curl.exe -I --proxy http://127.0.0.1:3128 https://api.github.com
```

若回傳 `HTTP/1.1 200 Connection established` 且隨後取得遠端回應標頭，代表 AuthProxy 轉發與認證均正常。

### 2. 常見問題表

| 症狀 | 可能原因 | 解決方式 |
| :--- | :--- | :--- |
| `ECONNREFUSED 127.0.0.1:3128` | `AuthProxy.exe` 尚未啟動或已關閉 | 啟動 `AuthProxy.exe` 並保持視窗開啟。 |
| `407 Proxy Authentication Required` | 上游代理帳密錯誤或過期 | 重新啟動 `AuthProxy.exe` 並重新輸入帳密更新 `credentials.json`。 |
| `UNABLE_TO_GET_ISSUER_CERT_LOCALLY` | 企業網路進行 SSL/TLS 檢測 | 依上方步驟設定 `NODE_EXTRA_CA_CERTS` 或 `antigravity.caCertificates`。 |
| 設定環境變數後工具仍直連 | 未重啟終端機或編輯器 | 關閉並重新開啟 PowerShell、CMD 與 VS Code。 |

---

## 📂 相關文件

- [上層 Proxy 認證機制與密碼特殊符號說明](./upstream-proxy-auth.md)
- [專案總覽與憑證設定（README.md）](../README.md)
