# The build stages run on the CI machine itself and cross-compile for the target (amd64 or arm64), so only the
# small final stage runs under emulation when CI builds the ARM image.
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG TARGETARCH
WORKDIR /repo
COPY Directory.Build.props stylecop.json .editorconfig global.json ./
COPY src/BuildMore.Domain/BuildMore.Domain.csproj src/BuildMore.Domain/
COPY src/BuildMore.Application/BuildMore.Application.csproj src/BuildMore.Application/
COPY src/BuildMore.Infrastructure/BuildMore.Infrastructure.csproj src/BuildMore.Infrastructure/
COPY src/BuildMore.WebAPI/BuildMore.WebAPI.csproj src/BuildMore.WebAPI/
RUN dotnet restore src/BuildMore.WebAPI/BuildMore.WebAPI.csproj -a $TARGETARCH -p:UseAppHost=false
COPY src/ src/
RUN dotnet publish src/BuildMore.WebAPI/BuildMore.WebAPI.csproj -c Release --no-restore -a $TARGETARCH --self-contained false -p:UseAppHost=false -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
RUN mkdir -p /data && chown $APP_UID /data
WORKDIR /app
COPY --from=build /app ./
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "BuildMore.WebAPI.dll"]
