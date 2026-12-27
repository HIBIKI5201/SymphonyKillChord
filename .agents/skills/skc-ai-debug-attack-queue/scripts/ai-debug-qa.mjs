#!/usr/bin/env node
import { createTransport } from './qa-transport.mjs';
import { parseOptions, numberOption, parseExpectations, stateRequests } from './qa-options.mjs';
import { runAging } from './qa-aging.mjs';

try {
  const [command, ...args] = process.argv.slice(2);
  const allowed = {
    snapshot: [], button: ['id', 'path'], run: ['seconds', 'repeat', 'queue', 'qa', 'expect'],
    'monitor-start': ['run-id', 'seconds'], 'monitor-status': [], 'monitor-stop': ['run-id'],
    state: ['player-invincible', 'enemy-invincible', 'player-health', 'player-barrier', 'player-attack-multiplier'],
  };
  if (!Object.hasOwn(allowed, command)) {
    throw new Error('Usage: ai-debug-qa.mjs snapshot [--no-ui] | button --id ENTITY_ID --path PATH | run --qa CBT:12-3 [--seconds 900] [--queue green:4,orange:8] [--repeat 1000] [--expect PATH==VALUE,PATH>=N] | monitor-start --run-id UUID [--seconds 900] | monitor-status | monitor-stop --run-id UUID | state [--clear] [--player-invincible on|off] [--enemy-invincible on|off] [--player-health N] [--player-barrier N] [--player-attack-multiplier N]');
  }
  const options = parseOptions(args, allowed[command], { snapshot: ['no-ui'], state: ['clear'] }[command] ?? []);
  let request;
  if (command === 'snapshot') { request = ['snapshot', { 'include-ui': !options['no-ui'] }]; }
  if (command === 'button') {
    // Unity 6.7 以降のボタンIDは 64bit の EntityId。JSONの数値では精度が落ちるため10進の文字列で渡す。
    const id = String(options.id ?? '');
    if (!/^\d{1,20}$/.test(id)) { throw new Error('button requires --id ENTITY_ID (decimal entityId from a fresh snapshot)'); }
    if (!options.path) { throw new Error('button requires --path from a fresh snapshot'); }
    request = ['button', { id, path: options.path }];
  }
  if (command === 'monitor-status') { request = ['monitor_status']; }
  if (command === 'monitor-start' || command === 'monitor-stop') {
    if (!options['run-id']) { throw new Error('--run-id UUID is required'); }
    request = command === 'monitor-start'
      ? ['monitor_start', { 'run-id': options['run-id'], 'duration-seconds': numberOption(options, 'seconds', 900, 1, 3600) }]
      : ['monitor_stop', { 'run-id': options['run-id'] }];
  }
  let result;
  if (command === 'run') {
    if (!/^(?:CBT|PC):\d+-\d+$/.test(options.qa ?? '')) { throw new Error('--qa must identify a sheet item, e.g. CBT:12-3 or PC:6-3'); }
    const seconds = numberOption(options, 'seconds', 900, 1, 3600);
    const repeat = numberOption(options, 'repeat', 1000, 1, 1000, true);
    const expectations = parseExpectations(options.expect);
    const controller = new AbortController();
    const stop = () => controller.abort();
    process.on('SIGINT', stop); process.on('SIGTERM', stop);
    try { result = await runAging(await createTransport(), { ...options, seconds, repeat, expectations, signal: controller.signal }); }
    finally { process.off('SIGINT', stop); process.off('SIGTERM', stop); }
    if (result.state === 'Failed' || result.state === 'Cancelled' || result.cleanupErrors.length
      || result.expectations.some(({ result: outcome }) => outcome !== 'Met')) { process.exitCode = 1; }
  } else if (command === 'state') {
    // 1つでも値が不正なら、何も付与せずに終える。
    const requests = stateRequests(options);
    const call = await createTransport();
    for (const request of requests) { result = await call(...request); }
  } else { result = await (await createTransport())(...request); }
  console.log(JSON.stringify(result));
} catch (error) { console.error(error.message); process.exitCode = 1; }
