# VetClinic API

REST API built with ASP.NET Core 10, Clean Architecture, MediatR,
FluentValidation, LanguageExt and PostgreSQL.

Chosen theme: a single veterinary clinic. The API manages pets, their owners,
veterinarians, appointments, medical records, pet categories (groups), category
links, medical attributes and pet images. Pet images are stored in Backblaze B2.
A notification is sent by email after a pet is created.

## Theme and role mapping

| PDF role | Domain entity | Table | Notes |
| --- | --- | --- | --- |
| Main entity | `Pet` | `pets` | Unique `Title`, description, timestamps, owned attributes |
| Group entity | `PetCategory` | `pet_categories` | Unique name, creation timestamp |
| Link entity | `PetCategoryLink` | `pet_category_links` | Composite primary key `(pet_id, pet_category_id)`, no surrogate key |
| Attachment | `Attachment` | `attachments` | Belongs to one pet, original name and storage path |
| Attributes value object | `PetAttributes` | `pets.attributes` (`jsonb`) | Nullable `Breed`, `WeightKg`, `Allergies` |
| Extra entity | `Owner` | `owners` | Pet owner; a pet belongs to one owner |
| Extra entity | `Veterinarian` | `veterinarians` | Clinic veterinarian; optional Clerk link |
| Extra entity | `Appointment` | `appointments` | Pet visit scheduled with a veterinarian |
| Extra entity | `MedicalRecord` | `medical_records` | Pet medical history; optional appointment; `Vaccination` is a record type |

A pet has many categories through `PetCategoryLink` and many attachments.
Deleting a pet cascades to its links and attachments. Deleting a category that
is still assigned to a pet is rejected.

## Technology stack

- .NET 10 / ASP.NET Core controllers
- MediatR commands, queries and validation pipeline
- FluentValidation
- LanguageExt `Option<T>` and `Either<L, R>`
- EF Core with Npgsql, code-first migrations, snake_case naming
- PostgreSQL
- Swagger UI in Development
- Backblaze B2 through the AWS S3-compatible API
- Gmail SMTP through MailKit
- xUnit, `WebApplicationFactory`, Testcontainers for PostgreSQL, FluentAssertions

## Project layout

```text
src/
  Domain/            entities, strongly-typed ids, PetAttributes value object
  Application/       commands, handlers, validators, queries, interfaces, errors
  Infrastructure/    EF Core, repositories, Backblaze storage, SMTP notifications
  Api/               controllers, DTOs, filters, error mapping, composition root
tests/
  Api.Tests.Integration/   HTTP integration tests
  Tests.Common/            WebApplicationFactory, base test, test doubles
  Tests.Data/              test data factories
```

Each layer exposes its own DI extension. `Program.cs` calls
`AddApplicationServices()` and `AddInfrastructureServices(configuration)`.

## Run locally

### Option A: Docker Compose (recommended)

Requirements: Docker with Compose.

```bash
cp .env.example .env
# Fill in Backblaze and SMTP values in .env.
docker compose up --build
```

- API: <http://localhost:5080>
- Swagger UI: <http://localhost:5080/swagger>
- PostgreSQL: `localhost:5433`

In Development the API auto-authenticates as a local `Admin`, so no Clerk token
is required for Swagger or Postman. Set
`AUTH_USE_DEVELOPMENT_AUTHENTICATION=false` in `.env` to exercise real Clerk
tokens.

The API applies EF Core migrations automatically on startup. The database is
stored in the Compose `postgres_data` volume (named `vet-clinic_postgres_data`
by default). Change host ports with `API_PORT` and `POSTGRES_PORT` in `.env`.

To stop the stack:

```bash
docker compose down
```

To remove the database volume as well:

```bash
docker compose down -v
```

### Option B: run the API with the .NET SDK

Requirements: .NET 10 SDK and a reachable PostgreSQL instance.

