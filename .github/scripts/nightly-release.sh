#!/usr/bin/env bash
# Tags main and starts the Android release if the app changed since the last Play upload.
# Needs gh (GH_TOKEN), a full clone and GITHUB_REPOSITORY. DRY_RUN=true only reports.
set -euo pipefail

api="repos/$GITHUB_REPOSITORY"
workflow=release-android.yml
head=$(git rev-parse origin/main)

finish() { echo "$1"; exit 0; }

# Successful release runs, newest first, as "run_id commit".
runs=$(gh api "$api/actions/workflows/$workflow/runs?status=success&per_page=50" \
  --jq '.workflow_runs[] | "\(.id) \(.head_sha)"')

last=""
while read -r id sha; do
  [ -n "$id" ] || continue
  # A run can succeed without uploading, so look at the upload step itself.
  uploaded=$(gh api "$api/actions/runs/$id/jobs" \
    --jq '[.jobs[].steps[] | select(.name | startswith("Upload to Google Play")) | select(.conclusion == "success")] | length')
  if [ "$uploaded" -gt 0 ]; then last=$sha; break; fi
done <<< "$runs"

# Only these folders end up in the app.
if [ -n "$last" ] && git diff --quiet "$last" "$head" -- Assets Packages ProjectSettings; then
  finish "No app changes since the last upload (${last:0:7})."
fi

active=$(gh api "$api/actions/workflows/$workflow/runs?per_page=20" \
  --jq '[.workflow_runs[] | select(.status != "completed")] | length')
[ "$active" -eq 0 ] || finish "A release is already running."

tested=$(gh api "$api/commits/$head/check-runs?check_name=Unity%20tests" \
  --jq '[.check_runs[] | select(.conclusion == "success")] | length')
if [ "$tested" -eq 0 ]; then
  echo "::error::Tests have not passed on ${head:0:7}, so nothing was released."
  exit 1
fi

# Reuse the tag if an earlier attempt already tagged this commit.
tag=$(git tag --points-at "$head" --list 'v*.*.*' | sort -V | tail -1)
new_tag=false
if [ -z "$tag" ]; then
  # The highest version used so far, by tag or by a manual run's artifact.
  latest=$({
    git tag --list 'v*.*.*' | sed 's/^v//'
    gh api "$api/actions/artifacts?per_page=100" \
      --jq '.artifacts[].name | select(startswith("android-aab-")) | split("-")[2]'
  } | grep -E '^[0-9]+\.[0-9]+\.[0-9]+$' | sort -V | tail -1 || true)
  IFS=. read -r major minor patch <<< "${latest:-1.0.0}"
  tag="v$((10#$major)).$((10#$minor)).$((10#$patch + 1))"
  new_tag=true
fi

echo "Last upload: ${last:-none}. Releasing ${head:0:7} as $tag."
[ "${DRY_RUN:-false}" != true ] || finish "Dry run: nothing tagged or started."

if [ "$new_tag" = true ]; then
  gh api "$api/git/refs" -f ref="refs/tags/$tag" -f sha="$head" > /dev/null
fi
# A tag made with the workflow token does not trigger workflows, so start the release directly.
gh workflow run "$workflow" --repo "$GITHUB_REPOSITORY" --ref "$tag" -f version="${tag#v}" -f upload=true
