#!/usr/bin/env bash
# AiFactory end-to-end trial script.
#
# Walks the full delivery loop against a running API:
#   1. Create app idea
#   2. Create phase 1 (PM)
#   3. Coder submits build
#   4. QA submits a failing review (NeedsFix path)
#   5. Coder fix-done
#   6. QA submits a passing review (QaPassed path)
#   7. PM advances phase
#   8. PM enqueues phase 2
#   9. List transitions
#
# Usage:
#   API_BASE=https://localhost:7044 \
#   TOKEN=<keycloak-jwt> \
#   ./scripts/ai-trial.sh

set -euo pipefail

API_BASE="${API_BASE:-https://localhost:7044}"
TOKEN="${TOKEN:?Set TOKEN to a Keycloak JWT with Admin role}"
CURL_OPTS=(-sS -k -H "Authorization: Bearer ${TOKEN}" -H "Content-Type: application/json")
IDEM() { printf 'trial-%s-%s' "$1" "$(date +%s%N)"; }
JQ() { jq -r "$1"; }

echo "== Step 1: create app idea"
APP_RESPONSE=$(curl "${CURL_OPTS[@]}" \
  -H "Idempotency-Key: $(IDEM app)" \
  -X POST "${API_BASE}/api/orchestration/apps" \
  -d '{"name":"Trial App","generalIdea":"'"$(printf 'A %.0s' {1..260})"'"}')
APP_ID=$(echo "${APP_RESPONSE}" | JQ '.id')
echo "App id: ${APP_ID}"

echo "== Step 2: create phase 1"
PHASE_RESPONSE=$(curl "${CURL_OPTS[@]}" \
  -H "Idempotency-Key: $(IDEM phase)" \
  -X POST "${API_BASE}/api/orchestration/phases" \
  -d "{\"appIdeaId\":\"${APP_ID}\",\"phaseNumber\":1,\"title\":\"Phase 1\",\"pmPlan\":\"Trial plan\"}")
PHASE_ID=$(echo "${PHASE_RESPONSE}" | JQ '.id')
echo "Phase id: ${PHASE_ID}"

echo "== Step 3: coder submits build"
curl "${CURL_OPTS[@]}" \
  -X POST "${API_BASE}/api/orchestration/phases/${PHASE_ID}/coder-submit" \
  -d "{\"buildSummary\":\"Built\",\"buildPassed\":true,\"idempotencyKey\":\"$(IDEM build)\"}" >/dev/null

echo "== Step 4: QA fails the review (NeedsFix path)"
FAIL_REVIEW=$(curl "${CURL_OPTS[@]}" \
  -X POST "${API_BASE}/api/orchestration/phases/${PHASE_ID}/qa-review" \
  -d "{\"score\":60,\"findings\":\"Bug remains\",\"idempotencyKey\":\"$(IDEM qa-fail)\"}")
echo "Status after failing QA: $(echo "${FAIL_REVIEW}" | JQ '.status') / NeedsFixBy=$(echo "${FAIL_REVIEW}" | JQ '.needsFixBy')"

echo "== Step 5: coder fix-done"
curl "${CURL_OPTS[@]}" \
  -X POST "${API_BASE}/api/orchestration/phases/${PHASE_ID}/fix-done" \
  -d "{\"fixedBy\":\"Coder\",\"fixSummary\":\"Patched\",\"idempotencyKey\":\"$(IDEM fix)\"}" >/dev/null

echo "== Step 6: QA passes the review"
PASS_REVIEW=$(curl "${CURL_OPTS[@]}" \
  -X POST "${API_BASE}/api/orchestration/phases/${PHASE_ID}/qa-review" \
  -d "{\"score\":95,\"findings\":\"All good\",\"idempotencyKey\":\"$(IDEM qa-pass)\"}")
echo "Status after passing QA: $(echo "${PASS_REVIEW}" | JQ '.status')"

echo "== Step 7: PM advances phase"
ADV=$(curl "${CURL_OPTS[@]}" \
  -H "Idempotency-Key: $(IDEM advance)" \
  -X POST "${API_BASE}/api/orchestration/phases/${PHASE_ID}/advance" \
  -d '{}')
echo "Advanced status: $(echo "${ADV}" | JQ '.status')"

echo "== Step 8: enqueue phase 2"
NEXT=$(curl "${CURL_OPTS[@]}" \
  -X POST "${API_BASE}/api/orchestration/apps/${APP_ID}/enqueue-next-phase" \
  -d "{\"title\":\"Phase 2\",\"pmPlan\":\"Next plan\",\"idempotencyKey\":\"$(IDEM next)\"}")
echo "Next phase: $(echo "${NEXT}" | JQ '.id') / status=$(echo "${NEXT}" | JQ '.status')"

echo "== Step 9: list transitions"
curl "${CURL_OPTS[@]}" "${API_BASE}/api/orchestration/phases/${PHASE_ID}/transitions" | jq

echo "Trial complete."
