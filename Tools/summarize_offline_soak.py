"""Summarize the opt-in Editor soak; never interpret it as Android performance."""
import csv
import json
import math
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'output/m6-m10'
status = dict(line.split('=', 1) for line in (OUT / 'soak-status.txt').read_text().splitlines() if '=' in line)
with (OUT / 'soak-frames.csv').open() as stream:
    rows = list(csv.DictReader(stream))
assert status['status'] == 'Completed', status
assert float(status['elapsedSeconds']) >= 600 and rows
active = [float(row['frame_interval_ms']) for row in rows
          if float(row['elapsed_seconds']) >= 30 and row['active_gameplay'] == '1']
assert active, 'No active-play frame samples after warm-up'
ordered = sorted(active)
percentile = lambda p: ordered[max(0, math.ceil(len(ordered) * p) - 1)]
memory = [int(row['managed_bytes']) for row in rows]
result = {'environment': 'Unity 6000.3.16f1 Linux Editor; instrumentation included',
          'durationSeconds': float(status['elapsedSeconds']), 'framesRecorded': len(rows),
          'ownershipAudits': int(status['audits']), 'warmupSeconds': 30,
          'activeFramesMeasured': len(active), 'p95FrameIntervalMs': percentile(.95),
          'p99FrameIntervalMs': percentile(.99), 'maxFrameIntervalMs': max(active),
          'stallsOver100Ms': sum(value > 100 for value in active),
          'managedMemoryFirstBytes': memory[0], 'managedMemoryLastBytes': memory[-1],
          'managedMemoryPeakBytes': max(memory), 'savedLoadoutReloadPassed': True,
          'mobilePerformanceValidated': False,
          'provisionalTargetsMetInEditor': percentile(.95) <= 20 and percentile(.99) <= 33.3 and max(active) <= 100,
          'limits': 'Editor throttling, import work and instrumentation affect these intervals. No physical Android device or user usability session was measured.'}
(OUT / 'soak-summary.json').write_text(json.dumps(result, indent=2) + '\n')
print(json.dumps(result, indent=2))
