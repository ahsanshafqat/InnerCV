# InnerCV — LinkedIn Online CV Builder & Private Score Coach

Build a clean, responsive online CV from a LinkedIn profile link using selectable templates, while receiving a **strictly private CV rating** highlighting strong points, weak points, and concrete improvement steps (never visible on your public CV link or PDF export).

## Stack & Architecture
- **Frontend:** React 19, TypeScript, Vite 6, Tailwind CSS v4 (`@tailwindcss/vite`), Lucide React, CSS-variable multi-theme engine (9 admin-configurable themes).
- **Backend:** ASP.NET Core Web API (.NET 10), Clean Architecture (`Domain` / `Application` / `Infrastructure` / `WebApi`), Entity Framework Core 10 (SQLite out of the box; swappable to PostgreSQL/SQL Server).
- **Patterns Used (No Redundant Generic Repository):**
  - Direct `IApplicationDbContext` over EF Core 10 `DbContext`
  - **Strategy Pattern:** `ICvEvaluationRule` (6 modular scoring rules) & `ILinkedInProfileProvider`
  - **Options Pattern:** `IOptions<JwtOptions>`, `IOptions<LinkedInProviderOptions>`
  - **Global `IExceptionHandler`** with RFC 9457 `ProblemDetails` + FluentValidation
  - **Privacy by Design:** Public `/api/v1/public/cvs/{slug}` returns `PublicCvResponse` (zero rating fields); owner `/api/v1/cvs/{id}` returns `PrivateEvaluationResponse`.

## Running Locally

### 1. Backend API (.NET 10)
```powershell
cd G:\Code\InnerCV
dotnet run --project src\InnerCV.WebApi\InnerCV.WebApi.csproj
```
- API runs at `http://localhost:5180`
- Swagger UI at `http://localhost:5180/swagger`

### 2. Frontend Client (React + Tailwind v4)
```powershell
cd G:\Code\InnerCV\client
npm install
npm run dev
```
- Frontend runs at `http://localhost:5173` (proxies `/api` → `http://localhost:5180`)

### 3. Unit Tests
```powershell
cd G:\Code\InnerCV
dotnet test
```

## Demo Accounts (Seeded Automatically)
- **Admin (Theme & Template Controls):** `admin@innercv.com` / `Admin@12345`
- **Demo User:** `alex@innercv.com` / `User@12345`
- **Sample Public CV:** `http://localhost:5173/cv/alex-morgan-demo`
