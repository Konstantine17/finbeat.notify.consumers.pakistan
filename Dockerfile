# Используем официальный образ .NET 9.0 SDK для сборки
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Копируем все исходные файлы (включая .slnx и все проекты)
COPY . .

# Восстанавливаем зависимости
RUN dotnet restore "FinBeat.Notify.Consumers.slnx"

# Собираем приложение
WORKDIR "/src/Src/FinBeat.Notify.Consumer.WebApi"
RUN dotnet build "FinBeat.Notify.Consumer.WebApi.csproj" /p:IsWolverineCodegen=true --no-restore -c Release -o /app/build

# Генерируем дополнительные файлы (codegen write)
RUN dotnet run --project "FinBeat.Notify.Consumer.WebApi.csproj"  /p:IsWolverineCodegen=true -- codegen write

# Пересобираем приложение после генерации файлов
RUN dotnet build "FinBeat.Notify.Consumer.WebApi.csproj" /p:IsWolverineCodegen=false --no-restore -c Release -o /app/build

# Публикуем приложение
RUN dotnet publish "FinBeat.Notify.Consumer.WebApi.csproj" --no-restore -c Release -o /app/publish

# Используем официальный образ .NET 9.0 runtime для выполнения
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app

# Создаем пользователя без прав root для безопасности
RUN groupadd -r appuser && useradd -r -g appuser appuser

# Копируем опубликованное приложение
COPY --from=build /app/publish .

# Устанавливаем владельца файлов
RUN chown -R appuser:appuser /app

# Переключаемся на пользователя appuser
USER appuser

# Открываем порты
EXPOSE 8080
EXPOSE 8081

# Настраиваем переменные окружения
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production

# Указываем точку входа
ENTRYPOINT ["dotnet", "FinBeat.Notify.Consumer.WebApi.dll"]
