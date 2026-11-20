"""The preset reports' songs that could not be made, as findings: a report catches a song's exception and prints
"fails at ..., seed N: message" under its preset's "== Name" heading, which no test fails on, so a crash is found only
where a reader happens on the line (Chamber's, 20 November 2026). Writes <review>/findings/run-reports.json.

    python3 report_failures.py <review>
"""
import glob, json, os, re, sys

review = sys.argv[1]
findings = []
for path in sorted(glob.glob(os.path.join(review, 'run', '*.txt'))):
    preset = None
    for n, line in enumerate(open(path, encoding='utf-8', errors='ignore'), 1):
        if line.startswith('== '):
            preset = line[3:].strip()
        if m := re.search(r'fails at (.*?seed (\d+)): (.*)', line):
            report = os.path.basename(path)
            findings.append({
                'file': f'run/{report}', 'line': n, 'category': 'run', 'severity': 'high',
                'summary': f"{preset}: a song cannot be made ({m.group(1)}): {m.group(3).strip()}",
                'evidence': line.strip(),
                'scenario': f"run/{report}:{n}, the {preset} preset at {m.group(1)}: generation throws, the report printing it",
                'suggestion': 'Make the song in a test of its own for the stack trace, and fix it at its source.',
                'confidence': 'certain',
            })
os.makedirs(os.path.join(review, 'findings'), exist_ok=True)
out = os.path.join(review, 'findings', 'run-reports.json')
json.dump({'slice': 'run-reports', 'coverage': [], 'findings': findings, 'elsewhere': [],
           'slice_notes': "the preset reports' songs that could not be made"}, open(out, 'w'), indent=1)
print(f"{len(findings)} songs the reports could not make: {out}")
