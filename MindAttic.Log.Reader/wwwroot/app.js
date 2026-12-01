// Bridge to MainWindow.xaml.cs's OnMessage/PostAsync. Every action is read-only — this app
// never writes a log entry, only queries them.
(function () {
  "use strict";

  const LEVEL_NAMES = ["Verbose", "Debug", "Information", "Warning", "Error", "Fatal"];

  let apps = []; // [{ key, store, appId, label }], from onApps (no path or connection string, M.LOGS-T73) — one entry per app per log store
  let currentSource = null; // one of apps

  function post(action, payload) {
    window.chrome.webview.postMessage(Object.assign({ action }, payload || {}));
  }

  function selectApp(key, { query = true } = {}) {
    const app = apps.find((a) => a.key === key);
    if (!app) return;
    currentSource = app;
    document.getElementById("appSelect").value = key;
    document.getElementById("sourceLabel").textContent = app.label;
    post("selectApp", { appId: key });
    if (query) runQuery();
  }

  function renderAppOptions() {
    const select = document.getElementById("appSelect");
    select.innerHTML = "";
    if (apps.length === 0) {
      const option = document.createElement("option");
      option.value = "";
      option.textContent = "(no apps found under %APPDATA%\\MindAttic\\Logging or the configured SQL Server databases)";
      select.appendChild(option);
      return;
    }
    for (const app of apps) {
      const option = document.createElement("option");
      option.value = app.key;
      option.textContent = app.key === "*" ? app.appId : app.key; // "*" searches every app (M.LOGS-T60)
      select.appendChild(option);
    }
  }

  function collectFilter() {
    const toIso = (id) => {
      const v = document.getElementById(id).value;
      return v ? new Date(v).toISOString() : null;
    };
    const level = document.getElementById("fLevel").value;
    return {
      sinceUtc: toIso("fSince"),
      untilUtc: toIso("fUntil"),
      minLevel: level === "" ? null : Number(level),
      application: document.getElementById("fApplication").value || null,
      category: document.getElementById("fCategory").value || null,
      searchText: document.getElementById("fSearch").value || null,
      maxResults: Number(document.getElementById("fMax").value) || 500,
    };
  }

  function runQuery() {
    if (!currentSource) {
      document.getElementById("statusLabel").textContent = "Choose an app first.";
      return;
    }
    document.getElementById("statusLabel").textContent = "Querying…";
    post("query", { sourceKey: currentSource.key, filter: collectFilter() });
  }

  function escapeHtml(s) {
    return String(s ?? "").replace(/[&<>"']/g, (c) => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[c]));
  }

  function renderRows(entries) {
    const body = document.getElementById("gridBody");
    body.innerHTML = "";
    for (const e of entries) {
      const tr = document.createElement("tr");
      const levelName = LEVEL_NAMES[e.level] ?? e.level;
      tr.innerHTML = `
        <td class="col-time">${escapeHtml(e.timestampUtc)}</td>
        <td class="col-level level-${levelName}">${levelName}</td>
        <td class="col-app">${escapeHtml(e.application)}</td>
        <td class="col-category">${escapeHtml(e.category)}</td>
        <td class="col-message">${escapeHtml(e.message)}</td>
      `;
      tr.addEventListener("click", () => showDetail(e));
      body.appendChild(tr);
    }
    document.getElementById("statusLabel").textContent = `${entries.length} row(s)`;
  }

  function renderIssues(issues) {
    const panel = document.getElementById("issues");
    const body = document.getElementById("issuesBody");
    body.innerHTML = "";
    panel.classList.toggle("hidden", issues.length === 0);
    document.getElementById("issuesTitle").textContent = `${issues.length} issue(s) in these results`;
    for (const i of issues) {
      const tr = document.createElement("tr");
      const levelName = LEVEL_NAMES[i.level] ?? i.level;
      tr.innerHTML = `
        <td class="col-count">${i.count}</td>
        <td class="col-level level-${levelName}">${levelName}</td>
        <td class="col-app">${escapeHtml(i.applications.join(", "))}</td>
        <td class="col-time">${escapeHtml(i.lastSeenUtc)}</td>
        <td class="col-message">${escapeHtml(i.shape)}</td>
      `;
      tr.title = `First seen ${i.firstSeenUtc}\n${i.sampleMessage}`;
      tr.addEventListener("click", () => {
        document.getElementById("fSearch").value = i.sampleMessage;
        runQuery();
      });
      body.appendChild(tr);
    }
  }

  function showDetail(entry) {
    const pane = document.getElementById("detailPane");
    document.getElementById("detailContent").textContent = JSON.stringify(entry, null, 2);
    pane.classList.remove("hidden");
  }

  window.mindAtticLogReader = {
    // MainWindow.OnMessage("ready") always posts onApps before onSettings (two awaited
    // PostAsync calls in that order), so `apps` is already populated by the time this runs.
    onApps(discovered) {
      apps = discovered;
      renderAppOptions();
    },
    onSettings(settings) {
      if (settings.lastAppId && apps.some((a) => a.key === settings.lastAppId)) selectApp(settings.lastAppId, { query: false });
      else if (apps.length > 0) {
        // The dropdown already shows apps[0], and re-picking the shown option fires no "change",
        // so without this a lone app (or a first run) could never be selected or queried.
        currentSource = apps[0];
        document.getElementById("sourceLabel").textContent = apps[0].label;
      }
    },
    onResults(entries) { renderRows(entries); },
    // Errors in the results grouped by shape, most frequent first (M.LOGS-T60).
    onIssues(issues) { renderIssues(issues); },
    onError(err) { document.getElementById("statusLabel").textContent = `Error: ${err.message}`; },
  };

  document.getElementById("appSelect").addEventListener("change", (e) => selectApp(e.target.value));
  document.getElementById("btnQuery").addEventListener("click", runQuery);
  document.getElementById("btnCloseDetail").addEventListener("click", () => document.getElementById("detailPane").classList.add("hidden"));

  post("ready");
})();
