# TutHoras — Plataforma de Tutorías Universitarias

> Red #1 de tutorías universitarias verificadas en Centroamérica (UCR · TEC · UNA · LEAD).  
> Conecta estudiantes con docentes certificados para sesiones 1-a-1 online con pizarra digital y pago en colones (SINPE Móvil, único método — ADR-014).

---

## 🧱 Arquitectura del monorepo

Este repositorio es un **monorepo** con tres componentes bien separados, cada uno con su propio stack, ciclo de despliegue y reglas de responsabilidad:

```mermaid
flowchart LR
    U[👤 Estudiante / Tutor]
    subgraph Edge["Edge / CDN"]
        V[Vercel / Netlify]
    end
    subgraph Web["🖥️ Frontend — web/"]
        N[Next.js 16 + React 19]
        T[Tailwind CSS 4]
        UI[shadcn/ui · base-nova]
    end
    subgraph Api["⚙️ Backend — api/"]
        D[.NET Core C# API]
        R[Reglas de negocio]
        S[Firma digital · Slots]
    end
    subgraph Data["🗄️ Datos"]
        P[(PostgreSQL)]
    end
    subgraph Hosting["Hosting del backend"]
        VPS[VPS]:::alt
        AZ[Azure / AWS]:::alt
    end

    U --> V --> N
    N -- HTTPS / REST --> D
    D <--> P
    D --- Hosting
```

### 🖥️ Frontend — Next.js / React + Tailwind CSS
**Ubicación:** [`web/`](./web)

- **Responsabilidad única:** pintar la interfaz, capturar los clics del usuario y ofrecer una experiencia fluida.
- **No** ejecuta reglas de negocio, **no** accede directo a la base de datos, **no** valida pagos. Esos son trabajos del backend.
- Stack: Next.js 16 (App Router), React 19, Tailwind CSS 4, shadcn/ui sobre `base-nova`, Material Symbols.
- **Despliegue:** Vercel (proyecto con Root Directory = `web/`, framework Next.js).

### ⚙️ Backend — .NET Core C# API
**Ubicación:** [`api/`](./api)

- **Responsabilidad:** recibe las peticiones del frontend, aplica las **reglas de negocio** (valida que la firma digital del comprobante SINPE sea correcta, que el *slot* horario no esté ocupado, que el tutor tenga credenciales verificadas, que el estudiante no haya reservado fuera de horario) y persiste la información.
- Stack: .NET 10 (C#), Entity Framework Core, JWT para autenticación, FluentValidation.
- **Despliegue:** Vercel Container Runtime (proyecto con Root Directory = `api/`, Framework Preset = Container — ADR-009).

### 🗄️ Base de datos — PostgreSQL
- **Responsabilidad:** ser la **bóveda segura** de toda la información transaccional (usuarios, sesiones, pagos, reseñas, atestados).
- En producción: **Neon** (Postgres gestionado; la integración Neon ↔ Vercel inyecta `DATABASE_URL`/`PG*`). En local: el `docker-compose.yml` (puerto 5433).
- Las migraciones **no** se aplican al arrancar el servicio: el job `migrate` de `.github/workflows/api-ci.yml` las aplica de forma one-shot (ADR-009).

---

## 📂 Estructura del repositorio

```
.
├── api/              # ⚙️ Backend .NET 10 (Clean Architecture + EF Core/PostgreSQL)
├── app/              # 📱 App Flutter nativa (Android + iOS) para estudiantes y tutores
├── portal/           # 🌐 Portal público (Next.js, separado de web/)
├── web/              # 🖥️ Frontend Next.js principal de la app
├── design/           # 🎨 Assets de diseño (Stitch, Figma exports)
├── .gitignore        # Ignores comunes del monorepo
└── README.md         # Este archivo
```

| Carpeta | Stack | Estado actual |
|---------|-------|----------------|
| `api/` | .NET 10 + EF Core + PostgreSQL | **Activo** — auth, tutores, reservas, SINPE, liquidaciones, catálogos |
| `app/` | Flutter (Riverpod + go_router + dio) | **Activo** — estudiantes y tutores (ADR-023) |
| `portal/` | Next.js | Reservada (`.gitkeep`); pensada para un portal público separado |
| `web/` | Next.js 16 + Tailwind 4 + base-nova | **Activo** — landing, directorio, paneles de estudiante/tutor y admin |
| `design/` | HTML/PNG/PS1 | Assets exportados desde Stitch |

---

## 🚀 Cómo empezar (desarrollo local)

### 1. Frontend (`web/`)
```bash
cd web
cp .env.example .env.local   # ajusta NEXT_PUBLIC_API_URL y Firebase
npm install
npm run dev          # http://localhost:3000
npm run lint         # eslint
npx tsc --noEmit     # typecheck
npm run build        # build de producción (valida env antes)
```

### 2. Backend (`api/`)
```bash
cd api
cp .env.example .env.local   # ajusta Jwt__Key, Cors__Origins, Sinpe__ReceptorPhone
dotnet restore
dotnet build
dotnet test                  # 428 tests (xUnit)
dotnet run                   # http://localhost:5037 (launchSettings)
```

Migraciones (desde la raíz de `api/`):
```bash
dotnet ef migrations add <Nombre> --project AuraLearn.Infrastructure \
  --startup-project AuraLearn.Api --output-dir Migrations
dotnet ef database update --project AuraLearn.Infrastructure --startup-project AuraLearn.Api
```

### 3. App Flutter (`app/`)
```bash
cd app
flutter pub get
flutter run --dart-define=API_BASE_URL=http://localhost:5037
```

### 4. Variables de entorno

Plantillas versionadas: `web/.env.example` y `api/.env.example`.

| Entorno | Dónde se configuran |
|---------|---------------------|
| Local | `web/.env.local`, `api/.env.local` (ignorados por git) |
| CI/CD | GitHub → Settings → Secrets and variables → Actions |
| Producción | Proyectos de Vercel (web y api) + Integración Neon + Blob store |

Ver `docs/ops/SECRETS.md` (matriz completa) y `docs/ops/deploy-runbook.md` (paso a paso).
**Nunca** subas secretos al repo.

---

## 🔐 Convenciones del repo

- **Conventional Commits** en los mensajes (`feat:`, `fix:`, `chore:`, `docs:`, etc.).
- `portal/` está reservada con `.gitkeep` porque Git no versiona carpetas vacías.
- Cada subproyecto mantiene su propio `.gitignore` anidado (Node, .NET, Dart) y hereda los ignores comunes del `.gitignore` raíz.
- Sin secretos en el repo: `.env*` (excepto `.env.example`) y `appsettings.*.json` (excepto `appsettings.json`) están ignorados.

---

## 📜 Licencia

© TutHoras, S.A. · Todos los derechos reservados.