Development authentication is enabled by default, so Clerk is optional locally.
Configure external-service secrets with user-secrets (never commit them):

```bash
cd src/Api

dotnet user-secrets set "Backblaze:Endpoint" "https://s3.us-east-005.backblazeb2.com"
dotnet user-secrets set "Backblaze:Region" "us-east-005"
dotnet user-secrets set "Backblaze:BucketName" "vet-clinic"
dotnet user-secrets set "Backblaze:KeyId" "<key-id>"
dotnet user-secrets set "Backblaze:ApplicationKey" "<application-key>"
dotnet user-secrets set "Backblaze:ForcePathStyle" "true"

dotnet user-secrets set "Smtp:Host" "smtp.gmail.com"
dotnet user-secrets set "Smtp:Port" "587"
dotnet user-secrets set "Smtp:Username" "<gmail-address>"
dotnet user-secrets set "Smtp:Password" "<gmail-app-password>"
dotnet user-secrets set "Smtp:FromAddress" "<gmail-address>"
dotnet user-secrets set "Smtp:FromName" "Vet Clinic"
dotnet user-secrets set "Smtp:UseStartTls" "true"

# Optional: disable the Development Admin identity and use real Clerk tokens.
dotnet user-secrets set "Auth:UseDevelopmentAuthentication" "false"
dotnet user-secrets set "Clerk:Authority" "https://<instance>.clerk.accounts.dev"
dotnet user-secrets set "Clerk:Audience" ""
```

Then run:

```bash
cd ../..
ASPNETCORE_ENVIRONMENT=Development ASPNETCORE_URLS=http://localhost:5080 \
  dotnet run --project src/Api
```

If PostgreSQL is not already running, start only the database container:

```bash
docker compose up -d postgres
```

and point `ConnectionStrings:DefaultConnection` at `localhost:5433` (or use the
full Docker Compose stack above).

## Configuration

Settings are bound to strongly-typed classes:

| Section | Class | Purpose |
| --- | --- | --- |
| `Backblaze` | `BackblazeOptions` | S3-compatible Backblaze B2 storage |
| `Smtp` | `SmtpOptions` | Gmail SMTP notification delivery |
| `Attachments` | `AttachmentOptions` | Upload size and allowed image types |
| `Cors` | `CorsSettings` | Browser origins allowed to call the API |
| `Clerk` | `ClerkSettings` | Clerk OIDC authority and optional audience |
| `Auth` | `AuthSettings` | Development-only auto-authentication switch |

Default values live in `src/Api/appsettings.json`. Real credentials belong in
user-secrets or in `.env` for Docker Compose. `.env` is ignored by Git.

The connection string is read from `ConnectionStrings:DefaultConnection`.

### Gmail

Use a Gmail App Password for `Smtp:Password`, not the Google account password.
Gmail requires STARTTLS on port 587. If an owner has no email address, the
pet-created notification is skipped and a log entry is written.

### Backblaze B2

Create a private bucket with S3-compatible access, then set:

- `Backblaze:Endpoint` - for example `https://s3.us-east-005.backblazeb2.com`
- `Backblaze:Region` - for example `us-east-005`
- `Backblaze:BucketName`
- `Backblaze:KeyId`
- `Backblaze:ApplicationKey`
- `Backblaze:ForcePathStyle` - `true` for Backblaze

### Clerk

In Development, `Auth:UseDevelopmentAuthentication=true` registers a local
authentication handler that signs every request in as `Admin`. This keeps
Swagger and Postman usable without a Clerk instance.

To validate real Clerk session tokens, set
`Auth:UseDevelopmentAuthentication=false` and configure the values below. The
API then validates Clerk tokens as JWT Bearer tokens.

Set:

- `Clerk:Authority` - your Clerk issuer, for example
  `https://<instance>.clerk.accounts.dev`
- `Clerk:Audience` - optional; leave empty if Clerk tokens do not contain an
  audience.

