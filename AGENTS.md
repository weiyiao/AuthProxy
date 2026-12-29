# Antigravity 專案開發核心規範 (Project Agent Rules)

本專案遵循 Antigravity 全域規範、通用技能 (Skills)、作業準則與實驗紀錄標準。Agent 在本專案中作業時，必須嚴格遵守以下核心準則：

---

## 1. 全面採用 YOLO Mode 自主執行模式 (YOLO Mode Autonomous Execution)
- **工作區內全自主推進**：遇到問題主動思考、分析、撰寫腳本排查、修復、驗證與建置，不因常態小事中斷使用者。
- **自主安全保障**：透過語法檢驗、建置編譯確保安全。
- **自動 Commit 與 Push**：功能實作或驗證無誤後主動執行 git 提交。

---

## 2. 專案外系統設定與環境異動事前確認規範 (Explicit Confirmation for External Changes)
- 嚴禁擅自更動專案目錄以外的作業系統設定、登錄檔、憑證庫或全域環境變數。
- 異動專案外環境前必須向使用者說明 Why、What、Impact 並獲得授權。

---

## 3. Windows PowerShell 5 指令碼開發標準 (PowerShell 5 Scripting Standards)
- **一律實體檔案化**：嚴禁於終端機臨時拼裝執行多行代碼。
- **版本修改記錄**：腳本頭部記載 Version、Date、Model 與 Note。
- **啟動資訊輸出**：最前方輸出 Script Name、Version、Time、User 與 Host。
- **中英文規範**：正體中文僅限註解與說明；輸出與日誌一律使用英文。
- **強制編碼格式**：所有 *.ps1 檔案必須採用 UTF-8 with BOM。

---

## 4. AI 對話、實驗腳本與結果三位一體紀錄規範 (Lab Notebook SOP)
- 實驗與排查紀錄一律建立在 `.agents/experiments/<YYYY-MM-DD>_<Topic>/`。
- 必備 `EXPERIMENT.md`、`scripts/` 與 `logs/` 完整封裝。

---

## 5. 高齡友善與無障礙文件排版規範 (Senior-Friendly Documentation)
- 拒絕密集文字磚塊，控制段落長度並保留空行。
- 善用視覺圖示 (Emoji) 與結構化表格整理資訊。

---

## 6. 專案專屬指令執行稽核紀錄規範 (Project Command Audit Log)
- **專案專屬紀錄檔**：每個專案必須在 `.agents/COMMAND_HISTORY.md` 維護一份獨立且完整的終端指令稽核紀錄。
- **追溯與透明度**：記錄 AI 在該專案中所執行的所有 PowerShell、CMD、Git 與工具指令，包含時間戳記、工作目錄、結束代碼 (Exit Code) 與輸出摘要。
- **無損交接支援**：任何工程師或 AI 模型接手專案時，皆能透過該檔案 100% 掌握前人與 AI 的實際操作歷史。

