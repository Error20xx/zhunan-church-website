# 竹南教會網站：統一管理後台開發計畫

## 專案目標

在保留現有 Vue 3 公開網站設計與功能的前提下，逐步加入前後端分離架構與統一管理後台。第一階段只處理「生命見證」的新增、查詢、編輯與刪除，讓管理者能安全管理內容，公開網站則透過 API 讀取已發布的見證。

開發原則：使用假資料與測試帳號，不直接使用真實會友資料；所有寫入操作都必須由後端驗證管理員權限；不修改 `main`，每個階段在功能分支上完成與驗證。

## 技術架構

- 前端：現有 Vue 3、Vite、Vue Router、Composition API
- 後端：`backend/ZhunanChurch.Api`、.NET 10 LTS、C#、ASP.NET Core Web API
- ORM：Entity Framework Core、Npgsql
- 資料庫：Supabase PostgreSQL
- 身分驗證：Supabase Auth；ASP.NET Core 驗證 Supabase JWT 與管理員權限
- 圖片儲存：Supabase Storage（後續階段導入）
- 前端部署：Netlify
- 後端部署：Render + Docker
- 雲端方案：以 Supabase、Netlify、Render 免費方案為前提

資料流預期為：

```text
Vue 公開網站／管理後台
        ↓ HTTPS + JWT（管理後台寫入時）
ASP.NET Core Web API
        ↓ EF Core + Npgsql
Supabase PostgreSQL
        ↘ Supabase Storage（圖片，後續導入）
```

## 第一階段開發範圍

- 生命見證資料模型與資料庫表
- 公開見證的查詢 API
- 管理員專用生命見證 CRUD API
- Supabase Auth 登入與 JWT 權限驗證
- 管理後台的生命見證列表、新增、編輯、刪除
- 圖片欄位的基本設計；實際 Storage 上傳列入後續階段
- API、資料庫、驗證與部署的基本文件

## 不在本次開發範圍的功能

- 活動報名與報名名單管理
- 聚會報名付款或票券功能
- 會員／會友完整資料管理
- 財務、奉獻、收據與帳務功能
- 即時聊天、推播通知與郵件行銷
- 活動照片管理後台
- 聚會資訊管理後台
- 直接修改現有網站視覺設計或其他公開頁面內容
- 使用真實會友資料測試

## Phase 0：專案準備

- [x] 閱讀 `AGENTS.md` 並確認與架構決策一致
- [x] 重新檢查 Git 工作目錄狀態
- [x] 確認 Node.js、npm、Git 與 .NET SDK 版本
- [x] 建立並切換至 `feature/admin-cms`
- [x] 建立本 `PROJECT_PLAN.md`
- [x] 確認現有前端結構不搬移、不修改既有 Vue 程式碼
- [ ] 由開發者確認並追蹤 `AGENTS.md`
- [ ] 以 `npm.cmd run build` 驗證現有前端建置
- [ ] 比較建置前後 Git 狀態，確認沒有既有程式碼被修改

## Phase 1：環境及 Supabase 建置

- [x] 建立 Supabase 測試專案（免費方案）
- [x] 建立本機開發用 Supabase project URL 與 anon key（未寫入 repository）
- [x] 建立測試用管理員帳號，不使用真實會友資料（由開發者在 Supabase 管理）
- [x] 以 `appsettings.example.json` 與 User Secrets 規劃本機設定，不提交任何密鑰
- [x] 確認 .NET 10 SDK（10.0.404）與 Supabase PostgreSQL 連線工具設定
- [x] 初步記錄 Supabase Connection String、Project URL、Publishable Key 的安全設定方式
- [x] 以 Npgsql 執行 `SELECT 1` 驗證 Supabase PostgreSQL 連線（Development-only `/api/health/database` 已回傳 HTTP 200）

## Phase 2：資料庫設計

- [x] 設計 `testimonies` 資料表（欄位與型態已由 InitialCreate migration 定義）
- [x] 將 `content` 保留為 PostgreSQL `text[]`，C# 使用 `string[]`
- [x] 決定分類欄位使用 `text` 與 CHECK constraint（得救、醫治、特會心得）
- [x] 加入 `is_published`、`created_at`、`updated_at`（本階段未加入需求外的 `published_at`）
- [x] 以 `image` text 欄位預留 Supabase Storage object path
- [x] 建立 EF Core `Testimony` Entity 與 `AppDbContext`
- [x] 建立 `InitialCreate` migration 與可審查的 `InitialCreate.sql`（已套用至 zhunan-church-dev）
- [x] 建立僅 Development 明確指令執行、可重複的五筆虛構測試資料 seed 工具
- [x] 建立分類、發布／精選／日期與更新時間索引；UTC timestamp 使用 `timestamp with time zone`

## Phase 3：C# 後端 CRUD API

- [x] 建立 `backend/ZhunanChurch.Api` ASP.NET Core Web API 專案（.NET 10 Controller-based）
- [x] 設定 EF Core 10.0.4 與 Npgsql PostgreSQL provider 10.0.0（本階段僅安裝套件，不建立 DbContext）
- [x] 建立基本 HealthController 與 GET /api/health（生命見證 Controller 留待 Phase 3）
- [x] 建立 `TestimoniesController`
- [x] 實作 `GET /api/testimonies`
- [x] 實作 `GET /api/testimonies/{id}`
- [x] 實作管理員用 `POST /api/admin/testimonies`（僅 Development）
- [x] 實作管理員用 `PUT /api/admin/testimonies/{id}`（僅 Development）
- [x] 實作管理員用 `DELETE /api/admin/testimonies/{id}`（僅 Development）
- [x] 建立 DTO，避免直接暴露 EF Entity
- [x] 加入模型驗證、分頁、排序與錯誤回應格式
- [x] 啟用 Swagger／OpenAPI 供本機測試，僅 Development 環境註冊與啟用

> Phase 3 CRUD API 已完成並以五筆 Development seed 資料驗證。管理 API 目前刻意僅在 Development 回應；Phase 4 完成 Supabase Auth JWT 與管理員授權前，不得部署或對外開放管理路由。

## Phase 4：身分驗證及權限

- [x] 建立 Supabase Auth 測試管理員與一般使用者（開發測試帳號）
- [x] 設定 ASP.NET Core JWT Bearer 驗證
- [x] 設定 Supabase JWKS、ES256、issuer、audience、expiration 驗證
- [x] 定義 UID Allowlist 管理員權限判斷方式
- [x] 在所有管理 API 加上 `[Authorize(Policy = "AdminOnly")]`
- [x] 在後端驗證管理員 UID，不依賴前端路由保護
- [x] 建立 `GET /api/admin/me`
- [x] Swagger 加入 Bearer Token Authorize 設定（僅 Development）
- [ ] 建立前端登入、登出與 token 保存流程
- [ ] 建立前端 route guard
- [ ] 處理 token 過期與 401／403 狀態

### Phase 4 實際驗收紀錄

- [x] 管理員 Access Token：`GET /api/admin/me` 回傳 HTTP 200
- [x] 管理員 Access Token：`GET /api/admin/testimonies` 回傳 HTTP 200
- [x] 一般使用者 Access Token：`GET /api/admin/me` 回傳 HTTP 403
- [x] 一般使用者 Access Token：`GET /api/admin/testimonies` 回傳 HTTP 403
- [x] 測試腳本已修正為明確指定 API Base URL，避免 5190/5188 Port 不一致
- [x] 管理員新增、修改、刪除臨時文章的完整腳本驗收（HTTP 201/200/204/404，資料恢復 5 筆）
- [x] 一般使用者對 GET、POST、PUT、DELETE 四種管理操作的完整腳本驗收（均 HTTP 403）
- [ ] Vue 管理後台登入、登出與 route guard
- [ ] 前端 401/403 與 Token 過期處理

> Phase 4 核心後端授權驗收已完成。過期 Token、錯誤 Issuer、錯誤 Audience、錯誤簽章等進階安全測試保留至 Phase 8；Vue 登入介面與管理後台列入 Phase 5。

## Phase 5：統一管理後台

- [x] 建立 Supabase Client、Session 初始化與自動更新
- [x] 建立管理員登入、登出與 `/api/admin/me` 權限確認流程
- [x] 建立管理後台路由與前端 Route Guard
- [x] 建立 AdminLayout、總覽頁與生命見證列表頁
- [x] 串接管理列表搜尋、分類篩選與後端分頁
- [x] 建立可重複使用的 TestimonyForm
- [x] 串接生命見證新增、查詢、編輯與刪除 API
- [x] 加入表單驗證、Loading、Empty、Error 與刪除確認
- [x] 建立 `.env.example`，不提交前端機密
- [x] 前端 `npm run build` 成功
- [x] Phase 5.1 修正後台 CSS namespace、登入頁版面與品牌名稱
- [x] 管理總覽統計改由管理 API 實際資料計算
- [x] 後端 CORS 以 `Cors:AllowedOrigins` 限制本機來源
- [ ] 使用瀏覽器實際完成管理員登入與 CRUD 驗收
- [ ] 使用瀏覽器驗證未登入與一般使用者 Route Guard
- [ ] 完成 RWD 多尺寸人工檢查

### Phase 5.2 調整紀錄

- [x] 將統計卡片與生命見證管理列表整合
- [x] `/admin` 改為重新導向 `/admin/testimonies`
- [x] 新增 `GET /api/admin/testimonies/statistics`（AdminOnly、資料庫端統計）
- [x] 管理列表支援 `featured` 與 `isPublished` 共同篩選及資料庫端分頁
- [x] 移除文章即時預覽，保留段落陣列轉換與離開提醒
- [x] 統一管理後台繁體中文介面及 Lucide 圖示
- [x] 修正登入頁卡片、輸入框、密碼按鈕與 RWD 樣式
- [x] 前端與後端 Build 成功
- [ ] Phase 5.2 瀏覽器人工驗收（登入、統計、篩選、手機版與公開路由回歸）

### Phase 5.3 調整紀錄

- [x] 側邊欄改用 Lucide 圖示並保留可擴充 AdminLayout
- [x] 新增可存取的 `ConfirmDialog.vue`，支援 Escape、遮罩關閉與焦點操作
- [x] 新增文章勾選、目前頁面全選與批次刪除操作
- [x] 新增 `POST /api/admin/testimonies/bulk-delete`，AdminOnly、最多 50 筆、交易式全有或全無
- [x] 批次刪除成功後重新取得列表與統計
- [x] 保留 PostgreSQL `text[]` 與 C# `string[]`
- [ ] 瀏覽器人工驗收批次刪除、Modal、Checkbox 與 RWD

## Phase 6：原本網站 API 串接（已完成）

- [x] 建立前端 API client 與 base URL 設定
- [x] 公開見證列表改由 API 讀取
- [x] 公開見證詳情改由 API 讀取
- [x] 保留 API 失敗時的友善錯誤畫面
- [x] 評估靜態資料 fallback；決定公開頁面以 API 為唯一來源，不使用靜態 fallback
- [x] 確認只有 `is_published` 的資料會出現在公開頁面
- [x] 更新前端 loading、空狀態與分頁行為

> 原始 Phase 6 七項工作、Phase 6.4-A 與 Phase 6.4-B 的使用者驗收均已完成。HTTP 500 與草稿實際資料驗收為使用者決定跳過，已明確記錄為跳過，不視為實測通過。

## Phase 7：圖片管理（進行中；待確認後開始實作）

- [ ] 建立 Supabase Storage bucket
- [ ] 定義圖片檔案類型、大小與尺寸限制
- [ ] 實作管理後台圖片選取與預覽
- [ ] 實作上傳至 Supabase Storage
- [ ] 將 object path 寫入後端資料庫
- [ ] 處理替換圖片與刪除舊圖片
- [ ] 公開頁面使用安全且可控的圖片 URL
- [ ] 加入圖片載入失敗 fallback

### Phase 7 開發目標與範圍

- 建立 Supabase Storage 圖片儲存流程，供管理後台選取、預覽與上傳見證文章圖片。
- 將安全可控的 object path 儲存至既有文章圖片欄位，不修改既有文章內容與資料表結構，除非後續盤點證明必要。
- 支援替換圖片、清理舊圖片，以及公開頁面的安全圖片 URL 與 fallback。

### Phase 7.1：Supabase Storage 與圖片管理安全規劃（已完成）

#### 現況盤點

- 前端 Supabase Client 位於 `src/lib/supabase.js`，只使用 `VITE_SUPABASE_URL` 與 `VITE_SUPABASE_PUBLISHABLE_KEY`，Session 持久化並自動更新。
- 後端使用 Supabase Auth JWT、JWKS、AdminOnly UID Allowlist；Service Role Key 尚未放入前端或現有設定。
- `Testimony.Image`、`TestimonyDto.Image` 與 PostgreSQL `image text` 目前接受 nullable 字串。
- 管理表單目前編輯圖片路徑文字；公開卡片、首頁與詳情透過 `ImageWithFallback.vue` 讀取 URL，null／載入失敗有 fallback。
- 目前圖片來源包含既有相對路徑與外部 URL；尚未發現 Supabase Storage bucket、Storage API 或 Policy 設定。

#### 建議架構與安全規劃

- 建議使用 Private Bucket `testimony-images`，由後端受 AdminOnly 保護的 API 代理上傳／刪除；公開頁面使用短期 signed URL 或後端產生的受控 URL。
- 不使用前端 Service Role Key；前端僅保留 Publishable Key 與後端 API Base URL。
- 若確認圖片完全公開且不含敏感資料，才評估 Public Bucket；Private Bucket 預設較符合最小權限原則。
- Object path 建議：`testimonies/{testimonyId}/{guid}.{normalizedExtension}`，禁止使用原始檔名作為唯一識別，並限制只能寫入 `testimonies/` 前綴。
- 替換流程：先上傳並驗證新物件，再更新文章 image path；確認新路徑成功後，僅刪除屬於該文章且未被共用的舊路徑。
- 預計 API：`POST /api/admin/testimonies/{id}/image`、`DELETE /api/admin/testimonies/{id}/image`，均需 AdminOnly。

#### Bucket、Policy、欄位與圖片規格

- Bucket 初始建議 Private；禁止匿名 upload、update、delete。
- Storage Policy 應限制路徑前綴與管理員操作；Service Role Key 只放後端 User Secrets／Render Secret Environment Variables，禁止進入 Git、前端 bundle、日誌或 Response。
- 既有 `image text nullable` 先維持，不新增 Migration；以 object path 或既有完整 URL 相容處理。
- 接受 JPG／JPEG、PNG、WebP，單檔上限 5 MB；後端同時驗證 MIME、檔案 signature／實際格式與副檔名。
- 建議最大尺寸長寬各不超過 4096px，拒絕 SVG／可執行內容；伺服器重新命名、限制路徑並以串流／大小上限避免濫用。
- 保留 `ImageWithFallback.vue`，相容既有相對路徑、外部 URL、null 與失效 Storage URL。

#### 相依性與風險

- 前置條件：確認 Bucket 可見性、Storage Policy、後端安全憑證來源與 signed URL 策略。
- Phase 7.2 順序：設定與 Storage 抽象 → 檔案驗證 → 上傳／刪除 API → 隔離測試檔權限與清理流程。
- 主要風險：Service Role Key 洩漏、任意路徑刪除、舊 URL 失效、孤兒檔案、共用物件誤刪、偽造檔案與 signed URL 過期。
- 本階段只完成盤點與規劃；未建立／刪除 Bucket、未修改 Policy、資料庫、文章或程式碼。

#### Phase 7.2：後端圖片管理基礎實作（已完成）

- [x] 已確認後端目前沒有 Supabase Storage SDK、Storage HTTP Client 或圖片管理 Service。
- [x] 已確認現有 `image` 欄位與 DTO 為 nullable text，公開 API 直接回傳目前字串值，尚未產生 Signed URL。
- [x] 已確認前端 Supabase Client 只使用 Publishable Key；Service Role Key 未出現在前端程式碼或追蹤設定檔。
- [x] Supabase Private Bucket `testimony-images` 已存在，Storage API 回應 HTTP 200，`public=false`。
- [x] Bucket 檔案大小限制為 5 MB，Allowed MIME Types 為 `image/jpeg`、`image/png`、`image/webp`。
- [x] User Secrets 已設定 ProjectUrl、StorageBucket、ServiceRoleKey 與 ConnectionStrings:Supabase；本次未輸出值。
- [x] PostgreSQL Health API HTTP 200，資料庫連線成功，未執行 Migration。
- [ ] C# Supabase SDK：目前未安裝 Supabase C# SDK；後續採官方 Storage HTTP API 或相容 HttpClient，不在本階段自行升級套件。
- [x] 新增 `IImageValidationService`／`ImageValidationService`，限制 5 MB 並驗證 PNG、JPEG、WebP signature。
- [x] 新增 `ISupabaseStorageService`／`SupabaseStorageService`，限制 `testimony-images` Bucket 與 `testimonies/` 路徑。
- [x] 新增 AdminOnly `POST /api/admin/testimonies/{id}/image` 與 `DELETE /api/admin/testimonies/{id}/image`。
- [x] 上傳成功後更新 Image path；更新失敗嘗試清理新物件；舊外部／相對 URL 不直接刪除。
- [x] JPEG／WebP 尺寸解析、Signed URL 轉換、Mock HttpClient 測試與補償測試已完成；自動化測試 29 passed。
- [x] 真實 Private Bucket 圖片上傳、Signed URL 讀取與精確刪除 Smoke Test 已完成；未授權 API 回歸仍由既有 Phase 4 權限測試涵蓋。

Phase 7.2 前置設定已具備；本次已修改後端基礎程式碼，但未修改資料庫、文章、Storage Policy 或部署設定。新版 `sb_secret_` API Key 僅作為 Storage API 的伺服器端 API Key／Authorization Bearer 使用，不作為 Supabase JWT Bearer Token 驗證使用。後端 Build 已成功（0 warnings、0 errors）。

### Phase 7 小階段與相依性

