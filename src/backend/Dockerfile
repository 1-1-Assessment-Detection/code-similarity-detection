FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish CodeSimilarity.Api/CodeSimilarity.Api.csproj -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
# Program.cs đọc appsettings.json ở thư mục cha của /app (tức /), nên phải chép file vào đó
COPY --from=build /src/appsettings.json /appsettings.json
# Chạy trực tiếp (không qua sh) để không mất các biến môi trường có dấu gạch ngang như CSD-API-KEY__Key
# Cổng mặc định của image là 8080
ENTRYPOINT ["dotnet", "CodeSimilarity.Api.dll"]
