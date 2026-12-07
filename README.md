# SourceGrader Project Portfolio

`https://sourcegrader-f2gwdxgbfrbubkf7.westus3-01.azurewebsites.net/login `

SourceGrader is a web application for managing courses and assignments, collecting student source-code submissions, and reviewing and grading that code with rubric-based scores and contextual feedback.

> **Portfolio project** — built as a CST-451 capstone project at GCU. This implementation turns the original requirements into a working, layered application while making several explicit design choices, including PostgreSQL persistence, role-based JWT authorization, and private Azure Blob Storage for submitted files.

## At a glance

| | |
|---|---|
| **Users** | Students and instructors |
| **Client** | React, TypeScript |
| **API** | ASP.NET Core API on .NET 10 |
| **Data** | Entity Framework (EF) Core 10, PostgreSQL |
| **File storage** | Azure Blob Storage |
| **Authentication** | JWTs and BCrypt password hashing |
| **Automated checks** | Frontend tests/build, backend unit, repository, integration, and component test suites |

## The problem and the product

Traditional assignment workflows scatter source code, grading rubrics, and feedback across separate tools. SourceGrader brings the course workflow into one place:

1. Instructors create courses and assignments, share a join code, and define an optional rubric.
2. Students join courses and submit source files or ZIP archives before the assignment deadline.
3. Instructors review the course roster, inspect source files in a browser, leave file/line/character-level comments, and score based on rubric criteria.
4. Students can revisit their graded submission, score, and feedback.
5. Students and instructors can message each other when they share a course.

The application currently supports text/source files rather than large/arbitrary file attachments. Uploads are limited to 200 files and 10 MB combined. ZIP contents are expanded server-side and validated for allowed file types, duplicate or unsafe paths, and binary data.

## Product walkthrough

```mermaid
flowchart LR
    Instructor["Instructor"]
    Student["Student"]
    Home["Courses and assignments"]
    Join["Join with course code"]
    Rubric["Rubric criteria"]
    Upload["Submit source files or ZIP"]
    Roster["Submission roster"]
    Review["Browser code review"]
    Feedback["File, line, or character feedback"]
    Grade["Rubric score"]
    Results["Graded submission and feedback"]
    Chat["Course-scoped messaging"]

    Instructor --> Home
    Home --> Rubric
    Home --> Roster
    Student --> Join --> Home
    Home --> Upload --> Roster
    Roster --> Review --> Feedback --> Grade
    Grade --> Results
    Student --> Results
    Instructor <--> Chat
    Student <--> Chat
```

## Architecture

The API is organized into Core domain entities and repository contracts, a Data project for EF Core/PostgreSQL persistence, and an API project for endpoint requests, authentication, and application services. The frontend calls the API using JSON or multipart form data (file uploads). Uploaded source files go to a private blob container while relational metadata, grades, messages, and feedback live in PostgreSQL.

```mermaid
flowchart LR
    subgraph Client["Browser"]
        UI["React + TypeScript UI"]
        Session["Tab-scoped auth session"]
    end

    subgraph Server["ASP.NET Core API"]
        Controllers["Controllers and DTOs"]
        Auth["JWT authentication<br/>role policies"]
        Services["Application services<br/>validation and access rules"]
        Repositories["Repositories / Unit of Work"]
        StoragePort["IFileStorage"]
    end

    subgraph Persistence["Persistence and storage"]
        EF["EF Core 10"]
        PostgreSQL[("PostgreSQL")]
        Azure["Private Azure Blob container"]
    end

    UI -->|"HTTPS: JSON / multipart + Bearer JWT"| Controllers
    Session --> UI
    Controllers --> Auth
    Controllers --> Services
    Services --> Repositories --> EF --> PostgreSQL
    Services --> StoragePort --> Azure
```

### Domain model

