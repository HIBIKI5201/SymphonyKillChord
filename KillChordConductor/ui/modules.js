// モジュール（Unity・CRI・仕様の写し）を選ぶ画面と、はじめの設定。app.js の関数・state を使う（動くのは app.js を読んだあと）。
// 出し入れは conductor modules apply に任せる。画面は、先に --dry-run で止まる理由が無いかを聞いてから動かす。
"use strict";

/* ── データ ───────────────────────────────────────── */

async function loadModules(options) {
  if (state.modulesLoading) { return; }
  state.modulesLoading = true;
  const args = ["modules", "list"];
  if (options && options.checkAccess) { args.push("--check-access"); }
  const result = await host.cliJson(args);
  state.modulesLoading = false;
  if (result.exitCode === 0 && result.data) { state.modules = result.data; state.modulesError = ""; }
  else { state.modules = null; state.modulesError = cliMessage(result, "モジュールの一覧を読めません。"); }
}

function moduleList() { return (state.modules && state.modules.modules) || []; }
function findModule(id) { return moduleList().find((module) => module.id === id); }
function moduleNames(ids) { return ids.map((id) => (findModule(id) || { name: id }).name).join("・"); }
function selectableModules() { return moduleList().filter((module) => module.kind !== "core"); }
function moduleOfSubmodule(path) { return moduleList().find((module) => module.submodules.includes(path)); }

/// 選んでいない（入っていない）モジュールか。一覧を読めないとき（古い conductor.exe など）は false にして、前と同じ動きにする。
function isModuleMissing(id) {
  const module = id && findModule(id);
  return Boolean(module && !module.isInstalled);
}

/// 取っていないと困るサブモジュール。入れないと選んだモジュールのものは数えない。
function missingSubmodules() {
  return ((state.status && state.status.submodules) || []).filter((item) => {
    if (item.state !== "missing") { return false; }
    const owner = moduleOfSubmodule(item.path);
    return !owner || owner.isInstalled;
  });
}

/* ── 出し入れ ─────────────────────────────────────── */

/// conductor modules apply の引数を作る。
function moduleApplyArgs(enable, disable, purge) {
  const args = ["modules", "apply"];
  if (enable.length) { args.push("--enable", ...enable); }
  if (disable.length) { args.push("--disable", ...disable); }
  if (purge && disable.length) { args.push("--purge-cache"); }
  return args;
}

/// 終わったときに呼ぶもの（実行の番号 → 関数）。
const moduleRunWaiters = new Map();

function onModuleRunExited(run) {
  const waiter = moduleRunWaiters.get(run.runId);
  if (!waiter) { return; }
  moduleRunWaiters.delete(run.runId);
  waiter(run.status === "ok");
}

/// モジュールを出し入れする。止まる理由があれば見せて、何もしない。
/// 戻り値は、最後まで終わったら true。
async function applyModules(enable, disable, options) {
  const { purge = false, skipConfirm = false } = options || {};
  if (state.moduleApplying) { return false; }
  if (enable.length + disable.length === 0) { return true; }
  const other = currentCapture();
  if (other) { toast("info", "ほかの実行の出力を受けています", "終わってから、もう一度試してください。"); openDrawer(other.id); return false; }

  state.moduleApplying = true;
  refreshModuleViews();
  let hasRun = false;
  try {
    const args = moduleApplyArgs(enable, disable, purge);
    const plan = await host.cliJson([...args, "--dry-run"]);
    if (plan.exitCode !== 0) {
      await blockedDialog((plan.data && plan.data.blockers) || [], cliMessage(plan, "モジュールを変えられません。"));
      return false;
    }

    if (disable.length && !skipConfirm) {
      const message = [`「${moduleNames(disable)}」を、この PC から外します。コミット済みのものは、あとで入れ直せます。`,
        purge ? "キャッシュも消すので、入れ直すときはもう一度ダウンロードします。" : "",
        ...((plan.data && plan.data.notes) || [])].filter(Boolean).join("\n\n");
      if (!(await confirmDialog("モジュールを外しますか？", message, "外す"))) { return false; }
    }

    const command = formatCommand(args);
    const started = await host.request("run", { args: [...args, "--yes"], kind: "capture" });
    if (!started.started) { toast("bad", "conductor を起動できませんでした", started.error || ""); return false; }

    // 途中で止めると git の作業が中途半端に残るので、「止める」は出さない。
    const run = { id: `r${Date.now()}`, runId: started.runId, title: "モジュールを変える", command, kind: "capture", key: "modules:apply",
      isUnstoppable: true, startedAt: Date.now(), status: "running", exitCode: null, lines: [`> ${command}`, ""] };
    const finished = new Promise((resolve) => moduleRunWaiters.set(started.runId, resolve));
    addRun(run);
    openDrawer(run.id);
    const isOk = await finished;
    hasRun = true;
    await Promise.all([loadModules(), loadSettings()]);
    toast(isOk ? "ok" : "bad", isOk ? "モジュールを変えました" : "モジュールを変えられませんでした", isOk ? "" : "下の出力を見てください。");
    return isOk;
  } finally {
    state.moduleApplying = false;
    // 止まったときは、選び直さなくて済むように下書きを残す。
    if (hasRun) { state.moduleDraft = {}; state.modulePurge = false; }
    refreshModuleViews();
  }
}

