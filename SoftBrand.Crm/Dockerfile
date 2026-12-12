FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src
COPY SoftBrand.Crm.csproj .
RUN dotnet restore
COPY . .
RUN dotnet publish -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS final
WORKDIR /app
RUN mkdir -p /data/uploads
ENV ASPNETCORE_URLS=http://+:8080
ENV UPLOAD_DIR=/data/uploads
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "SoftBrand.Crm.dll"]
