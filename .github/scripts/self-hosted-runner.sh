#!/usr/bin/env bash
# Job setup and cleanup for CI on a persistent runner.
#
# GitHub-hosted ubuntu images already provide clang and the libz linker name.
# twe-001 does not: `dev self-install` publishes the dev CLI with Native AOT,
# which links with clang and -lz. sudo on that machine is not passwordless, so
# the missing Debian packages are extracted into the runner tool cache.
#
# zlib1g-dev ships libz.so as a symlink to a sibling file from the zlib1g
# runtime package. Extracting only the -dev package leaves that symlink broken.
# The script retargets it at the system libz.so.1.
#
# The workflow step before checkout creates the job-local directories and
# gitconfig. prepare only checks that those paths were set and created.
#
# cleanup resets the job workspace. It does not remove docker containers.
# This job creates none, and twe-001 shares its daemon with developer
# workloads. Caches live under RUNNER_TEMP, which the runner deletes when
# the job ends.
set -euo pipefail

usage() {
  printf 'usage: %s prepare|verify|cleanup\n' "$(basename "$0")" >&2
  exit 2
}

log() {
  printf '%s\n' "$*"
}

die() {
  printf '::error::%s\n' "$*" >&2
  exit 1
}

multiarch() {
  if command -v gcc >/dev/null 2>&1; then
    gcc -dumpmachine
    return
  fi

  case "$(uname -m)" in
    x86_64) printf '%s\n' x86_64-linux-gnu ;;
    aarch64) printf '%s\n' aarch64-linux-gnu ;;
    *) die "cannot determine the Debian multiarch tuple" ;;
  esac
}

system_has_aot_prereqs() {
  local arch="$1"
  command -v clang >/dev/null 2>&1 || return 1
  [ -e "/usr/lib/${arch}/libz.so" ] || [ -e "/lib/${arch}/libz.so" ]
}

retarget_libz() {
  local libdir="$1"
  local arch="$2"
  local link="${libdir}/libz.so"
  local candidate system_libz=""

  if [ -e "${link}" ]; then
    return 0
  fi

  mkdir -p "${libdir}"
  for candidate in "/lib/${arch}/libz.so.1" "/usr/lib/${arch}/libz.so.1"; do
    if [ -e "${candidate}" ]; then
      system_libz="${candidate}"
      break
    fi
  done

  if [ -z "${system_libz}" ]; then
    die "zlib runtime library libz.so.1 is not installed"
  fi

  ln -sfn "${system_libz}" "${link}"
}