function refreshModuleViews() {
  if (wizard.isOpen) { renderWizard(); }
  renderPartial();
}

/// 入っていないモジュールの操作を押したときに、入れるかを聞く。
async function offerModule(id, wanted) {
  const module = findModule(id);
  if (!module) { return; }
  const message = `${wanted ? `「${wanted}」には、このモジュールが要ります。` : ""}${module.description}\n\nダウンロードに時間がかかることがあります。今すぐ入れますか？`;
  if (await confirmDialog(`「${module.name}」が入っていません`, message, "入れる")) { await applyModules([id], []); }
}

/// 止まった理由（変更のあるファイルなど）を見せる。
function blockedDialog(blockers, fallback) {
  return new Promise((resolve) => {
    const backdrop = $("#modal");
    const hasAccess = blockers.some((blocker) => blocker.kind === "access_denied");
    const body = blockers.length === 0 ? `<p>${esc(fallback)}</p>` : blockers.map((blocker) => `<div class="blocker"><p>${esc(blocker.message)}</p>
      ${blocker.items.length ? `<ul>${blocker.items.slice(0, 50).map((item) => `<li>${esc(item)}</li>`).join("")}</ul>` : ""}
      ${blocker.itemCount > 50 ? `<p class="faint">ほか ${blocker.itemCount - 50} 件</p>` : ""}</div>`).join("");
    backdrop.hidden = false;
    backdrop.innerHTML = `<div class="modal wide" role="alertdialog" aria-modal="true" aria-labelledby="modal-title">
      <h2 id="modal-title">まだ変えられません</h2><p>何も変えていません。次を片付けてから、もう一度試してください。</p>
      <div class="blockers">${body}</div>
      <div class="modal-actions">${hasAccess ? `<button class="btn" data-answer="access">${icon("external")}届いた招待を開く</button>` : ""}<button class="btn primary" data-answer="close">閉じる</button></div>
    </div>`;
    const finish = () => { backdrop.hidden = true; backdrop.innerHTML = ""; backdrop.onclick = null; document.removeEventListener("keydown", onKey, true); resolve(); };
    const onKey = (event) => { if (event.key === "Escape") { event.stopPropagation(); finish(); } };
    document.addEventListener("keydown", onKey, true);
    backdrop.onclick = (event) => {
      const answer = event.target.closest("[data-answer]");
      if (answer && answer.dataset.answer === "access") { openModuleAccess(); }
      else if (answer || event.target === backdrop) { finish(); }
    };
    backdrop.querySelector('[data-answer="close"]').focus();
  });
}

async function openModuleAccess() {
  const result = await host.cli(["modules", "access"]);
  if (result.exitCode !== 0) { toast("bad", "招待のページを開けませんでした", cliMessage(result, "")); }
}

/* ── 部品 ─────────────────────────────────────────── */

const MODULE_ICON = { core: "sparkle", unity: "cube", cri: "wave", spec: "book" };

