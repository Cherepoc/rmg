#!/bin/bash
# The tests in a memory cap of their own, on all the cores but four, as the machine runs other work beside them: the
# suite in 8 GB, four tests at a time, each making its songs on every core, and the corpus keeping songs only in what
# the cap leaves beyond the tests' work (TestCorpus.SongsKept). Run without a cap, the tests count the whole machine's
# memory as theirs. The heap may take 85% of the cap, not the runtime's 75%. The suite in one run took 8.5 minutes in
# 8 GB on 28 cores (peak 7.6 GB), 9.1 in 6 GB, and a namespace at a time 12.8 in 8 GB (6 November 2026); it outgrew 3 GB.
# By 23 December 2026 it took 31 minutes, and 60 on the edited songs (RMG_CORPUS_EDITED=1), past the limit below.
#
#   ./test.sh                                                     # the suite in one run
#   ./test.sh --parts                                             # the suite a namespace at a time, in a smaller cap
#   ./test.sh --treenode-filter "/*/*/SoloTest/*" --output detailed   # one class, its reports included
#   RMG_TEST_MEMORY=3G ./test.sh --parts                          # a smaller cap, which the whole suite outgrew
#   RMG_CORPUS_OFFSET=1000000 ./test.sh                           # other songs; without it, the whole suite on the day's
#   RMG_CORPUS_OFFSET=0 ./test.sh                                 # the songs every calibration was measured on
#   RMG_TEST_PARALLEL=3 ./test.sh                                 # three tests at a time, its peak further under the cap
#   RMG_TEST_TIMEOUT=90m ./test.sh                                # a longer limit than 40 minutes a run
#   ./test.sh --page                                              # the page's tests (Rmg.Tests.Page), some 4 minutes
#   ./test.sh --against before.txt [args]                         # as without it, then the failures not in an earlier run's output, failing only on those (not with --parts)
#
# Built first: dotnet build Rmg.slnx -c Release -p:UseSharedCompilation=false --disable-build-servers (or ./test.sh --build [args] to build the tests, capped too, then run them as without it: the whole suite where no filter follows).
set -eu
cd "$(dirname "$(realpath "$0")")"
export PATH=$HOME/.dotnet:$PATH DOTNET_GCHeapHardLimitPercent=0x55
# the run, then what fails in it and not in an earlier one's output, by name with its arguments, without its time; a run
# with no summary, past its limit or killed, fails too
if [ "${1:-}" = --against ]; then
  known=${2:?the output of an earlier run}
  grep -q '^ *total: ' "$known" || { echo "$known holds no finished run" >&2; exit 2; }
  shift 2
  failures() { grep '^failed ' "$1" | sed -E 's/ \([0-9hms ]+\)$//' | sort -u || true; }
  output=$(mktemp -p "$HOME/.cache")
  trap 'rm -f "$output"' EXIT
  "./$(basename "$0")" "$@" 2>&1 | tee "$output"
  grep -q '^ *total: ' "$output" || { echo "no summary: past its limit or killed (journalctl --user | grep oom)"; exit 1; }
  new=$(comm -13 <(failures "$known") <(failures "$output"))
  echo "failures not in $known: ${new:-none}"
  [ -z "$new" ]
  exit
fi
memory=${RMG_TEST_MEMORY:-8G}
cpus=0-$(( $(nproc) - 5 ))
# a run, or a namespace's, stopped past its limit, as a test caught in a loop once sat 8.5 hours with nothing printed
# (6 November 2026)
limit=${RMG_TEST_TIMEOUT:-40m}
if [ "${1:-}" = --build ]; then
  shift
  systemd-run --user --scope --quiet -p MemoryMax=$memory -p MemorySwapMax=0 -p AllowedCPUs=$cpus -- \
    dotnet build Rmg.Tests -c Release --nologo -v quiet -p:UseSharedCompilation=false --disable-build-servers
  # no compiler or MSBuild node left idle beside the suite: on 3 November 2026 theirs, some 1.2 GB, ran the machine out
  dotnet build-server shutdown >/dev/null 2>&1 || true
fi
# the whole suite on the day's songs where no offset is given, days since 1970 times a million, so that the rules meet
# songs they were never tuned on each day and a failure is found the day it is made (review #236; every review's run at
# offset 0 passed while the other offsets failed 98 times, 27 November 2026); a class or a test filtered stays at the
# songs every calibration and report was measured on, 0, so that its numbers compare from one day to the next. A
# failure at the day's offset is rerun with RMG_CORPUS_OFFSET set to it, and checked against the committed code there.
if [ -z "${RMG_CORPUS_OFFSET:-}" ] && [ "${1:-}" != --page ] && ! printf '%s\n' "$@" | grep -q -e '^--treenode-filter' -e '^--filter'; then
  export RMG_CORPUS_OFFSET=$(( $(date -u +%s) / 86400 * 1000000 ))
  echo "the day's songs: RMG_CORPUS_OFFSET=$RMG_CORPUS_OFFSET"
fi
run() { exec systemd-run --user --scope --quiet -p MemoryMax=$memory -p MemorySwapMax=0 -p AllowedCPUs=$cpus -- timeout --verbose "$limit" "$@"; }
# the page's tests, the server and the browser among them, peak at some 1.6 GB, as many at a time as they set (Parallelism)
if [ "${1:-}" = --page ]; then
  shift
  run dotnet run --project Rmg.Tests.Page -c Release --no-build -- "$@"
fi
# the suite a namespace at a time, each in a cap of its own, as the whole of it outgrew 3 GB on 5 November 2026 (its peak
# 3 GB, killed three times) while no namespace peaks over 2.8: the failures and the totals printed, failing where any fails
if [ "${1:-}" = --parts ]; then
  shift
  namespaces=$(grep -rl --include='*.cs' '\[Test\]' Rmg.Tests | grep -v -e /bin/ -e /obj/ | xargs grep -h '^namespace ' | sed 's/namespace \(.*\);/\1/' | sort -u)
  total=0 failing=""
  for namespace in $namespaces; do
    output=$(systemd-run --user --scope --quiet -p MemoryMax=$memory -p MemorySwapMax=0 -p AllowedCPUs=$cpus -- timeout --verbose "$limit" \
      dotnet run --project Rmg.Tests -c Release --no-build -- --maximum-parallel-tests "${RMG_TEST_PARALLEL:-4}" --treenode-filter "/*/$namespace/*/*" "$@" 2>&1) || true
    count=$(echo "$output" | sed -n 's/^ *total: //p' | tail -1)
    if ! echo "$output" | grep -q '^ *failed: 0$'; then
      failing="$failing $namespace"
      echo "$output" | grep -E '^failed |AssertionException|Exception:' | head -20
      [ -n "$count" ] || echo "$namespace: no summary, past its limit ($limit) or killed (journalctl --user | grep oom)"
    fi
    total=$((total + ${count:-0}))
  done
  echo "$total tests in $(echo "$namespaces" | wc -w) namespaces${failing:+, failing in:$failing}"
  [ -z "$failing" ]
  exit
fi
# four tests at a time, or as many as RMG_TEST_PARALLEL says, fewer where the suite's peak nears the cap
run dotnet run --project Rmg.Tests -c Release --no-build -- --maximum-parallel-tests "${RMG_TEST_PARALLEL:-4}" "$@"
