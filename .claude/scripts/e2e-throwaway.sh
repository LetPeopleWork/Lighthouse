#!/usr/bin/env bash
# Run a few Playwright specs against a throwaway Lighthouse: its own port, its own SQLite file and key store,
# the premium licence imported, and the instance stopped again at the end. Never touches a dev server or its data.
#
# Usage: .claude/scripts/e2e-throwaway.sh <log> <spec> [<spec> ...]   (extra Playwright arguments may follow the specs)
#   Run it as a background job and wait on <log> with wait-round.sh: it appends "exit=N" when it ends.
#   Pick only the specs that read what the change touched; this is a sanity check, not the suite.
# Env: E2E_PORT (default 5291).
#      E2E_AUTH=1 for specs that sign in (tests/specs/auth, tagged @auth or @rbac): starts the Keycloak of
#      examples/keycloak, unless one is running, and Lighthouse with sign-in on, the way ci_verifyauth.yml does.
#      The port is then 5169, because the realm only sends a browser back there. Run @auth and @rbac specs apart:
#      each expects a fresh instance.
#      E2E_SCREENSHOTS=1 runs @screenshot tests instead of leaving them out. They overwrite docs/assets, so always
#      name the one test: ... AuthScreenshots.spec.ts --grep "API Keys settings page"
#
# The frontend it serves is whatever `pnpm build` last wrote into the backend's wwwroot: build first if the
# frontend changed. It builds the backend into the checkout's own bin, so run it when no other dotnet build or
# test run is going in the same checkout.
set -uo pipefail

log="$1"; shift
: > "$log"
exec >>"$log" 2>&1

repo=$(git rev-parse --show-toplevel)
main_checkout=$(git worktree list --porcelain | awk '/^worktree /{print $2; exit}')
auth="${E2E_AUTH:-}"
port="${E2E_PORT:-5291}"
[ -n "$auth" ] && port=5169
keycloak_dir="$repo/examples/keycloak"
keycloak_realm="http://localhost:38080/realms/Lighthouse"
started_keycloak=""
work=$(mktemp -d "${TMPDIR:-/tmp}/lighthouse-e2e.XXXXXX")
backend_pid=""

finish() {
  local code=$1
  if [ -n "$backend_pid" ]; then
    kill "$backend_pid" 2>/dev/null
    wait "$backend_pid" 2>/dev/null
    # dotnet run starts the app as a child of its own, which outlives it: stop whatever still holds our port,
    # which was free when we started.
    fuser -k "$port/tcp" 2>/dev/null
  fi
  [ -n "$started_keycloak" ] && (cd "$keycloak_dir" && docker compose down)
  rm -rf "$work"
  echo "exit=$code"
  exit "$code"
}
fail() { echo "e2e-throwaway: $1"; finish 2; }

# The premium licence fixture is gitignored, so a worktree has none: take the main checkout's copy.
licence_rel="Lighthouse.EndToEndTests/tests/fixtures/valid_premium_license.json"
licence="$repo/$licence_rel"
if [ ! -f "$licence" ] && [ -f "$main_checkout/$licence_rel" ]; then
  cp "$main_checkout/$licence_rel" "$licence"
  echo "copied the premium licence fixture from $main_checkout"
fi
# Playwright skips a path that matches nothing as long as another one matches, and the run still ends green.
for spec in "$@"; do
  case "$spec" in
    *.spec.ts) [ -f "$repo/Lighthouse.EndToEndTests/$spec" ] || fail "no such spec: $spec" ;;
  esac
done

[ -f "$licence" ] || fail "no premium licence at $licence_rel (nor in $main_checkout); put it there and run again"

if curl -s -o /dev/null -m 2 "http://localhost:$port/"; then
  fail "something already answers on port $port; set E2E_PORT to a free port"
fi

# A Playwright bump needs its own browser build; installing an installed one takes a second.
echo "== browser"
(cd "$repo/Lighthouse.EndToEndTests" && pnpm exec playwright install chromium) || fail "playwright install chromium failed"

# In a fresh worktree nothing has built the migrations yet, and building the app alone does not build them.
for provider in Sqlite Postgres; do
  if [ ! -f "$repo/Lighthouse.Backend/Migrations/Lighthouse.Migrations.$provider.dll" ]; then
    echo "== migrations for $provider"
    dotnet build "$repo/Lighthouse.Backend/Lighthouse.Migrations.$provider" -v quiet --nologo || fail "the $provider migrations did not build"
  fi