const MODULE_STATE = {
  installed: { label: "入っています", kind: "ok" },
  dirty: { label: "入っています（変更あり）", kind: "warn" },
  incomplete: { label: "一部だけ入っています", kind: "warn" },
  not_installed: { label: "未導入", kind: "" },
  access_denied: { label: "権限がありません", kind: "bad" },
};

/// モジュールを選ぶカード。isOn は選んだ状態（今入っているかとは別）。
function renderModuleCard(module, isOn, options) {
  const { action, isDisabled = false, showsDetail = false } = options;
  const isCore = module.kind === "core";
  const stateInfo = MODULE_STATE[module.state] || { label: module.state, kind: "" };
  const isRecommended = state.home && state.home.role && module.recommendedRoles.includes(state.home.role);
  const disabled = isDisabled ? "disabled" : "";
  const detail = !showsDetail ? "" : `
    ${module.error ? `<div class="module-note bad">${esc(module.error)}</div>` : ""}
    ${module.missingSubmodules.length && module.isInstalled ? `<div class="module-note">取っていない: ${esc(module.missingSubmodules.join("・"))} <button class="btn small" data-action="module-install" data-id="${esc(module.id)}" ${disabled}>取得する</button></div>` : ""}
    ${module.changeCount ? `<details class="module-note"><summary>コミットしていない変更 ${module.changeCount} 件（片付けるまで外せません）</summary><ul>${module.changes.map((path) => `<li>${esc(path)}</li>`).join("")}</ul></details>` : ""}
    ${module.hasCache && !module.isInstalled ? `<div class="module-note">キャッシュが残っています（入れ直すのが速くなります） <button class="btn small ghost" data-action="module-purge" data-id="${esc(module.id)}" ${disabled}>キャッシュを消す</button></div>` : ""}`;
  return `<div class="module-card ${isOn ? "on" : ""}">
    <span class="launch-icon">${icon(MODULE_ICON[module.id] || "puzzle")}</span>
    <div class="module-body">
      <div class="module-title">${esc(module.name)}<span class="pill ${stateInfo.kind}">${esc(stateInfo.label)}</span>${isRecommended ? `<span class="pill accent">あなたの役職におすすめ</span>` : ""}</div>
      <div class="module-desc">${esc(module.description)}</div>
      ${module.audience ? `<div class="module-audience">対象: ${esc(module.audience)}</div>` : ""}${detail}
    </div>
    <button class="switch" role="switch" aria-checked="${Boolean(isOn)}" aria-label="${esc(module.name)}" data-action="${action}" data-id="${esc(module.id)}" ${isCore ? "disabled" : disabled}><span></span></button>
  </div>`;
}

/// ホームの起動カードの、モジュールが入っていないときの形。
function renderMissingModuleCard(moduleId, group, iconName, title, description) {
  return `<article class="launch-card ${group}">
    <div class="launch-top"><span class="launch-icon">${icon(iconName)}</span><div class="truncate"><div class="launch-title">${esc(title)}</div><div class="launch-desc">${esc(description)}</div></div></div>
    <div class="launch-state"><span class="pill">未導入</span></div>
    <div class="launch-actions"><button class="btn primary ${state.moduleApplying ? "loading" : ""}" data-action="module-offer" data-id="${esc(moduleId)}">${icon("download")}モジュールを入れる</button></div>
  </article>`;
}

/* ── モジュールのページ ───────────────────────────── */

function isModuleOn(module) { return module.id in state.moduleDraft ? state.moduleDraft[module.id] : module.isInstalled; }

function moduleDraftChanges() {
  const modules = selectableModules();
  return {
    enable: modules.filter((module) => isModuleOn(module) && !module.isInstalled).map((module) => module.id),
    disable: modules.filter((module) => !isModuleOn(module) && module.isInstalled).map((module) => module.id),
  };
}

function moduleChangeText(enable, disable) {
  return [enable.length ? `入れる: ${moduleNames(enable)}` : "", disable.length ? `外す: ${moduleNames(disable)}` : ""].filter(Boolean).join("　");
}

