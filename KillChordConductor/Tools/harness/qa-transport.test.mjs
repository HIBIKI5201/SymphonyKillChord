// qa-transport.mjs の引数の組み立てと応答の読み取りのテスト。Unity は使わない。
import assert from 'node:assert/strict';
import { join } from 'node:path';
import test from 'node:test';
import { stateRequests } from '../../../.agents/skills/skc-ai-debug-attack-queue/scripts/qa-options.mjs';
import { buildArguments, decodeResponse } from '../../../.agents/skills/skc-ai-debug-attack-queue/scripts/qa-transport.mjs';

test('専用コマンドの引数を組み立て、値を加工せずに渡す', () => {
  const root = join('repo', 'KillChordUnity');
  assert.deepEqual(buildArguments(root, 'button', { id: '4294967298', path: 'Canvas/"開始" $(x)', skipped: undefined }), [
    'command', 'skc_qa', 'button', '--format', 'json', '--project-path', root, '--',
    '--id', '4294967298', '--path', 'Canvas/"開始" $(x)', '--expected-assets-path', 'repo/KillChordUnity/Assets',
  ]);
  assert.deepEqual(buildArguments(root, 'snapshot', { 'include-ui': false }).slice(8, 10), ['--include-ui', 'false']);
});

test('文字列で包まれた応答 JSON を読み、拒否は応答付きの例外にする', () => {
  const status = { success: true, state: 'Idle' };
  assert.deepEqual(decodeResponse(JSON.stringify(JSON.stringify(status))), status);
  assert.deepEqual(decodeResponse(JSON.stringify(status)), status);
  const rejected = { success: false, message: 'Wrong Unity project' };
  assert.throws(() => decodeResponse(JSON.stringify(JSON.stringify(rejected))), error => {
    assert.deepEqual(error.response, rejected);
    return true;
  });
  assert.throws(() => decodeResponse('{"unexpected":1}'));
});

test('状態付与の指定を専用コマンドの列に変え、不正な値は拒否する', () => {
  assert.deepEqual(stateRequests({ 'player-invincible': 'on', 'player-attack-multiplier': '3', clear: true }), [
    ['state_clear'], ['player_invincible', { enabled: true }], ['player_attack_multiplier', { value: 3 }],
  ]);
  assert.throws(() => stateRequests({ 'enemy-invincible': 'true' }));
  assert.throws(() => stateRequests({ 'player-health': '-1' }));
  assert.throws(() => stateRequests({}));
});