1. **Phase 7.1 Storage 與安全規劃**：確認 bucket、檔案類型／大小／尺寸限制、RLS／Storage Policy 與環境變數；前置條件為 Supabase 專案與 Phase 6 完成。
2. **Phase 7.2 後端圖片管理基礎**：規劃或實作受 AdminOnly 保護的上傳／刪除流程與 object path 驗證；相依於 7.1，不能暴露 Service Role Key。
3. **Phase 7.3 管理後台選取與預覽**：接入檔案選取、預覽、上傳 Loading／Error 與替換流程；相依於 7.2，不影響既有 CRUD 表單欄位。
4. **Phase 7.4 公開圖片 URL 與 fallback**：確認公開頁面安全取得圖片、失效 URL fallback 與舊資料相容；相依於 7.2／7.3。
5. **Phase 7.5 測試與文件**：測試權限、檔案限制、替換／刪除、RWD、Build 與回歸；完成後才可結案 Phase 7。

### Phase 7 驗收標準

- [ ] 未登入或一般使用者不能上傳／刪除圖片。
- [ ] 僅允許規定檔案類型、大小與尺寸。
- [ ] 上傳成功後 object path 與文章資料正確同步。
- [ ] 替換圖片會安全處理舊圖片，不影響文章內容。
- [ ] 公開頁面不暴露私密金鑰或不受控 URL，圖片失效時有 fallback。
- [ ] 既有見證列表、詳情、首頁、管理 CRUD 與 RWD 不受破壞。
- [ ] 前後端 Build 與瀏覽器驗收完成。

## Phase 8：測試及安全性

- [ ] 建立 API 單元測試
- [ ] 建立 API 整合測試
- [ ] 測試未登入者不能寫入
- [ ] 測試一般使用者不能執行管理員操作
- [ ] 測試輸入驗證、SQL injection 與錯誤處理
- [ ] 測試 CORS 僅允許正式前端網域
- [ ] 測試公開 API 不洩漏草稿內容
- [ ] 測試前端管理後台路由保護
- [ ] 執行前端 build 與後端 build
- [ ] 不使用真實會友資料進行測試

## Phase 9：免費雲端部署

- [ ] 建立後端 Dockerfile
- [ ] 本機建立並測試 Docker image
- [ ] 建立 Render Web Service
- [ ] 設定 Render 的環境變數與 health check
- [ ] 設定 Supabase PostgreSQL connection string
- [ ] 設定 Netlify build command 與 publish directory
- [ ] 設定 Netlify API base URL
- [ ] 設定 production CORS
- [ ] 建立 Netlify SPA redirect
- [ ] 驗證前端、後端、資料庫跨服務連線
- [ ] 記錄免費方案限制與 cold start 行為

## Phase 10：文件與面試準備

- [ ] 更新 README 的本機啟動與部署方式
- [ ] 補充前端、後端、資料庫與驗證架構圖
- [ ] 補充 API endpoint 文件
- [ ] 補充資料庫 schema 與 migration 說明
- [ ] 補充環境變數與密鑰管理說明
- [ ] 補充錯誤處理與安全性決策
- [ ] 補充免費雲端部署流程
- [ ] 整理面試用的技術選型與 trade-off
- [ ] 整理從靜態資料遷移至 API 的過程
- [ ] 建立最終驗收清單

## Phase 6.3：公開見證文章 API 串接

- [x] 完成公開 API 與前端資料格式盤點
- [x] 新增不攜帶管理員 Token 的公開 API client
- [x] 公開見證故事列表改由 `GET /api/testimonies` 取得
- [x] 公開見證故事詳情改由 `GET /api/testimonies/{id}` 取得
- [x] 加入 Loading、Error、Empty 與 Not Found 狀態
- [x] 保留分類、精選、排序與既有路由版面
- [x] npm build 通過
- [x] 完成 `GET /api/testimonies` 公開 API
- [x] 完成 `GET /api/testimonies/{id}` 單篇文章公開 API
- [x] `TestimoniesView.vue` 改用 `publicApiRequest()`
- [x] `TestimonyDetailView.vue` 改用 `publicApiRequest()`
- [x] 公開 API 不需要管理員 JWT
- [x] 後端僅回傳已發布見證文章，草稿不得透過公開 API 取得
- [x] 前端與後端 Build 均已成功
- [x] Phase 6.3 已完成驗收

## Phase 6.4：公開網站整合驗收

- [ ] 公開見證文章列表與分類功能測試
- [ ] 文章詳情頁、上一篇／下一篇功能測試
- [ ] 草稿文章存取限制測試
- [ ] API 錯誤處理、載入狀態與空資料狀態測試
- [ ] 390px、768px、1440px RWD 測試
- [ ] 管理後台 CRUD 與發布功能回歸測試
- [ ] 管理後台新增、修改、發布及取消發布後公開資料同步測試

### Phase 6.4 實際驗收紀錄

- [x] 本機 API Health 與 Database Health 均回傳 HTTP 200
- [x] 公開列表 API 回傳 HTTP 200，`items` 可讀取
- [x] 公開單篇已發布文章 API 回傳 HTTP 200
- [x] 不存在文章 ID 回傳 HTTP 404
- [x] 非法 `pageSize=51` 回傳 HTTP 400
- [x] 公開分類篩選與精選篩選 API 回傳正確結果
- [ ] 瀏覽器整合驗收（列表、詳情、RWD、錯誤狀態）
- [ ] 管理後台 CRUD 與發布狀態同步回歸

#### 2026-11-27 公開前台瀏覽器驗收

- [ ] 本次未完成瀏覽器人工驗收：目前工作環境沒有可連線的 Chrome DevTools remote debugging（127.0.0.1:9222），且前後端服務當下未運作。
- [ ] 因此未將 7 篇列表、分類、詳情切換、錯誤狀態、Console 與 390/768/1440px RWD 標記為通過。
- [ ] 未修改資料庫、ID 20/21 測試文章或公開網站程式碼。

#### Phase 6.4 測試備註

- 2026-11-27：本機 API 唯讀確認目前共 7 筆，ID 1～5 為原有開發 seed，ID 20、21 為使用者自行新增的驗收測試資料；本次未刪除或修改任何資料。7 筆目前均為 `isPublished=true`，因此草稿存取限制尚未完成驗證。

## Phase 5.3.2：Admin UI CSS 隔離與版面修正

- [x] 側邊欄 Lucide Icon 使用 flex、固定尺寸與間距
- [x] 品牌區新增分隔線並限制於 `.admin-app`
- [x] 修正分類 select value 與驗證分類一致
- [x] 統一後台表單輸入框、select 與 focus 樣式
- [x] 批次刪除工具列左右對齊並支援手機換行
- [x] npm build 與 dotnet build 通過
- [ ] 使用瀏覽器完成 390px、768px、1440px 與公開頁面回歸驗收

## Phase 5.3.1：未儲存變更確認視窗

- [x] 將刪除確認視窗重構為可重用 ConfirmDialog
- [x] 以表單標準化快照比較 dirty state，支援恢復原值清除 dirty
- [x] 以自訂 ConfirmDialog 處理站內路由離開與取消操作
- [x] 以 beforeunload 保護重新整理及關閉分頁
- [x] 登出流程先經由路由守衛，再清除 Session
- [x] 移除管理後台未儲存變更的 window.confirm
- [x] npm build 通過
- [ ] 瀏覽器逐項驗收 Escape、焦點、390/768/1440px 與所有離開入口

## 分支與變更規則

- `main` 僅保留可部署狀態，不直接修改。
- 本次 Phase 0 準備工作使用 `feature/admin-cms`。
- 後續每個階段應先確認範圍，再在此功能分支或其子分支實作。
- 本次不執行 commit、push、merge 或正式部署。
- `AGENTS.md` 是目前既有未追蹤檔案，需由專案擁有者決定是否納入版本控制。

### Phase 6.4-A：首頁精選見證狀態與管理提示（已完成）

- 程式碼檢查：後端維持單一管理員設計，使用 CountAsync 與 HTTP 409 限制最多 3 篇精選；暫不導入 Advisory Lock，未來增加管理員時再評估交易鎖定。
- 首頁：補上公開 API 載入中的 Loading、失敗 Error 與無精選文章 Empty 狀態，仍只顯示已發布精選文章且最多 3 篇。
- 後台精選數量動態提示：已完成；表單顯示目前精選數量 X / 3，編輯中的精選文章會排除自身計數，達上限時停用其他文章的 Checkbox。
- 前端 Build：已成功（Vite 6.4.3）。
- 後端 Build：沿用先前成功紀錄，本次未修改後端。
- 瀏覽器人工驗收：已完成（使用者已完成實際瀏覽器驗收）。
- Phase 6.4-A 修正：編輯精選文章的數量顯示改為包含目前文章的資料庫總數；Checkbox 僅在編輯非精選文章或新增文章且達 3 篇時停用。
- Phase 6.4-A 修正：公開首頁卡片移除非同步載入後無法再次觸發的 reveal 狀態，保留公開 API、Error 與 Empty 狀態。
- 本次前端 Build：成功；瀏覽器人工驗收：已完成。
- Phase 6.4-A 即時數量修正：以原始精選狀態與目前 Checkbox 狀態計算 effectiveFeaturedCount，取消／重新勾選時即時更新顯示與上限提示；前端 Build 成功，瀏覽器人工驗收已完成。

### Phase 6.4-B：公開網站整合驗收（進行中）

- [ ] 公開文章列表與分類篩選瀏覽器驗收
- [ ] 詳情頁、上一篇／下一篇與 URL／內容一致性驗收
- [ ] 草稿文章無法透過公開 API 或直接網址取得
- [ ] API Loading、Error、Empty、404 狀態驗收
- [ ] 390px、768px、1440px 公開頁面 RWD 驗收
- [ ] 管理後台 CRUD 回歸驗收
- [ ] 發布／取消發布後公開網站資料同步驗收
- [ ] 其他公開頁面回歸驗收

#### Phase 6.4-B 第一階段：公開見證列表整合驗收（已完成）

- [x] `TestimoniesView.vue` 使用 `publicApiRequest('/api/testimonies?page=1&pageSize=50')`，公開請求不附加管理員 JWT。
- [x] 公開 API 分類查詢實測：得救 3 筆、醫治 2 筆、特會心得 3 筆。
- [x] 公開 API 精選查詢實測：`featured=true` 回傳 3 筆，`featured=false` 回傳 5 筆。
- [x] 公開 API 回傳的文章均為 `isPublished=true`；本次 API 查詢共 8 筆。
- [x] API 回應包含 `id`、`title`、`excerpt`、`author`、`category`、`date`、`image`、`featured`、`content` 等欄位。
- [x] 公開見證列表透過公開 API 取得資料。
- [x] 全部文章顯示正確，共 8 篇。
- [x] 得救、醫治、特會心得分類篩選與切換後資料更新正常（3、2、3 篇）。
- [x] 精選與非精選 API 查詢正常（3、5 篇）。
- [x] 文章卡片標題、摘要、作者、分類、圖片與日期與 API 資料一致。
- [x] 點擊卡片可進入正確文章詳情。
- [x] 前端分頁與分類切換正常。
- [x] 公開 API 不附加管理員 JWT。
- [x] 公開列表不顯示未發布文章的邏輯已確認。
- [x] 瀏覽器人工驗收已完成（使用者回報）。
- [ ] Loading、Error、Empty 的獨立情境測試列入後續整合驗收。

#### 發現的問題

- 公開列表目前採一次取得最多 50 筆後由前端分頁；目前 8 筆資料的瀏覽器驗收已完成。
- 公開列表頁不提供精選／非精選篩選 UI；此為目前產品決策，不視為 Bug，也不在本階段新增。

#### Phase 6.4-B 第二階段：公開見證詳情頁整合驗收（已完成）

- [ ] 詳情頁 API 取得單篇已發布文章
- [ ] 標題、作者、日期、分類與內文與 API 資料一致
- [ ] 圖片與 null fallback 顯示正常
- [ ] 上一篇／下一篇切換正常
- [ ] URL ID 與文章內容保持同步
- [ ] 快速連續切換時沒有舊回應覆蓋新文章
- [ ] 不存在 ID 顯示 HTTP 404／Not Found
- [ ] 草稿直接輸入網址無法取得內容
- [x] 已發布文章詳情正常顯示。
- [x] 直接輸入文章網址正常。
- [x] 標題、作者、日期、分類與內文正確。
- [x] 文章圖片及 fallback 正常。
- [x] 上一篇／下一篇正常切換。
- [x] URL 與文章內容同步。
- [x] 快速連續切換不會被舊 API 回應覆蓋。
- [x] 切換文章後正常回到頁面頂部。
- [x] 不存在文章顯示 404。
- [x] Loading、Error、Not Found 畫面已完成瀏覽器驗收。

#### 第二階段唯讀 API 檢查紀錄

- [x] 已發布文章 ID 3：HTTP 200，Response 包含標題、摘要、作者、分類、日期、圖片、精選狀態、content 與發布狀態。
- [x] 已發布文章 ID 2：HTTP 200。
- [x] 不存在文章 ID 999999：HTTP 404。
- [x] 不合法 ID `abc`：路由約束未匹配，HTTP 404，符合公開 API 不暴露資料的設計。
- [x] 公開詳情 API 由 `GetPublishedByIdAsync` 限制 `IsPublished=true`，Controller 不需要管理員 JWT。
- [x] `TestimonyDetailView.vue` 使用 route params watcher、`requestSequence` 防止舊回應覆蓋新文章，並在切換時捲動至頂部。
- [x] 圖片 null 時由 `ImageWithFallback.vue` 顯示 fallback；詳情圖片桌面高度 360px、手機高度 220px。
- [ ] 草稿 ID 直接網址測試：目前資料庫沒有可用的未發布文章，未建立或修改測試資料，因此尚未驗收。
- [x] 瀏覽器實際點擊上一篇、下一篇、快速連續切換、Loading、Error、Not Found 與圖片尺寸：使用者已完成人工驗收。

#### 第二階段發現與結論

- API 與前端詳情資料流程目前未發現程式碼層級錯誤。
- 未能完成草稿直接網址測試，原因是目前可查資料均為已發布狀態；不得以此推論草稿測試通過。

#### Phase 6.4-B 第三階段：草稿存取限制與 API 錯誤處理驗收（完成；部分項目經使用者決定跳過）

- [x] HTTP 400 錯誤處理
- [x] HTTP 404 錯誤處理
- [x] API 關閉或網路中斷時，列表與詳情 Error UI 正常顯示
- [x] API 請求失敗後 Loading 正常結束，不會永久卡住
- [x] API 恢復後列表與詳情頁可重新載入並取得資料

#### 第三階段唯讀檢查與 API 測試紀錄

- [x] 公開列表 Service 使用 `Where(item => item.IsPublished)`。
- [x] 公開單篇 Service 使用 `item.IsPublished && item.Id == id`，草稿不會由公開查詢回傳。
- [x] 公開 Controller 未套用管理員授權，公開 API 不附加管理員 JWT。
- [x] 非法分頁 `pageSize=51` 實測 HTTP 400。
- [x] 不存在文章 ID `999999` 實測 HTTP 404。
- [x] 不合法 ID `abc` 因路由約束不匹配回傳 HTTP 404。
- [x] 前端 API Client 保留 HTTP status；公開詳情頁分開處理 404、5xx、網路錯誤，並在 finally 結束 Loading。
- [x] 草稿存取限制已有程式碼檢查：公開列表與單篇查詢均限制 `IsPublished=true`；本階段未進行實際資料驗證。
- [跳過] HTTP 500 實際錯誤處理測試：使用者決定不納入本階段驗收。

#### 第三階段瀏覽器人工驗收補充紀錄

- [x] 公開列表 API 中斷時 Error UI 正常顯示。
- [x] 公開詳情 API 中斷時 Error UI 正常顯示。
- [x] 失敗後 Loading 正常結束。
- [x] API 恢復後列表及詳情重新載入正常。
- [x] HTTP 400、HTTP 404 實測通過。
- [x] API 停止／恢復服務層測試通過，PostgreSQL 未受影響。
- [跳過] HTTP 500 實際錯誤處理測試：使用者決定不納入本階段驗收。
- [跳過] 草稿不出現在公開列表的實際測試：使用者決定不納入本階段驗收。
- [跳過] 草稿直接網址存取測試：使用者決定不納入本階段驗收。
- [跳過] 草稿單篇公開 API HTTP 404 實測：使用者決定不納入本階段驗收。

#### 第三階段本機網路中斷／恢復測試紀錄

- [x] 測試前 API Health HTTP 200，前端 `/testimonies` HTTP 200。
- [x] 暫停 ASP.NET Core API 程序後，API Health 無法連線；前端開發伺服器仍正常，未停止 PostgreSQL。
- [ ] 列表與詳情頁的瀏覽器 Error UI、Console 與 Network：本次環境無可操作瀏覽器控制介面，未標記為通過。
- [x] 以 `dotnet run` 恢復 API 後，API Health HTTP 200、公開詳情 ID 3 HTTP 200，前端 `/testimonies` HTTP 200。
- [ ] Loading 不永久卡住與瀏覽器恢復後重新載入：待人工瀏覽器驗收。
- [ ] 本次未修改程式碼、資料庫、文章或 PostgreSQL 服務。

#### Phase 6.4-B 第四階段：RWD 與整體回歸驗收（進行中）

- [x] 390px 手機版 RWD：使用者已完成實際瀏覽器驗收
- [x] 768px 平板版 RWD：使用者已完成實際瀏覽器驗收
- [x] 1440px 桌面版 RWD：使用者已完成實際瀏覽器驗收
- [ ] 公開首頁回歸
- [ ] 公開見證列表與詳情回歸
- [ ] 管理員登入與登出
- [ ] 管理後台見證文章 CRUD
- [ ] 精選文章最多 3 篇限制
- [ ] 發布與取消發布同步
- [ ] 其他公開頁面及路由回歸
- [ ] 前端與後端 Build

#### 第四階段剩餘驗收執行順序

1. 公開網站功能回歸
   - [ ] 首頁精選文章與 Loading／Error／Empty
   - [ ] 公開列表、分類、分頁與卡片連結
   - [ ] 詳情頁、上一篇／下一篇與 Not Found
   - [ ] 其他公開頁面與路由
2. 管理後台功能回歸
   - [ ] 管理員登入與登出、Route Guard
   - [ ] 見證故事新增、讀取、修改、刪除
   - [ ] 精選文章最多 3 篇限制與 HTTP 409
   - [ ] 發布／取消發布後公開網站同步
3. 建置驗證
   - [ ] `npm.cmd run build`
   - [ ] `dotnet build backend/ZhunanChurch.Api/ZhunanChurch.Api.csproj --no-restore`

