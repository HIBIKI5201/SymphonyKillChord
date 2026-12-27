import assert from 'node:assert/strict';
import { mkdtempSync, readFileSync, rmSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import test from 'node:test';
import { collectQaProvenance, evaluateExpectations, runAging } from '../../../.agents/skills/skc-ai-debug-attack-queue/scripts/qa-aging.mjs';
import { parseExpectations } from '../../../.agents/skills/skc-ai-debug-attack-queue/scripts/qa-options.mjs';

test('expectations separate met, not met and missing values', () => {
  const snapshot = { isPlaying: true, sections: { player: { available: true, value: { health: 80, name: 'Symphony' } }, mission: { available: false } } };
  const conditions = parseExpectations(
    'isPlaying==true, sections.player.value.health>=100,sections.player.value.name==Symphony,sections.mission.value.isFinished==true,sections.player.value.name>1');
  assert.deepEqual(
    evaluateExpectations(conditions, snapshot).map(({ actual, result }) => [actual, result]),
    [[true, 'Met'], [80, 'NotMet'], ['Symphony', 'Met'], [null, 'Missing'], ['Symphony', 'NotMet']]);
  assert.deepEqual(parseExpectations(undefined), []);
});

test('parseExpectations rejects malformed conditions', () => {
  for (const text of ['health', '==1', 'health>=many', 'a==1,']) {
    assert.throws(() => parseExpectations(text), /--expect/);
  }
});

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
    const result = await runAging(fakeCall, { seconds: 0, repeat: 1, queue: '', qa: 'CBT:1-1', signal: controller.signal,
      expectations: parseExpectations('sections.scene.value.name==Stage_01,sections.mission.value.isFinished==true') }, tempRoot);
    assert.equal(stopCalled, true);
    const summary = JSON.parse(readFileSync(join(result.directory, 'summary.json'), 'utf8'));
    assert.equal(summary.evidenceKind, 'assisted-editor');
    assert.equal(summary.scene, 'Stage_01');
    assert.equal(summary.qaVerdict, 'Unverified');
    assert.deepEqual(summary.expectations.map(({ result: outcome }) => outcome), ['Met', 'Missing']);
    assert.equal('gitSha' in summary, true);
    assert.equal('isDirty' in summary, true);
    assert.equal('specRevision' in summary, true);
  } finally {
    rmSync(tempRoot, { recursive: true, force: true });
  }
});
