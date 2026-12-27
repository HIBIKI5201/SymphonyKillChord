import { execFile } from 'node:child_process';
import { randomUUID } from 'node:crypto';
import { appendFile, mkdir, open, unlink, writeFile } from 'node:fs/promises';
import { join } from 'node:path';
import { performance } from 'node:perf_hooks';
import { promisify } from 'node:util';

const execFileAsync = promisify(execFile);

/** Git コマンドを安全に実行し、失敗時は null を返す。 */
async function readGitValue(args, cwd) {
  try {
    const { stdout } = await execFileAsync('git', args, { cwd, windowsHide: true });
    return stdout.trim();
  } catch {
    return null;
  }
}

/** 証跡サマリーに紐づけるリポジトリ版・仕様書版・作業状態（絶対パス非公開）を収集する。 */
export async function collectQaProvenance(root = process.cwd(), snapshot = null) {
  const gitSha = await readGitValue(['rev-parse', 'HEAD'], root);
  const statusText = await readGitValue(['status', '--porcelain'], root);
  const isDirty = statusText === null ? null : statusText.length > 0;
  const specRevision = await readGitValue(['-C', join(root, 'Docs/NotionSpecifications'), 'log', '-1', '--format=%H %cI'], root);
  const scene = snapshot?.sections?.scene?.available ? (snapshot.sections.scene.value?.name ?? snapshot.sections.scene.value?.sceneName ?? null) : (snapshot?.sceneName ?? null);
  return {
    gitSha,
    isDirty,
    specRevision: specRevision || null,
    scene: scene || null,
    evidenceKind: 'assisted-editor',
  };
}

/**
 * 最後のスナップショットを期待値と比べる。値が取れなかった条件は、不一致と分けて Missing にする。
 * 結果は条件の成否だけを表し、QAシートの合否（qaVerdict）は変えない。
 */
export function evaluateExpectations(expectations, snapshot) {
  return expectations.map(expectation => {
    const { path, operator, expected } = expectation;
    const actual = path.split('.').reduce(
      (value, key) => (value !== null && typeof value === 'object' && Object.hasOwn(value, key) ? value[key] : undefined),
      snapshot);
    if (actual === undefined || actual === null) { return { ...expectation, actual: null, result: 'Missing' }; }
    const isComparable = typeof actual === 'number';
    const isMet = {
      '==': () => actual === expected,
      '!=': () => actual !== expected,
      '>=': () => isComparable && actual >= expected,
      '<=': () => isComparable && actual <= expected,
      '>': () => isComparable && actual > expected,
      '<': () => isComparable && actual < expected,
    }[operator]();
    return { ...expectation, actual, result: isMet ? 'Met' : 'NotMet' };
  });
}

