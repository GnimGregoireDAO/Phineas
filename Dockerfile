FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Phineas.Api/ Phineas.Api/
COPY Phineas.Application/ Phineas.Application/
COPY Phineas.Domain/ Phineas.Domain/
COPY Phineas.Infrastructure/ Phineas.Infrastructure/
COPY Phineas.slnx ./

RUN dotnet restore Phineas.slnx
RUN dotnet publish Phineas.Api/Phineas.Api.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
COPY --from=build /app/publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "Phineas.Api.dll"]
