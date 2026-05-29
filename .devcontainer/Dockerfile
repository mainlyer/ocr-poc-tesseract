FROM mcr.microsoft.com/dotnet/sdk:10.0-azurelinux3.0

RUN tdnf update -y \
    && tdnf install -y awk \
    && tdnf clean all

WORKDIR /workspace