function renderModules() {
  const head = `<header class="page-head"><div><h1>モジュール</h1><p>この PC に置くものを選びます。使わないものを外すと、容量を減らせます。</p></div>
    <button class="btn small" data-action="modules-refresh">${icon("refresh")}更新</button></header>`;
  if (!state.modules) {
    return `<div class="page">${head}${state.modulesError ? renderError("モジュールの一覧を読めません", state.modulesError) : `<div class="skeleton" style="height:320px"></div>`}</div>`;
  }

  const { enable, disable } = moduleDraftChanges();
  const role = state.home && state.home.roles.find((item) => item.id === state.home.role);
  const disabled = state.moduleApplying ? "disabled" : "";
  return `<div class="page">${head}
    ${role ? `<div class="module-toolbar"><button class="btn small ghost" data-action="module-preset" ${disabled}>${icon("sparkle")}${esc(role.label)}のおすすめに合わせる</button></div>` : ""}
    <div class="module-list">${moduleList().map((module) => renderModuleCard(module, isModuleOn(module), { action: "module-toggle", isDisabled: state.moduleApplying, showsDetail: true })).join("")}</div>
    ${enable.length + disable.length > 0 ? `<div class="module-apply">
      <div class="module-summary">${esc(moduleChangeText(enable, disable))}</div>
      ${disable.length ? `<label class="check-line"><input type="checkbox" id="module-purge" ${state.modulePurge ? "checked" : ""} ${disabled}><span>サブモジュールのキャッシュも消して、容量を空ける（入れ直すときに、もう一度ダウンロードします）</span></label>` : ""}
      ${commandBox(formatCommand(moduleApplyArgs(enable, disable, state.modulePurge)))}
      <div class="module-buttons"><button class="btn" data-action="module-reset" ${disabled}>元に戻す</button><button class="btn primary ${state.moduleApplying ? "loading" : ""}" data-action="module-apply">${icon("check")}適用する</button></div>
    </div>` : ""}
  </div>`;
}

/* ── はじめの設定 ─────────────────────────────────── */

const wizard = { isOpen: false, step: 1, renderedStep: 0, selection: {}, isChecking: false, plan: null, planMessage: "" };

function startWizardIfNeeded() {
  // 古い conductor.exe（modules が無い）や、役職を読めないときは出さない。
  if (!state.modules || !state.home || state.settings.wizardDone === "true") { return; }
  openWizard();
}

function openWizard() {
  if (!state.modules || !state.home) { toast("bad", "はじめの設定を開けません", state.modulesError || "モジュールの一覧を読めません。"); return; }
  wizard.isOpen = true;
  wizard.step = 1;
  resetWizardSelection();
  renderWizard();
}

function closeWizard() {
  wizard.isOpen = false;
  $("#wizard").hidden = true;
  $("#wizard").innerHTML = "";
}

/// 役職の勧めを選んでおく。もう入っているものは、勧めに無くても外さない（使っているかもしれないため）。
function resetWizardSelection() {
  const role = state.home.role;
  wizard.selection = {};
  for (const module of selectableModules()) { wizard.selection[module.id] = module.isInstalled || Boolean(role && module.recommendedRoles.includes(role)); }
}

function wizardChanges() {
  const modules = selectableModules();
  return {
    // 一部だけ入っているものは、足りない分を取る。
    enable: modules.filter((module) => wizard.selection[module.id] && (!module.isInstalled || module.missingSubmodules.length)).map((module) => module.id),
    disable: modules.filter((module) => !wizard.selection[module.id] && module.isInstalled).map((module) => module.id),
  };
}

function hasWizardChanges() {
  const { enable, disable } = wizardChanges();
  return enable.length + disable.length > 0;
}

/// 適用できるかを先に確かめる。確かめている間に選び直したときは、古い答えを捨てる。
async function checkWizardPlan() {
  const { enable, disable } = wizardChanges();
  const checkId = (wizard.checkId || 0) + 1;
  wizard.checkId = checkId;
  wizard.plan = null;
  wizard.planMessage = "";
  wizard.isChecking = hasWizardChanges();
  renderWizard();
  if (!wizard.isChecking) { return; }
  const result = await host.cliJson([...moduleApplyArgs(enable, disable, false), "--dry-run"]);
  if (wizard.checkId !== checkId) { return; }
  wizard.isChecking = false;
  wizard.plan = result.data;
  wizard.planMessage = result.exitCode === 0 ? "" : cliMessage(result, "モジュールを変えられません。");
  renderWizard();
}

