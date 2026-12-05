import assert from 'node:assert/strict';
import { mkdtempSync, readFileSync, rmSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import test from 'node:test';
import { collectQaProvenance, runAging } from '../../../.agents/skills/skc-ai-debug-attack-queue/scripts/qa-aging.mjs';

test('collectQaProvenance returns git metadata without absolute local paths', async () => {
  const repoRoot = process.cwd();
  const snapshot = {
    sections: {
      scene: { available: true, value: { name: 'InGame' } },
    },
  };
  const provenance = await collectQaProvenance(repoRoot, snapshot);
  assert.match(provenance.gitSha, /^[0-9a-f]{40}$/);
  assert.equal(typeof provenance.isDirty, 'boolean');
  assert.equal(provenance.scene, 'InGame');
  assert.equal(provenance.evidenceKind, 'assisted-editor');
  assert.equal(JSON.stringify(provenance).includes('C:\\'), false);
});

test('runAging writes provenance fields into summary.json', async () => {
  const tempRoot = mkdtempSync(join(tmpdir(), 'skc-qa-aging-'));
  try {
    let stopCalled = false;
    const fakeCall = async (expr) => {
      if (expr.startsWith('AIDebugQaApi.GetSnapshotJson')) {
        return { isPlaying: true, isEditorPaused: false, sections: { scene: { available: true, value: { name: 'Stage_01' } }, mission: { available: false } } };
      }
      if (expr === 'AIDebugAttackQueue.GetStatusJson()') {
        return { state: 'Idle' };
      }
      if (expr.startsWith('AIDebugQaMonitor.Start')) {
        const runId = expr.match(/"([^"]+)"/)[1];
        return { runId, state: 'Completed', errors: 0 };
      }
      if (expr === 'AIDebugQaMonitor.GetStatusJson()') {
        return { runId: 'mismatch-not-reached', state: 'Completed', errors: 0 };
      }
      if (expr.startsWith('AIDebugQaMonitor.Stop')) {
        stopCalled = true;
        return { state: 'Stopped', errors: 0 };
      }
      throw new Error(`Unexpected call: ${expr}`);
    };

    const controller = new AbortController();
    const result = await runAging(fakeCall, { seconds: 0, repeat: 1, queue: '', qa: 'CBT:1-1', signal: controller.signal }, tempRoot);
    assert.equal(stopCalled, true);
    const summary = JSON.parse(readFileSync(join(result.directory, 'summary.json'), 'utf8'));
    assert.equal(summary.evidenceKind, 'assisted-editor');
    assert.equal(summary.scene, 'Stage_01');
    assert.equal('gitSha' in summary, true);
    assert.equal('isDirty' in summary, true);
    assert.equal('specRevision' in summary, true);
  } finally {
    rmSync(tempRoot, { recursive: true, force: true });
  }
});