install_aot_prereqs() {
  local prefix="$1"
  local arch="$2"
  local work name deps deb
  local -a missing=()

  if [ -z "${RUNNER_TOOL_CACHE:-}" ]; then
    die "RUNNER_TOOL_CACHE is empty"
  fi

  case "${prefix}" in
    "${RUNNER_TOOL_CACHE}/native-aot-prereqs") ;;
    *) die "refusing to replace unexpected prefix: ${prefix}" ;;
  esac

  command -v apt-get >/dev/null 2>&1 || die "clang is missing and apt-get is not available"
  command -v apt-cache >/dev/null 2>&1 || die "clang is missing and apt-cache is not available"
  command -v dpkg-deb >/dev/null 2>&1 || die "clang is missing and dpkg-deb is not available"

  deps="$(apt-cache depends --recurse --no-recommends --no-suggests --no-conflicts --no-breaks --no-replaces --no-enhances clang zlib1g-dev)"
  while IFS= read -r name; do
    case "${name}" in
      ""|*" "*|"<"*">") continue ;;
    esac
    if dpkg-query -W -f '${Status}' "${name}" 2>/dev/null | grep -q 'install ok installed'; then
      continue
    fi
    missing+=("${name}")
  done < <(printf '%s\n' "${deps}" | awk 'NF == 1 { print }')

  if [ "${#missing[@]}" -eq 0 ]; then
    die "clang or libz.so is missing but apt reports every dependency installed"
  fi

  log "Downloading Native AOT prerequisites: ${missing[*]}"
  # The directory lives under RUNNER_TEMP, which the runner deletes with the job.
  # The EXIT trap still removes it when die or set -e stops the extract early.
  work="$(mktemp -d -p "${RUNNER_TEMP}")"
  trap 'rm -rf "${work}"' EXIT
  (
    cd "${work}"
    apt-get download "${missing[@]}"
  )
  rm -rf "${prefix}"
  mkdir -p "${prefix}"
  for deb in "${work}"/*.deb; do
    [ -f "${deb}" ] || die "apt-get download produced no packages"
    dpkg-deb -x "${deb}" "${prefix}"
  done
  rm -rf "${work}"
  trap - EXIT
  retarget_libz "${prefix}/usr/lib/${arch}" "${arch}"
}

ensure_aot_prereqs() {
  local arch="$1"

  if system_has_aot_prereqs "${arch}"; then
    log "Native AOT prerequisites are already installed."
    return 0
  fi

  local prefix="${RUNNER_TOOL_CACHE}/native-aot-prereqs"
  local libdir="${prefix}/usr/lib/${arch}"

  if [ -x "${prefix}/usr/bin/clang" ] && ! "${prefix}/usr/bin/clang" --version >/dev/null 2>&1; then
    log "Cached clang does not run. Downloading it again."
    rm -rf "${prefix}"
  fi

  if [ ! -x "${prefix}/usr/bin/clang" ]; then
    install_aot_prereqs "${prefix}" "${arch}"
  else
    retarget_libz "${libdir}" "${arch}"
  fi

  if [ ! -e "${libdir}/libz.so" ]; then
    die "libz.so is missing from ${libdir}"
  fi

  if [ -n "${GITHUB_PATH:-}" ]; then
    printf '%s\n' "${prefix}/usr/bin" >> "${GITHUB_PATH}"
  else
    export PATH="${prefix}/usr/bin:${PATH}"
  fi

  if [ -n "${GITHUB_ENV:-}" ]; then
    printf 'LIBRARY_PATH=%s\n' "${libdir}${LIBRARY_PATH:+:${LIBRARY_PATH}}" >> "${GITHUB_ENV}"
    printf 'CPATH=%s\n' "${prefix}/usr/include${CPATH:+:${CPATH}}" >> "${GITHUB_ENV}"
  else
    export LIBRARY_PATH="${libdir}${LIBRARY_PATH:+:${LIBRARY_PATH}}"
    export CPATH="${prefix}/usr/include${CPATH:+:${CPATH}}"
  fi

  log "Native AOT prerequisites ready at ${prefix}"
}

# The pre-checkout step is the only creator. These checks fail when that step
# and this list drift, instead of creating a second copy of the directories.
require_job_paths() {
  local name value
  for name in \
    HOME \
    NUGET_PACKAGES \
    NUGET_HTTP_CACHE_PATH \
    DOTNET_CLI_HOME \
    XDG_CONFIG_HOME \
    XDG_CACHE_HOME \
    XDG_DATA_HOME
  do
    value="${!name:-}"
    [ -n "${value}" ] || die "${name} is empty"
    [ -d "${value}" ] || die "${name} directory is missing: ${value}. The pre-checkout step creates it."
  done

  [ -n "${GIT_CONFIG_GLOBAL:-}" ] || die "GIT_CONFIG_GLOBAL is empty"
  [ -f "${GIT_CONFIG_GLOBAL}" ] || die "GIT_CONFIG_GLOBAL file is missing: ${GIT_CONFIG_GLOBAL}. The pre-checkout step creates it."
}

prepare() {
  [ -n "${RUNNER_TEMP:-}" ] || die "RUNNER_TEMP is empty"
  [ -n "${RUNNER_TOOL_CACHE:-}" ] || die "RUNNER_TOOL_CACHE is empty"
  require_job_paths
  # A substitution used as an argument swallows die: exit only leaves that subshell.
  local arch
  arch="$(multiarch)" || exit $?
  ensure_aot_prereqs "${arch}"
  log "runner=${RUNNER_NAME:-unknown}"
}

verify() {
  local missing=0
  local tool path
  [ -n "${RUNNER_TEMP:-}" ] || die "RUNNER_TEMP is empty"
  log "runner=${RUNNER_NAME:-unknown}"

  for tool in git dotnet gh openssl curl awk bash clang; do
    if path="$(command -v "${tool}")"; then
      log "ok ${tool} -> ${path}"
    else
      printf '::error::required tool missing: %s\n' "${tool}"
      missing=1
    fi
  done

  if path="$(command -v dotnet)"; then
    case "${path}" in
      /mnt/*)
        printf '::error::dotnet resolved to a Windows binary: %s\n' "${path}"
        missing=1
        ;;
    esac
    dotnet --list-sdks
  fi

  for tool in docker jq node; do
    if path="$(command -v "${tool}")"; then
      log "optional ${tool} -> ${path} (the pipeline does not invoke it)"
    else
      log "optional ${tool} is absent. The pipeline does not invoke it."
    fi
  done

  local src="${RUNNER_TEMP}/zlib-probe.c"
  local bin="${RUNNER_TEMP}/zlib-probe"
  cat > "${src}" << 'EOF'
#include <zlib.h>
int main(void) { return zlibVersion()[0] == 0; }
EOF
  clang -o "${bin}" "${src}" -lz
  "${bin}"
  log "clang linked libz"

  [ "${missing}" -eq 0 ]
}

cleanup_workspace() {
  local workspace="${GITHUB_WORKSPACE:-}"
  if [ -z "${workspace}" ] || [ ! -d "${workspace}/.git" ]; then
    log "No job workspace to reset."
    return 0
  fi

  git -C "${workspace}" reset --hard
  git -C "${workspace}" clean -ffdx
  log "Workspace reset."
}

cleanup() {
  [ -n "${RUNNER_TEMP:-}" ] || die "RUNNER_TEMP is empty"
  cleanup_workspace
  log "Left docker containers in place. This job creates none."
}

main() {
  local command="${1:-}"
  case "${command}" in
    prepare) prepare ;;
    verify) verify ;;
    cleanup) cleanup ;;
    *) usage ;;
  esac
}

main "$@"