Configure a Clerk JWT template that emits a `role` claim. Supported values:

- `Admin`
- `Manager`
- `Veterinarian`
- `Receptionist`

Authorization policies:

| Policy | Roles | Purpose |
| --- | --- | --- |
| `Admin` | `Admin` | Category management |
| `Manager` | `Admin`, `Manager` | High-level clinic management |
| `StaffRead` | `Admin`, `Manager`, `Veterinarian`, `Receptionist` | Read owners and veterinarians |
| `OwnerManagement` | `Admin`, `Manager`, `Receptionist` | Create/update/delete owners |
| `VeterinarianManagement` | `Admin`, `Manager` | Create/update/delete veterinarians |
| `AppointmentManagement` | `Admin`, `Manager`, `Receptionist` | Create/update/delete appointments |
| `AppointmentStatusManagement` | `Admin`, `Manager`, `Receptionist`, `Veterinarian` | Change appointment status |
| `Veterinarian` | `Veterinarian` | Veterinarian self-service |

Role behavior:

- `Admin` — full access;
- `Manager` — manages Owners, Veterinarians and Appointments;
- `Receptionist` — manages Owners and Appointments, only views Veterinarians;
- `Veterinarian` — views Owners/Veterinarians, manages own profile, views own appointments and can complete/no-show them.

There is no separate owner role. Any authenticated user without a staff role is
treated as a pet owner and can use the owner endpoints. Staff roles must be
assigned explicitly in Clerk public metadata.

For Docker Compose, set `CLERK_AUTHORITY` and `CLERK_AUDIENCE` in `.env`.

A Clerk **session** is a signed-in browser/device session for a user. It has a
status such as `active`, `expired`, `ended` or `revoked`. An expired session
means its lifetime or inactivity timeout has passed; sign in again to create a
new active session. A session token (JWT) has its own shorter lifetime and is
generated from an active session.

## API

All routes are relative to the API base URL. In Development the API
auto-authenticates as a local `Admin`, so no header is needed. When development
authentication is disabled, every controller requires a Clerk Bearer token:

```http
Authorization: Bearer <clerk-session-token>
```

GUID route values equal to `Guid.Empty` return `400` with a
`ValidationProblemDetails` body.

The requirements table lists `PUT /{items}`; this API uses `PUT /pets/{id}` so the
route identifies the resource being updated. That is the standard REST form and
makes the `404` case for an unknown item unambiguous.