/** 有限の観測と攻撃列の反復を行い、項目IDに結び付いた証跡を追記保存する。 */
export async function runAging(call, { seconds, repeat, queue, qa, signal, expectations = [] }, root = process.cwd()) {
  const runId = randomUUID();
  const directory = join(root, '.ai-debug-qa/runs', runId);
  await mkdir(directory, { recursive: true });
  const lockPath = join(root, '.ai-debug-qa/session.lock');
  const lock = await open(lockPath, 'wx');
  try { await lock.writeFile(JSON.stringify({ runId, pid: process.pid, directory })); }
  finally { await lock.close(); }
  const journal = join(directory, 'observations.jsonl');
  const provenance = await collectQaProvenance(root, null);
  const summary = { schemaVersion: 1, runId, qa, queue, seconds, repeat, environment: 'UnityEditor',
    ...provenance, state: 'Running', qaVerdict: 'Unverified', completedQueues: 0, cleanupErrors: [],
    expectations };
  let attackId, monitorOwned = false, monitor, snapshot;
  const start = performance.now();
  let observationStart = start;
  const record = async data => appendFile(journal, JSON.stringify({ capturedAtUtc: new Date().toISOString(), ...data }) + '\n', 'utf8');
  try {
    await writeFile(join(directory, 'request.json'), JSON.stringify(summary, null, 2), 'utf8');
    if (signal.aborted) { throw new Error('Cancelled before observation'); }
    snapshot = await call('snapshot');
    await record({ snapshot });
    if (!summary.scene) {
      const resolvedScene = snapshot?.sections?.scene?.available ? (snapshot.sections.scene.value?.name ?? snapshot.sections.scene.value?.sceneName ?? null) : (snapshot?.sceneName ?? null);
      if (resolvedScene) { summary.scene = resolvedScene; }
    }
    if (!snapshot.isPlaying || snapshot.isEditorPaused) { throw new Error('An unpaused PlayMode session is required'); }
    const activeQueue = await call('attack_status');
    if (activeQueue.state === 'Waiting') { throw new Error('An attack queue is already running'); }
    // 開始応答が失われても、finallyで自分のIDだけを停止する。
    monitorOwned = true;
    monitor = await call('monitor_start', { 'run-id': runId, 'duration-seconds': seconds });
    observationStart = performance.now();
    while (!signal.aborted && performance.now() - observationStart < seconds * 1000) {
      monitor = await call('monitor_status');
      snapshot = await call('snapshot', { 'include-ui': false });
      await record({ monitor, snapshot });
      if (monitor.runId !== runId) { throw new Error('Monitor session changed'); }
      if (monitor.errors > 0) { throw new Error('Unity reported an error; see observations.jsonl'); }
      if (monitor.state === 'Completed') { summary.state = 'DurationReached'; break; }
      if (monitor.state !== 'Running' || !snapshot.isPlaying) { throw new Error('Observation interrupted'); }
      if (queue) {
        if (snapshot.sections.mission.available && snapshot.sections.mission.value.isFinished) {
          summary.state = 'ScenarioEnded'; break;
        }
        if (attackId) {
          const attack = await call('attack_status');
          await record({ attack });
          if (attack.runId !== attackId) { throw new Error('Attack queue session changed'); }
          if (attack.state === 'Completed') { summary.completedQueues++; attackId = undefined; }
          else if (attack.state !== 'Waiting') { throw new Error(`Attack queue ${attack.state}`); }
        }
        if (!attackId) {
          if (summary.completedQueues >= repeat) { summary.state = 'RepeatLimitReached'; break; }
          if (signal.aborted) { break; }
          attackId = randomUUID();
          const remaining = Math.max(1, Math.min(120, seconds - (performance.now() - observationStart) / 1000));
          const attack = await call('attack_enqueue', { queue, prime: true, 'run-id': attackId, 'deadline-seconds': remaining.toFixed(3) });
          await record({ attack });
        }
      }
      await new Promise(resolve => {
        const finish = () => { clearTimeout(timer); signal.removeEventListener('abort', finish); resolve(); };
        const timer = setTimeout(finish, 1000);
        signal.addEventListener('abort', finish, { once: true });
        if (signal.aborted) { finish(); }
      });
    }
    if (summary.state === 'Running') { summary.state = signal.aborted ? 'Cancelled' : 'DurationReached'; }
  } catch (error) {
    summary.state = signal.aborted ? 'Cancelled' : 'Failed'; summary.error = error.message;
    try { await record({ failure: error.response ?? error.message }); }
    catch (writeError) { summary.cleanupErrors.push(writeError.message); }
  } finally {
    for (const [name, id] of [
      attackId && ['attack_cancel', attackId],
      monitorOwned && ['monitor_stop', runId],
    ].filter(Boolean)) {
      try {
        const response = await call(name, { 'run-id': id });
        if (name === 'monitor_stop') { monitor = response; }
        await record({ cleanup: response });
        if (response.cleanupPending) {
          const release = await call('attack_status');
          await record({ cleanup: release });
          if (release.runId !== attackId || release.cleanupPending) {
            throw new Error('Attack release not confirmed; resume gameplay or run cancel --force-release, then inspect queue status');
          }
        }
      }
      catch (error) { summary.cleanupErrors.push(error.message); }
    }
    if (monitorOwned) {
      try { snapshot = await call('snapshot'); await record({ finalSnapshot: snapshot }); }
      catch (error) { summary.cleanupErrors.push(error.message); }
    }
    if (monitor?.errors > 0) { summary.state = 'Failed'; summary.error ??= 'Unity reported an error'; }
    summary.elapsedSeconds = (performance.now() - start) / 1000;
    summary.lastMonitor = monitor;
    summary.lastSnapshot = snapshot;
    summary.expectations = evaluateExpectations(expectations, snapshot);
    try { await writeFile(join(directory, 'summary.json'), JSON.stringify(summary, null, 2), 'utf8'); }
    finally { await unlink(lockPath); }
  }
  return { ...summary, directory };
}
