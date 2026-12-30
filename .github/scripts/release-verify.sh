#!/usr/bin/env bash
# semantic-release verifyConditions step: refuse to start a release that cannot end well, BEFORE
# anything is analyzed, tagged, committed or published.
set -euo pipefail

# The key is the one-hour key the workflow's Trusted Publishing login got from nuget.org.
if [[ -z "${NUGET_KEY:-}" ]]; then
  {
    echo "NUGET_KEY is empty, so releases are disarmed."
    echo "The workflow's 'Log in to nuget.org' step gave no key: check the Trusted Publishing"
    echo "policy on nuget.org (owner eQuantic, repository core-mapper, workflow release.yml,"
    echo "environment nuget) and the NUGET_USER secret, then re-run the workflow."
  } >&2
  exit 1
fi

# Versions up to 2.2.1 were published by hand, without tags. With no tag to count from,
# semantic-release starts over at 1.0.0, a version nuget.org already has: the push would skip it
# and the run would pass with nothing published.
if ! git describe --tags --match 'v[0-9]*' --abbrev=0 > /dev/null 2>&1; then
  {
    echo "There is no v* tag to count the next version from."
    echo "Tag the commit 2.2.1 was published from, then re-run the workflow:"
    echo "  git push origin 03e47ea803e272472b1222a821149fc085472696:refs/tags/v2.2.1"
  } >&2
  exit 1
fi
