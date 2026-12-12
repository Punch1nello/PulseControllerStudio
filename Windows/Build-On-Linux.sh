#!/usr/bin/env bash
set -euo pipefail

script_dir="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
if ! command -v dotnet >/dev/null 2>&1; then
  echo ".NET 10 SDK gerekli. Linux'a .NET 10 SDK kurup yeniden çalıştır." >&2
  exit 1
fi
sdk_version="$(dotnet --version)"
if [[ "$sdk_version" != 10.* ]]; then
  echo ".NET 10 SDK gerekli; bulunan sürüm: $sdk_version" >&2
  exit 1
fi
for tool in curl sha256sum; do
  if ! command -v "$tool" >/dev/null 2>&1; then
    echo "Gerekli komut bulunamadı: $tool" >&2
    exit 1
  fi
done

installer_url='https://github.com/Alia5/VIIPER/releases/download/v0.9.0/viiper-windows-amd64.exe'
expected_sha256='142c144f6abee8b8a5f6a1abbc7018683444de71d2e45102cde6aaab9b2223e6'
temp_dir="$(mktemp -d)"
trap 'rm -rf "$temp_dir"' EXIT
installer_path="$temp_dir/viiper-windows-amd64.exe"

echo 'Resmî VIIPER kurulum bileşeni indiriliyor ve doğrulanıyor...'
curl --fail --location --retry 3 "$installer_url" --output "$installer_path"
echo "$expected_sha256  $installer_path" | sha256sum --check --status || {
  echo 'VIIPER SHA-256 doğrulaması başarısız oldu.' >&2
  exit 1
}

dotnet publish "$script_dir/PulseControllerStudio.csproj" \
  --configuration Release \
  --runtime win-x64 \
  --self-contained true \
  --output "$temp_dir/publish" \
  -p:PublishSingleFile=true \
  -p:IncludeNativeLibrariesForSelfExtract=true \
  -p:IncludeAllContentForSelfExtract=true \
  -p:EnableCompressionInSingleFile=true \
  "-p:ViiperInstallerPath=$installer_path"

cp "$temp_dir/publish/PulseControllerStudio.exe" "$script_dir/PulseControllerStudio.exe"
echo "Hazır: $script_dir/PulseControllerStudio.exe"
