// Optional independent check. Numeric aggregates are passed by pipe, never logged.
const fs = require('node:fs');
const os = require('node:os');
const path = require('node:path');
const readline = require('node:readline');
const { spawnSync } = require('node:child_process');

async function main() {
  const root = path.join(process.env.CLAUDE_CONFIG_DIR || path.join(os.homedir(), '.claude'), 'projects');
  const folders = [root];
  const messages = new Map();
  let latest = 0;
  while (folders.length) {
    const folder = folders.pop();
    for (const item of fs.readdirSync(folder, { withFileTypes: true })) {
      const file = path.join(folder, item.name);
      if (item.isDirectory()) { folders.push(file); continue; }
      if (!item.isFile() || !item.name.endsWith('.jsonl')) continue;
      const lines = readline.createInterface({ input: fs.createReadStream(file), crlfDelay: Infinity });
      for await (const line of lines) {
        let record;
        try { record = JSON.parse(line); } catch { continue; }
        const msg = record.message;
        if (record.type !== 'assistant' || !msg?.id || !msg.usage) continue;
        const time = Date.parse(record.timestamp);
        if (!Number.isFinite(time) || time > Date.now()) continue;
        const u = msg.usage;
        if (!Number.isSafeInteger(u.input_tokens) && !Number.isSafeInteger(u.output_tokens)) continue;
        const count = (u.input_tokens || 0) + (u.output_tokens || 0) +
          (u.cache_read_input_tokens || 0) + (u.cache_creation_input_tokens || 0);
        const last = messages.get(msg.id);
        if (!last || time > last.time || (time === last.time && count > last.count)) messages.set(msg.id, { time, count });
        latest = Math.max(latest, time);
      }
    }
  }
  if (!latest) { console.log('Sem amostra real elegível.'); return; }
  const until = latest + 1;
  const expected = [...messages.values()].filter(m => m.time > until - 5 * 3600000).reduce((sum, m) => sum + m.count, 0);
  const test = spawnSync(path.join(__dirname, '..', 'bin', 'DuoChecks.exe'), ['--compare-history'], {
    input: until + '\n' + expected + '\n', encoding: 'utf8', windowsHide: true
  });
  if (test.status !== 0) throw Error('Falha ao comparar a leitura independente.');
  console.log('Claude histórico: a soma independente coincidiu com o DUO.');
}
main().catch(() => { console.error('Conferência indisponível ou divergente. Compile os testes e verifique a pasta local.'); process.exitCode = 1; });
