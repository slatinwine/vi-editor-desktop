const fs = require('fs');
const vm = require('vm');
const path = require('path');

const html = fs.readFileSync(path.join(__dirname, 'index.html'), 'utf8');
const scripts = [...html.matchAll(/<script>([\s\S]*?)<\/script>/g)].map(m => m[1]);
const main = scripts[1]; // block 0 = pako, block 1 = app

const noop = () => {};
function mkEl() {
  const el = {
    style: {}, dataset: {}, children: [], value: '', textContent: '', innerHTML: '',
    classList: { add: noop, remove: noop, toggle: noop, contains: () => false },
    appendChild: noop, insertAdjacentHTML: noop, setAttribute: noop, addEventListener: noop,
    querySelector: () => null, querySelectorAll: () => [],
    getBoundingClientRect: () => ({ left: 0, top: 0, width: 1000, height: 700 }),
    focus: noop, remove: noop, click: noop, select: noop,
  };
  return new Proxy(el, {
    get(t, k) { return k in t ? t[k] : noop; },
    set(t, k, v) { t[k] = v; return true; }
  });
}

const document = {
  querySelector: mkEl, querySelectorAll: () => [],
  createElement: mkEl, createElementNS: mkEl, addEventListener: noop,
  body: mkEl(), title: ''
};
const window = { addEventListener: noop, chrome: null };
const localStorage = { getItem: () => null, setItem: noop };
const setTimeoutStub = () => 0;

const ctx = {
  document, window, localStorage, console,
  setTimeout: setTimeoutStub, clearTimeout: noop,
  structuredClone, Math, JSON, TextDecoder, TextEncoder,
  Number, String, Object, Array, Set, Map, RegExp, Error, Date,
  parseFloat, parseInt, isNaN, isFinite
};
vm.createContext(ctx);

let failures = 0;
function ok(cond, label) {
  if (cond) console.log('  PASS', label);
  else { console.log('  FAIL', label); failures++; }
}

try {
  new vm.Script(main).runInContext(ctx);
  const ev = (expr) => vm.runInContext(expr, ctx);
  console.log('主脚本加载成功');

  console.log('\n[注册表]');
  ok(ev('Object.keys(KINDS).length') >= 22, 'KINDS 节点类型 >= 22 (实际 ' + ev('Object.keys(KINDS).length') + ')');
  ok(ev('PALETTE.length') >= 8, 'PALETTE 分组 >= 8');

  console.log('\n[几何/格式化]');
  ok(ev('orthPath(0,100,200,100)') === 'M0,100 L200,100', 'orthPath 直线');
  ok(ev('orthPath(0,0,200,100)').includes('L100,0'), 'orthPath 折线');
  ok(ev('fmtNum(2)') === '2', 'fmtNum 整数');
  ok(ev('fmtNum(0.1+0.2)') === '0.3', 'fmtNum 浮点 ' + ev('fmtNum(0.1+0.2)'));
  ok(ev('fmtVal(true)') === '真', 'fmtVal 布尔');
  ok(ev('fmtVal(null)') === '—', 'fmtVal 空');
  ok(ev("safeName('我的 工程:测试/1')") === '我的_工程_测试_1', 'safeName 清洗 ' + ev("safeName('我的 工程:测试/1')"));

  console.log('\n[数据流求值]');
  ok(ev('KINDS.add.fn(2,3)') === 5, 'add.fn(2,3)=5');
  ok(ev("KINDS.concat.fn('a','b')") === 'ab', 'concat');
  ok(ev('KINDS.and.fn(true,false)') === false, 'and');
  ok(ev("(()=>{try{KINDS.div.fn(10,0);return false}catch(e){return e.message==='除数为零'}})()"), 'div 除零抛错');

  console.log('\n[新增产品级函数存在]');
  ['setDirty', 'isHosted', 'drawMarquee', 'finishMarquee', 'openText', 'saveJson', 'runProgram'].forEach(f =>
    ok(ev('typeof ' + f) === 'function', f + ' 存在'));

  console.log('\n[宿主降级]');
  ok(ev('isHosted()') === false, '无宿主时 isHosted=false（浏览器降级）');

  console.log('\n[工程序列化往返]');
  ev("openText('t.json', JSON.stringify({format:'tong-vi-doc',name:'冒烟',nodes:[],wires:[],seq:1}))");
  ok(ev('state.name') === '冒烟', 'openText 载入工程名');

  console.log('\n结果: ' + (failures ? failures + ' 项失败' : '全部通过'));
  if (failures) process.exitCode = 1;
} catch (e) {
  console.error('SMOKE FAIL:', e.message);
  console.error((e.stack || '').split('\n').slice(0, 8).join('\n'));
  process.exitCode = 1;
}