done

# A worktree's first build can run before the migration DLLs exist (they are HintPath references), and the
# incremental build then never rewrites the deps file without them, so the app cannot find its migrations.
for deps in "$repo"/Lighthouse.Backend/Lighthouse.Backend/bin/Debug/net11.0/*/Lighthouse.deps.json; do
  [ -f "$deps" ] && ! grep -q Lighthouse.Migrations.Sqlite "$deps" && rm -f "$deps"
done

if [ -n "$auth" ]; then
  if ! curl -s -f -o /dev/null -m 3 "$keycloak_realm"; then
    echo "== keycloak"
    started_keycloak=1
    (cd "$keycloak_dir" && docker compose up -d) || fail "keycloak did not start"
    for _ in $(seq 1 60); do
      curl -s -f -o /dev/null -m 3 "$keycloak_realm" && break
      sleep 2
    done
    curl -s -f -o /dev/null -m 3 "$keycloak_realm" || fail "keycloak did not answer within 2 minutes"
  fi
fi

echo "== backend on :$port (data in $work)"
(
  cd "$repo/Lighthouse.Backend/Lighthouse.Backend" || exit 1
  export Database__Provider=sqlite
  export Database__ConnectionString="Data Source=$work/lighthouse.db"
  export Kestrel__Endpoints__Http__Url="http://localhost:$port"
  export Encryption__KeyStorePath="$work/keys"
  # As in CI: the specs that sign in at a tracker expect a stand-in for it.
  export Lighthouse__OAuth__UseStubProvider=true
  export Lighthouse__BaseUrl="http://localhost:$port"
  if [ -n "$auth" ]; then
    export Embed__Enabled=true
    export Authentication__Enabled=true
    export Authentication__Authority="$keycloak_realm"
    export Authentication__ClientId="lighthouse-app"
    Authentication__ClientSecret=$(python3 -c 'import json, sys
print(next(c["secret"] for c in json.load(open(sys.argv[1]))["clients"] if c["clientId"] == "lighthouse-app"))' "$keycloak_dir/realm-export.json")
    export Authentication__ClientSecret
    export Authentication__CallbackPath="/api/auth/callback"
    export Authentication__SignedOutCallbackPath="/api/auth/signout-callback"
    export Authentication__Scopes='["openid", "profile", "email"]'
    export Authentication__AllowedOrigins__0="http://localhost:5173"
    export Authentication__SessionLifetimeMinutes=480
    export Authentication__RequireHttpsMetadata=false
    export Authorization__Enabled=true
    export Authorization__EmergencySystemAdminSubjects__0="bc58019b-61fb-4cf9-9315-976faf7238aa"
    export Authorization__GroupClaimName="groups"
  fi
  exec dotnet run --launch-profile http
) > "$work/backend.log" 2>&1 &
backend_pid=$!

for _ in $(seq 1 90); do
  curl -s -o /dev/null -m 2 "http://localhost:$port/api/latest/license" && break
  kill -0 "$backend_pid" 2>/dev/null || { tail -20 "$work/backend.log"; fail "backend exited before it answered"; }
  sleep 2
done
curl -s -o /dev/null -m 2 "http://localhost:$port/api/latest/license" || { tail -20 "$work/backend.log"; fail "backend did not answer within 3 minutes"; }

# With sign-in on nobody may import a licence from here; those specs import their own.
if [ -z "$auth" ]; then
  echo "== licence"
  curl -s -m 30 -X POST -F "file=@$licence" "http://localhost:$port/api/latest/license/import" | grep -q '"isValid":true' \
    || fail "the licence import was refused"
fi

echo "== specs: $*"
cd "$repo/Lighthouse.EndToEndTests" || fail "no Lighthouse.EndToEndTests"
without_screenshots=(--grep-invert @screenshot)
[ -n "${E2E_SCREENSHOTS:-}" ] && without_screenshots=()
LIGHTHOUSEURL="http://localhost:$port/" pnpm exec playwright test "$@" "${without_screenshots[@]}" --reporter=line
finish $?