#### 第四階段 RWD 驗收紀錄

- [x] 390px 手機版：使用者完成實際瀏覽器驗收並通過。
- [x] 768px 平板版：使用者完成實際瀏覽器驗收並通過。
- [x] 1440px 桌機版：使用者完成實際瀏覽器驗收並通過。
- [ ] 上述以外的功能回歸與 Build 尚未完成，Phase 6 尚未結案。

#### 第四階段第二部分：公開網站功能回歸紀錄

HTTP 可達性檢查（非瀏覽器互動驗收）：

- [x] `/`、`/about`、`/testimonies`、`/testimonies/3`、`/gallery`、`/attendance-notice` 與未知路徑均回傳 HTTP 200，代表 Vite SPA 路由入口可達。
- [ ] 無法透過本次環境確認畫面渲染、點擊、導覽、Console 或 Network；Chrome DevTools remote debugging 不可用。

公開首頁：

- [x] 首頁精選文章、卡片內容與導覽：使用者完成瀏覽器人工驗收。

公開見證列表：

- [x] 公開見證列表、分類篩選與分頁：使用者完成瀏覽器人工驗收。
- [x] 卡片內容及連結：使用者完成瀏覽器人工驗收。

公開見證詳情：

- [x] 詳情頁、上一篇／下一篇與 URL／文章內容同步：使用者完成瀏覽器人工驗收。

其他公開頁面：

- [x] `/about`、`/gallery`、`/attendance-notice` 與 Not Found：使用者完成瀏覽器人工驗收。

#### 公開網站功能回歸完成紀錄

- [x] 首頁精選文章與導覽
- [x] 公開見證列表、分類篩選、分頁、卡片內容及連結
- [x] 詳情頁、上一篇／下一篇、URL 與文章內容同步
- [x] About、Gallery、Attendance Notice、Not Found
- [ ] Loading／Error／Empty 的獨立故障情境仍依第三階段紀錄處理

本部分已由使用者完成實際瀏覽器人工驗收；管理後台回歸與前後端 Build 尚未完成。

#### 第四階段第三部分：管理後台功能回歸驗收（進行中）

- [ ] 管理員登入與登出
- [ ] 未登入直接進入管理頁面的限制與 Route Guard
- [ ] 見證文章新增
- [ ] 見證文章編輯
- [ ] 見證文章刪除
- [ ] 精選文章最多 3 篇
- [ ] 取消精選後重新選取
- [ ] 發布與取消發布
- [ ] 管理後台修改後公開網站同步
- [ ] HTTP 409 精選上限防護
- [ ] 前端 Build
- [ ] 後端 Build

#### 第四階段第三部分：管理後台登入與權限回歸驗收紀錄

- [x] 管理員使用正確帳密登入：使用者完成瀏覽器人工驗收。
- [x] 登入成功後進入管理後台：使用者完成瀏覽器人工驗收。
- [x] 登出清除登入狀態：使用者完成瀏覽器人工驗收。
- [x] 登出後無法直接存取管理頁面：使用者完成瀏覽器人工驗收。
- [x] 未登入直接輸入 `/admin`：使用者完成瀏覽器人工驗收。
- [x] 未登入直接輸入 `/admin/testimonies`：使用者完成瀏覽器人工驗收。
- [x] Route Guard 導向登入頁：使用者完成瀏覽器人工驗收；並保留 Session 初始化程式碼檢查紀錄。
- [x] 重新整理後登入狀態正常：使用者完成瀏覽器人工驗收。
- [x] 未授權 `GET /api/admin/me` 實測 HTTP 401。
- [x] 未授權 `GET /api/admin/testimonies` 實測 HTTP 401。
- [ ] Browser Console、Network 與實際畫面：未驗收，DevTools remote debugging 不可用。

#### 第四階段第四部分：見證文章 CRUD 回歸驗收（進行中）

- [ ] 管理員查詢見證故事列表與統計
- [ ] 新增見證故事
- [ ] 編輯見證故事
- [ ] 刪除見證故事
- [ ] 表單驗證與錯誤訊息
- [ ] 未儲存變更確認視窗
- [ ] 儲存成功後列表與統計更新
- [ ] CRUD 回歸過程不修改既有正式文章

#### CRUD 回歸執行紀錄

- [x] API Health HTTP 200。
- [x] 未附加管理員 Token 呼叫管理列表 API 回傳 HTTP 401，授權限制仍生效。
- [x] 前端管理列表路由 HTTP 入口可達（HTTP 200）。
- [ ] 管理列表畫面、統計、搜尋、分類、分頁與狀態：未驗收。
- [ ] 建立 `[TEST-CRUD-20261128]` 專用測試文章：Blocked；目前沒有可操作的管理員瀏覽器 Session，未建立任何測試資料。
- [ ] 編輯測試文章：Blocked；沒有測試文章 ID。
- [ ] 刪除測試文章：Blocked；沒有測試文章 ID，未執行刪除操作。
- [ ] 表單驗證、未儲存變更、成功／失敗提示與 Loading：未驗收。
- [ ] 測試文章 ID、測試結果與清理結果：無；本次未建立測試文章。

本次未修改原有 8 篇文章、精選狀態、資料庫、權限或管理員帳號；未執行 Migration、Commit、Push 或部署。

本次未修改程式碼、資料庫、文章或權限，也未進入管理後台回歸測試。

#### 第四階段唯讀盤點與驗收計畫

頁面範圍：

- 公開：首頁、見證列表、見證詳情、關於我們、活動照片、聚會／通知等既有公開路由。
- 管理：管理員登入、見證故事列表、見證故事新增、編輯表單與確認對話框。

RWD 驗收基準：

- [ ] 390px：確認無水平捲動、卡片單欄、表單欄位與按鈕可操作、手機 Sidebar 可開關。
- [ ] 768px：確認雙欄／單欄切換、圖片比例、導覽列與管理表格可閱讀。
- [ ] 1440px：確認內容最大寬度、卡片排列、Sidebar、彈窗與通知訊息對齊。

整體回歸清單：

- [ ] 首頁精選文章最多顯示 3 篇，Loading／Error／Empty 正常。
- [ ] 公開見證列表、分類、分頁與卡片連結。
- [ ] 公開詳情、上一篇／下一篇、圖片 fallback 與 Not Found。
- [ ] 管理員登入、登出、Route Guard 與返回公開網站。
- [ ] 見證故事新增、讀取、修改、刪除及未儲存變更提示。
- [ ] 精選文章最多 3 篇及 HTTP 409 防護。
- [ ] 發布／取消發布後重新載入公開網站的同步結果。
- [ ] 關於我們、活動照片、通知頁與其他公開路由回歸。
- [ ] 前端 `npm.cmd run build`。
- [ ] 後端 `dotnet build backend/ZhunanChurch.Api/ZhunanChurch.Api.csproj --no-restore`。

目前狀態：本段為唯讀盤點；尚未進行 390px、768px、1440px 的瀏覽器實際驗收，也尚未將任何未測項目標記為通過。

#### 第四階段 390px 手機版實際驗收紀錄

- [ ] 本次未完成瀏覽器實際驗收：雖然本機存在 Chrome 程序，但未提供可操作的瀏覽器控制介面，Chrome DevTools remote debugging `127.0.0.1:9222` 連線逾時。
- [ ] 因此首頁、公開列表、詳情、Gallery、通知頁、Not Found、管理登入、管理列表與新增／編輯表單均未標記為通過。
- [ ] 水平溢出、圖片比例、文字換行、Sidebar、表格、彈窗與通知均待使用者以 390×844 瀏覽器人工驗收。
- [ ] 本次未修改程式碼、資料庫、文章或權限設定；無截圖證據可提供。

#### Phase 6.4-B 驗收標準

- 公開列表實際顯示 API 回傳的已發布文章，分類、精選與分頁結果一致。
- 詳情頁的 URL、文章內容、上一篇／下一篇及推薦內容保持一致。
- 草稿文章透過公開 API 與直接網址均回傳 Not Found，不得洩漏內容。
- Loading、Error、Empty、404 狀態均可由瀏覽器實際重現且不永久卡住。
- 390px、768px、1440px 無水平溢出、重疊或不可操作元件。
- 管理後台 CRUD、發布、取消發布與精選設定回歸測試完成。
- 發布狀態變更後重新載入公開網站，資料與後端狀態一致。
- 公開網站其他路由及管理員登入流程未受影響。

### Phase 7 啟動條件（已確認）

Phase 7「圖片管理」僅在以下條件全部滿足後啟動：

- [x] 原始 Phase 6 七項功能均已完成並記錄最終狀態
- [x] Phase 6.4-A 與 Phase 6.4-B 使用者驗收完成；明確跳過項目已註記
- [x] 前端與後端 Build 已有成功紀錄
- [x] 沒有使用者回報的重大未處理 Bug
- [x] `PROJECT_PLAN.md` 已記錄 Phase 6 最終狀態與驗收證據

#### Phase 7.2 第二階段：Signed URL 與公開 DTO 整合（進行中）

- [x] `ISupabaseStorageService`／`SupabaseStorageService` 新增 Private Bucket Signed URL 產生功能，效期固定為 3600 秒；Signed URL 不寫入資料庫。
- [x] 僅允許 `testimonies/{testimonyId}/{file}` 且符合指定文章 ID 的 Storage path 進行簽署，外部 URL、既有相對路徑與 `null` 保持相容。
- [x] 公開列表與單篇 API 在 DTO 組裝後轉換受控 Storage path；簽署失敗時記錄非敏感警告並將圖片設為 `null`，文章資料仍正常回傳。
- [x] 同一列表內相同物件路徑只建立一次簽署工作，避免重複請求；管理 API 維持原始 Image path 使用方式。
- [x] `ImageWithFallback.vue` 無需改動即可接收 Signed URL、外部 URL、相對路徑或 `null`。
- [x] 後端 Build：`dotnet build backend/ZhunanChurch.Api/ZhunanChurch.Api.csproj --no-restore`，0 warnings、0 errors。
- [ ] Signed URL 真實 Storage 回應、失敗補償與 Mock HttpClient 自動化測試：待驗收；未修改正式文章或資料庫。
- [ ] Phase 7.2 尚未完成，Phase 7.3 尚未開始。

#### Phase 7.2 第三階段：圖片驗證補強與自動化測試（進行中）

- [x] `ImageValidationService` 補上 PNG、JPEG、WebP 實際尺寸解析。
- [x] 寬度與高度均限制為不超過 4096px；損壞、截斷、無法解析或尺寸不合法的圖片會被拒絕。
- [x] 解析前仍以檔案大小上限 5 MB 及格式 Signature 判斷，未僅依賴 MIME Type 或副檔名。
- [x] JPEG 解析採串流掃描 Marker，WebP 支援 VP8、VP8L、VP8X，避免將整個檔案載入記憶體。
- [x] 後端 Build：`dotnet build backend/ZhunanChurch.Api/ZhunanChurch.Api.csproj --no-restore`，0 warnings、0 errors。
- [x] 建立獨立測試專案 `backend/ZhunanChurch.Api.Tests`，使用 xUnit、Mock `HttpMessageHandler`，並引用正式 API 專案；未連線正式 PostgreSQL 或 Supabase Storage。
- [x] 圖片驗證測試涵蓋合法 PNG、JPEG、WebP（VP8／VP8L／VP8X）、5 MB 上限、4096px 上限、MIME／副檔名不一致、錯誤 Signature。
- [x] Storage Service Mock 測試涵蓋 Signed URL 成功、apikey Header、HTTP 401／403／500、非法路徑與 path traversal。
- [x] 自動化測試補充 Storage timeout、網路中斷、無效 JSON、空／缺欄位 Response、HTTP 錯誤、上傳／刪除 Header 與錯誤傳遞；測試結果：19 passed、0 failed、0 skipped。
- [x] 新增 `AdminTestimonyImagesControllerTests`，以隔離 Fake Service／Storage 實際呼叫 Controller，驗證新圖上傳、資料更新、舊有自有圖片清理、上傳失敗清理，以及外部 URL、相對路徑、`null` 與其他文章路徑的刪除限制。
- [x] 自動化測試總結果：25 passed、0 failed、0 skipped。
- [x] 補上圖片替換時 DB 更新失敗、新圖清理失敗、舊圖刪除失敗，以及圖片刪除時 DB 更新失敗／Storage 刪除失敗測試。
- [x] 修正刪除流程先刪 Storage 再更新 DB 的一致性風險：現在先清除 DB Image，成功後才嘗試刪除舊物件；清理失敗記錄非敏感警告，避免資料庫保留失效路徑。
- [x] 自動化測試總結果：29 passed、0 failed、0 skipped。
- [ ] 真實 Storage 驗收仍待隔離測試物件與使用者人工確認；未操作正式文章或圖片。

#### Phase 7.2 最後階段：真實 Supabase Storage Smoke Test

- [x] 使用一次性本機工具 `backend/StorageSmokeTest` 讀取既有 User Secrets；未將 Secret、Signed URL 或完整敏感資訊輸出。
- [x] 確認 `testimony-images` Bucket 存在且為 Private。
- [x] 在不建立文章、不呼叫文章 API 的情況下，於 `testimonies/999999/{guid}.png` 建立兩個隨機測試物件。
- [x] 兩個 PNG 均成功上傳，並透過 3600 秒設定產生 Signed URL、成功讀取圖片內容（各 32 bytes）。
- [x] 兩個測試物件均依精確 Object Path 清理成功，未刪除其他路徑物件。
- [x] Smoke Test 執行後已移除一次性工具原始碼，避免誤提交。
- [ ] 尚未進行正式文章圖片替換；Phase 7.2 功能驗收完成前仍需保留既有自動化測試與部署前檢查紀錄。
- [ ] Signed URL 真實 Private Bucket 讀取、效期與失敗情境仍待隔離環境驗收。
- [ ] Phase 7.3 尚未開始。

#### Phase 7.2 最終結案（已完成）

- [x] 後端圖片管理 Service、AdminOnly 上傳／刪除 API、圖片格式與尺寸驗證完成。
- [x] PNG、JPEG、WebP（VP8／VP8L／VP8X）驗證、5 MB 與 4096px 限制完成。
- [x] Signed URL 與公開 DTO 整合完成，效期設定為 3600 秒；資料庫不儲存 Signed URL。
- [x] 外部 URL、舊相對路徑與 `null` 圖片相容處理完成。
- [x] 圖片替換、刪除與失敗補償流程完成；29 項自動化測試通過（0 failed、0 skipped）。
- [x] 真實 Private Bucket Smoke Test 通過：兩個隨機 PNG 上傳、Signed URL 讀取及精確路徑刪除均成功，測試物件已清理。
- [x] Smoke Test 原始碼已移除；先前產生的 `backend/StorageSmokeTest/bin`、`obj` 暫存目錄因環境刪除政策未能移除，未使用強制刪除或修改權限。
- [x] Phase 7.2 正式結案；未修改正式文章、資料庫 Schema、Storage Policy 或管理員權限。

#### Phase 7.3：管理後台圖片選取與預覽（規劃中）

前置條件：Phase 7.2 已完成；沿用既有 AdminOnly 圖片 API，不新增資料表或前端 Secret。

實作計畫：

- [ ] 在 `TestimonyForm.vue` 增加本機圖片選取、檔名／格式／大小資訊與前端預檢查。
- [ ] 使用 `URL.createObjectURL` 顯示本機預覽，元件卸載或檔案更換時釋放 URL。
- [ ] 編輯既有文章時顯示目前 Image（Signed URL、外部 URL、相對路徑皆相容）。
- [ ] 新增文章先儲存取得文章 ID，再上傳圖片；若上傳失敗保留文章與原輸入，不自動重複上傳。
- [ ] 編輯文章先上傳新圖，成功後更新表單 Image；失敗時保留舊圖片。
- [ ] 提供刪除圖片操作與成功／失敗通知，沿用既有刪除 API。
- [ ] 加入上傳 Loading、按鈕防重複提交與錯誤訊息。
- [ ] 以 390px、768px、1440px 驗證圖片預覽、按鈕與表單 RWD。
- [ ] 完成前端 Build、後端回歸 Build、管理 CRUD 與公開圖片 fallback 回歸測試後，才進入 Phase 7.4。

Phase 7.3-A 實作紀錄：

- [x] `TestimonyForm.vue` 新增本機圖片選取、格式／5 MB 前端檢查、檔名由瀏覽器檔案資訊提供及本機預覽。
- [x] 使用 `URL.createObjectURL` 預覽，重新選取、清除及元件卸載時呼叫 `URL.revokeObjectURL`。
- [x] 編輯既有文章仍保留原 Image 值；未呼叫上傳／刪除 API，也未改變文章儲存流程。
- [x] 不符合格式或大小時保留原圖片，不取代目前有效圖片。
- [x] 新增管理後台圖片欄位 namespace 樣式，支援既有管理後台 RWD。
- [x] 前端 Build：`npm.cmd run build` 成功。
- [ ] 瀏覽器人工驗收（合法 PNG／JPEG／WebP 預覽、重新選圖、清除、390／768／1440px）：待使用者驗收。
- [ ] Phase 7.3-B 上傳 API 串接尚未開始。

#### Phase 7.3-B：管理後台圖片上傳與文章儲存整合（進行中）

- [x] `TestimonyForm.vue` 送出事件攜帶選取的本機檔案，未將 Object URL 或 Signed URL 放入文章 JSON。
- [x] `AdminTestimonyFormView.vue` 先儲存文章欄位；新增文章先取得 API 回傳的 ID，再呼叫既有 `POST /api/admin/testimonies/{id}/image`。
- [x] 使用 `FormData` 上傳檔案，沿用既有 `apiRequest`、Bearer Session 與 AdminOnly API。
- [x] 圖片上傳失敗時保留已儲存文章，不刪除文章，顯示「文章已儲存，但圖片上傳失敗，請重新上傳圖片。」並保留表單狀態。
- [x] 圖片上傳成功後重新取得文章資料，確保畫面使用後端保存的 Image path／Signed URL。
- [x] 「清除圖片」只清除本機新選取檔案與 Object URL，不呼叫刪除 API，不會刪除原有 Storage 圖片。
- [x] 前端 Build 成功；後端既有自動化測試 29 passed、0 failed、0 skipped。
- [ ] 編輯、新增、上傳失敗與重新上傳的瀏覽器人工驗收尚未完成。
- [ ] 390px、768px、1440px RWD 與真實管理員圖片操作尚待驗收。

