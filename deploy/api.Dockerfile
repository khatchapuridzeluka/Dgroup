# The build stages run on the CI machine itself and cross-compile for the target (amd64 or arm64), so only the
# small final stage runs under emulation when CI builds the ARM image.
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG TARGETARCH
WORKDIR /repo
COPY Directory.Build.props stylecop.json .editorconfig global.json ./
COPY src/SilverMoon.Domain/SilverMoon.Domain.csproj src/SilverMoon.Domain/
COPY src/SilverMoon.Application/SilverMoon.Application.csproj src/SilverMoon.Application/
COPY src/SilverMoon.Infrastructure/SilverMoon.Infrastructure.csproj src/SilverMoon.Infrastructure/
COPY src/SilverMoon.WebAPI/SilverMoon.WebAPI.csproj src/SilverMoon.WebAPI/
RUN dotnet restore src/SilverMoon.WebAPI/SilverMoon.WebAPI.csproj -a $TARGETARCH -p:UseAppHost=false
COPY src/ src/
RUN dotnet publish src/SilverMoon.WebAPI/SilverMoon.WebAPI.csproj -c Release --no-restore -a $TARGETARCH --self-contained false -p:UseAppHost=false -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
RUN mkdir -p /data && chown $APP_UID /data
WORKDIR /app
COPY --from=build /app ./
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "SilverMoon.WebAPI.dll"]
