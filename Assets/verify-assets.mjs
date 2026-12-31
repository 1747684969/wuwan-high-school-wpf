import { readFileSync, readdirSync, lstatSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { createHash } from 'node:crypto';
import { fileURLToPath } from 'node:url';

const root = process.argv[2] ? resolve(process.argv[2]) : fileURLToPath(new URL('.', import.meta.url));
const failures = [];
const fail = message => failures.push(message);
const requireValue = (ok, message) => { if (!ok) throw new Error(message); };
const licenses = new Set(['CC0', 'OFL', 'MIT', 'CC-BY', 'Project-original']);
const registered = new Map(), ids = new Set(), files = new Set(), dirs = new Set(), guids = new Set();
const fold = name => name.normalize('NFC').toLowerCase();
const sha = bytes => createHash('sha256').update(bytes).digest('hex');
const text = bytes => new TextDecoder('utf-8', { fatal: true }).decode(bytes);
const validName = name => typeof name === 'string' && !/[\\:\0]/u.test(name)
  && !name.split('/').some(p => !p || p === '.' || p === '..' || /[. ]$/.test(p));
const mediaTypes = {
  illustration: /^art\/september_sky\.jpg$/, font: /^fonts\/.+\.ttf$/, icon: /^icons\/.+\.svg$/, hdri: /^hdri\/.+\.hdr$/,
  texture: /^(?:textures|models)\/.+\.(?:jpg|exr)$/, model: /^models\/.+\.blend$/,
  mesh: /^models\/classroom\/school_desk_mesh\.json$/
};
const admin = ['specs/specs.json', 'specs/project-files.json', 'specs/needs-manual.md',
               'specs/Lucide-LICENSE.txt', 'specs/NotoSansSC-OFL.txt'];
const originalNotices = {
  'specs/Lucide-LICENSE.txt': 'b495047bd93a9b06913511076f504daba17d5bbeb3e0650f3bb53a4220329c57',
  'specs/NotoSansSC-OFL.txt': '1c05c68c34f9708415aada51f17e1b0092d2cea709bf4a94cd38114f9e73d7d9'
};
// Optional before the first build. Refresh pins each file that has actually been generated.
const generated = new Set([
  'DefaultVolumeProfile.asset', 'UniversalRenderPipelineGlobalSettings.asset',
  'Scenes/September.unity', 'Resources/SchoolCalendar.json', 'Resources/SchoolSurface.mat',
  'Resources/SchoolSky.mat', 'Resources/SchoolEmitter.mat',
  'SchoolSettings/SchoolRenderer.asset', 'SchoolSettings/SchoolURP.asset'
]);
const projectPath = /^(?:(?:Scripts|Editor)\/(?:[a-zA-Z0-9_]+\/)*[a-zA-Z0-9_]+\.cs|Shaders\/[a-zA-Z0-9_]+\.shader|link\.xml|README\.md|verify-assets\.mjs)$/;

function loadJson(name) {
  const path = join(root, 'specs', name);
  requireValue(!lstatSync(path).isSymbolicLink(), '不允许链接 ' + name);
  return JSON.parse(text(readFileSync(path)));
}
function register(name, kind, row) {
  requireValue(validName(name), '非法路径 ' + String(name));
  requireValue(!registered.has(fold(name)), '重复路径 ' + name);
  registered.set(fold(name), {name, kind, row});
}
function registerMedia(row, type) {
  requireValue(row && typeof row.file === 'string' && /^assets\//i.test(row.file), '媒体路径无效');
  const name = row.file.slice(7);
  requireValue(Object.hasOwn(mediaTypes, type) && mediaTypes[type].test(name), '媒体类型或目录错误 ' + name);
  requireValue(Number.isSafeInteger(row.size) && row.size > 0 && /^[a-f0-9]{64}$/.test(row.sha256),
               '媒体大小或哈希无效 ' + name);
  register(name, type, row);
}
function checkSpec(row) {
  requireValue(row && typeof row === 'object' && !Array.isArray(row), '规格格式无效');
  for (const field of ['id', 'type', 'source', 'usage', 'forbidden']) {
    requireValue(typeof row[field] === 'string' && row[field].trim(), '规格缺少 ' + field);
  }
  requireValue(licenses.has(row.license), '许可无效 ' + row.id);
  if (row.license !== 'CC0') {
    requireValue(typeof row.attribution === 'string' && row.attribution.trim(), '缺少署名 ' + row.id);
  }
  requireValue(!ids.has(row.id), '重复 id ' + row.id);
  ids.add(row.id);
  registerMedia(row, row.type);
  if (!row.canonical) {
    // New artwork and native-resolution maps are not renamed copies of legacy files.
    const allowed = new Map([
      ['september_sky', 'Assets/art/september_sky.jpg'],
      ['school_desk_albedo_2k', 'Assets/models/classroom/textures/school_desk_albedo_2k.jpg'],
      ...['albedo', 'normal_gl', 'roughness'].map(k =>
        [`concrete_049_${k}_2k`, `Assets/textures/campus/concrete_049_${k}_2k.jpg`])
    ]);
    const poster = row.id === 'september_sky';
    requireValue(allowed.get(row.id) === row.file && row.type === (poster ? 'illustration' : 'texture')
      && row.license === (poster ? 'Project-original' : 'CC0')
      && row.width === (poster ? 1920 : 2048) && row.height === (poster ? 1080 : 2048)
      && Array.isArray(row.aliases) && row.aliases.length === 0 && row.derived === undefined, '新增资产规格不匹配 ' + row.id);
    return;
  }
  registerMedia(row.canonical, row.type);
  const isAlias = row.sha256 === row.canonical.sha256;
  requireValue(isAlias || row.id === 'school_desk', '副本不是原始内容 ' + row.id);
  const expectedAliases = isAlias ? [row.canonical.file] : [];
  requireValue(JSON.stringify(row.aliases) === JSON.stringify(expectedAliases), '别名错误 ' + row.id);
  if (row.derived !== undefined) {
    requireValue(row.id === 'school_desk' && Array.isArray(row.derived) && row.derived.length === 1
      && row.derived[0].type === 'mesh', '未知派生资产 ' + row.id);
    registerMedia(row.derived[0], 'mesh');
  }
}
function walk(dir, parent = '') {
  for (const child of readdirSync(dir, {withFileTypes: true})) {
    const name = parent + child.name;
    if (child.isSymbolicLink()) fail('不允许符号链接 ' + name);
    else if (child.isDirectory()) { dirs.add(name); walk(join(dir, child.name), name + '/'); }
    else if (child.isFile()) files.add(name);
    else fail('不支持的文件类型 ' + name);
  }
}
function checkMesh(buffer) {
  const data = JSON.parse(text(buffer));
  const {positions, normals, uv, indices} = data;
  requireValue(data.source === 'school_desk' && data.version === 1
    && [positions, normals, uv, indices].every(a => Array.isArray(a) && a.length && a.every(Number.isFinite)),
    '派生课桌网格格式错误');
  const count = positions.length / 3;
  requireValue(Number.isInteger(count) && normals.length === positions.length && uv.length === count * 2
    && indices.length % 3 === 0 && indices.every(i => Number.isInteger(i) && i >= 0 && i < count),
    '派生课桌网格维度或索引错误');
}
function checkMeta(name, bytes) {
  const target = name.slice(0, -5);
  const folder = dirs.has(target) && [...registered.values()].some(e => e.name.startsWith(target + '/'));
  const file = files.has(target) && registered.get(fold(target))?.name === target;
  requireValue(folder || file, '孤立或未登记的元数据');
  const yaml = text(bytes);
  const guid = /^fileFormatVersion: 2\r?\nguid: ([a-f0-9]{32})\r?$/m.exec(yaml)?.[1];
  requireValue(yaml.startsWith('fileFormatVersion: 2') && guid && !guids.has(guid)
    && folder === /^folderAsset: yes\r?$/m.test(yaml), '元数据格式、目标或 GUID 错误');
  guids.add(guid);
}
function checkGenerated(name, source) {
  if (name === 'Resources/SchoolCalendar.json') {
    const calendar = JSON.parse(source);
    requireValue(calendar?.projectName && calendar?.academicYearStart, '校历内容不完整');
    return;
  }
  const marker = name.endsWith('.mat') ? 'Material:' :
    name.endsWith('.unity') ? 'RenderSettings:' : 'MonoBehaviour:';
  requireValue(source.startsWith('%YAML 1.1') && source.includes('\n' + marker), 'Unity 生成项格式错误');
}
function checkFile(name) {
  if (name.endsWith('.meta')) return checkMeta(name, readFileSync(join(root, name)));
  const entry = registered.get(fold(name));
  requireValue(entry, '未登记');
  requireValue(entry.name === name, '路径大小写不一致');
  const bytes = readFileSync(join(root, name));
  requireValue(bytes.length > 0, '空文件');
  if (entry.row) {
    requireValue(bytes.length === entry.row.size, '大小不符');
    requireValue(!/<(?:!doctype\s+html|html\b|head\b)/i.test(bytes.subarray(0,1024).toString()), '疑似 HTML');
    requireValue(sha(bytes) === entry.row.sha256, 'SHA-256 不符');
    if (entry.kind === 'mesh') checkMesh(bytes);
    return;
  }
  const source = text(bytes);
  requireValue(source.trim() && !source.includes('\0'), '工程文件应为有效 UTF-8 文本');
  if (name.endsWith('.cs')) requireValue(/\bnamespace\s+\w+/.test(source), '预期 C# 命名空间');
  if (name.endsWith('.shader')) requireValue(/\bShader\s+"[^"]+"/.test(source), '预期 ShaderLab 着色器');
  if (name === 'link.xml') requireValue(/<linker>[\s\S]*<\/linker>/.test(source), '预期链接器描述');
  if (Object.hasOwn(originalNotices, name)) requireValue(sha(bytes) === originalNotices[name], '许可声明已变更');
  if (entry.kind === 'generated') checkGenerated(name, source);
}

try {
  requireValue(!lstatSync(root).isSymbolicLink() && !lstatSync(join(root, 'specs')).isSymbolicLink(),
               '根目录和规格目录不得使用链接');
  const rows = loadJson('specs.json');
  requireValue(Array.isArray(rows) && rows.length > 0, 'specs.json 必须是非空数组');
  for (const row of rows) checkSpec(row);
  for (const name of admin) register(name, 'admin');
  const project = loadJson('project-files.json');
  requireValue(Array.isArray(project.files), '工程登记表无效');
  for (const name of project.files) {
    requireValue(projectPath.test(name), '工程登记表中不允许素材 ' + name);
    register(name, 'project');
  }
  walk(root);
  for (const name of project.metadata ?? []) {
    requireValue(validName(name) && name.endsWith('.meta') && files.has(name), '缺失或无效的元数据 ' + name);
  }
  const expected = new Set(project.generated ?? []);
  for (const name of expected) requireValue(generated.has(name), '未识别的生成项 ' + name);
  for (const name of generated) if (expected.has(name) || files.has(name)) register(name, 'generated');
  for (const name of files) {
    try { checkFile(name); } catch (error) { fail(name + ' ' + error.message); }
  }
  for (const {name} of registered.values()) if (!files.has(name)) fail('缺失文件 ' + name);
} catch (error) { fail(error.message); }
if (failures.length) {
  for (const error of failures) console.error('FAIL ' + error);
  process.exit(1);
}
console.log('PASS: ' + ids.size + ' 个资产全部登记');
console.log('核对文件 ' + files.size + '，含 Unity 元数据 ' + guids.size + '。');
