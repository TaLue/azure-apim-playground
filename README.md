# APIM Playground — Todo API

Playground เล็ก ๆ ไว้ลองเล่น **Azure API Management (APIM)** โดยยืม *โครงสร้าง / naming / layering*
จากโปรเจค `parameter-setup-service` (Clean Architecture 4 layer) มาใช้ แต่เนื้อในเป็น **Todo CRUD**
ง่าย ๆ

> หัวใจของ playground: **auth / policy ทั้งหมดอยู่ที่ APIM** — backend ไม่เช็ก header / auth อะไรเลย
> รับ request แล้วทำงานทันที (เชื่อว่า APIM กรองมาแล้ว)

---

## โครงสร้างโปรเจค

```
ApimPlayground.sln
src/
  Domain/          # Entities (Todo), Interfaces (ITodoRepository)         [ไม่ depend ใคร]
  Application/     # Result/Error, DTOs, ITodoService + TodoService, DI    [depend Domain]
  Infrastructure/  # InMemoryTodoRepository (ConcurrentDictionary), DI     [depend Application]
  Presentation/    # TodosController, Program.cs, Swagger, DI              [depend Infrastructure]
infra/
  main.bicep                  # orchestrate
  main.parameters.json
  modules/appservice.bicep    # App Service Plan (Linux B1) + Web App
  modules/apim.bicep          # APIM Consumption + API + product + subscription + policy
  apim/policies/inbound.xml   # subscription key + rate-limit-by-key + CORS
azure.yaml                    # azd: service "api" -> App Service
api.http                      # ตัวอย่างยิง API (local + ผ่าน APIM + ทดสอบ 429)
```

Dependency flow: `Presentation → Infrastructure → Application → Domain`

---

## API surface

| Method | Path           | Body                  |
| ------ | -------------- | --------------------- |
| GET    | `/todos`       | -                     |
| GET    | `/todos/{id}`  | -                     |
| POST   | `/todos`       | `{ title, isDone }`   |
| PUT    | `/todos/{id}`  | `{ title, isDone }`   |
| DELETE | `/todos/{id}`  | -                     |
| POST   | `/auth/token`  | - (ออก JWT token)     |

`Todo = { Guid id, string title, bool isDone, DateTime createdAt }`

---

## รันแบบ local

```bash
dotnet run --project src/Presentation
```

- เปิด Swagger: http://localhost:5080/swagger
- ยิง `/todos` ได้เลย — **ไม่ต้องมี subscription key** เพราะ local คือยิง backend ตรง ๆ ไม่ผ่าน APIM
- ดูตัวอย่างใน `api.http` (ส่วนที่ 1)

> ⚠️ subscription key + rate-limit **เห็นผลเฉพาะตอน deploy ผ่าน APIM** เท่านั้น
> ตอน local ไม่มี policy ใด ๆ — เป็นไปตาม design

---

## ออก JWT token (`POST /auth/token`)

endpoint นี้ **เซ็น** JWT (HS256) ไว้ใช้ทดสอบ `validate-jwt` ที่ APIM
backend ไม่ได้ validate token เอง และ endpoint นี้เป็น public (ไม่มี auth ในตัว)

**สำคัญเรื่อง encoding:** secret ที่เก็บใน Key Vault เป็น **base64 string**
ตอนเซ็น token เราจะ `Convert.FromBase64String(secret)` ก่อนเอา byte[] เป็น signing key
เพื่อให้ตรงกับที่ APIM `validate-jwt` ตีความ key เป็น base64

### set `Jwt:Secret` ตอนรัน local

ต้อง set ก่อน ไม่งั้น `POST /auth/token` จะได้ `500` (`Jwt.Secret`)
ค่าต้องเป็น base64 string ที่ valid

สร้าง secret ตัวอย่าง (32 byte base64):

```bash
openssl rand -base64 32
# หรือ PowerShell:
# [Convert]::ToBase64String((1..32 | % { Get-Random -Max 256 }))
```

วิธี set — เลือกอย่างใดอย่างหนึ่ง:

```powershell
# A) env var (config ใช้ __ แทน : สำหรับ nested key)
$env:Jwt__Secret = "<base64-secret>"
dotnet run --project src/Presentation

# B) user-secrets (ต้อง init UserSecretsId ใน Presentation.csproj ก่อน)
dotnet user-secrets --project src/Presentation init
dotnet user-secrets --project src/Presentation set "Jwt:Secret" "<base64-secret>"
dotnet run --project src/Presentation
```

ตอน deploy จริง: ค่าจริงมาจาก **Key Vault → App Service** (ผ่าน app setting `Jwt__Secret`)
appsettings.json จึงเว้น `"Jwt": { "Secret": "" }` ไว้

### ทดสอบ

```bash
curl -X POST http://localhost:5080/auth/token
# -> { "token": "eyJ...", "expiresIn": 3600 }   (payload: sub, name, jti, exp ~1 ชม.)
```

ดูตัวอย่างเพิ่มใน `api.http` (ส่วนที่ 1.5)

---

## Deploy ขึ้น Azure (azd)