#### Phase 7.3-B 修正：管理後台既有圖片 Signed URL 預覽

- [x] 後端 `TestimonyDto` 新增 `ImagePreviewUrl`，管理 API 保留原始 `Image` Object Path，並透過既有 Storage Service 產生預覽 Signed URL。
- [x] 公開 API 仍使用 `Image` 回傳 Signed URL；管理 API 不將 Signed URL 寫入資料庫。
- [x] 前端編輯表單優先使用 `imagePreviewUrl` 顯示既有 Private Bucket 圖片，外部 URL／相對路徑維持相容。
- [x] 移除前端手動輸入圖片路徑欄位，保留資料庫 Image 欄位與既有 API 格式。
- [x] 「清除圖片」僅清除本機選取與 Object URL，不直接刪除原 Storage 圖片；正式圖片刪除仍由既有 AdminOnly API 負責。
- [x] 前端 Build 成功。
- [x] 後端自動化測試：29 passed、0 failed、0 skipped（使用 `--no-build`，因 API 程序 PID 10512 鎖定 exe）。
- [ ] 後端完整 Build 因執行中的 `ZhunanChurch.Api (PID 10512)` 鎖定 `ZhunanChurch.Api.exe` 未完成；需停止該 API 後重試。
- [ ] ID 25、Signed URL fallback、圖片替換／清除與 390／768／1440px 仍待瀏覽器人工驗收。

#### Phase 7.3-B 修正：移除既有圖片（已完成）

- [x] 編輯表單新增「移除圖片」操作；點擊後僅隱藏預覽並標記待移除，不立即呼叫 API。
- [x] 儲存文章後才呼叫既有 `DELETE /api/admin/testimonies/{id}/image`，不修改資料庫 Schema 或 Storage Policy。
- [x] 刪除失敗會保留錯誤狀態，不導向列表、不假裝成功。
- [x] 上傳新圖片、移除既有圖片與一般文章儲存仍使用同一個防重複提交流程。
- [x] 前端 Build 成功；後端自動化測試 29 passed、0 failed、0 skipped。
- [x] 使用者完成瀏覽器人工驗收：既有圖片顯示、移除、重新載入、Storage 清理、資料庫 Image 更新、圖片替換、失敗處理及 RWD 均通過。

Phase 7.3-B 最終驗收：已完成。未修改資料庫 Schema、Storage Policy、管理員權限或其他文章圖片。

#### Phase 7.3-C：公開圖片顯示與相容性回歸（進行中）

- [x] 檢查首頁、公開列表與詳情均沿用 `ImageWithFallback`，圖片錯誤不會阻止文章文字與導覽渲染。
- [x] `ImageWithFallback.vue` 監聽 `src` 變更並重置失敗狀態，確保圖片替換或重新載入 Signed URL 後可再次嘗試顯示。
- [x] 保留 `null`、外部 HTTP/HTTPS URL、舊相對路徑及後端 Signed URL 的既有處理方式。
- [x] 既有圖片區塊保留固定容器尺寸與 `object-fit: cover`，降低載入期間版面跳動並維持 RWD。
- [x] 前端 Build 成功。
- [x] 後端自動化測試：29 passed、0 failed、0 skipped。
- [x] 後端 Build 成功，0 warnings、0 errors。
- [ ] 公開首頁、列表、詳情的 Signed URL 失效 fallback、圖片替換／移除同步與 390／768／1440px 尚待瀏覽器人工驗收。

#### Phase 7.3-C：公開圖片顯示與相容性回歸（規劃中）

尚未完成工作：

- [ ] 公開首頁精選文章使用 Signed URL 正常顯示圖片。
- [ ] 公開見證列表與詳情頁圖片載入、失效 fallback 與 Loading／Error 狀態。
- [ ] 外部 HTTP／HTTPS URL、舊相對路徑與 `null` 圖片相容性回歸。
- [ ] 管理後台與公開頁面不暴露 Service Role Key、Object path 不被誤當公開永久 URL。
- [ ] 圖片替換、移除後公開頁面重新載入資料一致性。
- [ ] 390px、768px、1440px 公開頁面圖片 RWD 驗收。
- [ ] 前端與後端 Build、公開 API 與管理 CRUD 回歸測試。

預計修改檔案：

- `src/components/ImageWithFallback.vue`
- `src/components/TestimonyCard.vue`
- `src/views/HomeView.vue`
- `src/views/TestimoniesView.vue`
- `src/views/TestimonyDetailView.vue`
- 必要時才調整 `src/assets/styles/*`；後端原則上不修改。

資料與安全範圍：

- 不涉及資料庫 Schema、Migration 或 Storage Policy。
- 不修改正式文章與既有圖片。
- 不新增前端金鑰；公開頁面只接收後端 DTO 的圖片 URL。
- 主要風險為 Signed URL 過期、fallback 遺漏、舊路徑誤判與圖片載入錯誤未結束 Loading。

建議實作順序：

1. 盤點公開頁面目前 ImageWithFallback 與 API DTO 使用方式。
2. 建立/確認受控圖片 URL 與 fallback 狀態處理。
3. 先回歸首頁、列表、詳情，再測試圖片替換／移除後同步。
4. 執行公開頁面與管理後台回歸、Build 及三種尺寸 RWD 驗收。

主要風險與處理：

- 前端只傳送檔案與管理員 JWT，不接觸 Service Role Key。
- 不把 Signed URL 寫入資料庫；Image 欄位仍保存 Object Path 或既有相容字串。
- 新增文章必須先取得 ID 才能使用 `testimonies/{id}/...` 上傳路徑。
- 預覽 URL 必須清理，避免瀏覽器記憶體洩漏。

#### Phase 7 最終結案

- [x] Phase 7.1 至 Phase 7.3 已完成實作與使用者驗收紀錄。
- [x] 未修改資料庫 Schema、Migration、Storage Policy、JWT、管理員權限或正式文章資料。

#### Phase 8.1-A：現有測試環境唯讀盤點（已完成）

- [x] `backend/ZhunanChurch.Api.Tests/` 為獨立 .NET 10 xUnit 專案。
- [x] 套件：xUnit 2.9.3、xUnit runner 3.1.4、Microsoft.NET.Test.Sdk 17.14.1、coverlet.collector 6.0.4。
- [x] 現有測試涵蓋 ImageValidationService、SupabaseStorageService 與 AdminTestimonyImagesController；最新結果 29 passed、0 failed、0 skipped。
- [x] 測試使用 Fake Service、Mock HttpMessageHandler 與隔離記憶體資料，未連線正式 PostgreSQL、Supabase Auth 或 Storage。
- [ ] 測試缺口：TestimonyService／DbContext／DTO 完整單元測試、Controller HTTP pipeline、JWT／JWKS／AdminOnly middleware、CORS、公開草稿隔離、EF text[]／DateOnly mapping、前端元件與 RWD。

Phase 8.1-B 建議順序：DTO／查詢驗證 → TestimonyService → 公開／管理 Controller → JWT／AdminOnly Policy。

Phase 8.1-C 建議順序：WebApplicationFactory pipeline → 隔離資料庫 EF 整合 → Mock JWKS／Storage → 完整安全性與回歸測試。

#### Phase 8.1-C：API 整合測試（第一階段，部分完成）

- [x] 新增 `backend/ZhunanChurch.Api.Tests/ApiWebApplicationFactoryTests.cs`，使用 `Microsoft.AspNetCore.Mvc.Testing` 10.0.4 啟動實際 ASP.NET Core HTTP pipeline。
- [x] 使用測試專用 Fake `ITestimonyService` 與測試 Authentication Handler；未使用正式 JWT、Supabase Auth、Storage 或 Secret。
- [x] 覆蓋 Health API HTTP 200、公開列表 HTTP 200、公開單篇不存在 HTTP 404、無效查詢參數 HTTP 400、管理 API 未提供憑證 HTTP 401。
- [x] DatabaseHealth 在測試設定清空連線字串時回傳 HTTP 503；未連接正式 PostgreSQL。
- [x] 測試結果：58 passed、0 failed、0 skipped；原有 52 項測試全部保留並通過。
- [ ] 本階段尚未完成隔離 PostgreSQL 整合測試；目前 pipeline 測試刻意以 Fake Service 隔離資料層，不能宣稱 PostgreSQL／Npgsql 行為已驗證。
- [ ] AdminOnly 403、有效測試身分、ModelState pipeline、例外處理 middleware、CORS 與 AdminMe 尚待建立更完整的測試專用授權／主機設定後驗證。
- [ ] 尚未發現需修改正式 API 的缺陷；整合測試中的 403 與正式 JWT scheme 綁定，需在不放寬正式安全設定的測試替身方案中處理。

Phase 8.2 規劃：建立隔離 PostgreSQL（容器或明確獨立測試資料庫）驗證 EF/Npgsql text[]、DateOnly、RLS 邊界與 Migration；補齊 JWT／AdminOnly 401/403、ModelState、例外處理、CORS 及公開草稿隔離的完整 HTTP 回歸測試。不得連接正式資料庫或使用正式金鑰。

#### Phase 8.1-C 第二階段：PostgreSQL／Npgsql 整合測試與 API Pipeline 補強（Blocked）

- [ ] Docker CLI／Docker Engine 未安裝或不可用（`docker version` 無法執行），因此無法安全啟動一次性 PostgreSQL Testcontainer。
- [ ] 依限制未改用 EF Core InMemory 冒充 PostgreSQL；Npgsql `text[]`、DateOnly、ILIKE、Migration 與 PostgreSQL 分頁整合測試暫時 Blocked。
- [x] 重新執行既有 WebApplicationFactory 與單元測試：58 passed、0 failed、0 skipped。
- [x] 現有 Pipeline 已覆蓋 Health 200、公開列表 200、不存在文章 404、無效查詢 400、未授權管理 API 401、DatabaseHealth 無連線設定 503。
- [ ] ModelState 完整管理 POST／PUT 400、有效測試身分 403、例外處理 Middleware、CORS 與完整 AdminMe Pipeline 尚未完成。
- [ ] 未發現可在無隔離 PostgreSQL 條件下安全修正的正式程式缺陷；目前 `Program.cs` 未註冊一般 Exception Handler，未將其擅自視為已驗證的 500 規格。

解除 Blocked 的前置條件：安裝並啟動 Docker Engine（或提供獨立、明確非正式的 PostgreSQL 測試資料庫），確認可由測試專案建立與清理隔離資料庫後，才執行 Migration／Npgsql mapping／ILIKE 整合測試。

#### Phase 8.1-C 第三階段：API Pipeline 錯誤處理與 ModelState（部分完成）

- [x] 使用測試專用 Bearer Authentication Handler 覆蓋正式 JWT scheme，透過 `X-Test-Auth` 只在測試中建立隔離身分；未使用正式 JWT 或 Secret。
- [x] 管理員新增空 JSON 會經由 `[ApiController]` 自動 ModelState 驗證回傳 HTTP 400。
- [x] 管理員新增不合法 JSON 會回傳 HTTP 400。
- [x] 重新執行完整測試：60 passed、0 failed、0 skipped；原有 58 項測試全部保留並通過。
- [ ] 尚未測試無效 Content-Type、PUT 完整欄位錯誤及確認 Service 未被呼叫的精確 Spy 斷言。
- [ ] `Program.cs` 目前沒有統一 `UseExceptionHandler`／Exception Middleware；未擅自新增正式錯誤架構，因此未宣稱 500 Response 格式已驗證。保留至後續安全性階段決策。
- [ ] AdminOnly 有效身分 403、AdminMe Pipeline、CORS 與 PostgreSQL 整合仍未完成；PostgreSQL 部分持續因 Docker 不可用而 Blocked。

#### Phase 8.2 第一階段：身分驗證與管理員權限測試（測試替身完成）

- [x] 使用 WebApplicationFactory 測試專用 Bearer Handler，隔離模擬一般使用者與管理員 subject；未使用正式 Supabase Auth、JWT、JWKS 或 Secret。
- [x] 未提供測試憑證的管理 API：HTTP 401。
- [x] 無效／過期測試憑證：HTTP 401。
- [x] 一般已驗證使用者存取管理列表與 AdminMe：HTTP 403。
- [x] 管理員測試身分存取管理列表與 AdminMe：HTTP 200。
- [x] 一般使用者呼叫圖片上傳與刪除 API：HTTP 403；未觸發正式 Storage。
- [x] 測試結果：65 passed、0 failed、0 skipped；原有 60 項測試全部保留並通過。
- [ ] 以上為測試 Authentication Handler／AdminOnly Policy 流程測試，不等同真實 Supabase ES256 簽章、JWKS 金鑰輪替或過期 JWT 驗證。
- [ ] 真實 JWT／JWKS、IDOR 跨資源授權、正式 Storage 權限與 PostgreSQL 整合仍保留後續安全性與整合測試。

#### Phase 8.2 第二階段：真實 ES256 JWT／JWKS 驗證測試（Blocked）

- [x] 已檢查正式設定：Issuer 為 `Supabase:ProjectUrl` 加上 `/auth/v1`，JWKS 為固定 well-known 路徑，使用 `HttpDocumentRetriever { RequireHttps = true }`。
- [x] 已確認 TokenValidationParameters 強制 ES256、issuer、audience、expiration、subject 與簽章驗證；AdminOnly 使用 UID Allowlist。
- [ ] 尚未建立真實 ES256/JWKS 自動化測試。現有架構沒有可注入的 JWKS URL／HttpClient，WebApplicationFactory 測試主機也沒有可安全提供 HTTPS JWKS Mock 的憑證端點。
- [ ] 未為測試而修改正式 JWT 信任設定、關閉 HTTPS 或接受測試金鑰；因此正確／錯誤簽章、過期、nbf、issuer、audience、未知 kid、JWKS 錯誤與 key rotation 均維持 Blocked。
- [x] 既有隔離測試重新執行：65 passed、0 failed、0 skipped；這些是測試 Handler／Policy 測試，不等同真實 ES256/JWKS 驗證。
- [ ] 後續需先設計可注入且僅限測試環境的 JWKS 文件載入抽象，或提供具有效 TLS 的隔離 Mock JWKS 服務，再執行本階段測試。

#### Phase 8.2 第二階段：JWKS 測試注入實作（架構完成，驗證案例待補）

- [x] 新增 `ISupabaseJwksRetriever` 抽象，`SupabaseJwksRetriever` 改由 DI 注入 `HttpClient`，移除 static HttpClient。
- [x] `Program.cs` 透過 `IHttpClientFactory` 註冊正式 Retriever，並以 Options 設定原有 `ConfigurationManager` 快取（12 小時 AutomaticRefresh、5 分鐘 Refresh）。
- [x] 正式 Retriever 明確拒絕非 HTTPS JWKS 位址；正式 `RequireHttps = true`、ES256、issuer、audience、expiration、subject 與 UID Allowlist 設定均保留。
- [x] 重新執行既有測試：65 passed、0 failed、0 skipped，原有測試未退化。
- [ ] 真正 ES256 JWT Bearer Middleware 測試案例（簽章、過期、nbf、issuer、audience、未知 kid、JWKS 錯誤與 key rotation）尚未新增；需建立只在測試 Host 替換 `ISupabaseJwksRetriever` 的專用 Factory，避免目前既有測試 Handler 與正式 scheme 混用。
- [ ] 本階段尚未宣稱真實 JWT/JWKS 驗證完成；正式環境仍使用 Supabase HTTPS JWKS，不接受測試金鑰。

#### Phase 8.2 第二階段：真實 ES256 JWT Bearer Middleware 測試（已完成）

- [x] 新增 `backend/ZhunanChurch.Api.Tests/JwtBearerIntegrationTests.cs` 與獨立 `JwtWebApplicationFactory`。
- [x] 使用真正的 JwtBearer Middleware 與正式 Bearer scheme；未使用既有測試 Authentication Handler。
- [x] 測試金鑰由測試執行期間以 ECDSA P-256 在記憶體產生，未寫入檔案、設定或 Git。
- [x] Fake `ISupabaseJwksRetriever` 僅註冊於測試 Host，提供測試 OpenID Configuration signing keys；Production 不可能載入測試 Retriever 或測試金鑰。
- [x] 正確 ES256 管理員 Token：HTTP 200。
- [x] 錯誤簽章、過期／尚未生效、錯誤 issuer／audience、未知 kid：HTTP 401。
- [x] 一般使用者使用正確簽章 Token 可通過 Authentication 但被 AdminOnly Policy 拒絕：HTTP 403。
- [x] 正式 `RequireHttps`、ES256、issuer、audience、expiration、subject、UID Allowlist 與 AdminOnly 設定均未降低。
- [x] 完整測試結果：72 passed、0 failed、0 skipped；原有 65 項測試全部保留。
- [ ] 尚未涵蓋真實 JWKS HTTP 500／錯誤 JSON、ConfigurationManager 實際 key rotation refresh 與 IDOR／Storage 整合，保留至後續階段。

#### Phase 8.2 第二階段補強：JWKS 錯誤與 ConfigurationManager 輪替（Blocked）

- [ ] 已嘗試以獨立測試 Factory 與可變 Retriever 驗證 JWKS 暫時錯誤及未知 `kid` refresh，但目前錯誤會在 Development pipeline 以 HTTP 500 結束，且輪替測試無法在不新增正式 Exception Middleware／不改變現有 ConfigurationManager 行為下穩定隔離。
- [ ] 因此未將 JWKS HTTP 500／503、非法 JSON、缺欄位、網路中斷、恢復後驗證及真正 key rotation 標記為通過；測試檔未保留不穩定或會誤導的案例。
- [x] 清理後完整測試仍為 72 passed、0 failed、0 skipped，原有 72 項保留。
- [ ] 後續需先決定正式 API 的未處理 JWKS 例外應由統一 Exception Middleware 轉為非敏感 500，並設計可控制 ConfigurationManager refresh 的測試專用抽象，再重新建立這些案例。

#### Phase 8.2 第三階段：IDOR 與 Supabase Storage 權限安全測試（部分完成）

