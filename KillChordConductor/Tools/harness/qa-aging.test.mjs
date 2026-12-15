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
    const fakeCall = async (name, options) => {
      if (name === 'snapshot') {
        return { isPlaying: true, isEditorPaused: false, sections: { scene: { available: true, value: { name: 'Stage_01' } }, mission: { available: false } } };
      }
      if (name === 'attack_status') {
        return { state: 'Idle' };
      }
      if (name === 'monitor_start') {
        return { runId: options['run-id'], state: 'Completed', errors: 0 };
      }
      if (name === 'monitor_status') {
        return { runId: 'mismatch-not-reached', state: 'Completed', errors: 0 };
      }
      if (name === 'monitor_stop') {
        stopCalled = true;
        return { state: 'Stopped', errors: 0 };
      }
      throw new Error(`Unexpected call: ${name}`);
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
