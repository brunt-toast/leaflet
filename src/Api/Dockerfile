FROM mcr.microsoft.com/dotnet/sdk:11.0-resolute AS build
WORKDIR /repo

COPY Directory.Build.props Directory.Build.targets Directory.Build.rsp nuget.config ./
COPY src/Core/Core.csproj src/Core/
COPY src/Api/Api.csproj src/Api/

# Skip the SDK bootstrap in Directory.Build.targets; the image already has the SDK
RUN touch .prebootstrap.cache
RUN dotnet restore src/Api/Api.csproj

COPY src/Core/ src/Core/
COPY src/Api/ src/Api/
RUN dotnet publish src/Api/Api.csproj --no-restore -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:11.0-resolute AS final
WORKDIR /app

RUN mkdir -p /data/blobs && chown -R app:app /data

COPY --from=build /app .

ENV ASPNETCORE_HTTP_PORTS=1347
EXPOSE 1347

USER app
ENTRYPOINT ["dotnet", "Api.dll"]