- [x] 確認目前 `Testimony` 沒有 owner／resource-owner 欄位；管理權限是整個 Controller 的 AdminOnly UID Allowlist，不是文章擁有權模型。
- [x] 新增 WebApplicationFactory 測試：一般使用者修改／刪除任意文章 ID 均為 HTTP 403；管理員查詢不存在 ID 為 HTTP 404；匿名圖片刪除為 HTTP 401。
- [x] 既有圖片 Controller 測試覆蓋外部 URL、舊相對路徑、null、其他文章 Object Path 與 path traversal 不得刪除；Fake Storage 未連正式 Storage。
- [x] 測試結果：75 passed、0 failed、0 skipped；原有 72 項測試全部保留。
- [ ] 真實 Private Bucket 匿名／Publishable Key 上傳、刪除與 Signed URL 拒絕測試尚未執行；需另行確認安全的唯讀或隔離測試物件，避免操作正式檔案。
- [ ] 真實 IDOR／Storage 權限整合仍受限於目前沒有 resource-owner 模型；本階段僅驗證 AdminOnly 與受控 Storage path 邊界，不宣稱細粒度擁有權授權。
- [ ] JWKS 錯誤與 ConfigurationManager rotation Blocked 狀態保留。

Phase 8.3 規劃：在不連接正式資料的前提下，補齊安全性回歸、例外處理／非敏感錯誤格式、CORS、真實或隔離 Storage 權限驗收，以及 Docker 可用後的 PostgreSQL/Npgsql 整合測試。

#### Phase 8.3：輸入驗證、SQL Injection 與錯誤處理測試（第一階段完成）

- [x] 依現有 DTO／Query Parameters 規則保留並通過必填、空白、長度、分類、日期、Content 段落、分頁與圖片欄位驗證測試。
- [x] WebApplicationFactory 補充管理 POST 不合法 JSON 與錯誤 Content-Type 測試；不合法 JSON 為 HTTP 400，`text/plain` 為 ASP.NET Core 預期的 HTTP 415 Unsupported Media Type。
- [x] 檢查 `TestimonyService`：Category 使用 LINQ equality、關鍵字使用 `EF.Functions.ILike`，未使用字串拼接或 `FromSql`／`ExecuteSql`；目前查詢由 EF Core 參數化。
- [ ] 真實 PostgreSQL SQL Injection 整合測試仍 Blocked（Docker 不可用）；InMemory 無法驗證實際 SQL 產生與 ILIKE 行為，未冒充通過。
- [ ] `Program.cs` 目前沒有統一 Exception Middleware；Service、資料庫、JWKS、Storage 例外的非敏感 HTTP 500 格式尚未新增或驗收，未擅自修改正式錯誤架構。
- [x] 完整測試結果：76 passed、0 failed、0 skipped；原有 75 項測試全部保留。
- [ ] JWKS HTTP 錯誤與 ConfigurationManager Key Rotation Blocked 狀態仍保留，不因本階段測試變更而標記完成。

Phase 8.4 啟動條件：完成並驗收統一非敏感 Exception Middleware、CORS 與敏感資訊保護測試；Docker 或獨立隔離 PostgreSQL 可用後完成 Npgsql／SQL Injection 整合測試；所有 Blocked 項目有明確處置決策。

#### Phase 8.4：CORS、公開 API 資料保護及前端 Route Guard（盤點與規劃）

##### Phase 8.4-A CORS 現況

- `Program.cs` 讀取 `Cors:AllowedOrigins`；未設定時僅預設 `http://localhost:5173` 與 `http://127.0.0.1:5173`。
- 目前 Policy 使用 `WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod()`，未設定 `AllowCredentials`；Origin 不是任意來源，但 Header／Method 尚未採最小白名單。
- `.env.example` 的前端 API Base URL 為本機 `http://127.0.0.1:5188`；目前 repository 未確認 Netlify 正式網域或 Render API 網域，因此不可擅自加入 Production Origin。
- 本輪未修改 CORS。下一步應先由部署設定確認正式前端 Origin，再以 Configuration 分別設定 Development／Production 來源，並限制必要 Methods／Headers，加入 OPTIONS Preflight 測試。

##### Phase 8.4-B 公開 API 資料保護現況

- 公開 Controller 僅呼叫 `GetPublishedAsync`／`GetPublishedByIdAsync`；Service 以 `IsPublished` 過濾，草稿隔離規則已有 Service 測試與程式碼檢查。
- 公開 DTO 不包含管理 API 的建立／更新控制欄位之外的內部資料；Image 仍支援 null、外部 URL、舊相對路徑及受控 Signed URL。
- 尚需以隔離 PostgreSQL 驗證 ILIKE、分頁及草稿資料實際結果；Docker 不可用，維持 Blocked。

##### Phase 8.4-C 前端 Route Guard 現況

- `src/router/index.js` 的 `beforeEach` 等待 `useAuth().initialized`，無 Session 導向 `/admin/login` 並保留 redirect。
- 有 Session 時呼叫 `/api/admin/me`；401／403 或其他錯誤會登出並導回登入頁。
- 後端 AdminOnly 仍是實際授權來源，前端 Guard 僅是導覽體驗控制。
- 尚未建立前端自動化測試環境；需先盤點是否引入 Vitest／Router Test Utils，避免不必要套件擴張。

##### Phase 8.4-D 下一步實作順序

1. 確認 Netlify／Render 正式 Origin（未確認前不修改 Production CORS）。
2. 最小化 CORS Header／Method 設定並補 WebApplicationFactory Preflight 測試。
3. 補強公開 DTO／草稿隔離的可執行測試；PostgreSQL 特有測試維持 Blocked。
4. 盤點前端測試工具後，建立 Route Guard 的 Session／401／403／redirect 測試。
5. 執行前後端 Build 與整合回歸。

Phase 8.5 啟動條件：正式 Origin 已確認且 CORS 驗收通過、公開 API 資料保護與 Route Guard 測試完成、前後端 Build 通過，且 PostgreSQL／JWKS Blocked 項目有明確處置紀錄。

#### Phase 8.4-C：前端 Admin Route Guard 自動化測試（已完成基本覆蓋）

- [x] 新增最小前端測試環境：Vitest 2.1.9、Vue Test Utils 2.4.6、jsdom 25.0.1，新增 `test:unit` 指令與 `vitest.config.js`。
- [x] 新增 `src/router/router.guard.test.js`，使用 Mock Auth 與 Mock API，不連接 Supabase 或正式 API。
- [x] 覆蓋未登入 `/admin/testimonies` 導向登入頁並保留 redirect。
- [x] 覆蓋 Session 尚未初始化時等待，初始化後繼續管理流程。
- [x] 覆蓋 `/api/admin/me` 403 時登出並導向登入頁，保留 forbidden reason。
- [x] 前端單元測試：3 passed、0 failed。
- [x] 前端 Build：成功。
- [x] 後端測試：81 passed、0 failed、0 skipped；原有測試保留。
- [ ] 尚未覆蓋 Session 過期 401、網路錯誤、登出後瀏覽器重新整理、登入後 redirect 的完整瀏覽器／Supabase Session 實測；需後續補充 Mock 情境或人工驗收。
- [x] 已確認前端 Guard 不是唯一安全防線，後端 AdminOnly Policy 仍負責實際授權。

Phase 8.4-D 啟動條件：補齊或明確記錄前端 Guard 剩餘 Mock／人工驗收、公開 API 與 CORS 整合回歸，並確認前後端 Build 均成功。

#### Phase 8.4-D：前後端整合回歸與安全性驗收（部分完成）

- [x] 前端 Route Guard 補強測試：AdminMe 401、Session 過期／失效、網路錯誤均登出並導向登入頁；未登入 redirect 與一般使用者 403 行為保留。
- [x] 前端單元測試：5 passed、0 failed。
- [x] 前端 Build：成功。
- [x] 後端 CORS Development Preflight／未知 Origin、公開 API 草稿隔離、管理 API 401／403／ES256 測試均已由既有測試覆蓋。
- [x] 後端測試：81 passed、0 failed、0 skipped；後端 Build：0 warnings、0 errors。
- [ ] Production CORS 尚未測試：Netlify 正式網域與 Render API URL 尚未建立，不能擅自加入或宣稱正式 Origin 驗收通過。
- [ ] 尚未進行瀏覽器人工驗收：未登入／登入後重新整理／登出後重新整理／Session 過期／一般使用者與 390px、768px、1440px。
- [ ] PostgreSQL、JWKS HTTP 錯誤／Key Rotation 及真實 Storage 權限 Blocked 項目持續保留。
- [ ] Phase 8.4 尚未整體結案；需完成正式網域設定後的 CORS 驗收與瀏覽器清單，才可進入 Phase 8.5。

#### Phase 8.4 最終結案（已完成）

- [x] 使用者完成瀏覽器人工驗收 10/10：未登入 `/admin` 與 `/admin/testimonies` 導向登入頁、管理員登入、重新整理 Session、登出後限制、redirect 返回、公開首頁／列表／詳情、草稿隔離、圖片顯示／移除／替換同步，以及 390px／768px／1440px RWD。
- [x] 自動化測試：後端 81 passed、前端 5 passed。
- [x] 前端 Build 成功；後端 Build 成功（0 warnings、0 errors）。
- [x] Phase 8.4 已完成，未將仍屬環境限制的 PostgreSQL、JWKS、Storage Pipeline、Production CORS 實際網域驗收誤列為通過。

#### Phase 8.5：全面回歸與安全性結案（進行中）

##### 8.5-A 完整測試與 Build

- [ ] 前端 unit test、前端 Build、後端 test、後端 Build。
- [ ] 確認既有測試全部保留，失敗時不得刪除測試掩蓋問題。

##### 8.5-B 敏感資訊與 Git 安全檢查

- [ ] Git tracked files、`.gitignore`、`.env`／`.env.example`、`appsettings`、User Secrets 使用方式與前端金鑰範圍檢查。
- [ ] 搜尋疑似 JWT／API Key／Service Role Key／Database Password／Connection String，只回報檔案與結果，不輸出值。

##### 8.5-C 部署前設定檢查

- [ ] Production ASP.NET 設定、CORS fail-closed、ES256／JWKS、AdminOnly UID、Private Bucket、Health、Netlify SPA redirect、API Base URL、Dockerfile 與 Render 環境變數清單。

##### 8.5-D 結案報告

- [ ] 整理 Phase 8.1～8.5 測試、Build、人工驗收、Blocked 與部署前待辦，判斷是否具備進入 Phase 9 條件。

Phase 8.5 必須保留的 Blocked：PostgreSQL 真實整合、Npgsql ILIKE／分頁、JWKS HTTP 錯誤、ConfigurationManager Key Rotation、Storage API Pipeline、Production CORS 正式網域、真實 Storage 權限。解除條件為 Docker／隔離 PostgreSQL、可控且安全的 JWKS 測試環境、正式部署網域與隔離 Storage 驗收條件可用。

Phase 9 啟動條件：Phase 8.5 完成且所有 Blocked 項目有明確接受／解除決策、前後端 Build 通過、無未處理重大安全問題、部署設定與回滾方案完成。

#### Phase 8.5-B 補強：npm 依賴套件安全性評估（已分析，未套用修補）

`npm audit`／`npm audit --json` 結果：14 vulnerabilities（7 moderate、5 high、2 critical）。本次僅唯讀檢查，未執行 `npm audit fix` 或 `--force`，未修改 package.json／package-lock.json。

| 套件／來源 | 目前解析版本 | 嚴重程度 | 原因摘要 | 修補建議 | 正式環境影響 |
|---|---:|---|---|---|---|
| `@vue/server-renderer`（Vue transitive，Vue 3.5.40） | 3.5.40 | high | attribute-name blacklist XSS | 升級 Vue 至 >=3.5.42，屬 patch，先驗證 Build／前端測試 | Vue 為 production dependency，需優先處理；目前 SPA 未使用 SSR，但仍應更新 |
| `nanoid`（Vite/PostCSS transitive） | 3.3.16 | high | zero-size custom generator 可無限迴圈 | 升級相依鏈至 >=3.3.18；不建議手改 lockfile | build dependency，非瀏覽器 runtime |
| `source-map-js`（Vue/PostCSS transitive） | 1.2.1 | high | indexed source-map offset DoS | 升級至 npm audit 建議的安全 patch | build／compiler dependency |
| `@vitest/mocker`（Vitest dev） | 2.1.9 | moderate | mock redirect path traversal／code injection | audit 建議需 Vitest 5.1.2，屬 major，先建立相容性分支評估 | 僅測試環境，不進 production bundle |
| `tinypool`（Vitest dev） | 1.1.1 | critical | prototype pollution gadget 可能導致 RCE | 與 Vitest major 升級一併評估 | 僅測試執行環境；CI／本機仍需注意 |
| `esbuild`（Vite/Vitest transitive） | 0.25.12／nested 0.21.5 | moderate | dev server 跨網站讀取回應 | 升級 Vite/Vitest 相依鏈；Vitest 路徑需 major 評估 | build／dev dependency，不是 production runtime |
| `glob`／`minimatch`（@vue/test-utils → js-beautify transitive） | glob 10.5.0／minimatch 9.0.9 | moderate | cancellation traversal／globparts DoS | 升級 @vue/test-utils／相依鏈；先驗證測試 | 僅測試工具鏈 |

其他 audit advisories 為上述相依鏈重複計數或同一套件的不同 advisory；`npm audit` 顯示的 14 項不代表 14 個獨立直接依賴。

建議順序：先以非破壞性 patch 更新 Vue（>=3.5.42）及可安全更新的 Vite/PostCSS 相依鏈，執行前端測試與 Build；再另開相容性變更評估 Vitest 5 major 升級。不得直接使用 `npm audit fix --force`。目前未修改套件，Phase 8.5-B 仍保留為待處理安全議題。

#### Phase 8.5-B 第二階段：Production Dependencies 安全更新（部分完成）

- [x] 先備份 `package.json` 與 `package-lock.json`（備份檔僅作本機操作參考，未納入部署）。
- [x] 以非破壞性 patch 更新 `vue` 宣告版本：`^3.5.13` → `^3.5.42`；解析版本為 Vue／`@vue/server-renderer` 3.5.42，修補原 high severity advisory。
- [x] 未升級 Vitest、未使用 `npm audit fix --force`、未加入 overrides，未修改後端。
- [x] npm audit：更新前 14（7 moderate、5 high、2 critical）→ 更新後 12（7 moderate、3 high、2 critical）。
- [x] 前端 unit test：5 passed；前端 Build：成功。
- [ ] 剩餘漏洞主要來自 Vitest 2 相依鏈（`@vitest/mocker`、`tinypool`、nested Vite／esbuild）與 build／test transitive（`nanoid`、`source-map-js`、`glob`／`minimatch`）。audit 建議 Vitest 5.1.2 但屬 major，依本階段決策暫不升級。
- [ ] `nanoid`／`source-map-js` 目前由 PostCSS／Vue compiler 相依鏈帶入，未使用 overrides 強制版本；需另行評估 Vite／PostCSS 相容更新。
- [ ] Phase 8.5-B 尚未完全結案，剩餘 Development／Build 工具漏洞與 npm audit 風險需在後續相容性更新或風險接受決策中處理。

#### Phase 8.5-B 第四階段：Production Dependencies 剩餘 High 漏洞修補（部分完成）

- [x] 依 `npm explain` 確認 `nanoid@3.3.16` 由 PostCSS 8.5.23 帶入，`source-map-js@1.2.1` 由 Vue compiler／PostCSS 帶入；未進行 major framework 升級。
- [x] 執行相容範圍內 `npm update nanoid source-map-js`，只同步更新 lockfile 可解析的 patch 版本；未使用 `npm audit fix --force`、未使用 overrides、未升級 Vitest。
- [x] `npm audit --omit=dev`：修補後 `found 0 vulnerabilities`，Production High 從 2 降至 0。
- [x] `npm audit` 全量：10 vulnerabilities（7 moderate、1 high、2 critical）；剩餘問題全部來自 Vitest／測試工具鏈（`@vitest/mocker`、nested esbuild、glob／minimatch、tinypool），不進入 production bundle。
- [x] 前端 unit test：5 passed；前端 Build：成功；Vue 維持 3.5.42、Vite 維持 6.4.3、Vitest 維持 2.1.9。
- [ ] 剩餘 Critical `tinypool` 與 moderate 測試工具漏洞需另行評估 Vitest 5 major 升級；本階段依要求不升級 Vitest。

#### Phase 8.5-B 第五階段：Vitest 5 測試工具鏈安全升級評估（已完成唯讀研究）

- [x] 目前完整 audit：10 vulnerabilities（7 moderate、1 high、2 critical）；`npm audit --omit=dev`：0 vulnerabilities，Production 維持無 audit 漏洞。
- [x] 目前依賴樹：Vitest 2.1.9 → `tinypool@1.1.1`、`@vitest/mocker@2.1.9`、`vite-node@2.1.9` → nested Vite 5.4.21／esbuild 0.21.5；主 Vite 為 6.4.3／esbuild 0.25.12。
- [x] npm metadata 顯示目前 Vitest 最新穩定版為 5.1.2；其 engines 要求 Node `^22.12.0 || ^24.0.0 || >=26.0.0`，peer `vite` 要求 `^6.4.0 || ^7.0.0 || ^8.0.0`，因此與 Vite 6.4.3 版本範圍相容，但會提高 Node 執行環境要求。
- [x] `@vue/test-utils@2.4.6` peer 依賴 Vue，未宣告 Vitest major 限制；`jsdom@25.0.1` 要求 Node >=18，與 Vitest 5 peer `jsdom: *` 相容；現有 `vitest.config.js`（Vite Vue plugin、jsdom、globals）及 `router.guard.test.js` 預期可作為升級驗證基礎，但仍需實際試跑。
- [ ] 方案 A：維持 Vitest 2，風險最低、無 lockfile 大變動，但保留 `tinypool` Critical 與工具鏈 advisory。
- [ ] 方案 B（建議下一輪隔離分支）：升級 Vitest 5.1.2，連動更新 vite-node／tinypool／@vitest/mocker；可消除目前 Critical，但需確認 Node >=22.12、Vite 6.4、jsdom、Vue Test Utils、既有 Router Guard 測試與 CI 環境，lockfile 變動較大。
- [ ] 方案 C：若部署／開發 Node 無法升級，維持 Vitest 2 並限制測試環境輸入、隔離 CI worker，記錄風險接受；不應以 overrides 偽造修補。
- [x] 本階段未修改 package.json／package-lock.json、未安裝套件、未執行 audit fix。
- [ ] 建議升級順序：先確認 Node／CI 版本 → 建立獨立 Vitest 5 變更 → 安裝後執行 audit、5 項前端測試、Build，再決定是否合併；失敗時回復 package.json／lockfile 即可，不觸及應用程式碼。

