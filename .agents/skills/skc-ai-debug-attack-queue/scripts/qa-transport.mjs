import { spawn } from 'node:child_process';
import { readFile, realpath } from 'node:fs/promises';
import { join, resolve } from 'node:path';

// Editor 側の専用コマンド（KillChord.Editor.AIDebugPlay.AIDebugQaCliCommands）のグループ名。
const GROUP = 'skc_qa';

/** 終了コードとUnity CLI・API双方の失敗を検査する。 */
export function decodeResponse(stdout) {
  let value = JSON.parse(stdout.trim());
  for (let depth = 0; depth < 6; depth++) {
    if (typeof value === 'string') { value = JSON.parse(value); continue; }
    if (!value || typeof value !== 'object') { break; }
    if (value.Success === false || value.success === false || value.isError === true) {
      const error = new Error(JSON.stringify(value));
      error.response = value;
      throw error;
    }
    if (Object.hasOwn(value, 'Result')) { value = value.Result; continue; }
    if (value.success === true && ('state' in value || 'schemaVersion' in value || value.result?.dispatched === true)) { return value; }
    if (value.result !== undefined) { value = value.result; continue; }
    if (value.data !== undefined) { value = value.data; continue; }
    if (value.returnValue !== undefined) { value = value.returnValue; continue; }
    if (value.value !== undefined) { value = value.value; continue; }
    if (Array.isArray(value.content) && value.content.length === 1 && value.content[0].type === 'text') {
      value = value.content[0].text; continue;
    }
    break;
  }
  throw new Error('Unknown Unity CLI response; refusing to treat it as success');
}

/** シェルを介さずにCLIを呼び、時間と出力量を制限する。 */
function execute(file, args, cwd, timeoutMs = 15000) {
  return new Promise((resolveResult, reject) => {
    const child = spawn(file, args, { cwd, windowsHide: true, shell: false, stdio: ['ignore', 'pipe', 'pipe'] });
    let stdout = '', stderr = '', failure;
    const timer = setTimeout(() => { failure = new Error('Unity CLI timed out; operation outcome is unknown'); child.kill(); }, timeoutMs);
    child.on('error', error => { clearTimeout(timer); reject(error); });
    for (const [stream, append] of [[child.stdout, text => { stdout += text; }], [child.stderr, text => { stderr += text; }]]) {
      stream.setEncoding('utf8');
      stream.on('data', text => {
        append(text);
        if (stdout.length + stderr.length > 4 * 1024 * 1024) {
          failure = new Error('Unity CLI output exceeded 4 MiB'); child.kill();
        }
      });
    }
    child.on('close', code => {
      clearTimeout(timer);
      if (failure) { reject(failure); }
      else if (code !== 0) { reject(new Error(`unity exit ${code}: ${stderr || stdout}`)); }
      else { resolveResult(stdout); }
    });
  });
}

/** Unity CLI の実行ファイル。公式のインストーラーは単体の実行ファイルを PATH に置く。 */
function cliCommand() {
  return process.env.UNITY_CLI_EXECUTABLE ? resolve(process.env.UNITY_CLI_EXECUTABLE) : 'unity';
}

/** 専用コマンドを呼ぶ引数を作る。値はシェルも C# も通らず、そのまま引数として渡る。undefined の項目は省く。 */
export function buildArguments(root, name, options = {}) {
  const expected = join(root, 'Assets').replaceAll('\\', '/');
  return [
    'command', GROUP, name, '--format', 'json', '--project-path', root, '--',
    ...Object.entries({ ...options, 'expected-assets-path': expected })
      .filter(([, value]) => value !== undefined)
      .flatMap(([key, value]) => [`--${key}`, String(value)]),
  ];
}

/** リポジトリのルートを渡されたときは、その直下の Unity プロジェクト（KillChordUnity/）を返す。 */
async function resolveUnityProject(path) {
  try {
    await readFile(join(path, 'ProjectSettings/ProjectVersion.txt'), 'utf8');
    return path;
  } catch {
    return join(path, 'KillChordUnity');
  }
}

/** 呼び出し先Editorのprojectを毎回照合する。起動・インストールは行わない。 */
export async function createTransport(project = process.cwd()) {
  const root = await resolveUnityProject(await realpath(project));
  await readFile(join(root, 'ProjectSettings/ProjectVersion.txt'), 'utf8');
  const command = cliCommand();
  return async (name, options) => decodeResponse(await execute(command, buildArguments(root, name, options), root));
}
