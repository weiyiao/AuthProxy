# 🔧 AuthProxy 原始碼專案

本目錄為 **Auth-Proxy** 主控台專案，使用 **C# 15 / .NET 11** 撰寫，已依職責拆分為多個獨立模組並加入安全強化。

---

## 📁 模組結構

| 檔案 | 職責說明 |
| :--- | :--- |
| `AuthProxy.csproj` | 專案檔（`net11.0`、`PlatformTarget=AnyCPU`、`Nullable=enable`、`ImplicitUsings=enable`、`LangVersion=15.0`），相依 `System.Security.Cryptography.ProtectedData`。 |
| `Program.cs` | 程式入口：定義監聽位址（`127.0.0.1:3128`）與上游代理（`192.168.1.2:80`）、載入憑證並啟動 `ProxyServer`。 |
| `Properties/AssemblyInfo.cs` | 組件名稱與版本屬性。 |
| `Auth/CredentialConfig.cs` | `credentials.json` 模型（`Username`、`EncryptedPassword`、舊版相容 `Password`）。 |
| `Auth/CredentialProvider.cs` | 憑證載入（環境變數 → `credentials.json` → **不回顯密碼輸入**）、Windows DPAPI 加解密與 `ZeroMemory` 清除。 |
| `Proxy/ProxyServer.cs` | TCP 監聽、HTTPS `CONNECT` 雙向隧道建立、HTTP 轉發與 Keep-Alive 判斷。 |
| `Proxy/StreamCopier.cs` | 使用 `ArrayPool<byte>.Shared` 搬運串流，支援定長、Chunked 與流量進度回報。 |
| `Http/HttpHelper.cs` | HTTP 標頭讀取（含 64 KB 上限）、請求行與標頭解析、過濾 `Proxy-Authorization`／`Proxy-Connection`。 |
| `Diagnostics/TrafficStats.cs` | 作用中連線數與上下傳累計流量統計（150ms 節流更新）。 |
| `Diagnostics/ByteCounter.cs` | 單一通道的位元組計數器。 |

---

## ⚙️ 建置與發布指令

```powershell
# Release 編譯
dotnet build -c Release

# 發布為自包含單一執行檔（可依目標架構選擇 win-x64 或 win-x86，輸出至根目錄 release/）
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o ..\..\release
dotnet publish -c Release -r win-x86 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o ..\..\release
```

---

## 📌 預設端點

- **本機監聽**：`http://127.0.0.1:3128`
- **上游代理**：`192.168.1.2:80`