ต้องมี [Azure Developer CLI (`azd`)](https://aka.ms/azd) + login (`azd auth login`)

**ต้อง set secret 2 ตัวก่อน** (เก็บลง Key Vault):

```bash
azd env set JWT_SIGNING_SECRET "<base64-ของ-signing-key>"   # -> KV secret jwt-secret
azd env set GATEWAY_KEY "<shared-secret-อะไรก็ได้>"          # -> KV secret gateway-key
azd up
```

> ⚠️ `JWT_SIGNING_SECRET` ต้องเป็น **base64 string เดียวกัน** ที่ใช้ทั้งสองฝั่ง:
> - APIM `validate-jwt` `<key>` ตีความเป็น base64 → decode เป็น bytes
> - .NET `TokenService` ทำ `Convert.FromBase64String` → bytes
> ใช้ค่าเดิมที่เทสต์ผ่านใน portal เพื่อให้ token เก่ายังใช้ได้
>
> `GATEWAY_KEY` เป็น shared secret ธรรมดา (**ไม่ต้อง base64**) — APIM แนบมาบน header
> `X-Gateway-Key` ทุก request, backend เทียบแบบ constant-time ถ้าไม่ตรง/ไม่มี → `403`

azd จะถาม environment name / region แล้ว:
1. provision: App Service (Linux B1) + APIM (Consumption) + **Key Vault** (+ managed identity ทั้ง 2 ตัว + RBAC)
2. deploy: backend ขึ้น App Service (service `api` ใน `azure.yaml`)

หลังเสร็จ azd จะ print outputs:

| Output             | ความหมาย                                  |
| ------------------ | ----------------------------------------- |
| `APIM_GATEWAY_URL` | gateway ของ APIM                          |
| `TODO_API_BASE_URL`| `{gateway}/todos` — ใช้ยิงใน `api.http`    |
| `BACKEND_HOSTNAME` | hostname ของ App Service (ยิงตรง bypass APIM ได้) |
| `KEY_VAULT_NAME`   | ชื่อ Key Vault ที่เก็บ `jwt-secret`          |

### path ต่อกันยังไง (ไม่ให้ซ้อน)

- APIM API `path = ''` (root) + controller `[Route("todos")]`
- ⇒ ยิงผ่าน APIM = `https://{apim}.azure-api.net/todos`
- APIM forward ไป backend `https://{app}.azurewebsites.net/todos`
- **ไม่มี `/todos/todos`** เพราะ APIM path เว้นว่างไว้โดยตั้งใจ

---

## ดึง subscription key

`infra/modules/apim.bicep` ออก output `subscriptionKey` ให้แล้ว ดูได้จาก:

```bash
azd env get-values | grep -i subscription   # ถ้า map ไว้
```

หรือดึงตรงจาก Azure (วิธีที่แนะนำ — ไม่พึ่ง output ที่เป็น secret):

```bash
az apim subscription show \
  --resource-group <rg-name> \
  --service-name <apim-name> \
  --sid playground-sub \
  --query primaryKey -o tsv
```

(หรือเปิด Azure Portal → APIM → Subscriptions → *Playground Subscription* → Show/copy key)

เอา key ไปใส่ `@apimKey` ใน `api.http`

---

## ทดสอบ policy ที่ APIM (ใช้ `api.http` ส่วนที่ 2)

policy ปัจจุบัน (`infra/apim/policies/inbound.xml`): subscription key + `validate-jwt` (ข้าม path `/auth`) + `rate-limit`

1. **ขอ token**: `POST /auth/token` พร้อม subscription key (path `/auth` ข้าม validate-jwt) → ได้ `{ token }`
2. **`GET /todos` มี key แต่ไม่มี Bearer** → `401` (validate-jwt)
3. **`GET /todos` มี key + `Authorization: Bearer <token>`** → `200`
4. **ยิงรัวเกิน 5 ครั้ง / 10 วินาที** → ครั้งที่เกินได้ `429 Too Many Requests`
   (`rate-limit` รวมทั้ง instance — Consumption tier ไม่รองรับ `rate-limit-by-key`)

### ป้องกันการยิง backend ตรง (gateway key)

APIM แนบ header `X-Gateway-Key` (จาก KV secret `gateway-key`) ทุก request, backend มี
middleware เทียบแบบ constant-time:

- ยิงผ่าน APIM → APIM แนบ header ให้ → `200`
- ยิง **App Service URL ตรง** (`https://{app}.azurewebsites.net/todos`) โดยไม่มี header → `403`
- ยกเว้น `/swagger`; ถ้า `Gateway:Key` ว่าง (local dev) middleware จะ inert ไม่ block

---

## หมายเหตุ

- ไม่มี bicep CLI ใน repo — bicep จะถูก compile ตอน `azd up` (หรือ `az bicep build`)
- output `subscriptionKey` จะมี linter warning ว่าเป็น secret — ตั้งใจไว้เพื่อความสะดวกของ playground
- store เป็น in-memory (`ConcurrentDictionary`) → restart backend ข้อมูลหาย เป็นเรื่องปกติ
