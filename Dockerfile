# check=skip=InvalidDefaultArgInFrom
# NODE_VERSION has no default on purpose, so a build that does not pass it fails
# instead of quietly using some other Node. This check only warns about exactly that.
ARG NODE_VERSION
FROM --platform=$TARGETPLATFORM mcr.microsoft.com/dotnet/aspnet:11.0 AS base
USER app
WORKDIR /app
EXPOSE 80 443

# Copy the default certificate
COPY ["Lighthouse.Backend/Lighthouse.Backend/certs/LighthouseCert.pfx", "/app/certs/LighthouseCert.pfx"]

# The exact SDK the CI pipelines install. Each SDK adds its own version of a build package that the
# NuGet lockfile records, so a newer SDK than the one that wrote the lockfile fails the restore.
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:11.0.100 AS build
ARG BUILD_CONFIGURATION=Release
ARG VERSION=0.0.1
WORKDIR /src
COPY ["Lighthouse.Backend/", "."]
WORKDIR "/src"
RUN dotnet restore "./Lighthouse.sln" --locked-mode
RUN dotnet build "Lighthouse.Backend/Lighthouse.Backend.csproj" -c "$BUILD_CONFIGURATION" -o /app/build/
RUN dotnet build "Lighthouse.Migrations.Postgres/Lighthouse.Migrations.Postgres.csproj" \
	-c "$BUILD_CONFIGURATION" \
	-o /app/build/
RUN dotnet build "Lighthouse.Migrations.Sqlite/Lighthouse.Migrations.Sqlite.csproj" \
	-c "$BUILD_CONFIGURATION" \
	-o /app/build/

FROM --platform=$BUILDPLATFORM node:${NODE_VERSION}-bookworm-slim AS node-builder
WORKDIR /node
COPY Lighthouse.Frontend /node
RUN npm install -g "pnpm@$(node -p "require('./package.json').packageManager.split('@')[1].split('+')[0]")" \
    && pnpm install --frozen-lockfile --ignore-scripts \
    && pnpm run build-docker

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN mkdir -p ./Lighthouse.Backend/wwwroot
COPY --from=node-builder /node/dist/. ./Lighthouse.Backend/wwwroot/
RUN dotnet publish "./Lighthouse.Backend/Lighthouse.Backend.csproj" \
	-c "$BUILD_CONFIGURATION" \
	-o /app/publish \
	/p:UseAppHost=false \
	/p:PublishSingleFile=false \
	/p:Version="$VERSION" \
	--no-self-contained \
	/p:EnablePublishBeforeCleanup=true

FROM base AS final
WORKDIR /app

# Install the latest PostgreSQL client tools from the PGDG apt repository.
# pg_dump is backwards compatible, so the latest client works with any supported server version.
# Both downloads retry: a single dropped connection to postgresql.org used to fail the whole image build.
USER root
RUN echo 'Acquire::Retries "5";' > /etc/apt/apt.conf.d/80-retries \
	&& apt-get update \
	&& apt-get install -y --no-install-recommends curl gnupg \
	&& curl --proto "=https" -fsS --retry 5 --retry-all-errors --retry-delay 5 --connect-timeout 20 \
	-o /tmp/postgresql.asc https://www.postgresql.org/media/keys/ACCC4CF8.asc \
	&& gpg --dearmor -o /etc/apt/trusted.gpg.d/postgresql.gpg /tmp/postgresql.asc \
	&& rm /tmp/postgresql.asc \
	&& echo "deb [signed-by=/etc/apt/trusted.gpg.d/postgresql.gpg] https://apt.postgresql.org/pub/repos/apt \
	$(. /etc/os-release && echo "$VERSION_CODENAME")-pgdg main" \
	> /etc/apt/sources.list.d/pgdg.list \
	&& apt-get update \
	&& apt-get install -y --no-install-recommends postgresql-client \
	&& rm -rf /var/lib/apt/lists/* \
	&& mkdir -p /app/logs /app/data && chown -R app:app /app/logs /app/data
USER app

COPY --from=publish /app/publish .
COPY LICENSE NOTICE /app/

# The base image asks for a port of its own through ASPNETCORE_HTTP_PORTS. The endpoint settings
# below win over it, and the framework reports every address it discards as a startup warning -
# which this app puts in front of its users as a problem with their instance. Emptying it leaves one
# place deciding the ports; it never bound anything anyway.
ENV ASPNETCORE_HTTP_PORTS=""
ENV Kestrel__Endpoints__Http__Url="http://+:80"
ENV Kestrel__Endpoints__Https__Url="https://+:443"
ENV LIGHTHOUSE_DOCKER="true"
ENTRYPOINT ["dotnet", "Lighthouse.dll"]