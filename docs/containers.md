# Container images: API and web (ARM64 and AMD64)

Two images, both built for `linux/arm64` by default:

| Image | Built from | Serves | Port |
|---|---|---|---|
| `myhomemanager-api` | `src/Presentation/Shopping.Api/Dockerfile` (context: repository root) | the API, production mode, non-root | 8080 |
| `myhomemanager-web` | `src/Presentation/Shopping.Web/Dockerfile` (context: the web folder) | the PWA with nginx; `/api` is proxied to the API | 8080 |

## Build

```bash
make images                              # both, linux/arm64, loaded into the local Docker
make image-api PLATFORM=linux/amd64      # one image, for another platform
make images IMAGE_OUTPUT=--push IMAGE_PREFIX=ghcr.io/<owner>/myhomemanager IMAGE_TAG=1.0.0
```

The arm64 build runs on any x86 machine: the .NET SDK and Node run on the build machine and
cross-compile, and the arm64 final stage only copies files. No QEMU is needed to build. Running an
arm64 image does need an arm64 host, or QEMU/binfmt on the machine that runs it.

Check the architecture of a built image:

```bash
docker image inspect myhomemanager-api:latest --format '{{.Architecture}}'   # arm64
```

## Run

The API needs PostgreSQL and the Google client ID. Secrets come from the environment, never from the image:

```bash
docker run -d --name api -p 8080:8080 \
  -e ConnectionStrings__Shopping="Host=db;Database=myhomemanager;Username=postgres;Password=<password>" \
  -e Authentication__Google__ClientId="<client id>.apps.googleusercontent.com" \
  myhomemanager-api:latest

docker run -d --name web -p 4200:8080 \
  -e API_UPSTREAM=http://api:8080 \
  -e GOOGLE_CLIENT_ID="<client id>.apps.googleusercontent.com" \
  myhomemanager-web:latest
```

Both containers must share a Docker network so that `api` resolves. Open http://localhost:4200.

### Environment

| Variable | Image | Meaning |
|---|---|---|
| `ConnectionStrings__Shopping` | api | PostgreSQL connection string (required) |
| `Authentication__Google__ClientId` | api | Google client ID that tokens must be issued to (required for sign-in) |
| `Authentication__Microsoft__ClientId` | api | Microsoft application ID, when Microsoft sign-in is enabled |
| `API_UPSTREAM` | web | Where `/api` goes (default `http://api:8080`) |
| `GOOGLE_CLIENT_ID` | web | Written into `/config.json` at start (public value) |
| `MICROSOFT_CLIENT_ID` | web | Same, for Microsoft (optional) |

The web container writes `/config.json` from these variables at start, so the same image runs in any
environment. The copy in `public/config.json` is replaced inside the container.

## Security notes

- Both images run as a non-root user. The API image sets `DOTNET_EnableDiagnostics=0`, which turns off
  the .NET debugger and profiler endpoints.
- Swagger is not served in the API image (it is mapped in Development only). Requests to its URL get
  401 because of the fallback policy.
- `.dockerignore` files keep `.env`, `config.local.json`, `node_modules`, `bin` and `obj` out of the
  build context.
- The API's telemetry is set up for the console only (`Telemetry:ConsoleExporter`). Traces and metrics
  are not exported anywhere in the container yet.

## Checked

- `linux/arm64` builds of both images, with no emulation (the build machine is x86).
- The arm64 API image contains arm64 binaries (`Shopping.Api` is an aarch64 ELF) and runs as user `app`.
- `linux/amd64` builds run end to end against PostgreSQL 17: `/config.json` from the environment,
  `/api` proxied to the API (401 without a token), SPA fallback for `/lists/...`, cache headers on
  hashed files, and no OpenAPI document served in production.
- The arm64 images have not been started. That needs an arm64 host.
