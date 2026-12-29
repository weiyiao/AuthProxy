# 🔧 AuthProxy 還原原始碼專案

本目錄是由 `AuthProxy.exe`（解包出之 `AuthProxy.dll`）反編譯還原、最佳化並依功能分目錄整理後的 **.NET 10 (C#)** 可編譯專案。

---

## 📁 目錄結構

```text
src/AuthProxy/
├── Program.cs                  # 程式入口：顯示標題、載入憑證、啟動伺服器
├── AuthProxy.csproj            # .NET 10 主控台專案檔（net10.0、x86、Nullable）
├── Properties/
│   └── AssemblyInfo.cs         # 組件版本與名稱屬性
├── Proxy/                      # 代理伺服器核心
│   ├── ProxyServer.cs          # TCP 監聽、HTTPS CONNECT 隧道、HTTP 轉發
│   └── StreamCopier.cs         # ArrayPool 串流搬運、定長／Chunked 傳輸
├── Http/                       # HTTP 協定與標頭解析
│   └── HttpHelper.cs           # 標頭／行讀取（含 64KB 上限）、解析與狀態驗證
├── Auth/                       # 憑證載入與設定模型
│   ├── CredentialProvider.cs   # 環境變數 → credentials.json → 遮罩密碼輸入
│   └── CredentialConfig.cs     # credentials.json 資料模型
└── Diagnostics/                # 流量統計與計數
    ├── TrafficStats.cs         # 作用中連線與上下傳累計流量（150ms 節流）
    └── ByteCounter.cs          # 單一通道位元組計數器
```

---

## ⚙️ 建置指令

```powershell
# Release 編譯
dotnet build -c Release

# 發布為與原版相同的 win-x86 單一執行檔
dotnet publish -c Release -r win-x86 --self-contained true -p:PublishSingleFile=true
```

---

## 📌 與先前實驗報告的差異修正

- **實際上游代理埠號為 `192.168.1.2:80`**（原 `EXPERIMENT.md` 報告中誤記為 `192.168.1.2:3128`）。
- 本機監聽端點確認為 **`http://127.0.0.1:3128`**。
