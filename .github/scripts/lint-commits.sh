#!/usr/bin/env bash
# lint-commits.sh <rev-range> [pr-title]
set -euo pipefail

subject='^((feat|fix|refactor|perf|test|docs|style|build|ci|chore)(\([a-z0-9-]+\))?!?|merge): [^A-Z ].*[^.]$'
fail=0

check_subject() {
  if ! [[ $2 =~ $subject ]] || (( ${#2} > 72 )); then
    echo "$1: want 'type(scope): summary', lowercase, no full stop, 72 characters at most: $2"
    fail=1
  fi
}

for sha in $(git rev-list --perl-regexp --author='^(?!dependabot\[bot\])' "$1"); do
  check_subject "${sha:0:7}" "$(git log -1 --format=%s "$sha")"
  if git log -1 --format=%B "$sha" | grep -qiE 'co-authored-by:.*(claude|copilot|cursor|codex|anthropic|openai)|generated with'; then
    echo "${sha:0:7}: no AI attribution in commits"
    fail=1
  fi
done

if [[ -n ${2:-} ]]; then check_subject "pull request title" "$2"; fi

exit $fail
