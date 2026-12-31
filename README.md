# 🛠️ AuthProxy (`Auth-Proxy`)

本專案為本機代理認證轉發工具 **Auth-Proxy**，使用 **C# 15 / .NET 11** 撰寫。

透過在本機監聽 `http://127.0.0.1:3128`，自動為所有 HTTP 與 HTTPS 連線加上 Basic 認證標頭後，轉發至企業上游代理伺服器 `192.168.1.2:80`。

---

## 📌 目錄索引

1. [主要功能](#主要功能)
2. [執行與下載](#執行與下載)
3. [憑證設定方式](#憑證設定方式)
4. [專案目錄結構](#專案目錄結構)
5. [建置與發布](#建置與發布)
6. [開發規範與版控說明](#開發規範與版控說明)

---

## ✨ 主要功能

| 功能項目 | 說明 |
| :--- | :--- |
| **本機代理轉發** | 監聽 `http://127.0.0.1:3128`，將流量轉送至上游代理 `192.168.1.2:80`。 |
| **HTTPS / HTTP 支援** | 支援 HTTPS `CONNECT` 雙向隧道，以及一般 HTTP 的定長（`Content-Length`）與分段（`Transfer-Encoding: chunked`）傳輸。 |
| **安全憑證管理** | 支援環境變數、`credentials.json`（Windows DPAPI 加密）與**完全不回顯**的互動式密碼輸入。 |
| **記憶體安全清理** | 產生 Base64 認證標頭與加解密過程中的敏感 byte 陣列，均透過 `CryptographicOperations.ZeroMemory` 清除。 |
| **即時流量顯示** | 啟動時可選擇是否顯示詳細 Log；關閉時會每 150ms 更新作用中連線數與累計上傳／下載流量。 |
| **記憶體池與防護** | 串流搬運採用 `ArrayPool<byte>.Shared`，HTTP 標頭設有 **64 KB** 讀取上限。 |

---

## 📥 執行與下載

編譯好的單一執行檔**不納入 Git 版控**，請直接至 GitHub Releases 下載：

- **最新版本**：[v1.3.0 - AuthProxy (.NET 11 / C# 15, win-x64 & win-x86)](https://github.com/weiyiao/AuthProxy/releases/tag/v1.3.0)
- **壓縮檔**：
  - `AuthProxy-v1.3.0-win-x64.zip`（34 MB，原生 64 位元，建議使用）
  - `AuthProxy-v1.3.0-win-x86.zip`（31.69 MB，32 位元）
- **使用方式**：解壓縮後直接執行 `AuthProxy.exe`，並將需要代理的應用程式指向 `http://127.0.0.1:3128`。

---

## 🔐 憑證設定方式

程式會依下列順序自動取得代理帳號與密碼：

| 優先順序 | 來源 | 說明 |
| :---: | :--- | :--- |
| **1** | **環境變數** | 設定 `AUTHPROXY_USERNAME` 與 `AUTHPROXY_PASSWORD`。 |
| **2** | **`credentials.json`** | 讀取執行檔同目錄的 `credentials.json`（優先解密 `EncryptedPassword`，向下相容舊版 `Password` 欄位）。 |
| **3** | **互動式輸入** | 提示輸入帳號與密碼（密碼輸入**完全不顯示任何字元**，支援 Backspace 刪除）。 |

### ⚠️ 將密碼寫入 `credentials.json` 時必須加密

> [!WARNING]
> 請勿在 `credentials.json` 中使用明文 `Password` 欄位（該欄位僅為向下相容保留）。
> 所有寫入設定檔的密碼**務必使用 `EncryptedPassword` 欄位以 Windows DPAPI 加密**。

加密格式範例：

```json
{
  "Username": "your.account",
  "EncryptedPassword": "AQAAANCMnd8BFdERjHoAwE/Cl+sBAAAA...",
  "Password": null
}
```

### 如何加密並產生 `credentials.json`

#### 方法一：透過 `AuthProxy.exe` 自動產生（最推薦）

1. 直接執行 `AuthProxy.exe`。
2. 依序輸入代理帳號與密碼（密碼輸入過程**完全不顯示任何字元**）。
3. 出現提示 `是否將帳號與加密密碼（Windows DPAPI）儲存至 credentials.json? (Y/N)：` 時輸入 **`Y`**。
4. 程式會自動在執行檔同目錄產生已加密的 `credentials.json`。

#### 方法二：使用 Windows PowerShell 手動產生

若想在不啟動代理的情況下預先產生 `credentials.json`，可於 PowerShell（在 `AuthProxy.exe` 所在目錄）執行以下指令：

```powershell
# 1. 安全輸入帳號與密碼（密碼輸入不回顯）
$user   = Read-Host "Enter proxy username"
$secure = Read-Host "Enter proxy password" -AsSecureString

# 2. 轉為 UTF-8 位元組並以 Windows DPAPI (CurrentUser) 加密
$bstr  = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure)
try {
    $plain     = [Text.Encoding]::UTF8.GetBytes([Runtime.InteropServices.Marshal]::PtrToStringBSTR($bstr))
    $encrypted = [Security.Cryptography.ProtectedData]::Protect(
        $plain,
        $null,
        [Security.Cryptography.DataProtectionScope]::CurrentUser
    )
    $cipherBase64 = [Convert]::ToBase64String($encrypted)
} finally {
    if ($plain) { [Array]::Clear($plain, 0, $plain.Length) }
    [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($bstr)
}

# 3. 輸出 credentials.json
@{
    Username          = $user
    EncryptedPassword = $cipherBase64
} | ConvertTo-Json | Set-Content -Path ".\credentials.json" -Encoding UTF8
```

> [!NOTE]
> 在 **Windows PowerShell 5.1** 若提示找不到 `[Security.Cryptography.ProtectedData]`，請在執行前先補一行：
> `Add-Type -AssemblyName System.Security`

> [!IMPORTANT]
> `EncryptedPassword` 使用 **Windows DPAPI (`CurrentUser`)** 加密，僅限**同一台電腦、同一個 Windows 帳號**可解密；若更換電腦或帳號，請重新執行上述步驟產生。
> `credentials.json` 已加入 `.gitignore`，請勿將個人憑證提交至 Git。

---

## 📁 專案目錄結構

```text
AuthProxy/
├── README.md                        # 專案總覽與使用說明（本文件）
├── AGENTS.md                        # AI 代理人與專案開發核心規範
├── .gitignore                       # 排除建置產物、release/、AuthProxy.exe、credentials.json 等
├── .gitattributes                   # Git LFS 規則（*.exe、*.zip）
└── src/
    └── AuthProxy/                   # .NET 11 主控台專案
        ├── README.md                # 原始碼模組說明
        ├── AuthProxy.csproj         # 專案檔（net11.0、AnyCPU、Nullable、ImplicitUsings、ProtectedData）
        ├── Program.cs               # 程式入口：顯示標題、載入憑證、啟動伺服器
        ├── Properties/
        │   └── AssemblyInfo.cs      # 組件屬性設定
        ├── Auth/
        │   ├── CredentialConfig.cs  # credentials.json 資料模型
        │   └── CredentialProvider.cs# 憑證載入、不回顯輸入與 DPAPI 加解密
        ├── Proxy/
        │   ├── ProxyServer.cs       # TCP 監聽、CONNECT 隧道與 HTTP 轉發
        │   └── StreamCopier.cs      # ArrayPool 串流複製（定長／Chunked／進度紀錄）
        ├── Http/
        │   └── HttpHelper.cs        # 標頭讀取（64KB 上限）、解析與狀態驗證
        └── Diagnostics/
            ├── TrafficStats.cs      # 作用中連線數與上下傳流量統計
            └── ByteCounter.cs       # 單一連線位元組計數器
```

---

## ⚙️ 建置與發布

### 環境需求

- **.NET 11 SDK**

### 常用指令

```powershell
# 1. Release 編譯
dotnet build src/AuthProxy/AuthProxy.csproj -c Release

# 2. 發布為自包含單一執行檔（可依目標架構選擇 win-x64 或 win-x86，輸出至 release/）
dotnet publish src/AuthProxy/AuthProxy.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o release
dotnet publish src/AuthProxy/AuthProxy.csproj -c Release -r win-x86 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o release
```

---

## 🛡️ 開發規範與版控說明

- **不追蹤建置產物**：`bin/`、`obj/`、`publish/`、`release/` 與根目錄 `AuthProxy.exe` 皆已列入 `.gitignore`；正式執行檔統一發布至 GitHub Releases。
- **不追蹤機密資訊**：`credentials.json` 與 `*.env` 皆已列入 `.gitignore`。
- **開發規範**：本專案遵循 [AGENTS.md](./AGENTS.md) 中的各項工程與文件排版規範。

---

## 📚 延伸閱讀

- [Windows AI 開發工具透過 AuthProxy 設定指南](docs/windows-ai-cli-proxy-setup.md)（Claude Code、GitHub Copilot、Codex CLI、Antigravity CLI）
- [上層 Proxy 認證機制與密碼特殊符號說明](docs/upstream-proxy-auth.md)