function wizardCheckRow(kind, title, text) {
  const iconName = { ok: "check", info: "refresh" }[kind] || "alert";
  return `<div class="check ${kind}"><span class="check-icon">${icon(iconName)}</span><div class="check-text"><strong>${esc(title)}</strong><span>${esc(text)}</span></div></div>`;
}

function renderWizardChecks() {
  const git = state.modules.git || {};
  const { enable, disable } = wizardChanges();
  const rows = [
    git.supportsSparse ? wizardCheckRow("ok", "Git", git.version) : wizardCheckRow("warn", "Git", `${git.version || "見つかりません"}。新しい Git を入れてください（Unity を外すのに要ります）。`),
    git.hasLfs ? wizardCheckRow("ok", "Git LFS", "入っています") : wizardCheckRow("warn", "Git LFS", "見つかりません。大きいファイルを取るときに要ることがあります。"),
  ];
  const blockers = (wizard.plan && wizard.plan.blockers) || [];
  if (!hasWizardChanges()) { rows.push(wizardCheckRow("ok", "モジュール", "変えるものはありません。このまま始められます。")); }
  else if (wizard.isChecking) { rows.push(wizardCheckRow("info", "取得する権限と、手元の変更を確かめています…", "GitHub へのサインインの画面が出たら、進めてください。")); }
  else if (blockers.length) {
    rows.push(...blockers.map((blocker) => wizardCheckRow("bad", (findModule(blocker.module) || { name: "モジュール" }).name, blocker.message)));
    if (blockers.some((blocker) => blocker.kind === "access_denied")) { rows.push(`<div><button class="btn small" data-action="module-access">${icon("external")}届いた招待を開く</button></div>`); }
  }
  else if (wizard.planMessage) { rows.push(wizardCheckRow("bad", "モジュール", wizard.planMessage)); }
  else { rows.push(wizardCheckRow("ok", "モジュール", moduleChangeText(enable, disable))); }

  return `<div class="checks">${rows.join("")}</div>${hasWizardChanges() ? `<div class="wizard-command"><div class="field-label">同じことをするコマンド</div>${commandBox(formatCommand(moduleApplyArgs(enable, disable, false)))}</div>` : ""}`;
}

function renderWizard() {
  if (!wizard.isOpen) { return; }
  const role = state.home.role;
  const isBusy = state.moduleApplying ? "disabled" : "";
  const canFinish = !hasWizardChanges() || (wizard.plan && !wizard.planMessage && !wizard.isChecking);
  const nextButton = (step, disabled) => `<button class="btn primary" data-action="wizard-step" data-step="${step}" ${disabled ? "disabled" : ""}>次へ${icon("chevronRight")}</button>`;
  const steps = {
    1: { title: "あなたの役職を選んでください", text: "役職に合わせて、ホームの並びと、入れるもののおすすめを決めます。あとから変えられます。",
      body: `<div class="role-grid" role="radiogroup">${state.home.roles.map((item) => { const info = ROLE_INFO[item.id] || { icon: "user", note: "" }; return `<button class="role-card" role="radio" aria-checked="${role === item.id}" data-action="wizard-role" data-id="${esc(item.id)}"><span class="check-mark">${icon("check")}</span><span class="avatar">${icon(info.icon)}</span><strong>${esc(item.label)}</strong><span>${esc(info.note)}</span></button>`; }).join("")}</div>`,
      next: nextButton(2, !role) },
    2: { title: "この PC に入れるものを選んでください", text: "おすすめを選んであります。もう入っているものは、オンのままにしてあります。あとから「モジュール」で変えられます。",
      body: `<div class="module-list">${moduleList().map((module) => renderModuleCard(module, module.kind === "core" || wizard.selection[module.id], { action: "wizard-toggle" })).join("")}</div>`,
      next: nextButton(3, false) },
    3: { title: "確かめて始めます", text: "取得には時間がかかることがあります。進み具合は、画面の下に出ます。",
      body: renderWizardChecks(),
      next: `${wizard.planMessage ? `<button class="btn" data-action="wizard-recheck" ${isBusy}>${icon("refresh")}もう一度確かめる</button>` : ""}<button class="btn primary ${state.moduleApplying ? "loading" : ""}" data-action="wizard-finish" ${canFinish ? "" : "disabled"}>${icon("check")}${hasWizardChanges() ? "適用して始める" : "始める"}</button>` },
  };
  const step = steps[wizard.step];
  const backdrop = $("#wizard");
  const scroll = backdrop.querySelector(".wizard-body");
  const top = scroll && wizard.renderedStep === wizard.step ? scroll.scrollTop : 0;
  backdrop.hidden = false;
  backdrop.innerHTML = `<div class="wizard" role="dialog" aria-modal="true" aria-labelledby="wizard-title">
    <div class="wizard-head"><div class="wizard-steps" aria-label="${wizard.step} / 3">${[1, 2, 3].map((number) => `<span class="${number === wizard.step ? "current" : number < wizard.step ? "done" : ""}">${number < wizard.step ? icon("check") : number}</span>`).join("")}</div>
      <h2 id="wizard-title">${step.title}</h2><p>${step.text}</p></div>
    <div class="wizard-body">${step.body}</div>
    <div class="wizard-foot"><button class="btn ghost" data-action="wizard-later" ${isBusy}>あとで決める</button><span class="grow"></span>
      ${wizard.step > 1 ? `<button class="btn" data-action="wizard-step" data-step="${wizard.step - 1}" ${isBusy}>戻る</button>` : ""}${step.next}</div>
  </div>`;
  backdrop.querySelector(".wizard-body").scrollTop = top;
  wizard.renderedStep = wizard.step;
}

