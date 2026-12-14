#!/bin/bash
# Commits the files given with the message given, measured: builds the commit in a worktree of its own, prints how many
# songs it changed against its parent's (of the corpus's 256, the others and the edited songs, --fingerprint-songs), and writes the
# listening questions again there (ListeningQuestionsTest.Write), amending listening.json into the commit where it changed,
# so that the questions' songs are the songs the commit makes (CLAUDE.md), and adds how many songs changed to the
# message, "; 3 of 256 songs changed (5 of 463 others, 2 of 64 edited)", a reason amended in after where one is worth it. Run with
# nothing else building or testing.
#
#   ./commit-measured.sh "The bass's fix (review #12)" Rmg.Core/Composition/Bass.cs Rmg.Tests/Bass/BassTest.cs
#   git add -p Rmg.Core/Composition/Bass.cs && ./commit-measured.sh --staged "The bass's first fix (review #12)"
set -eu
root="$(dirname "$(realpath "$0")")"
cd "$root"
export PATH=$HOME/.dotnet:$PATH
# the listening questions written over the corpus's own songs, whatever offset the shell has set (ListeningQuestionsTest.Write)
export RMG_CORPUS_OFFSET=0
# or, --staged first, what is staged as it is, a hunk of a file another commit takes the rest of (git add -p)
staged=false
if [ "$1" = --staged ]; then staged=true; shift; fi
message=$1; shift
$staged || git add -- "$@"
git commit -q -m "$message"
commit=$(git rev-parse HEAD)
# its worktree on disk, not in /tmp, a small tmpfs other work fills, which ran out under one (6 November 2026)
worktrees=${RMG_WORKTREES:-$HOME/.cache/rmg-worktrees}
mkdir -p "$worktrees"
tree=$(mktemp -d -p "$worktrees")
trap 'git -C "$root" worktree remove --force "$tree/wt" >/dev/null 2>&1 || true; rm -rf "$tree"' EXIT
git worktree add -q --detach "$tree/wt" "$commit~1"
cd "$tree/wt"
build() {
  systemd-run --user --scope --quiet -p MemoryMax=8G -p MemorySwapMax=0 -p AllowedCPUs=0-$(( $(nproc) - 5 )) -- \
    dotnet build "$1" -c Release --nologo -v quiet -p:UseSharedCompilation=false --disable-build-servers 2>&1 | grep -E " error |Error\(s\)" | sort -u
  dotnet build-server shutdown >/dev/null 2>&1 || true
}
# the CLI's build as the checked-out tree targets it, the projects' shared settings or, before them, its own project's,
# which a commit may change, as the parent's .NET does the commit's
cli() { echo "Rmg/bin/Release/$(cat Directory.Build.props Rmg/Rmg.csproj 2>/dev/null | sed -n 's:.*<TargetFramework>\(.*\)</TargetFramework>.*:\1:p' | head -1)/Rmg.dll"; }
# the parent's songs, then the commit's
build Rmg/Rmg.csproj
dotnet "$(cli)" --fingerprint-songs > "$tree/before.txt"
git checkout -q --detach "$commit"
build Rmg.slnx
dotnet "$(cli)" --fingerprint-songs > "$tree/after.txt"
changed() { diff <("$1" "$tree/before.txt") <("$1" "$tree/after.txt") | grep -c '^<' || true; }
corpus() { head -256 "$1"; }
others() { tail -n +257 "$1" | grep -v '^edited/' || true; }
edited() { grep '^edited/' "$1" || true; }
counts="$(changed others) of $(others "$tree/after.txt" | wc -l) others, $(changed edited) of $(edited "$tree/after.txt" | wc -l) edited"
songs="songs changed: $(changed corpus) of 256 corpus ($counts)"
# and the listening questions as its songs have them
"$tree/wt/test.sh" --treenode-filter "/*/*/ListeningQuestionsTest/Write" | grep -E "failed:|succeeded:" | tr -s ' \n' ' '
echo
if git diff --quiet -- Rmg.WebApi/Client/listening.json; then
  echo "the listening questions unchanged"
else
  cp Rmg.WebApi/Client/listening.json "$root/Rmg.WebApi/Client/listening.json"
  cd "$root"
  git add Rmg.WebApi/Client/listening.json
  git commit -q --amend --no-edit
  echo "the listening questions written again, into the commit"
fi
# the songs it changed in its message
git -C "$root" commit -q --amend -m "$(git -C "$root" log -1 --format=%s); $(changed corpus) of 256 songs changed ($counts)"
git -C "$root" log --oneline -1
# last, so that a tail of the output keeps it
echo "$songs"
