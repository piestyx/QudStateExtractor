#!/usr/bin/env bash
set -euo pipefail

MOD_NAME="QudStateExtractor"
MOD_DIR="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd -P)"
OUT_DIR="${MOD_DIR}/ModAssemblies"
OUT_DLL="${OUT_DIR}/${MOD_NAME}.dll"

err() {
  echo "ERROR: $*" >&2
  exit 1
}

GAME_DIR=""
if [[ $# -ge 1 ]]; then
  GAME_DIR="$1"
elif [[ -n "${CAVES_OF_QUD_DIR:-}" ]]; then
  GAME_DIR="${CAVES_OF_QUD_DIR}"
else
  err "Missing game path. Pass it as the first argument or set CAVES_OF_QUD_DIR."
fi

if [[ ! -d "${GAME_DIR}" ]]; then
  err "Game directory does not exist: ${GAME_DIR}"
fi

MANAGED_DIR="${GAME_DIR}/CoQ_Data/Managed"
if [[ ! -d "${MANAGED_DIR}" ]]; then
  err "Managed DLL directory not found: ${MANAGED_DIR}"
fi

REQUIRED_DLLS=(
  "Assembly-CSharp.dll"
  "0Harmony.dll"
  "UnityEngine.CoreModule.dll"
)
for dll in "${REQUIRED_DLLS[@]}"; do
  if [[ ! -f "${MANAGED_DIR}/${dll}" ]]; then
    err "Missing required DLL: ${MANAGED_DIR}/${dll}"
  fi
done

COMPILER=()
if command -v mono-csc >/dev/null 2>&1; then
  COMPILER=(mono-csc)
elif command -v mcs >/dev/null 2>&1; then
  COMPILER=(mcs)
elif command -v dotnet >/dev/null 2>&1; then
  # Run Roslyn against Qud's own runtime assemblies, without a project or NuGet.
  sdk="$(dotnet --list-sdks | tail -n 1)"
  sdk_dir="${sdk#*\[}"
  csc="${sdk_dir%\]}/${sdk%% *}/Roslyn/bincore/csc.dll"
  [[ -n "$sdk" && -f "$csc" ]] || err "Install a .NET SDK or Mono compiler."
  COMPILER=(dotnet "$csc" -nologo -noconfig -nostdlib+)
  for dll in mscorlib.dll System.dll System.Core.dll; do
    [[ -f "${MANAGED_DIR}/$dll" ]] || err "Missing required DLL: ${MANAGED_DIR}/$dll"
    COMPILER+=("-reference:${MANAGED_DIR}/$dll")
  done
else
  err "No C# compiler found. Install Mono (mono-csc/mcs) or a .NET SDK."
fi

NETSTANDARD_DLL="${NETSTANDARD_DLL:-}"
if [[ -n "${NETSTANDARD_DLL}" ]]; then
  [[ -f "${NETSTANDARD_DLL}" ]] || err "NETSTANDARD_DLL is set but missing: ${NETSTANDARD_DLL}"
else
  for candidate in \
    "${MANAGED_DIR}/netstandard.dll" \
    "/usr/lib/mono/4.8-api/Facades/netstandard.dll" \
    "/usr/lib/mono/4.7.2-api/Facades/netstandard.dll" \
    "/usr/lib/mono/4.7.1-api/Facades/netstandard.dll"; do
    if [[ -f "${candidate}" ]]; then
      NETSTANDARD_DLL="${candidate}"
      break
    fi
  done
  [[ -n "${NETSTANDARD_DLL}" ]] || err "Could not find netstandard facade. Set NETSTANDARD_DLL=/path/to/netstandard.dll"
fi

shopt -s nullglob
CS_FILES=("${MOD_DIR}"/{core,exporters,patches,scrapers}/*.cs)

if [[ ${#CS_FILES[@]} -eq 0 ]]; then
  err "No C# source files found in this repo."
fi

[[ ! -L "${OUT_DIR}" && ! -L "${OUT_DLL}" ]] || err "Refusing to build through an output symlink."
mkdir -p "${OUT_DIR}"

REFERENCE_ARGS=(
  "-reference:${MANAGED_DIR}/Assembly-CSharp.dll"
  "-reference:${MANAGED_DIR}/0Harmony.dll"
  "-reference:${MANAGED_DIR}/UnityEngine.CoreModule.dll"
  "-reference:${NETSTANDARD_DLL}"
)

# Some patch targets use UI types exposed from UnityEngine.UI.dll.
if [[ -f "${MANAGED_DIR}/UnityEngine.UI.dll" ]]; then
  REFERENCE_ARGS+=("-reference:${MANAGED_DIR}/UnityEngine.UI.dll")
fi

if ! "${COMPILER[@]}" \
  -target:library \
  "-out:${OUT_DLL}" \
  "${REFERENCE_ARGS[@]}" \
  "${CS_FILES[@]}"; then
  err "Compilation failed. Verify CAVES_OF_QUD_DIR, references, and source compatibility."
fi

echo "Build succeeded: ${OUT_DLL}"
