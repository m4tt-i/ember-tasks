#!/usr/bin/env bash
# Uploads one .kiln package as a new version to Kiln Nexus (https://kiln.nexus).
#
# https://kiln.nexus/me/tokens documents how the token is sent and its permissions, but not the upload itself. Those calls
# are the ones that the site's own upload page makes (author-upload.mjs, read on 2026-12-31). If the site changes, this
# script stops with the site's answer.
#
# The token needs the permissions versions:write and projects:read, and for "publish" also versions:publish.
#
# Usage: upload-kiln-nexus.sh check|draft|publish PACKAGE VERSION CHANNEL CHANGELOG_FILE
#   check    asks whether the token may upload to the project; creates nothing and needs no package
#   draft    uploads the version, but it stays hidden until the owner publishes it on the site
#   publish  uploads the version, and the site publishes it once its own checks have passed
set -euo pipefail

mode=$1 package=$2 version=$3 channel=$4 changelog_file=$5
api=${KILN_NEXUS_API:-https://kiln.nexus/api/v1}
poll_seconds=${POLL_SECONDS:-10}
: "${KILN_NEXUS_PROJECT_ID:?is missing}"

fail() { echo "::error::$*"; exit 1; }

case $mode in check|draft|publish) ;; *) fail "Unknown mode: $mode" ;; esac
[ -n "${KILN_NEXUS_TOKEN:-}" ] || fail "The repository secret KILN_NEXUS_TOKEN is missing."
[ "$mode" = check ] || [ -s "$package" ] || fail "The package $package is missing or empty."

answer=$(mktemp)
trap 'rm -f "$answer"' EXIT

# Calls the API with the token. Sets $status and leaves the JSON answer in $answer.
call() {
  local method=$1 path=$2 body=${3:-}
  local arguments=(--silent --show-error --max-time 60 --request "$method" --output "$answer" --write-out '%{http_code}'
    --header "Authorization: Bearer $KILN_NEXUS_TOKEN" --header 'Accept: application/json')
  if [ -n "$body" ]; then arguments+=(--header 'Content-Type: application/json' --data "$body"); fi
  status=$(curl "${arguments[@]}" "$api/$path") || fail "Kiln Nexus did not answer."
}

# The site explains every refusal with an error name, a message, and sometimes a list of problems.
refused() { fail "$1 (HTTP $status): $(jq -c '{error, message, problems, state}' "$answer" 2>/dev/null || echo 'no readable answer')"; }

if [ "$mode" = check ]; then
  # An empty request names no file, so the site cannot create a version from it. Its refusal tells whether the token works:
  # it checks the sign-in first (401 or 403) and the content afterwards (400 or 422).
  call POST "projects/$KILN_NEXUS_PROJECT_ID/versions" '{}'
  case $status in
    400|422) echo "Kiln Nexus accepted the token. Nothing was uploaded." ;;
    401) refused "Kiln Nexus did not accept the token. It is wrong, expired, or must be sent in another way" ;;
    403) refused "The token may not upload to this project. Check its permissions and projects on https://kiln.nexus/me/tokens" ;;
    *) refused "Unexpected answer to the token check" ;;
  esac
  exit 0
fi

# With the token, the list also contains drafts. Only a finished version blocks a new upload, because an earlier upload that
# was interrupted must not. Kiln Nexus itself decides about all other states.
# The packages for Kiln 0.2 and 1.0 share a version number, so the mod API in the manifest tells them apart.
api_version=$(unzip -p "$package" '*kiln.mod.json' | jq -er .apiVersion) || fail "The manifest in $package names no apiVersion."
call GET "projects/$KILN_NEXUS_PROJECT_ID/versions"
[ "$status" = 200 ] || refused "The versions could not be read"
existing=$(jq -r --arg version "$version" --arg api "$api_version" '[.versions[] | select(.version == $version and .api == $api) | .state] | join(" ")' "$answer")
case " $existing " in
  *" published "*|*" ready "*) fail "Version $version for mod API $api_version already exists on Kiln Nexus (state: $existing)." ;;
  "  ") ;;
  *) echo "::notice::An unfinished version $version already exists on Kiln Nexus (state: $existing)." ;;
esac

name=$(basename "$package")
size=$(($(wc -c < "$package")))
sha256=$(shasum -a 256 "$package" | cut -d ' ' -f 1)
if [ "$mode" = publish ]; then when=auto; else when=later; fi

request=$(jq -n --arg name "$name" --argjson size "$size" --arg sha256 "$sha256" --arg version "$version" \
  --arg channel "$channel" --arg publish "$when" --rawfile changelog "$changelog_file" \
  '{files: [{name: $name, size: $size, sha256: $sha256, role: "primary"}],
    version: $version, channel: $channel, publish: $publish, changelog: $changelog}')
call POST "projects/$KILN_NEXUS_PROJECT_ID/versions" "$request"
case $status in 2??) ;; *) refused "Kiln Nexus refused the new version" ;; esac

version_id=$(jq -er .version.id "$answer") || fail "Kiln Nexus gave the new version no ID."
echo "Kiln Nexus created the version $version_id."

# The site names an address for the file, or none if it already has exactly this file.
upload=$(jq -c --arg sha256 "$sha256" 'first(.uploads[]? | select(.sha256 == $sha256)) // empty' "$answer")
if [ -n "$upload" ]; then
  if echo "$upload" | jq -e '.multipart' > /dev/null; then
    fail "Kiln Nexus wants this file in several parts, which this script does not support. Upload it on the site."
  fi

  # The storage is another server. Its address already contains the permission, so it must never get the token.
  headers=()
  while IFS= read -r header; do headers+=(--header "$header"); done < <(
    echo "$upload" | jq -r '(.headers // {}) | to_entries[] | select(.key | test("^(content-length|host)$"; "i") | not) | "\(.key): \(.value)"')
  status=$(curl --silent --show-error --max-time 600 --retry 3 --output /dev/null --write-out '%{http_code}' \
    ${headers[@]+"${headers[@]}"} --upload-file "$package" "$(echo "$upload" | jq -er .url)") || fail "The file could not be sent."
  case $status in 2??) echo "The file was sent." ;; *) fail "The storage refused the file (HTTP $status)." ;; esac
fi

# 202 means that the site is still comparing the file with its announced checksum.
for _ in $(seq 60); do
  call POST "mod-versions/$version_id/finish" '{"parts":{}}'
  [ "$status" = 202 ] || break
  sleep "$poll_seconds"
done
case $status in 2??) ;; *) refused "Kiln Nexus could not finish the upload" ;; esac
[ "$status" != 202 ] || fail "Kiln Nexus is still checking the file. Look at the version on the site."

# The site then runs its own checks. Their names are not documented, so report the state instead of guessing the outcome.
state=unknown
for _ in $(seq 30); do
  call GET "mod-versions/$version_id"
  if [ "$status" = 200 ]; then
    state=$(jq -r '.state // "unknown"' "$answer")
    case $state in published|ready) break ;; esac
  fi
  sleep "$poll_seconds"
done
echo "State on Kiln Nexus: $state"
[ -z "${GITHUB_STEP_SUMMARY:-}" ] || echo "**Kiln Nexus:** version $version has the state \`$state\`." >> "$GITHUB_STEP_SUMMARY"
if [ "$mode" = publish ] && [ "$state" != published ]; then
  echo "::warning::The version was uploaded but is not public yet (state: $state). Check it on https://kiln.nexus/mods/ember-tasks"
fi
