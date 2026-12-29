# 🔐 上層 Proxy 認證機制與密碼特殊符號說明

本文件說明 **Auth-Proxy** 如何取得帳號密碼、如何帶入上層 Proxy（Upstream Proxy），以及密碼包含特殊符號時是否需要轉換或跳脫。

---

## 🧭 一、上層 Proxy 是怎麼帶入帳號密碼的？

Auth-Proxy 使用標準的 **HTTP Basic Authentication**，整體流程分為 3 個步驟。

### 1. 依優先順序取得帳號密碼

程式會在 `CredentialProvider.GetCredentials`（`src/AuthProxy/Auth/CredentialProvider.cs`）依序讀取以下來源，只要取得非空值就不會再往下詢問：

| 優先順序 | 來源 | 說明 |
| :---: | :--- | :--- |
| 1 | 環境變數 | 讀取 `AUTHPROXY_USERNAME` 與 `AUTHPROXY_PASSWORD`。 |
| 2 | `credentials.json` | 讀取執行檔同目錄的設定檔。優先使用 Windows DPAPI 解密 `EncryptedPassword`，若無則讀取明文 `Password`。 |
| 3 | 主控台互動輸入 | 提示使用者手動輸入帳號與密碼（密碼輸入時不顯示任何字元）。 |

### 2. 編碼成 Basic Auth 標頭

在 `CredentialProvider.BuildBasicAuthHeader` 中，程式會將 `"{username}:{password}"` 以 **UTF-8** 轉換為位元組陣列，再進行 **Base64** 編碼：

```http
Proxy-Authorization: Basic <Base64(username:password)>
```

編碼完成後，程式會立即呼叫 `CryptographicOperations.ZeroMemory` 清除記憶體中的原始位元組，降低明文殘留風險。

### 3. 附加到送往上游的 HTTP 請求

在 `ProxyServer`（`src/AuthProxy/Proxy/ProxyServer.cs`）中，以下 3 種送往上層 Proxy 的請求都會帶上 `Proxy-Authorization` 標頭：

- **啟動驗證**（`VerifyUpstreamAuthAsync`）：發送 `CONNECT www.google.com:443 HTTP/1.1` 測試連線與驗證帳密。
- **HTTPS 通道**（`HandleConnectAsync`）：轉發 `CONNECT` 請求。
- **一般 HTTP 轉發**（`HandlePlainHttpAsync`）：轉發 HTTP 請求。

同時，`HttpHelper.AppendPassthroughHeaders`（`src/AuthProxy/Http/HttpHelper.cs`）會先過濾掉客戶端原本帶進來的 `Proxy-Authorization` 與 `Proxy-Connection` 標頭，避免重複或衝突。

---

## 🔤 二、密碼有特殊符號需要轉換嗎？

**結論：不需要做 URL Encode**（例如不必把 `@` 轉成 `%40`，也不必把 `#` 轉成 `%23`）。

Auth-Proxy 並不是把帳號密碼拼進 `http://user:pass@proxy:port` 這種 URL 字串中，而是直接對原始帳密執行 **UTF-8 + Base64** 後放進 HTTP 標頭。

因此，密碼包含以下符號都可以直接原樣使用：

- `@`、`:`、`#`、`?`、`&`、`%`、`$`、空白等常見符號

---

## ⚠️ 三、不同輸入方式的轉義注意事項

雖然 **Auth-Proxy 本身不需要 URL Encode**，但依照你提供帳密的來源不同，仍須注意該格式本身的跳脫規則：

| 輸入方式 | 是否需要轉換 / 轉義 | 注意事項 |
| :--- | :---: | :--- |
| **主控台互動輸入** | ❌ 不需要 | 直接輸入真實密碼即可（程式會略過控制字元）。 |
| **`credentials.json` 加密欄 (`EncryptedPassword`)** | ❌ 不需要 | 由程式透過 Windows DPAPI + Base64 自動加密儲存，無需手動處理。 |
| **`credentials.json` 明文欄 (`Password`)** | ⚠️ 需要 JSON 跳脫 | 手動編輯 JSON 時，反斜線 `\` 需寫成 `\\`、雙引號 `"` 需寫成 `\"`。 |
| **環境變數 (`AUTHPROXY_PASSWORD`)** | ⚠️ 需要 Shell 跳脫 | 避免 `$`、`"`、`%`、`&` 等符號被終端機提前解析。PowerShell 建議使用單引號 `'...'` 包裹（若密碼內含單引號，請寫成兩個單引號 `''`）。 |

### PowerShell 設定環境變數範例

```powershell
$env:AUTHPROXY_USERNAME = 'domain\user'
$env:AUTHPROXY_PASSWORD = 'P@ss:word#123$%'
```

---

## 💡 四、其他相容性提醒

- **帳號不可包含冒號 `:`**：依據 HTTP Basic Auth 規範，`:` 用於分隔帳號與密碼；但**密碼**包含 `:` 沒有問題（上游只會切第一個 `:`）。
- **非 ASCII 字元（例如中文）**：Auth-Proxy 固定使用 `UTF-8` 編碼帳密。如果上層 Proxy 伺服器僅支援 ISO-8859-1 / Latin-1，含中文字元的密碼可能會在上游端驗證失敗。
- **不要使用含有 `%XX` 的密碼除非那就是真實密碼**：如果你把 `@` 事先轉成 `%40` 再交給 Auth-Proxy，上游 Proxy 會收到字面上的 `%40` 而導致驗證失敗。

---

## 📂 相關原始碼

- [CredentialProvider.cs](../src/AuthProxy/Auth/CredentialProvider.cs)
- [CredentialConfig.cs](../src/AuthProxy/Auth/CredentialConfig.cs)
- [ProxyServer.cs](../src/AuthProxy/Proxy/ProxyServer.cs)
- [HttpHelper.cs](../src/AuthProxy/Http/HttpHelper.cs)
