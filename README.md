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

## Deploy ขึ้น Azure (azd)

ต้องมี [Azure Developer CLI (`azd`)](https://aka.ms/azd) + login (`azd auth login`)

```bash
azd up
```

azd จะถาม environment name / region แล้ว:
1. provision: App Service (Linux B1) + APIM (Consumption)
2. deploy: backend ขึ้น App Service (service `api` ใน `azure.yaml`)

หลังเสร็จ azd จะ print outputs:

| Output             | ความหมาย                                  |
| ------------------ | ----------------------------------------- |
| `APIM_GATEWAY_URL` | gateway ของ APIM                          |
| `TODO_API_BASE_URL`| `{gateway}/todos` — ใช้ยิงใน `api.http`    |
| `BACKEND_HOSTNAME` | hostname ของ App Service (ยิงตรง bypass APIM ได้) |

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

1. **ไม่ใส่ key** → `401 Unauthorized` (require subscription key)
2. **ใส่ key ถูก** → `200`
3. **ยิงรัว GET เกิน 5 ครั้ง / 10 วินาที** → ครั้งที่เกินได้ `429 Too Many Requests`
   (`rate-limit-by-key`, counter-key = `context.Subscription.Id`)

---

## หมายเหตุ

- ไม่มี bicep CLI ใน repo — bicep จะถูก compile ตอน `azd up` (หรือ `az bicep build`)
- output `subscriptionKey` จะมี linter warning ว่าเป็น secret — ตั้งใจไว้เพื่อความสะดวกของ playground
- store เป็น in-memory (`ConcurrentDictionary`) → restart backend ข้อมูลหาย เป็นเรื่องปกติ
