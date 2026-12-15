#!/usr/bin/env node

import { randomUUID } from 'node:crypto';
import { createTransport } from './qa-transport.mjs';
import { parseOptions, numberOption } from './qa-options.mjs';

try {
  const [command, ...args] = process.argv.slice(2);
  const allowed = { enqueue: ['queue', 'run-id', 'timeout'], status: [], cancel: ['run-id'] };
  if (!Object.hasOwn(allowed, command)) { throw new Error('Expected enqueue, status or cancel'); }
  const flags = { enqueue: ['no-prime'], status: ['verbose'], cancel: ['force-release'] };
  const options = parseOptions(args, allowed[command], flags[command]);
  let request;
  if (command === 'enqueue' && options.queue) {
    const timeout = numberOption(options, 'timeout', 120, 1, 3600);
    request = ['attack_enqueue', { queue: options.queue, prime: !options['no-prime'], 'run-id': options['run-id'] ?? randomUUID(), 'deadline-seconds': timeout }];
  } else if (command === 'status') { request = ['attack_status', { 'include-diagnostics': Boolean(options.verbose) }]; }
  else if (command === 'cancel' && options['run-id']) {
    request = ['attack_cancel', { 'run-id': options['run-id'], 'force-release': Boolean(options['force-release']) }];
  }
  else { throw new Error('enqueue requires --queue; cancel requires --run-id from status'); }
  const response = await (await createTransport())(...request);
  console.log(JSON.stringify(response));
  if (command === 'cancel' && response.cleanupPending) { process.exitCode = 1; }
} catch (error) {
  console.error(error.message);
  if (error.response) { console.error(JSON.stringify(error.response)); }
  process.exitCode = 1;
}