#### Phase 8.5-B 第六階段：Vitest 5.1.2 安全升級（已完成）

- [x] 環境符合要求：Node `v24.18.0`、npm `11.16.0`；無 `.nvmrc`／`.node-version` 額外限制。
- [x] `vitest`：`2.1.9` → `5.1.2`；Vite 維持 `6.4.3`、Vue 維持 `3.5.42`、Vue Test Utils `2.4.6`、jsdom `25.0.1`。
- [x] 相依樹改為 Vitest 5.1.2／`@vitest/mocker@5.1.2`，共用 Vite 6.4.3；舊 nested Vite 5、tinypool 及 nested esbuild 已移除。
- [x] 前端測試：5 passed、0 failed；`router.guard.test.js`、jsdom、Mock Auth/API、非同步 Session 初始化均通過。
- [x] 前端 Build：成功。
- [x] `npm audit --omit=dev`：0 vulnerabilities。
- [x] 完整 `npm audit`：5 vulnerabilities（4 moderate、1 high）；原 2 critical（tinypool）與 `@vitest/mocker` advisory 已解除。
- [ ] 剩餘漏洞為 `vite <=6.4.3` launch-editor／dev middleware advisory（1 high）及 `glob`／`minimatch` 測試工具鏈（4 moderate）；Vite 6.4.3 依本階段限制未升級，需另行評估安全 patch 與相容性。
- [x] 未使用 `--force`、overrides，未修改後端、資料庫、Supabase 或部署設定。

#### Phase 8.5-B 第三階段：剩餘 npm 漏洞深入分析（已完成唯讀評估）

- [x] `npm audit --omit=dev` 顯示 Production 可達漏洞為 2 個 high：`nanoid <3.3.18`（GHSA-2v37-7h3g-55p8，zero-size custom generator 可能無限迴圈）與 `source-map-js 1.0.0–1.2.1`（GHSA-68fv-2mgg-jv7q，惡意 indexed source map offset 造成 event-loop DoS）。兩者均由 PostCSS／Vue compiler／Vite 相依鏈帶入，未直接進入應用程式 runtime bundle；仍應在相容更新中處理。
- [x] 完整 `npm audit` 的 12 項為 7 moderate、3 high、2 critical；Critical 來自 `tinypool <=2.1.1`（GHSA-5gmw-xhrv-c9v3、GHSA-85c8-ppgw-ccpr，Vitest worker options prototype pollution／RCE gadget）且僅由 Vitest 2.1.9 dev 相依；`@vitest/mocker` 的 path traversal／code injection advisories 為 moderate，亦僅測試環境。
- [x] `npm explain` 確認：`tinypool`／`@vitest/mocker`／nested Vite 5.4.21／esbuild 0.21.5 均由 Vitest 2.1.9 帶入；主 Vite 6.4.3 使用 esbuild 0.25.12。`nanoid`／`source-map-js` 由 PostCSS、Vue compiler 與 Vite 帶入；`glob`／`minimatch` 由 `@vue/test-utils` → `js-beautify` 帶入。
- [x] Production／Development 風險已分離：Production audit 僅 2 high；Critical 與大部分 moderate 僅在測試／開發工具執行、worker 或 dev server 使用特定輸入時觸發，不會隨前端 production bundle 提供。
- [ ] 未修改 package.json／lockfile，未使用 overrides、`npm audit fix` 或 `--force`。
- [ ] Vitest 5 升級評估：可能同步升級 `vite-node`／nested Vite／tinypool，需先確認 Node engine、Vite 6、Vue Test Utils 2.4.6、jsdom 25 與 `router.guard.test.js` 相容性；預期 lockfile 會大幅變動，應在獨立變更中執行並完整回歸，不在本階段直接升級。
- [ ] 建議下一輪順序：先評估可相容的 Vite／PostCSS patch 是否可消除 `nanoid`／`source-map-js`，再規劃 Vitest 5 major 升級；若暫不升級，需在 CI／本機限制不可信測試輸入並記錄風險接受。

#### Phase 8.5 執行紀錄

##### 8.5-A 完整測試與 Build（已完成）

- [x] `npm.cmd run test:unit`：5 passed、0 failed。
- [x] `npm.cmd run build`：成功。
- [x] `dotnet test backend/ZhunanChurch.Api.Tests/ZhunanChurch.Api.Tests.csproj`：81 passed、0 failed、0 skipped。
- [x] `dotnet build backend/ZhunanChurch.Api/ZhunanChurch.Api.csproj --no-restore`：成功，0 warnings、0 errors。

##### 8.5-B 敏感資訊與 Git 安全檢查（已完成唯讀掃描）

- [x] `.gitignore` 忽略 `.env`、`.env.*`、`node_modules`、`bin`、`obj`，並保留 `!.env.example`。
- [x] `.env.example` 僅包含 placeholder；目前 `.env.local` 存在但未列入 tracked files，未輸出內容。
- [x] Tracked files 未發現疑似 `sb_secret_`、Service Role、Bearer JWT、private key、password 或完整 Connection String 的內容（僅回報掃描結果，未輸出機密）。
- [x] `appsettings.json` 無機密；`appsettings.example.json` 僅為 placeholder／操作說明；User Secrets 仍由 ASP.NET Core Configuration 讀取。
- [x] 前端環境範例僅使用 Supabase Publishable Key，不包含 Service Role Key 或資料庫密碼。

##### 8.5-C 部署前設定檢查（部分完成）

- [x] Production CORS 缺少 `Cors:AllowedOrigins` 時 fail-closed；JWT ES256／JWKS、AdminOnly、Private Bucket 與 Health API 架構已盤點。
- [x] Netlify SPA `public/_redirects` 存在；前端 `VITE_API_BASE_URL` 使用環境變數。
- [ ] Render 尚未建立，正式前端／API 網域尚未確認，Production CORS 實際 Origin 驗收仍 Blocked。
- [ ] repository 尚未發現 Dockerfile；Render Docker 建置需求與環境變數清單需在部署前補齊，未宣稱部署就緒。

##### 8.5-D 結案判定（尚未結案）

- [x] 已整理 Phase 8.1～8.4 的自動化測試、Build、人工驗收與安全檢查結果。
- [x] 已保留 Blocked：PostgreSQL／Npgsql 真實整合、JWKS HTTP 錯誤與 ConfigurationManager Key Rotation、Storage API Pipeline／真實權限、Production CORS 正式網域。
- [ ] Phase 8.5 尚未全部完成；尚不具備進入 Phase 9 的完整條件。解除條件包括隔離 PostgreSQL、可控 JWKS 錯誤／輪替環境、正式網域與 Docker／Render 設定完成。

#### Phase 8.4-A：CORS 最小化與自動化測試（已完成開發與 Development 驗證）

- [x] Development 未提供設定時僅允許 `http://localhost:5173` 與 `http://127.0.0.1:5173`。
- [x] 非 Development 不再使用 localhost fallback；`Cors:AllowedOrigins` 缺少時使用空白白名單，採 fail-closed。
- [x] Header 限制為 `Authorization`、`Content-Type`；未使用 `AllowCredentials`。
- [x] Method 限制為 GET、POST、PUT、DELETE、OPTIONS。
- [x] WebApplicationFactory Preflight 測試確認兩個本機 Origin 可取得 `Access-Control-Allow-Origin` 與允許 Method。
- [x] 未知 Origin 不會取得 `Access-Control-Allow-Origin`。
- [x] 測試結果：80 passed、0 failed、0 skipped；原有 77 項測試保留並通過。
- [ ] Production 正式前端 Origin 尚未提供，尚未進行正式網域 CORS 人工／部署驗收；設定正式 Origin 後需再驗證 Preflight、Authorization 與實際 GET／POST／PUT／DELETE。

#### Phase 8.4-B：公開 API 資料保護與草稿隔離（部分完成）

- [x] `TestimonyService` 公開查詢使用 `IsPublished` 條件；公開列表、單篇、分類、Keyword、分頁與 Featured 查詢均不應繞過發布條件。
- [x] 新增測試確認 `Featured=true` 的草稿不會出現在公開精選結果，`TotalCount` 與 Items 均只包含已發布資料。
- [x] 既有測試覆蓋草稿單篇回傳 null／Controller 404、公開 DTO 的 Image／ImagePreviewUrl 相容性、Managed Object Path Signed URL、簽署失敗 null fallback、外部 URL／相對路徑／null。
- [x] 完整測試結果：81 passed、0 failed、0 skipped；原有 80 項測試保留。
- [ ] PostgreSQL 特有 ILIKE、分頁與實際資料庫草稿隔離仍因 Docker 不可用而 Blocked，未以 InMemory 冒充整合測試。

Phase 8.4-C 啟動條件：公開 API 資料保護測試完成可執行部分、PostgreSQL Blocked 狀態持續記錄，並準備前端 Route Guard 測試環境盤點。

#### Phase 8.3 第二階段：Exception Middleware 與敏感資訊保護（已完成基礎實作）

- [x] 新增 `backend/ZhunanChurch.Api/Middleware/ExceptionHandlingMiddleware.cs`，以最小範圍攔截未處理例外並回傳一致 JSON。
- [x] HTTP 500 回應只包含非敏感固定訊息與 TraceId，不包含 Exception.Message、Stack Trace、連線字串、JWT、Secret 或 Signed URL。
- [x] Log 僅記錄 TraceId 與 ExceptionType，不記錄例外訊息或敏感憑證。
- [x] 既有 Controller 明確回傳的 400、401、403、404、409 不由 Middleware 改寫。
- [x] 新增 WebApplicationFactory Service Exception 測試；HTTP 500 與敏感資訊檢查通過。
- [x] 完整測試結果：77 passed、0 failed、0 skipped；原有 76 項測試全部保留。
- [ ] Database、JWKS、Storage 特定例外的獨立測試仍受 PostgreSQL／JWKS Blocked 狀態影響；尚未宣稱相關整合測試完成。

#### Phase 8.3 第三階段：Database、JWKS、Storage 例外處理整合測試（部分完成）

- [x] DatabaseHealth 無連線設定的安全 503 行為已由 WebApplicationFactory 覆蓋；一般 Service 未預期例外已確認進入 Exception Middleware 並回傳安全 500。
- [x] Storage Service 已有 Mock HttpClient 的 HTTP 401／403／500、無效 JSON、網路中斷、timeout 測試；圖片 Controller 已覆蓋上傳／刪除失敗與補償清理情境。
- [x] Middleware 回歸確認 400、401、403、404、409 不被改寫；未預期例外回傳 500 且不含 Exception Message／Stack Trace／Secret。
- [ ] 真實 Npgsql connection/query／SaveChanges 例外仍未連接 PostgreSQL，因 Docker 不可用而 Blocked；目前未以 InMemory 冒充資料庫整合測試。
- [ ] JWKS Retriever 例外發生於 Authentication Handler 內，需另行處理其 401／500 行為與非敏感回應；Key Rotation 仍 Blocked。
- [ ] 尚未建立獨立 Storage API Pipeline 例外測試；目前已完成 Service、Controller 與 Middleware 層級隔離測試。
- [x] 完整測試結果：77 passed、0 failed、0 skipped；原有 77 項測試保留。
- [ ] Phase 8.3 最終結案仍需：Docker／隔離 PostgreSQL 可用、JWKS 錯誤與輪替有明確測試方案、Storage Pipeline 例外與敏感資訊檢查完成。

Phase 8.2 第二階段架構評估補充：

- `Program.cs` 直接建立 `ConfigurationManager<OpenIdConnectConfiguration>`，並傳入 `SupabaseJwksRetriever`；該 retriever 內部使用 static `HttpClient`，未使用 JwtBearer options 的 BackchannelHttpHandler。
- 因此單純在 WebApplicationFactory 設定 `BackchannelHttpHandler` 無法攔截目前 JWKS 請求；也不能以 HTTP TestServer 取代，因正式 retriever 要求 HTTPS。
- 最小安全方案是後續在正式程式加入可注入的 `IConfigurationRetriever<OpenIdConnectConfiguration>`／具名 HttpClient 抽象，僅由測試 Host 替換 retriever 或 HttpMessageHandler；正式環境仍保留 RequireHttps、ES256、issuer、audience、expiration、subject 與 UID Allowlist。
- 目前尚未修改正式 Program.cs 或 JWT 設定，真實 ES256／JWKS 測試維持 Blocked，等待確認此最小測試注入方案後再實作。

#### Phase 8.1-B 第一部分：DTO 與查詢參數驗證測試（已完成）

- [x] 新增 `backend/ZhunanChurch.Api.Tests/TestimonyDtoValidationTests.cs`。
- [x] 測試有效 Create Request、nullable Image、預設 Featured／IsPublished 狀態。
- [x] 測試必填欄位、空白文字、允許分類、DateOnly 預設／有效日期。
- [x] 測試 Page／PageSize 邊界、Category 與 Keyword 長度規則。
- [x] 測試 Content 段落長度、Image 長度、TestimonyDto 的 Image／ImagePreviewUrl／IsPublished／Content mapping。
- [x] 測試結果：40 passed、0 failed、0 skipped；原有 29 項測試全部保留並通過。
- [x] 未連線正式 PostgreSQL、Supabase Auth、Storage，未使用 Secret、JWT 或正式資料。
- [ ] 本部分未發現需修改正式程式碼的缺陷；目前 DataAnnotations 與 `IValidatableObject` 規則依實際程式碼測試。
- [ ] 下一部分：TestimonyService 單元測試；尚未開始 Controller／Middleware 整合測試。

#### Phase 8.1-B 第二部分：TestimonyService 單元測試（已完成）

- [x] 測試公開列表只回傳已發布文章、草稿與不存在 ID 不可取得。
- [x] 測試分類篩選、分頁、總筆數／總頁數。
- [x] 測試新增、指定文章更新與刪除，不影響其他文章。
- [x] 測試 `Image=null`、外部 URL、相對路徑相容性。
- [x] 使用 Fake Storage 驗證 managed Object Path Signed URL、簽署失敗 null fallback，以及重複路徑只簽署一次。
- [x] 新增 `Microsoft.EntityFrameworkCore.InMemory` 10.0.4 僅供測試使用；未連線正式 PostgreSQL。
- [x] 測試結果：45 passed、0 failed、0 skipped；原有 40 項測試全部保留。
- [ ] InMemory 不支援 Npgsql `EF.Functions.ILike` 翻譯，因此關鍵字搜尋 SQL 行為保留至 Phase 8.1-C PostgreSQL／整合測試；非正式程式缺陷。
- [ ] Controller HTTP pipeline、JWT／AdminOnly middleware 與 PostgreSQL 特有 mapping 尚未測試。

#### Phase 8.1-B 第三部分：Controller 單元測試（已完成）

- [x] 新增 `backend/ZhunanChurch.Api.Tests/TestimoniesControllerUnitTests.cs`，使用 Fake `ITestimonyService` 直接測試 Controller 行為；未啟動完整 HTTP pipeline，因此不將本部分視為整合測試。
- [x] 覆蓋公開列表成功回應、公開單篇成功回應及不存在文章的 404。
- [x] 覆蓋管理新增 201、更新 200／不存在 404、刪除 204／不存在 404。
- [x] 覆蓋 `FeaturedLimitExceededException` 轉換為 HTTP 409，以及 DTO 回應與 CreatedAtAction 路由資料。
- [x] 公開列表測試確認 Controller 原樣回傳 Service 提供的已發布資料；草稿排除規則由 TestimonyService 測試覆蓋。
- [x] 圖片上傳／刪除 Controller 的路徑安全與補償行為已由既有 `AdminTestimonyImagesControllerTests.cs` 覆蓋，本階段未重複建立相同案例。
- [x] 測試結果：52 passed、0 failed、0 skipped；原有 45 項測試全部保留並通過。
- [ ] ModelState 自動 400、JWT／AdminOnly middleware、HTTP exception pipeline、Health／DatabaseHealth／AdminMe Controller 尚未於本部分覆蓋，保留至 Phase 8.1-C 整合測試。
- [ ] 尚未發現需修改正式 Controller 的缺陷；Service 例外轉換與 500 行為需在 WebApplicationFactory pipeline 驗證。

Phase 8.1-C 下一步規劃：使用隔離 WebApplicationFactory／測試設定驗證路由、ModelState 400、JWT／AdminOnly 授權、例外處理、CORS，以及必要的 EF/PostgreSQL 特有 mapping；不得連接正式資料庫、Storage 或使用正式 Secret。

#### Phase 8.5-B 第七階段：Vitest 5 升級後剩餘漏洞評估（已完成）

- [x] 完整 `npm audit`：5 項（1 high、4 moderate、0 critical）。
- [x] `npm audit --omit=dev`：0 vulnerabilities；剩餘漏洞均不進入 Production dependencies／前端 production bundle。
- [x] High advisory 均由 Vite `6.4.3` 開發工具鏈／`launch-editor` 觸發：GHSA-698v-4r3x-3vcv、GHSA-r825-w8mm-5pxw、GHSA-587h-7wmj-h5pm、GHSA-9jrq-w75r-8gcw、GHSA-rq7h-c2jc-7f22；影響開發伺服器、Windows editor command handling、custom middleware／檔案服務情境，不影響已產出的 Production build。修補需升級 Vite，未在本階段擅自升級。
- [x] Moderate advisory：glob GHSA-3g3m-2fjr-6pw4、minimatch GHSA-g3hv-75wg-m249，以及由 `js-beautify`／`editorconfig` 傳遞的相依項；僅由 `@vue/test-utils` 測試工具鏈引入，未進 Production。現有版本已有可用修補範圍，但需上游相容更新，未使用 overrides。
- [x] 依賴來源確認：Vite 為直接 devDependency；glob/minimatch 經 `@vue/test-utils -> js-beautify` 引入。
- [x] `npm.cmd run test:unit`：5 passed；`npm.cmd run build`：成功；Vitest `5.1.2`、Vite `6.4.3`、Vue `3.5.42` 維持相容。
- [ ] 剩餘風險：開發環境仍應限制不可信來源與 custom middleware 暴露；若要清除 High，下一步需評估相容的 Vite 安全版本（可能涉及 Minor/Major 變更），並重新執行完整回歸。

