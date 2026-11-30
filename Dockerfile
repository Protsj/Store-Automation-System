# Stage 1: Build and publish ASP.NET Core application
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["StoreAutomatization.csproj", "./"]
RUN dotnet restore "StoreAutomatization.csproj"
COPY . .
RUN dotnet publish "StoreAutomatization.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Stage 2: Runtime container image
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENV DOTNET_RUNNING_IN_CONTAINER=true
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "StoreAutomatization.dll"]