| Method | Route | Description |
| --- | --- | --- |
| `POST` | `/pet-categories` | Create a category |
| `GET` | `/pet-categories` | List categories with optional search |
| `GET` | `/pet-categories/{id}` | Category details, including its pets |
| `PUT` | `/pet-categories/{id}` | Rename a category |
| `DELETE` | `/pet-categories/{id}` | Delete an unused category |
| `POST` | `/owners` | Create an owner (admin/manager/receptionist) |
| `GET` | `/owners` | List/search owners (clinic staff) |
| `GET` | `/owners/me` | Current user's owner profile |
| `POST` | `/owners/me` | Create or claim the current user's owner profile |
| `PUT` | `/owners/me` | Update the current user's owner profile |
| `POST` | `/owners/me/claim` | Claim an existing owner by verified email |
| `POST` | `/veterinarians` | Create a veterinarian (admin/manager) |
| `GET` | `/veterinarians` | List/search veterinarians (clinic staff) |
| `GET` | `/veterinarians/me` | Current veterinarian's profile |
| `POST` | `/veterinarians/me` | Create or claim the current veterinarian's profile |
| `PUT` | `/veterinarians/me` | Update the current veterinarian's profile |
| `POST` | `/veterinarians/me/claim` | Claim an existing veterinarian by verified email |
| `GET` | `/veterinarians/{id}` | Veterinarian details (clinic staff) |
| `PUT` | `/veterinarians/{id}` | Update a veterinarian (admin/manager) |
| `DELETE` | `/veterinarians/{id}` | Delete a veterinarian (admin/manager) |
| `GET` | `/owners/{id}` | Owner details, including pets (clinic staff) |
| `PUT` | `/owners/{id}` | Update an owner (admin/manager/receptionist) |
| `DELETE` | `/owners/{id}` | Delete an owner without pets (admin/manager/receptionist) |
| `POST` | `/appointments` | Create an appointment (admin/manager/receptionist) |
| `GET` | `/appointments` | Light appointment list with query filters, scoped by role |
| `GET` | `/appointments/{id}` | Full appointment details, scoped by role |
| `PUT` | `/appointments/{id}` | Update a scheduled appointment (admin/manager/receptionist) |
| `PATCH` | `/appointments/{id}/status` | Change appointment status |
| `DELETE` | `/appointments/{id}` | Delete an appointment (admin/manager/receptionist) |
| `POST` | `/pets/{petId}/medical-records` | Create a medical record (admin/manager/veterinarian) |
| `GET` | `/medical-records` | List/search medical records, scoped by role |
| `GET` | `/medical-records/{id}` | Medical record details, scoped by role |
| `PUT` | `/medical-records/{id}` | Update a medical record |
| `DELETE` | `/medical-records/{id}` | Delete a medical record |
| `POST` | `/pets` | Create a pet with a title, category ids and optional attributes |
| `GET` | `/pets` | List pets, including assigned categories |
| `POST` | `/pets/filter` | Filter pets by text, species, age and dates |
| `GET` | `/pets/{id}` | Pet details, including categories and attachments |
| `PUT` | `/pets/{id}` | Update a pet and re-sync category links |
| `DELETE` | `/pets/{id}` | Delete a pet; links and attachments cascade |
| `POST` | `/pets/{id}/images` | Upload a JPEG, PNG or WebP image |
| `GET` | `/pets/{id}/images` | List a pet's images |
| `GET` | `/images/{id}` | Download an image |
| `DELETE` | `/images/{id}` | Delete an image |

### Query filters

`GET /pet-categories`:

- `name` (case-insensitive partial match);
- `createdAtFrom`, `createdAtTo`.

`GET /owners` and `GET /veterinarians`:

- `fullName`, `phone`, `email`, `address` (case-insensitive partial matches);
- `createdAtFrom`, `createdAtTo`;
- `updatedAtFrom`, `updatedAtTo`.