#### Phase 8.5-C-1：Docker 環境與專案結構唯讀盤點（已完成盤點）

- [x] Docker CLI／Engine 不可用：`docker` 指令不存在，因此未執行容器建立、啟動或部署；未自行安裝或修改系統設定。
- [x] 後端為 ASP.NET Core `net10.0`，使用 Microsoft .NET 10 SDK／ASP.NET Core Runtime；主要套件包含 JwtBearer、EF Core 10、Npgsql 10、Swashbuckle。
- [x] Production 啟動方式為 `dotnet ZhunanChurch.Api.dll`；現有 `launchSettings.json` 僅供 Development 使用 `http://localhost:5255`。容器應以 Render 提供的 `PORT` 綁定 HTTP 監聽埠，不應依賴 launchSettings。
- [x] Health 路徑為 `GET /api/health`。資料庫健康檢查為 `GET /api/health/database`，僅在 Development 執行，缺少資料庫連線設定時回傳 HTTP 503。
- [x] User Secrets 僅供本機 Development；正式容器不得複製 User Secrets 或 `appsettings.Development.json`。
- [x] 部署環境變數名稱（僅列名稱）：`ASPNETCORE_ENVIRONMENT`、`ASPNETCORE_URLS`／Render `PORT`、`ConnectionStrings__Supabase`、`Supabase__ProjectUrl`、`Supabase__ServiceRoleKey`、`Supabase__StorageBucket`、`Supabase__AdminUserIds__0...N`、`Cors__AllowedOrigins__0...N`。
- [x] 建議 Multi-stage Dockerfile：`.NET SDK 10` restore/build/publish → `ASP.NET Core Runtime 10` 複製 publish output，以非 root 使用者執行；Secret 僅由 Render Environment Variables 注入。
- [x] 建議 `.dockerignore` 排除 `**/bin/`、`**/obj/`、`.git/`、`.vs/`、`.env*`、User Secrets、測試輸出與暫存檔，但保留 `.csproj`、原始碼及必要設定範本。
- [ ] 部署阻塞：Docker Engine 未安裝／未啟動、Render 尚未建立、正式 API／Netlify Origin 未確定；Dockerfile、`.dockerignore`、容器 Build 與 Render 健康檢查尚未實作或驗證。

#### Phase 8.5-C-2：後端 Dockerfile 與 .dockerignore（已完成本機 Smoke Test）

- [x] 新增根目錄 `Dockerfile`，採 .NET 10 SDK build stage 與 ASP.NET Core 10 runtime stage；目前 API 無其他 `ProjectReference`，只需還原 `ZhunanChurch.Api.csproj`。
- [x] Build stage 執行 restore／Release publish；Runtime stage 僅複製 publish output，未複製 User Secrets、Development 設定或本機輸出。
- [x] Runtime 使用 `ASPNETCORE_ENVIRONMENT=Production`；EntryPoint 以 Render `PORT` 綁定 `0.0.0.0`，未提供時安全回退至 8080。
- [x] 新增根目錄 `.dockerignore`，排除 Git、IDE、bin／obj、node_modules、dist、`.env*`（保留 `.env.example`）、Development 設定、測試輸出與暫存檔。
- [x] 已以一般 `dotnet publish --configuration Release --no-restore` 驗證 publish 成功；此結果不等同 Docker Image Build。
- [x] 本機 Docker Image Build 成功。Production 與 Development 容器的 `/api/health` 均回 200，Development 缺少資料庫連線設定時 `/api/health/database` 回 503。Development 測試容器已清理，Production 測試容器保留。
- [ ] Render Service、正式 `PORT`、API URL 與 Netlify Origin 尚未設定，部署前仍需進行環境變數與 CORS 實際驗收。

#### Phase 8.5-C-4：Docker 部署安全修正第一階段（本機驗證完成，待人工確認）

- [x] Runtime 使用官方 ASP.NET Core 10 映像的 `app` 帳號（`USER app`），保留 Multi-stage Build、Production 預設與 Render 動態 `PORT`。
- [x] 補強各層 `.env`、`.env.*`、`secrets.json`、Development 設定、UserSecrets、bin／obj、node_modules 與測試輸出的 Docker 排除規則，保留 `.env.example`。確認 `appsettings.Development.json` 未被 Git 追蹤後加入 Git 忽略規則，並驗證規則生效。
- [x] Runtime 發佈輸出排除 `appsettings.example.json` 和 `web.config`。EF Core Design 與相關組件暫保留，待能驗證 EF 工具與 API 發佈相依性後再評估精簡。
- [x] 本機映像 `zhunan-church-api:phase-8.5-c-4` 建置成功。兩個 Production 容器分別使用預設埠 8080 和 `PORT=10000`，API 主程序 UID 均為 1654，`/api/health` 均回 200，`/api/health/database` 均回 404。新測試容器已清理，原 Production 測試容器保留。
- [x] 在新映像的 `/app` 和 `/home/app` 未發現環境檔、User Secrets、Development 設定或上述排除的發佈檔案。內建設定的資料庫與 Storage 憑證欄位為空或未設定。未執行完整映像層機密掃描。
- [ ] 待人工確認後，再獨立驗證 PostgreSQL、Auth、Storage 和 CORS，包含 Storage 憑證類型與 Header 的相容性，以及 Render 的部署設定與 Health Check。本階段未連接 Supabase、未建立 Render 服務、未提交或部署。

#### Phase 8.5-C-5-A：Supabase 隔離整合測試準備（盤點與規劃完成，待人工確認）

**PostgreSQL 與初始化**

