FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["nuget.config", "nuget.config"]
COPY ["src/domain/CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application/CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.csproj", "domain/CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application/"]
COPY ["src/domain/CodeDesignPlus.Net.Microservice.MicrosoftGraph.Domain/CodeDesignPlus.Net.Microservice.MicrosoftGraph.Domain.csproj", "domain/CodeDesignPlus.Net.Microservice.MicrosoftGraph.Domain/"]
COPY ["src/domain/CodeDesignPlus.Net.Microservice.MicrosoftGraph.Infrastructure/CodeDesignPlus.Net.Microservice.MicrosoftGraph.Infrastructure.csproj", "domain/CodeDesignPlus.Net.Microservice.MicrosoftGraph.Infrastructure/"]
COPY ["src/entrypoints/CodeDesignPlus.Net.Microservice.MicrosoftGraph.Rest/CodeDesignPlus.Net.Microservice.MicrosoftGraph.Rest.csproj", "entrypoints/CodeDesignPlus.Net.Microservice.MicrosoftGraph.Rest/"]
RUN dotnet restore "./entrypoints/CodeDesignPlus.Net.Microservice.MicrosoftGraph.Rest/CodeDesignPlus.Net.Microservice.MicrosoftGraph.Rest.csproj" /p:PublishReadyToRun=true
COPY ["src/domain/", "domain/"]
COPY ["src/entrypoints/CodeDesignPlus.Net.Microservice.MicrosoftGraph.Rest/", "entrypoints/CodeDesignPlus.Net.Microservice.MicrosoftGraph.Rest/"]

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
RUN dotnet publish "./entrypoints/CodeDesignPlus.Net.Microservice.MicrosoftGraph.Rest/CodeDesignPlus.Net.Microservice.MicrosoftGraph.Rest.csproj" \
    -c "$BUILD_CONFIGURATION" \
    -o /app/publish \
    /p:UseAppHost=false \
    /p:PublishReadyToRun=true

FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine AS final
WORKDIR /app
EXPOSE 5000
# GC: valores por defecto de .NET salvo DATAS apagado (Kappali pendings/783). Las variables DOTNET_GC* se leen en
# hexadecimal: un porcentaje se escribe 0x46, nunca 70. Sin DATAS la memoria se queda estable bajo carga.
ENV DOTNET_RUNNING_IN_CONTAINER=true \
    DOTNET_GCDynamicAdaptationMode=0
USER app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "CodeDesignPlus.Net.Microservice.MicrosoftGraph.Rest.dll"]