`GET /appointments` filters are listed in [Appointments](#appointments).

`GET /medical-records`:

- `petId`, `appointmentId`, `veterinarianId`;
- `type`;
- `title` (case-insensitive partial match);
- `recordedAtFrom`, `recordedAtTo`;
- `nextDueAtFrom`, `nextDueAtTo`;
- `createdAtFrom`, `createdAtTo`;
- `updatedAtFrom`, `updatedAtTo`.

`POST /pets/filter` accepts `microchipId`, `name`, `species`, `ageYearsFrom`,
`ageYearsTo`, `createdAtFrom` and `createdAtTo`.

Date bounds are inclusive UTC values.

### Validation

- Category name: required, max 255 characters, unique.
- Pet title: required, 3–255 characters after trimming, unique.
- Pet description: required, 3–500 characters.
- Pet microchip id: required, 3–255 characters, unique.
- Pet category ids: required and non-empty.
- Medical record title: 3–255 characters.
- Medical record description: 3–2000 characters.
- Medical record next due date must be after the recorded date.
- Owner and veterinarian email values are unique when present.
- Any id in a route or request body must be non-empty; `Guid.Empty` is rejected
  with `400 Bad Request`.
- Uniqueness is checked in command handlers and returned as `409 Conflict`.

### Status codes

| Situation | Status |
| --- | --- |
| Successful read/update | `200 OK` |
| Successful create | `201 Created` |
| Successful delete | `204 No Content` |
| Validation failure | `400 Bad Request` (`ValidationProblemDetails`) |
| Authenticated but missing the required role | `403 Forbidden` |
| Missing pet, owner, veterinarian, category, appointment, medical record, image or profile | `404 Not Found` |
| Duplicate name/title/microchip/email, category in use, owner has pets, appointment overlap, invalid status transition, medical record appointment/pet mismatch or veterinarian has medical records | `409 Conflict` |
| Unexpected infrastructure failure | `500 Internal Server Error` |

Reads outside the caller's ownership scope return `404 Not Found` rather than
`403` so their existence is not leaked.

Uniqueness is checked in the command handlers. Pet title uniqueness is also
enforced by a database unique index. The pet update command runs inside a
database transaction.

### Owner access

`Owner` has an optional `ExternalUserId` that stores the Clerk `sub`. A
staff-created owner starts unlinked. An authenticated non-staff user can:

- create their own owner profile with `POST /owners/me`;
- claim an existing staff-created owner with `POST /owners/me/claim` when the
  Clerk email matches the owner email.

A pet owner can access only the owner linked to their `ExternalUserId` and that
owner's pets and images. Clinic staff can view all owners and pets; management
is controlled by the policies above.

### Veterinarian access

`Veterinarian` also has an optional `ExternalUserId`. `Admin` and `Manager` can
create and manage veterinarian records. Other clinic staff can view
veterinarians. A user with the `Veterinarian` Clerk role can use the
`/veterinarians/me` endpoints to create, claim or update their own profile.

### Appointments

Appointments belong to a pet and a veterinarian. Statuses are `Scheduled`,
`Completed`, `Cancelled` and `NoShow`.

`Admin`, `Manager` and `Receptionist` can create and manage appointments.
A veterinarian sees only their own appointments and can set `Completed` or
`NoShow`. A pet owner sees only appointments for their own pets.

`GET /appointments` does not join pet or veterinarian tables and returns all
appointment fields, including `Reason`, `Notes`, `CreatedAt` and `UpdatedAt`.
`GET /appointments/{id}` joins `pets` and `veterinarians` and returns their
scalar fields as nested `AppointmentPetDto` and `AppointmentVeterinarianDto`
objects. It does not join owners, categories or attachments.

`GET /appointments` supports query filters:

- `petId`
- `veterinarianId`
- `status`
- `scheduledAtFrom`, `scheduledAtTo`
- `durationMinutes`
- `reason` (case-insensitive partial match)
- `createdAtFrom`, `createdAtTo`
- `updatedAtFrom`, `updatedAtTo`

`Id` and `Notes` are not filterable.

### Medical records

A medical record belongs to a pet and a veterinarian. `AppointmentId` is
optional; when it is set, the appointment must belong to the same pet.
`Vaccination` is a `MedicalRecordType`, not a separate entity. `NextDueAt`
supports vaccination and follow-up reminders.

Clinic staff can read all records. `Admin`, `Manager` and `Veterinarian` can
create, update and delete medical records; a veterinarian can manage only their
own records and can attach records only to their own appointments. A pet owner
can read records for their own pets.

The pet entity does not store a separate `IsVaccinated` flag. Vaccination history
is represented by medical records, and `NextDueAt` can be used for reminders.

### Pet title

The pet title is required on both `POST /pets` and `PUT /pets/{id}`. It must be
unique and contain 3-255 characters after leading and trailing whitespace is
trimmed. A missing, empty or too-short title returns `400 Bad Request` with a
`ValidationProblemDetails` body.

### Images

Uploads are multipart/form-data with the field name `file`. Allowed content:

- JPEG (`image/jpeg`, `.jpg`, `.jpeg`)
- PNG (`image/png`, `.png`)
- WebP (`image/webp`, `.webp`)
- Maximum size: 10 MiB

The storage path is `{petId}/{attachmentId}{extension}`. The attachment row is
created first; if the storage upload fails, the row is removed on a best-effort
basis. Backblaze B2 is used in normal runs; integration tests replace it with an
in-memory store.

### Notifications

After a pet is created, the handler enqueues a pet-created notification. A
background service consumes the queue and sends the email through Gmail SMTP.
Delivery is best-effort: a failed email does not roll back the pet. In
integration tests the real SMTP service is replaced with an in-memory test
double.

## Tests

Requirements: .NET 10 SDK and Docker. No local PostgreSQL instance is needed.

```bash
dotnet test VetClinic.slnx
```

If Docker is exposed through a non-default socket:

```bash
DOCKER_HOST=unix:///var/run/docker.sock dotnet test VetClinic.slnx
```

The integration suite:

- starts PostgreSQL with Testcontainers;
- applies the real EF Core migrations;
- replaces the notification service and file storage with test doubles;
- covers all required PDF scenarios: category CRUD, owner CRUD, pet CRUD,
  category-link synchronization, attributes persistence, cascade delete,
  image upload/download/delete, notification, validation, CORS, authentication
  and role checks;
- also covers veterinarian and appointment management, medical records,
  owner/veterinarian linking, list filters, role-scoped access and transaction
  rollback.

The suite currently contains 229 integration tests.

Useful checks:

```bash
dotnet ef migrations has-pending-model-changes \
  --project src/Infrastructure \
  --startup-project src/Api
```

## Postman

Import `postman/VetClinic.postman_collection.json` into Postman.

1. Set the collection variable `baseUrl` to the running API, for example
   `http://localhost:5080`.
2. In Development, skip the Clerk Setup folder: the API authenticates requests
   as a local `Admin`. For other environments, fill the Clerk Setup variables:
   - `clerkSecretKey` - Clerk Secret Key;
   - `clerkEmail` - email of the Clerk user to test;
   - `clerkRole` - `Admin`, `Manager`, `Veterinarian` or `Receptionist`;
   - `clerkTemplateName` - name of the Clerk JWT template, default
     `vet-clinic`.
3. Run the **Clerk Setup** folder in order:
   - Find User by Email;
   - Set User Role;
   - List Sessions (all statuses);
   - List Active Sessions (only `active`);
   - Create Token from Template;
   - Verify API Token.

   The token request stores the generated JWT in `authToken`, and the
   collection sends it as `Authorization: Bearer {{authToken}}`.

   If you already have a token, you can set `authToken` directly and skip the
   setup folder.
4. For the image upload request, select `postman/sample.png` if Postman does not
   resolve the bundled path automatically.
5. Requests are grouped by resource: Pet Categories, Owners, Veterinarians,
   Pets, Appointments, Medical Records and Images. Most folders contain create,
   read, update and delete requests. Owners and Veterinarians also contain
   self-service requests; Images contains upload, list, download and delete.

The collection stores created ids in collection variables. When starting from
an empty database, run Create Category, Create Owner, Create Veterinarian,
Create Pet and Create Appointment before Create Medical Record.

The delete requests remove the data created in their folder. For a full demo
run, skip the Delete requests until the end, or run only the create/read/update
requests individually. Running an entire folder that contains Delete will
remove data needed by later folders. List requests contain example filter
values; clear or uncheck a parameter to remove it.

`clerkSecretKey` is sensitive. Keep it in Postman variables only; do not commit
it to the repository or put it in `appsettings.json`.

## Migrations

Migrations are committed under `src/Infrastructure/Migrations` and are applied
automatically when the API starts.

To add a migration:

```bash
dotnet ef migrations add <Name> \
  --project src/Infrastructure \
  --startup-project src/Api
```

## Repository rules

- No real secrets are committed.
- `appsettings.json` contains placeholders only.
- Docker Compose reads secrets from `.env`, which is ignored by Git.
- The integration tests never call Gmail or Backblaze.
