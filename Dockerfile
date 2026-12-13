# Build and publish the ASP.NET Core application in separate stages.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY TaskManager.csproj ./
RUN dotnet restore
COPY . ./
RUN dotnet publish -c Release -o /app/publish --no-restore

# The runtime image contains only the published application and ASP.NET Core runtime.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish ./
RUN mkdir -p /app/data && chown -R app:app /app
ENV ASPNETCORE_URLS=http://+:8080
ENV DB_PATH=/app/data/tasks.db
EXPOSE 8080
USER app
ENTRYPOINT ["dotnet", "TaskManager.dll"]
