# syntax=docker/dockerfile:1
#
# Web image (the PWA) for linux/amd64 and linux/arm64. Build from this folder:
#   docker buildx build --platform linux/arm64 -t myhomemanager-web .
#
# The static files are built once on the build machine ($BUILDPLATFORM), so no arm64 code runs
# during the build. The final stage only copies files, so the arm64 image builds without emulation.

ARG NODE_VERSION=22-alpine
ARG NGINX_VERSION=1.27-alpine

FROM --platform=$BUILDPLATFORM node:${NODE_VERSION} AS build
WORKDIR /app

# Packages first, so the layer is reused until package-lock.json changes.
COPY package.json package-lock.json ./
RUN npm ci

COPY . .
RUN npm run build

# Non-root nginx that listens on 8080. Templates in /etc/nginx/templates are filled from the environment
# when the container starts.
FROM nginxinc/nginx-unprivileged:${NGINX_VERSION} AS final

COPY --from=build /app/dist/shopping-web/browser /usr/share/nginx/html
COPY nginx/default.conf.template /etc/nginx/templates/default.conf.template

# Where /api goes. In Compose or Kubernetes this is the API's service name and port.
ENV API_UPSTREAM=http://api:8080 \
    GOOGLE_CLIENT_ID= \
    MICROSOFT_CLIENT_ID=

EXPOSE 8080
