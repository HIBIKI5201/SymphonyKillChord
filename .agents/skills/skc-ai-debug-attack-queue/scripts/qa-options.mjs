/** 未知の引数、重複、値の欠落を実行前に拒否する。 */
export function parseOptions(args, values, flags = []) {
  const result = {};
  for (let index = 0; index < args.length; index++) {
    const name = args[index].startsWith('--') ? args[index].slice(2) : '';
    if ((!values.includes(name) && !flags.includes(name)) || Object.hasOwn(result, name)) {
      throw new Error(`Unknown or repeated argument: ${args[index]}`);
    }
    if (flags.includes(name)) { result[name] = true; continue; }
    const value = args[++index];
    if (value === undefined || value.startsWith('--') || value.trim() === '') { throw new Error(`Missing value: --${name}`); }
    result[name] = value;
  }
  return result;
}

/** 有限の数値だけを受け入れる。 */
export function numberOption(options, key, fallback, minimum, maximum, integer = false) {
  const value = options[key] === undefined ? fallback : Number(options[key]);
  if (!Number.isFinite(value) || value < minimum || value > maximum || (integer && !Number.isInteger(value))) {
    throw new Error(`--${key} must be ${integer ? 'an integer' : 'a number'} in ${minimum}..${maximum}`);
  }
  return value;
}

/**
 * 期待値の指定（例: sections.mission.value.isFinished==true,sections.player.value.health>0）を条件の列に変える。
 * パスは最後のスナップショットのJSONをたどる。右辺はJSONの値として読み、読めなければ文字列とする。
 */
export function parseExpectations(text) {
  if (text === undefined) { return []; }
  return text.split(',').map(part => {
    const match = /^\s*([A-Za-z_]\w*(?:\.\w+)*)\s*(==|!=|>=|<=|>|<)\s*(.+?)\s*$/.exec(part);
    if (!match) { throw new Error(`--expect must be PATH OP VALUE (OP: == != >= <= > <): ${part}`); }
    const [, path, operator, raw] = match;
    let expected;
    try { expected = JSON.parse(raw); } catch { expected = raw; }
    if (!['==', '!='].includes(operator) && typeof expected !== 'number') {
      throw new Error(`--expect ${operator} requires a number: ${part}`);
    }
    return { path, operator, expected };
  });
}

/** state の指定を、呼び出す専用コマンドの列に変える。--clear は付与より先に行う。 */
export function stateRequests(options) {
  const requests = options.clear ? [['state_clear']] : [];
  for (const key of ['player-invincible', 'enemy-invincible']) {
    if (options[key] === undefined) { continue; }
    if (options[key] !== 'on' && options[key] !== 'off') { throw new Error(`--${key} must be on or off`); }
    requests.push([key.replaceAll('-', '_'), { enabled: options[key] === 'on' }]);
  }
  for (const [key, maximum] of [['player-health', 1e6], ['player-barrier', 1e6], ['player-attack-multiplier', 1000]]) {
    if (options[key] === undefined) { continue; }
    requests.push([key.replaceAll('-', '_'), { value: numberOption(options, key, undefined, 0, maximum) }]);
  }
  if (requests.length === 0) { throw new Error('state requires at least one option'); }
  return requests;
}