async function finishWizard() {
  const { enable, disable } = wizardChanges();
  if (!(await applyModules(enable, disable))) { await checkWizardPlan(); return; }
  if (!(await setSetting("wizardDone", "true"))) { return; }
  closeWizard();
  gotoPage("home");
}

/* ── 操作 ─────────────────────────────────────────── */

/// data-action の名前 → 動かすもの。引数は押したものの dataset。
const MODULE_ACTIONS = {
  "module-toggle": ({ id }) => { state.moduleDraft[id] = !isModuleOn(findModule(id)); renderPartial(); },
  "module-reset": () => { state.moduleDraft = {}; state.modulePurge = false; renderPartial(); },
  "module-preset": () => {
    for (const module of selectableModules()) { state.moduleDraft[module.id] = module.recommendedRoles.includes(state.home.role); }
    renderPartial();
    const { enable, disable } = moduleDraftChanges();
    if (enable.length + disable.length === 0) { toast("info", "もう、おすすめのとおりです", ""); }
  },
  "module-apply": () => { const { enable, disable } = moduleDraftChanges(); return applyModules(enable, disable, { purge: state.modulePurge }); },
  "module-install": ({ id }) => applyModules([id], []),
  "module-offer": ({ id }) => offerModule(id, ""),
  "module-purge": async ({ id }) => {
    const accepted = await confirmDialog("キャッシュを消しますか？", `「${findModule(id).name}」を入れ直すときに、もう一度ダウンロードします。`, "消す");
    if (accepted) { await applyModules([], [id], { purge: true, skipConfirm: true }); }
  },
  "module-access": () => openModuleAccess(),
  "modules-refresh": () => loadModules({ checkAccess: true }).then(renderPartial),
  "wizard-open": () => openWizard(),
  "wizard-later": () => closeWizard(),
  "wizard-role": async ({ id }) => {
    if (!(await setSetting("role", id))) { return; }
    await loadHome();
    resetWizardSelection();
    render();
    renderWizard();
  },
  "wizard-toggle": ({ id }) => { wizard.selection[id] = !wizard.selection[id]; renderWizard(); },
  "wizard-step": ({ step }) => { wizard.step = Number(step); if (wizard.step === 3) { checkWizardPlan(); } else { renderWizard(); } },
  "wizard-recheck": () => checkWizardPlan(),
  "wizard-finish": () => finishWizard(),
};

document.addEventListener("change", (event) => {
  if (event.target.id === "module-purge") { state.modulePurge = event.target.checked; renderPartial(); }
});