```mermaid
erDiagram
    USER ||--o{ COURSE : teaches
    USER ||--o{ STUDENT_COURSE : enrolls
    COURSE ||--o{ STUDENT_COURSE : includes
    COURSE ||--o{ ASSIGNMENT : defines
    ASSIGNMENT o|--o| RUBRIC : uses
    RUBRIC ||--o{ RUBRIC_CRITERIA : contains
    USER ||--o{ SUBMISSION : submits
    ASSIGNMENT ||--o{ SUBMISSION : receives
    SUBMISSION ||--|{ SUBMISSION_FILE : contains
    SUBMISSION ||--o| GRADED_ASSIGNMENT : receives
    SUBMISSION ||--o{ SUBMISSION_FEEDBACK : has
    FEEDBACK ||--o| SUBMISSION_FEEDBACK : linked_as
    USER ||--o{ MESSAGE : sends
    USER ||--o{ MESSAGE : receives
```

## Design and engineering highlights

- **Clear boundaries:** `SourceGrader.Core` contains domain entities/contracts, `SourceGrader.Data` owns EF Core configuration and migrations, and `SourceGrader.Api` owns controllers, services, DTO mappings, and HTTP concerns.
- **Authorization at the boundary and domain operation:** JWT role policies protect student/instructor routes, while service-level  checks enforce access to individual courses and submissions.
- **Transactional grading:** each rubric criterion must be scored exactly once and within its point range. Grade replacement is performed inside a database transaction.
- **Safer source uploads:** upload expansion is bounded by the same file-count and aggregate-size limits as normal uploads. Paths are normalized, traversal paths are rejected, ignored generated folders are dropped, and content checked for null bytes.
- **Storage abstraction:** submission storage uses `IFileStorage`. Tests use in-memory storage so as to not depend on Azure.
- **Explicit data behavior:** EF Core relationships and delete rules are configured on dependent entities. PostgreSQL is the supported database.

## Technology and repository layout

```text
backend/
  SourceGrader.slnx
  src/
    SourceGrader.Core/       Domain entities and repository contracts
    SourceGrader.Data/       DbContext, EF configuration, repositories, migrations
    SourceGrader.Api/        ASP.NET Core API, services, controllers, auth
  Tests/SourceGrader.Tests/  Unit, integration, and component tests
frontend/
  src/
    api/                     API client
    auth/                    Session and protected-route handling
    components/              Shared UI components
    pages/                   Course, assignment, messaging, submission, and grading screens
    lib/                     File-tree, feedback, upload logic
.github/workflows/
  build_and_deploy.yml       Build, frontend test, package, and Azure deployment workflow
```

## Functional Requirements and Coverage

The table below summarizes the supplied functional requirements and compares them with the current repository

| ID | Requirement summary | Current coverage |
|---|---|---|
| FR-1 | Student registration, login, and profile updates | **Implemented.** Registration/login, profile editing, and password change are available. |
| FR-2 | Professor registration, login, and profile updates | **Implemented.** Instructor accounts use the same role-aware account flow; profiles include instructor-specific department information. |
| FR-3 | Instructor course list and add/delete actions | **Implemented.** Instructors can list, create, and delete courses.
| FR-4 | Students see current courses and upcoming assignments | **Implemented.** Students see enrolled courses and assignment due dates/status within each course. |
| FR-5 | Instructor sees submitted and missing students per assignment | **Implemented.** The roster includes all enrolled students and submission status. |
| FR-6 | Instructor comments on files or lines of source code | **Implemented.** Feedback supports file-level, line/range, and character-range targets. |
| FR-7 | Student uploads ZIP and server expands it | **Implemented.** ZIPs are expanded on upload and pass through file/path/size validation. |
| FR-8 | Instructor views student source code | **Implemented.** In-browser file browsing and text viewing are implemented. |

## Non-functional requirements and coverage

