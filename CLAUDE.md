# CLAUDE.md — APIM Playground

คู่มือสำหรับ AI agent / dev ที่เข้ามาทำงานต่อในโปรเจคนี้

## โปรเจคนี้คืออะไร

Playground ไว้ลองเล่น **Azure APIM** เนื้อในเป็น Todo CRUD ง่าย ๆ ยืม shape ของ Clean Architecture
4 layer มาจาก `parameter-setup-service` แต่ **ตัด business logic / EF / Mapster / FluentValidation ทิ้งหมด**
(dependency-free, store เป็น in-memory)

**กฎเหล็ก:** auth / rate-limit / CORS อยู่ที่ **APIM เท่านั้น** — backend ห้ามมี `[Authorize]`,
ห้ามเช็ก header, ห้ามมี auth middleware ใด ๆ

## Layout (4 layer)

```
src/Domain/          Entities/Todo.cs, Interfaces/ITodoRepository.cs        [ไม่ depend ใคร]
src/Application/      Common/{Result,Error,ErrorType}.cs, DTOs/, Interfaces/ITodoService.cs,
                     Services/TodoService.cs, DependencyInjection.cs        [depend Domain]
src/Infrastructure/  Repositories/InMemoryTodoRepository.cs, DependencyInjection.cs  [depend Application]
src/Presentation/    Controllers/TodosController.cs, Utils/ErrorResultUtils.cs,
                     Extensions/DependencyInjection.cs, Program.cs          [depend Infrastructure]
```

Dependency flow: `Presentation → Infrastructure → Application → Domain`

## Naming convention

- file-scoped namespace = ชื่อ assembly ตรง ๆ: `Domain.Entities`, `Application.Services`,
  `Infrastructure.Repositories`, `Presentation.Controllers` (ไม่มี company/product prefix)
- `I[Entity]Service` / `[Entity]Service`, `I[Entity]Repository` / `[Entity]Repository`,
  `[Entity]Controller`
- private field = `_camelCase`, async method ลงท้าย `Async`
- **Allman braces** (`{` ขึ้นบรรทัดใหม่) — ต่างจาก reference ที่เป็น K&R โดยตั้งใจ
- DI แบบ per-layer extension method: `AddPresentation().AddApplication().AddInfrastructure()`
  (chain ใน `Program.cs`)

## Result pattern

`Application/Common/Result.cs` — `Result` / `Result<T>` + `Error` (Code, Description, Type) +
`ErrorType { Failure, Validation, NotFound }`

- Service คืน `Task<Result<T>>` / `Task<Result>` ไม่โยน exception สำหรับ flow ปกติ
- Controller เช็ก `result.IsFailure` แล้ว `return result.ToActionErrorResult(this)`
  (`Presentation/Utils/ErrorResultUtils.cs` map ErrorType → 404 / 400 / 500)

## Coding style (บังคับด้วย `.editorconfig`)

- เว้น 1 space รอบ operator
- **ห้าม vertical / column alignment** ของ `=` หรือ value ทุกที่ (assignment, object initializer,
  dictionary, enum, const) — `.editorconfig` ไม่เปิด option align ใด ๆ เลย
- ก่อน commit ให้รัน `dotnet format` ได้ — จะไม่ไปจัด alignment ให้

```
var abcde = 20;        // ✅ ถูก
var a = 1000 - 200;

var abcde = 20;        // ❌ ผิด (อย่า align)
var a     = 1000 - 200;
```

## รัน local

```bash
dotnet run --project src/Presentation
# Swagger: http://localhost:5080/swagger
```

local = ยิง backend ตรง ไม่ผ่าน APIM → ไม่ต้องมี subscription key, ไม่มี rate-limit (ตาม design)

## Deploy

```bash
azd up      # provision App Service (Linux B1) + APIM (Consumption) แล้ว deploy backend
```

- backend service = `api` ใน `azure.yaml` → App Service (tag `azd-service-name: api` ใน appservice.bicep)
- infra orchestrate ที่ `infra/main.bicep` → `modules/appservice.bicep` + `modules/apim.bicep`
- APIM policy อยู่ที่ `infra/apim/policies/inbound.xml` (โหลดเข้า bicep ด้วย `loadTextContent`)

## ทดสอบ rate-limit (หลัง deploy)

1. ดึง subscription key (ดู README หัวข้อ "ดึง subscription key" หรือ `az apim subscription show ... --sid playground-sub`)
2. ใส่ `@apimBase` + `@apimKey` ใน `api.http` ส่วนที่ 2
3. ยิง GET `/todos` รัว ๆ เกิน **5 ครั้ง / 10 วินาที** → ครั้งที่เกินได้ **429**
   - policy: `rate-limit-by-key calls="5" renewal-period="10" counter-key="@(context.Subscription.Id)"`
4. ยิงโดยไม่ใส่ key → **401**

## จุดที่ต้องระวัง

- APIM API `path = ''` (root) จงใจ + controller `[Route("todos")]` → URL = `{gateway}/todos`
  (ถ้าตั้ง APIM path เป็น `todos` ด้วยจะกลายเป็น `/todos/todos` — **ห้าม**)
- subscription scope ที่ **product** (`/products/playground`) ไม่ใช่ทั้ง service — เพื่อให้ key ใช้ได้จริง
  บน Consumption tier
- store เป็น in-memory singleton → restart ข้อมูลหาย (ปกติสำหรับ playground)
- **JWT (`POST /auth/token`, HS256):** secret อ่านจาก `Jwt:Secret` (`JwtOptions` ผ่าน `IOptions`,
  bind ด้วย `BindConfiguration` ใน `AddApplication`). secret เป็น **base64** → ต้อง
  `Convert.FromBase64String(secret)` ก่อนทำ signing key ให้ตรงกับ APIM `validate-jwt`.
  backend ไม่ validate token เอง / endpoint เป็น public. ค่าจริงมาจาก Key Vault → App Service
  (app setting `Jwt__Secret`); appsettings.json เว้น secret ว่างไว้
  - set local: `$env:Jwt__Secret = "<base64>"` ไม่งั้น `/auth/token` ได้ 500
- **Gateway key (กัน backend ถูกยิงตรงข้าม APIM):** `GatewayKeyMiddleware`
  ([Presentation/Middleware](src/Presentation/Middleware/GatewayKeyMiddleware.cs)) เทียบ header
  `X-Gateway-Key` กับ `Gateway:Key` (`GatewayOptions`) แบบ constant-time
  (`CryptographicOperations.FixedTimeEquals`) ไม่ตรง/ไม่มี → 403; ยกเว้น `/swagger`;
  **key ว่าง → inert** (local). วาง middleware หลัง Swagger ก่อน `MapControllers`
  - APIM แนบ header จาก named value `{{gateway-key}}` (KV-backed); ค่าจริงมาจาก Key Vault
    → App Service app setting `Gateway__Key`. `GATEWAY_KEY` **ไม่ต้องเป็น base64** (ต่างจาก jwt)
  - set local: `$env:Gateway__Key = "<secret>"`