- API 以 `AppDbContext` 和 Npgsql 存取 `public.testimonies`。目前唯一的 EF Core Migration 是 `20261126093007_InitialCreate`，同目錄有 Model Snapshot 和對應的 `InitialCreate.sql`。空白測試資料庫只需套用一次初始 Migration，擇一透過 EF 或審查後的 SQL；SQL 已寫入 `__EFMigrationsHistory`，不應再重複執行另一份初始化。API 啟動流程未自動套用 Migration。
- 主鍵為 `bigint identity`。文章日期使用 C# `DateOnly` 對應 PostgreSQL `date`，段落陣列使用 `text[]`，建立與更新時間使用 `timestamp with time zone`。分類有 CHECK 約束，索引涵蓋 `category`、`(is_published, featured, date)`、`updated_at`。現有 Migration 與 `ILIKE` 查詢使用 PostgreSQL 內建功能，未要求額外 Extension。
- Migration 啟用 RLS（列級安全性），並撤銷 `anon`、`authenticated` 對表與序列的權限。SQL 預期這些 Supabase 角色已存在。後續須分別驗證初始化角色可執行 DDL，以及 API 的測試資料庫角色在 RLS 生效下具備所需表、序列和 CRUD 權限。另驗證一般使用者不能經 Supabase Data API 讀到草稿。
- `ConnectionStrings__Supabase` 使用 Npgsql 格式，僅提供欄位模板 `Host=<測試主機>;Port=5432;Database=<測試資料庫>;Username=<測試角色>;Password=<執行時注入>;SSL Mode=VerifyFull;Root Certificate=<容器內 CA 路徑>`。從測試專案 Connect 頁面取得實際主機、埠與帳號格式。Direct 連線適合有 IPv6 的環境及初始化；若容器網路只有 IPv4，優先驗證 Shared Pooler 的 Session 模式。兩種模式的帳號格式可能不同。
- TLS 驗收使用 `VerifyFull` 檢查憑證鏈及主機名，由 UID 1654 讀取容器內的唯讀 CA 檔。後續測試同時確認專案端 SSL Enforcement，若走 pooler，須確認 pooler 到 PostgreSQL 的連線也受保護。憑證或主機名不符時應拒絕連線。[Supabase 連線](https://supabase.com/docs/guides/database/connecting-to-postgres) · [SSL Enforcement](https://supabase.com/docs/guides/platform/ssl-enforcement) · [Npgsql 參數](https://www.npgsql.org/doc/connection-string-parameters)

**Auth**

- `SupabaseJwksRetriever` 透過 HTTPS 取得測試專案的 `/auth/v1/.well-known/jwks.json`，解析 JWKS 公鑰供 ASP.NET Core JWT 驗章。API 只接受 ES256 簽章，檢查 issuer（同一測試專案的 `/auth/v1`）、audience `authenticated`、期限及非空 `sub`。`AdminOnly` 將 `sub` 解析為 GUID，與 `Supabase__AdminUserIds__0` 等項目比對。JWKS 自動更新間隔設定為 12 小時，手動請求更新的最短間隔設定為 5 分鐘。
- 待核准後，在獨立專案準備兩個可使用 Email／Password 登入的測試帳號，確認專案啟用 ES256 簽署並依專案設定完成信箱確認。只將管理員的測試 Auth User ID 加入允許清單。使用現有登入頁或 Supabase JS `signInWithPassword`，透過測試專案 URL、publishable key 和個別登入憑證取得 session 的 `access_token`，以 `Authorization: Bearer` 呼叫本機 API。測試密碼、access token 與 refresh token 只在當次測試使用，避免出現在程式碼、Git、終端輸出或測試報告。[Supabase JWT](https://supabase.com/docs/guides/auth/jwts) · [簽署金鑰](https://supabase.com/docs/guides/auth/signing-keys)

**Storage**

- `SupabaseStorageService` 使用 `Supabase__ProjectUrl` 和 `Supabase__StorageBucket` 建立 Storage URL。Bucket 未設定時預設 `testimony-images`。現有程式從 `Supabase__ServiceRoleKey` 讀取憑證，只傳送 `apikey` Header。設定名稱沿用專案現況，實際憑證類型仍需確認。建議優先用獨立測試專案的新式伺服器 secret key 驗證現有 Header。若選擇舊式 `service_role` JWT，須按 Storage 文件另審查 `Authorization: Bearer` 的相容性。伺服器金鑰具 RLS bypass 權限，僅由後端執行環境注入。[API Keys](https://supabase.com/docs/guides/getting-started/api-keys) · [Storage 權限](https://supabase.com/docs/guides/storage/security/access-control)
- 測試使用明確指定的 Private Bucket。管理端以 `AdminOnly` 保護圖片上傳與刪除；新物件由 API 產生 `testimonies/{id}/{guid}.{ext}`，資料庫儲存物件路徑。API 簽署與清理只處理符合文章 ID 的受管理路徑。公開見證只查詢已發布資料，受管理圖片由後端簽署，使用期限目前為 1 小時。Signed URL 在到期前可憑網址讀取，測試報告只記狀態。若未來改採使用者 JWT，Storage 政策通常須允許上傳的 INSERT、刪除的 SELECT／DELETE，以及簽署網址的 SELECT。本階段未評估或修改現有 Bucket Policy。

**隔離環境與設定**

- 人工核准後才建立專用 Supabase 測試專案，使用獨立 project ref、PostgreSQL、Auth 與 Private Bucket。只準備兩個測試帳號、帶有可辨識測試前綴的已發布文章與草稿，以及自行製作的小型 PNG／JPEG／WebP。不得匯入正式資料或共用正式憑證。後續所有寫入前，先核對資料庫主機、Auth issuer 和 Storage URL 指向同一隔離專案。
- 後端設定名稱為 `ConnectionStrings__Supabase`、`Supabase__ProjectUrl`、`Supabase__AdminUserIds__0`、`Supabase__StorageBucket`、`Supabase__ServiceRoleKey`、`Cors__AllowedOrigins__0`、`ASPNETCORE_ENVIRONMENT`、`PORT`。前端設定名稱為 `VITE_SUPABASE_URL`、`VITE_SUPABASE_PUBLISHABLE_KEY`、`VITE_API_BASE_URL`。前端只接受 publishable key；測試資料庫憑證與 Storage 伺服器金鑰僅在執行時注入後端。
- 主測試使用本機 Production 容器。若需要透過 `/api/health/database` 檢查 `SELECT 1`，另外啟動僅綁定本機的 Development 容器，並指向同一隔離測試資料庫。

**待執行測試與預期結果**

| 測試 | 預期結果 |
| --- | --- |
| 初始化與 schema 檢查 | 只有一筆初始 Migration 紀錄，欄位型別、分類約束、三個索引、RLS 與角色權限符合定義。 |
| TLS 與健康檢查 | 正確主機與 CA 可連線。錯誤主機名或 CA 被拒絕。Production `/api/health` 為 200，`/api/health/database` 為 404。Development 資料庫端點在可連線時為 200，缺少設定時為 503。 |
| Auth 與寫入權限 | `GET /api/admin/me` 對管理員回 200、一般使用者回 403，缺少、過期或無效 JWT 回 401。對見證與圖片寫入重複驗證 401／403，且無副作用。 |
| 見證資料與公開隔離 | 管理員新增、編輯、刪除依序回 201、200、204。重讀後日期不變、段落順序一致，分類、`ILIKE` 搜尋和分頁符合查詢。草稿不出現在公開列表，直接讀取回 404。 |
| Private Storage | 管理員上傳回 200，物件路徑與文章 ID 一致。直接匿名讀取私有物件失敗，已發布文章的簽署網址在期限內可讀，過期後拒絕存取。刪除回 204，並另外驗證 DB 路徑已清除且 Storage 物件已移除。 |
| CORS | 允許的本機前端來源可通過 preflight 並存取 API，未列入的來源不收到允許跨來源存取的回應 Header。 |

**未解決事項**

- [ ] 尚未建立隔離專案、Migration 未套用。容器到測試 PostgreSQL 的網路、CA 可讀性、TLS、初始化及執行角色權限均待實測。
- [ ] 尚未驗證 ES256 測試 Token、JWKS 錯誤與輪替快取行為、Storage 憑證相容性及 Private Bucket 的實際操作。圖片刪除的 204 不能單獨證明物件已刪除，因目前清理失敗時僅記錄警告。
- [x] 本階段只盤點程式碼、核對公開文件和更新計畫。未連線 Supabase、套用 Migration、建立帳號或修改 Storage Policy，亦未執行 Git 寫入或部署。

#### Phase 8.5-C-5-B：Supabase Storage 整合唯讀盤點與測試準備（待人工確認）

- 依使用者提供的資訊，`zhunan-church-dev` 已建立 `testimony-images-test`，設為 Private，限制 5 MB，允許 JPEG、PNG、WebP。本次未向 Supabase 查詢或變更 Bucket 設定。下一階段只使用此測試 Bucket，原有 `testimony-images` 的物件不得修改、替換或刪除。
- ASP.NET Core 將 `Supabase__StorageBucket` 映射到 `Supabase:StorageBucket`，上傳、刪除與簽署共用該設定。值缺少時會回退至 `testimony-images`，空字串也不會觸發預設值。測試啟動前須確認有效設定恰為 `testimony-images-test`、`Supabase__ProjectUrl` 指向測試專案，且資料庫和測試文章也屬於核准的隔離範圍。任何一項不符即停止。伺服器金鑰有專案層級的高權限，Bucket 設定本身不會限制金鑰的權限。
- 本機 Development 的 User Secrets 已有符合 Supabase 新式伺服器 secret key 格式的值。檢查只辨識格式，未輸出值、送出請求或驗證金鑰歸屬／有效性。此次執行程序的環境變數、後端 appsettings 與本機既有 Production 容器的同名環境變數皆未設定該值。`Supabase__ServiceRoleKey` 是歷史設定名稱，程式對三種操作都只傳 `apikey`。這符合新式 secret key 用法。若有人改用舊式 `service_role` JWT，須先驗證與 Storage 文件所述 Bearer 用法的相容性。下一階段由人工核對金鑰屬於 `zhunan-church-dev`，透過執行時環境注入，不新增至程式碼、設定檔、Docker Image 或 Git。[Supabase API Keys](https://supabase.com/docs/guides/getting-started/api-keys) · [Storage 權限](https://supabase.com/docs/guides/storage/security/access-control)

| 操作 | 現行路徑與行為 |
| --- | --- |
| 上傳 | `POST /api/admin/testimonies/{id}/image` 需 `AdminOnly`，以 multipart 欄位 `file` 接收圖片。後端將原始圖片串流 POST 至 `/storage/v1/object/{bucket}/testimonies/{id}/{guid}.{ext}`，附驗證後的 Content-Type。Storage 非 2xx 會拋出例外，未處理錯誤由 middleware 回安全的 500。成功更新 DB 後回 200；若 DB 更新失敗或文章消失，會嘗試清理新物件。替換成功後會嘗試清理舊的受管理物件。 |
| 刪除 | `DELETE /api/admin/testimonies/{id}/image` 需 `AdminOnly`。無圖片回 404，非受管理路徑回 400。先清除 DB 路徑，再呼叫 `DELETE /storage/v1/object/{bucket}/{path}`。Storage 的 2xx 或 HTTP 404 視為完成。其他清理失敗僅記警告，控制器仍可能回 204，須另查物件是否存在。 |
| 簽署網址 | 見證讀取流程對受管理路徑呼叫 `POST /storage/v1/object/sign/{bucket}/{path}`，逐段編碼路徑，送出 `expiresIn` 秒數並解析 `signedURL`。目前見證流程使用 3600 秒，無獨立公開簽署端點。無效路徑、超出有效期範圍或 JSON 缺少網址時回空值。非 2xx、網路失敗與逾時會拋出例外，見證讀取流程對這些錯誤降級為無圖片 URL；無效 JSON 未被該降級邏輯捕捉，可能回安全的 500。 |

- 現有 `SupabaseStorageServiceTests` 使用假的 HTTP Handler 驗證 `apikey`、上傳／刪除方法、簽署回應、無效路徑、HTTP 錯誤、格式錯誤與逾時。`AdminTestimonyImagesControllerTests` 使用假的 Storage 與見證服務驗證寫入順序及清理失敗，`ImageValidationServiceTests` 驗證圖片格式與限制，API pipeline 測試含匿名圖片刪除回 401。本次僅讀取測試，未執行；現有測試未證明託管 Supabase 接受實際金鑰，或自訂 Bucket 已在整合環境生效。
- 下一階段先以假 HTTP Handler 驗證三種請求都使用 `testimony-images-test`。人工核准整合測試後，只對當次新建的測試文章及其新產生物件測試三種小型合法圖片、非法格式、匿名／非管理員拒絕、私有物件直接讀取失敗、簽署網址可讀及到期失效。替換與刪除後分別核對 DB 路徑及物件，記錄狀態而不記錄 Token 或完整 Signed URL。若需測試接近 5 MB 的圖片，須另核對 Bucket 的檔案限額與 API 對整個 multipart 請求的 5 MiB 限額，表單額外資料會使可上傳的圖片略小於請求上限。
- 下一階段後端環境變數為 `Supabase__ProjectUrl`、`Supabase__StorageBucket`（`testimony-images-test`）、`Supabase__ServiceRoleKey`、`ConnectionStrings__Supabase`、`Supabase__AdminUserIds__0`、`ASPNETCORE_ENVIRONMENT`、`PORT`。如以瀏覽器操作，另需 `Cors__AllowedOrigins__0`、`VITE_SUPABASE_URL`、`VITE_SUPABASE_PUBLISHABLE_KEY`、`VITE_API_BASE_URL`。
- 待人工確認測試專案與金鑰歸屬、隔離資料庫與測試帳號是否就緒，以及實際 Storage 回應、上傳大小邊界與失敗清理行為。本階段只更新本計畫，未連線 Supabase、未上傳或刪除物件、未修改資料庫、Bucket、Policy 或正式設定，也未執行 Commit、Push 或部署。

#### Phase 8.5-C-5-C：Supabase Storage 真實整合測試（安全前置檢查未通過）

- 已讀取 Phase 8.5-C-5-A、5-B。執行程序未設定 `Supabase__StorageBucket`，Development User Secrets 的 Bucket 值與 `testimony-images-test` 不符，因此在送出請求前停止。
- Development User Secrets 的 Project URL 符合 Supabase HTTPS 格式，金鑰符合新式伺服器 secret key 格式。現有紀錄未提供可核對的測試專案 Project Ref，格式也無法證明金鑰歸屬。因此尚未確認 URL 與金鑰均屬於 `zhunan-church-dev`。
- 未執行任何 Storage HTTP 請求。上傳、物件存在性、匿名讀取、簽署與讀取、替換及內容比對、刪除與確認物件不存在、錯誤憑證及不存在物件等案例均待執行，沒有實測 HTTP 狀態。沒有建立物件，因此無清理項目。
- 恢復前由人工確認測試專案的非機密 Project Ref 或 URL，並在該專案的 Dashboard 核對本機配置的金鑰歸屬。測試程序須明確使用 `Supabase__StorageBucket=testimony-images-test`。金鑰不得貼到對話或寫入紀錄。
- 本次未輸出金鑰、變更設定、連線 Supabase、操作 Bucket 或資料庫、執行 Migration、Commit、Push 或部署。

**恢復前置複查（待人工確認）**

- Development User Secrets 的 `Supabase:ProjectUrl` 與人工確認的 `https://zgsllduvvkwfxvteijdd.supabase.co` 完全一致。Project Ref 為 `zgsllduvvkwfxvteijdd`，專案名稱為 `zhunan-church-dev`。
- Development User Secrets 的 `Supabase:StorageBucket` 仍與 `testimony-images-test` 不符。本機程序、Windows 使用者與系統層級均未設定 `Supabase__StorageBucket`，因此測試 Bucket 尚未就緒。原有 `testimony-images` 禁止操作。
- 在上述三個環境變數範圍內，未發現 Project URL 或 Bucket 的覆蓋值。也檢查了 `ASPNETCORE_`、`DOTNET_` 前綴與兩種鍵名分隔符。現有本機測試容器未設定兩個標準環境變數，API 的 launch profile 也沒有覆蓋這兩項。
- 金鑰歸屬仍待人工在 `zhunan-church-dev` 確認。URL 一致只確認目標主機。這次未輸出金鑰、未發送 Storage HTTP 請求，也未變更環境設定、Supabase 資源或資料庫。等候人工確認與測試 Bucket 明確設定後再恢復整合測試。

**第二次恢復檢查（本機目標設定通過，待人工確認金鑰歸屬）**

- Development User Secrets 的 `Supabase:ProjectUrl` 與 `https://zgsllduvvkwfxvteijdd.supabase.co` 完全一致，對應已確認的 `zhunan-church-dev` Project Ref `zgsllduvvkwfxvteijdd`。
- Development User Secrets 的 `Supabase:StorageBucket` 已明確設為 `testimony-images-test`。原有 `testimony-images` 仍禁止操作。
- 本機程序、Windows 使用者及系統層級均未發現覆蓋 Project URL 或 Bucket 的環境變數。檢查涵蓋標準鍵名與 `ASPNETCORE_`、`DOTNET_` 前綴。
- Service Role Key 歸屬仍待人工確認。本次只更新本計畫，未輸出金鑰、發送 Storage HTTP 請求或變更 Supabase 資源。整合測試維持暫停。

#### 管理儀表板 Vue 模板修復

- [x] 修復 `AdminDashboardView.vue` 受亂碼破壞的 HTML 標籤與繁體中文，並以 UTF-8 儲存。載入、錯誤與成功區塊為同層相鄰的條件分支，空列表與最近更新清單也使用相鄰分支。
- [x] 保留原有 API 呼叫、統計計算、最近五筆更新與管理連結。`npm run build` 成功，`npm run test:unit` 通過現有 5 項測試。
- [x] 重新修復工作區再次出現的模板亂碼及破損標籤。以 Vue SFC 編譯器個別驗證 Dashboard 的 script 與 template，另確認前端建置成功、5 項單元測試通過。

#### 管理後台圖片預覽與表單版面修正

- [x] 編輯表單只將後端的 `imagePreviewUrl` 或完整 HTTP(S) 圖片網址用於預覽，不再把 Storage object path 當成公開圖片 URL。保留原始 `image` 路徑供 CRUD 與圖片刪除流程使用，並為圖片載入失敗顯示提示。
- [x] 新選圖片仍使用 Blob URL 即時預覽，移除圖片會清除預覽並保留既有刪除旗標。上傳、儲存與刪除 API 流程未改動。
- [x] 表單輸入欄位加入 `box-sizing: border-box`、`max-width: 100%`、`min-width: 0`，textarea 僅允許垂直調整，並限制 Grid、Flex 子元素不撐開卡片。
- [x] `npm run build` 成功，`npm run test:unit` 通過 5 項測試。未部署至 Netlify。

#### Supabase Signed URL `file://` 修正

- [x] 確認根因是 `SupabaseStorageService.CreateSignedUrlAsync()` 對沒有 HTTP Scheme 的相對 `signedURL` 使用 `Uri.TryCreate(..., UriKind.Absolute)`，.NET 將其解讀為 `file://` URI 並直接回傳。
- [x] 修正為只接受 HTTP／HTTPS 絕對 Signed URL。相對回應會以設定的 Supabase Project Origin 和 `/storage/v1/` 組合，保留 Supabase 回傳的 path、query 與 token。非 HTTP／HTTPS Scheme 會拒絕，不會送到前端。
- [x] 新增相對 Signed URL 不得變成 `file://`、保留 query token，以及拒絕 `file://` 回應的測試。後端測試通過 83 項，Release 建置成功，0 警告、0 錯誤。前端建置成功。
- [ ] 尚未部署 Render 或驗證正式 Signed URL。部署新 API 映像後，需以管理員 API 呼叫確認 `imagePreviewUrl` 開頭為 `https://`，再由 Netlify Branch Deploy 重新建置後驗證編輯頁、替換和移除圖片流程。本次未上傳、刪除或修改既有圖片。

#### Signed URL 診斷與格式回歸測試

- [x] 為 `SupabaseStorageService` 加入安全結構化記錄，只記錄欄位是否存在、是否為空、相對或絕對解析結果、URI Scheme 及最終 Scheme，不記錄 URL、query、token、Authorization 或金鑰。
- [x] 補齊 `/object/sign/...`、`object/sign/...`、HTTPS 絕對網址、`file://` 拒絕、query string 與 token 保留測試。後端測試通過 85 項，Release Build 與前端 Build 均成功。
- [ ] 待 Render 部署此版本後，從非敏感 Logs 確認實際 JSON 欄位與 Scheme 分類，再以管理員 API 驗證 `imagePreviewUrl` 為 HTTPS。尚未部署、上傳、刪除或修改圖片。

#### Signed URL 解析順序修正

- [x] 修正 `CreateSignedUrlAsync()` 的解析順序。只有明確以 `http://` 或 `https://` 開頭的值才進入 `Uri.TryCreate(..., UriKind.Absolute)`。相對路徑不再交給絕對 URI parser，因此不會再次被 .NET 判斷成 `file://`。
- [x] 支援 `object/sign/...`、`/object/sign/...`、`/storage/v1/object/sign/...`、HTTP 與 HTTPS 絕對網址。相對路徑組合時會移除既有的 `storage/v1/` 前綴，避免重複加入，並保留原始 query string 與 token。
- [x] `file://`、`javascript:`、`data:` 等其他 Scheme 會在 URI 解析前拒絕。診斷記錄不包含完整 URL、query、token、Authorization 或金鑰。
- [x] 新增回歸測試後，後端單元測試通過 89 項，Release Build 成功，前端 Build 成功，`git diff --check` 通過。
- [ ] 尚未 Push 或部署 Render。部署後需從 Logs 確認相對 Signed URL 被記錄為 relative path，且 API 的 `imagePreviewUrl` 使用 HTTPS。

#### 生命見證刪除後 Storage 圖片清理

- [x] `TestimonyService.DeleteAsync` 現在先讀取文章圖片路徑，使用既有 `ISupabaseStorageService.IsManagedPath` 驗證 `testimonies/{articleId}/...`，並確認沒有其他文章引用相同路徑。資料庫刪除成功後才呼叫既有 `DeleteAsync`。
- [x] `BulkDeleteAsync` 保留原有資料庫交易與全有或全無行為。交易 Commit 後逐一清理符合路徑的圖片，單張清理失敗只記錄 `TestimonyId` 與可重試狀態，不阻止其他圖片清理。資料庫交易未成功時不會呼叫 Storage。
- [x] 外部 URL、舊相對路徑、文章 ID 不一致、沒有圖片及仍被其他文章引用的路徑均不會交給 Storage 刪除。刪除專用檢查要求 `testimonies/{id}/{guid}.{jpg|jpeg|png|webp}`，且 Bucket 仍由伺服器端設定控制，未接受請求端傳入的刪除路徑。既有獨立圖片刪除 API、替換流程、AdminOnly 與 Storage 404 視為已不存在的行為均保留。
- [x] 新增單篇、批次、共享路徑、外部／舊路徑、ID 不一致、Storage 失敗、缺少批次文章及繼續清理等測試。完整後端測試通過 101 項，Release Build、前端 Build 與 `git diff --check` 均成功。
- [ ] 目前以包含文章 ID、受管理圖片路徑及 `Retryable=true` 的結構化錯誤日誌作為重試線索，尚未新增 Outbox 或持久化清理佇列。若正式環境要求服務重啟後仍保證重試，下一階段需先設計清理佇列資料表與 Migration，經審查後再執行，不在本次修改中變更正式資料庫。

#### Production Supabase PostgreSQL 連線驗證準備

- [x] 已確認 API 透過 `builder.Configuration.GetConnectionString("Supabase")` 讀取資料庫設定，Render 的 `ConnectionStrings__Supabase` 會正確映射到 `ConnectionStrings:Supabase`。EF Core 使用 `AppDbContext` 和 Npgsql。
- [x] Production 不開放 `GET /api/health/database`，該端點仍受 Development 環境限制並回傳 404，沒有為診斷而新增公開資料庫 API。
- [x] 已完成後端驗證。`dotnet test backend/ZhunanChurch.Api.Tests/ZhunanChurch.Api.Tests.csproj --configuration Release --no-restore` 通過 81 項測試。第一次與建置並行時曾因 `VBCSCompiler` 鎖定 DLL 導致建置失敗，改用 `-p:UseSharedCompilation=false` 後 `dotnet build` 成功，0 警告、0 錯誤。
- [ ] 尚未直接驗證 Render 執行個體到 Supabase 的網路與資料庫連線，因本機沒有 Render Shell 或正式環境連線權限。建議在 Render 內以一次受控的、需要既有管理員 JWT 的 `GET /api/admin/testimonies?page=1&pageSize=1` 驗證 EF Core 查詢，回應 200 代表設定、連線、schema 與查詢均可用。未授權請求應為 401，不能用它判斷資料庫失敗。
- [ ] 驗證前先在 Render Dashboard 核對 `ConnectionStrings__Supabase` 已設定且值為測試過的 TLS 連線字串，避免在 Logs、Shell 或 HTTP 回應顯示內容。執行管理 API 後只記錄 HTTP 狀態與非敏感錯誤類型，完成後清除測試 Token。不要執行 Migration 或任何寫入 API。

#### 緊急追查：刪除文章後 Storage 物件仍存在

- [x] 部署狀態證據（診斷當時）：分支 `feature/admin-cms` 的 `HEAD` 與 `origin/feature/admin-cms` 同為 `a139d9b`（Signed URL 修正）；文章刪除後 Storage 清理程式當時只存在工作區未提交變更，因此當時不能假設 Render 已包含清理邏輯。後續已完成獨立 Commit 並 Push，詳見本節最新狀態。
- [x] 根因判定：已部署的 `HEAD` 版本 `TestimonyService.DeleteAsync` 只刪除 PostgreSQL 文章；`BulkDeleteAsync` 亦未呼叫 Storage。這與「文章已消失、`testimonies/25/...` 物件仍存在」完全一致。工作區版本才會在 DB Commit 後呼叫既有 `ISupabaseStorageService.DeleteAsync`。
- [x] 工作區 Storage DELETE 組成為 `DELETE /storage/v1/object/{設定的Bucket}/testimonies/{articleId}/{guid}.{extension}`，Bucket 由伺服器端設定控制，並以 `apikey` header 驗證；不接受請求端傳入 Bucket 或任意路徑。新增安全結構化記錄，只記錄 ImagePath、Bucket、是否有路徑、HTTP 狀態、成功／404 視為已清理及失敗類型，不記錄金鑰、Authorization、Token 或完整 Signed URL。
- [x] 新增假的 HTTP Handler 測試，驗證 DELETE method、`testimony-images` Bucket、完整 object path、`apikey` header、HTTP 204 成功、HTTP 404 視為已不存在，以及其他狀態會拋出清理錯誤；未對 Supabase 發送請求。
- [ ] Netlify Branch Deploy 的實際 API Host 不能由本機檔案推定；需在瀏覽器 DevTools 的 Network 查看請求主機。工作區 `.env.local` 僅代表本機 API 設定，不能證明 Render 已部署清理版本。Render 版本需在部署紀錄／Runtime Logs 核對提交 SHA。
- [x] 診斷當時尚未 Push、部署或操作物件；後續 Push 狀態已於下方更新。既有 orphan object 仍需另經人工核准的清理程序，不在本階段處理。
- [x] localhost 診斷：發現舊 API 程序曾鎖定 `bin/Debug/net10.0/ZhunanChurch.Api.exe`；已停止舊程序，以工作區最新原始碼重新建置並啟動 `http://127.0.0.1:5188`。目前程序為 `dotnet run --project ... --no-build`，載入 `backend/ZhunanChurch.Api/bin/Debug/net10.0/ZhunanChurch.Api.dll`，DLL 建置時間為 2026-12-01 22:14:37。
- [x] 新增單篇刪除診斷欄位：`ImagePathPresent`、`ManagedPathValidation`、`FileNameValidation`、`ExtensionValidation`、`SharedReference`、`WillCallStorageDelete`，並在呼叫 Storage 前及 `SupabaseStorageService.DeleteAsync` 入口記錄安全日誌。
- [x] 依人工提供的 ID 28 路徑 `testimonies/28/2f5019c3e533466383d7944123fd6b45.png` 靜態核對：路徑前綴、文章 ID、32 碼 GUID 與副檔名均符合，且未發現可推定的共用路徑；預期 `WillCallStorageDelete=true`。本次未呼叫刪除 API，因此尚未實際進入 Storage DeleteAsync。

#### 生命見證後台功能完成與本機驗收更新

- [x] 程式碼完成：生命見證新增、編輯、內容管理、單篇刪除及批次刪除流程完成；圖片上傳、預覽、Signed URL、替換、舊圖清理、文章刪除後清理、批次清理、路徑驗證、共用圖片保護及 Storage 404 處理均已實作。
- [x] 單元測試完成：目前 .NET 單元測試 101 項全部通過。Release Build、前端 `npm run build` 與 `git diff --check` 亦已通過。
- [x] 本機實際驗收完成：使用者已驗證單篇刪除的 PostgreSQL DELETE、Supabase Storage HTTP DELETE 成功（HTTP 200）及 cleanup completed；批次刪除、圖片替換與舊圖片清理亦已實際驗收成功。
- [x] GitHub Push 完成：Commit `8426dd20d90f28d94d83fa4d763f6c606ec254b0`，訊息為 `feat: add Supabase Storage cleanup on testimony deletion`，已 Push 至 `origin/feature/admin-cms`。目前本地與遠端分支同步。
- [ ] 尚未標示為正式上線：Render API 部署與正式環境驗收、Netlify 前端部署與正式環境驗收，以及 Production 圖片上傳、替換、單篇刪除與批次刪除測試仍待執行。
- [ ] Storage 清理失敗的持久化 Outbox／Cleanup Queue 尚未實作；目前僅有可追蹤診斷日誌。管理員監控與重試介面亦尚未實作。

#### 舊生命見證靜態資料清理（本機工作區，待審查）

- [x] 已確認公開首頁、見證列表與詳細頁均透過 Supabase PostgreSQL API 取得文章；受管理圖片由 Supabase Storage Signed URL 提供。本機靜態文章資料不再是正式資料來源。
- [x] 已將公開列表仍需使用的分類設定抽離至 `src/data/testimonyCategories.js`，`TestimoniesView.vue` 的分類名稱、順序與篩選值維持不變。
- [x] 已移除不再使用的 `src/data/testimonies.js` 及 `public/images/testimonies/` 下 9 張舊本機圖片。未操作 Supabase Storage 中任何物件或資料。
- [ ] 本分支尚未 Commit、Push 或部署；需完成前端 Build、單元測試、舊路徑搜尋及人工頁面驗收後，再由人工審查是否提交。