| ID | Requirement summary | Current coverage |
|---|---|---|
| NFR-1 | Encrypt traffic and use role-aware JWTs | **Implemented at the application layer.** HTTPS redirection and JWT issuer, audience, signature, lifetime, and role validation are configured. |
| NFR-2 | Students see feedback and final rubric score after grading | **Implemented.** Student submission details expose the grade and feedback after grading.|
| NFR-3 | Clean, minimal UI | **Implemented.** The app uses a course-focused navigation and role-aware links and display. |
| NFR-4 | Messaging between students and instructors | **Implemented.** Student-to-instructor messaging is implemented for users sharing a course in some way. |
| NFR-5 | Instructor aware when students message | **Implemented/Partial.** Messages have read state and conversations are refreshed while the Messages page is visible. An unread message icon/alert is not implemented for visual clarity. |
| NFR-6 | Page/task response time under one second | **Implemented/Verified.** Manual tests indicate response and page load times under 1 second. |
| NFR-8 | Availability above 99.9%, monitored with UptimeRobot | **Implemnented/Verified** A dedicated UptimeRobot monitor exists and confirms 100% availibility as of its last ping (see below)  |

![UptimeRobot monitor](./uptime-robot-monitor.png)

## User setup/run guide

### Prerequisites

- .NET 10 SDK
- Node.js and npm
- A running PostgreSQL instance
- Azure Storage account connection string for submission upload/read operations
- EF Core CLI (`dotnet-ef`) compatible with EF Core 10 when applying migrations

### 1. Configure the backend

Create a `.env` file.

```powershell
Copy-Item backend\.env.example backend\.env
```

Edit `backend\.env` and set values for the database, JWT signing key, and Azure Storage connection string.

`Jwt:Issuer`, `Jwt:Audience`, and `Jwt:ExpiryMinutes` have defaults in `backend/src/SourceGrader.Api/appsettings.json`. The JWT key must be at least 32 characters. Azure storage is first used when a file is uploaded or read, so its connection string is required for those operations.

### 2. Create/update the database and start the API

```powershell
Set-Location backend
dotnet restore
dotnet ef database update -p src/SourceGrader.Data -s src/SourceGrader.Data
dotnet run --project src/SourceGrader.Api --launch-profile https
```

The HTTPS launch profile listens at `https://localhost:7051` by default.

### 3. Start the frontend

Open a second terminal from the repository root:

```powershell
Set-Location frontend
npm.cmd ci
npm.cmd run dev
```

Open the local URL that Vite printed in the terminal. Register an account through the app and choose the appropriate student or instructor role and complete the profile.

### 4. Run checks

```powershell
Set-Location frontend
npm.cmd test
npm.cmd run lint
npm.cmd run build
```

```powershell
dotnet test Tests/SourceGrader.Tests
```

## System administrator and deployment guide

### Current deployment path

The GitHub Actions workflow in `.github/workflows/build_and_deploy.yml` runs on pushes to `main` or manual triggers on GH. It installs frontend deps, runs frontend tests, builds the frontend, builds and publishes the API, packages the frontend into the API's `wwwroot`, then deploys to an Azure Web App resource.

### Production configuration checklist

1. **Setup resources.** Provide a Postgres database and Azure Storage account for BLOB storage. Restrict network access and identities to the application.
2. **Configure the Web App resource.** Set `ConnectionStrings__Default`, `Jwt__Key`, and `Azure_Storage_Account_Connection_String`  settings. Configure the appropriate `Jwt__Issuer`, `Jwt__Audience`, and `Jwt__ExpiryMinutes` values if the defaults are not appropriate.
3. **Protect secrets.** Generate a unique signing key of at least 32 characters. Store it and database/storage credentials in Azure App Service settings or similar.
4. **Enforce HTTPS.** Configure the hosting endpoint and custom domain TLS certificate.
5. **Apply schema changes.** Back up the database as needed, review the migrations, then apply it using the configured production connection string from the `backend` directory:

   ```powershell
   dotnet ef database update -p src/SourceGrader.Data -s src/SourceGrader.Data
   ```

6. **Verify blob access.** Check that the configured identity can create the container and read, write, and delete blobs. Test an  upload and file read after deployment.
7. **Deploy and initial test.** Run the Actions deployment with the required Azure configuration and repository settings. Verify login, course access, a small submission, grading, and student review in the deployment.

## Next steps

- Add admin role and admin-course control/editing.
- Add repository linking and cloning ability for instructors
- Add an unread message indicator in the Messages nav link.
- Allow messaging between everyone, not just instructors<->students
- Add backend migration workflow/GH Action.

## License

This project is distributed under the [MIT License](LICENSE).
