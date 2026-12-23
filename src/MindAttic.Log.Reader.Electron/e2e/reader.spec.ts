// The WPF Reader's behaviour (MindAttic.Log.Reader: wwwroot/app.js, MainWindow.xaml.cs), checked on the Electron Reader.
// docs/electron/PARITY.md names the test here that covers each item, under "Checked by". Every log store
// is made up in a temp folder and the settings are redirected there, so this machine's own logs are never opened.
import { execFileSync } from "node:child_process";
import { existsSync, mkdirSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { dirname, join, resolve } from "node:path";
import { DatabaseSync } from "node:sqlite";
import { fileURLToPath } from "node:url";
import { BridgeError } from "@mindattic/electron-bridge";
import { FakeHost } from "@mindattic/electron-testing";
import {
  appEnvironment,
  attachConsoles,
  attachScreenshots,
  callHost,
  discoveryFolderIn,
  hostState,
  launchApp,
  testFailed,
  writeFakeHostDiscovery,
  type AppFolders,
  type LaunchedApp,
} from "@mindattic/electron-testing/playwright";
import { expect, test } from "@playwright/test";
import contract from "../contract.ts";

const APP = resolve(dirname(fileURLToPath(import.meta.url)), "..");
const REPO = resolve(APP, "../..");
const APP_NAME = "MindAttic.Log.Reader";
const UIHOST = resolve(APP, "../MindAttic.Log.Reader.UiHost/bin/Debug/net10.0/MindAttic.Log.Reader.UiHost.exe");
const EVERY_APP = "(every app)";
const COLUMNS = ["Timestamp (UTC)", "Level", "Application", "Category", "Message"];

let folders: AppFolders;
let reader: LaunchedApp;

// ---- The made-up stores ----

interface Row {
  /** Minutes after START. */
  readonly minute: number;
  /** LogSeverity: 0 Verbose to 5 Fatal. */
  readonly level: number;
  readonly category?: string;
  readonly message: string;
  readonly application?: string;
  readonly template?: string;
  readonly exception?: string;
}

/** Long before any run, so a time filter leaves out what the app under test logs about itself. */
const START = Date.UTC(2026, 2, 2, 12, 0);
/** A timestamp as MindAttic.Log stores it and the grid prints it. */
const stamp = (time: number) => new Date(time).toISOString().replace("Z", "0000Z");
const at = (minute: number) => stamp(START + minute * 60_000);
/** A time as the Since and Until boxes take it: local, to the minute. */
function picked(minute: number): string {
  const d = new Date(START + minute * 60_000);
  const two = (n: number) => String(n).padStart(2, "0");
  return `${String(d.getFullYear())}-${two(d.getMonth() + 1)}-${two(d.getDate())}T${two(d.getHours())}:${two(d.getMinutes())}`;
}

const failedRequest = { level: 4, category: "Alpha.Net", template: "Request {Id} failed" };
const TIMEOUT = "System.TimeoutException: too slow\n   at Alpha.Net.Send()";
const ALPHA: readonly Row[] = [
  { minute: 0, level: 0, category: "Alpha.Start", message: "starting up" },
  { minute: 1, level: 1, category: "Alpha.Config", message: "config read" },
  { minute: 2, level: 2, category: "Alpha.Jobs", message: "job 100% done" },
  { minute: 3, level: 3, category: "Alpha.Jobs", message: "disk_low on D" },
  { minute: 4, ...failedRequest, message: "Request 17 failed", exception: TIMEOUT },
  { minute: 5, ...failedRequest, message: "Request 18 failed", exception: TIMEOUT },
  { minute: 6, level: 5, category: "Alpha.Core", message: "line one\nline two" },
  { minute: 7, level: 2, message: "helper says hi", application: "E2E.Alpha.Helper" },
];
/** Newest first, as the grid shows them; a line break shows as a space. */
const ALPHA_MESSAGES = ALPHA.map((row) => row.message.replace("\n", " ")).reverse();
const BETA: readonly Row[] = [
  { minute: 8, level: 2, category: "Beta", message: "beta ready" },
  { minute: 9, ...failedRequest, category: "Beta.Net", message: "Request 19 failed", exception: TIMEOUT },
];
/** One more than Max allows, all a day before the other stores' rows. */
const BIG: readonly Row[] = Array.from({ length: 5001 }, (_, i) => ({
  minute: -1440 + i / 1000,
  level: 2,
  category: "Big",
  message: `big ${String(i)}`,
}));

const storeFile = (appId: string) => join(folders.roaming, "Logging", appId, "MindAttic.Log.db");

function makeStore(appId: string, rows: readonly Row[]): void {
  mkdirSync(dirname(storeFile(appId)), { recursive: true });
  const db = new DatabaseSync(storeFile(appId));
  try {
    // LogSchema.CreateTableSqlite, without its indexes.
    db.exec(`CREATE TABLE MindAttic_Log (Id INTEGER PRIMARY KEY AUTOINCREMENT, TimestampUtc TEXT NOT NULL,
      Level INTEGER NOT NULL, Application TEXT NOT NULL, Category TEXT NULL, Message TEXT NOT NULL,
      MessageTemplate TEXT NULL, Exception TEXT NULL, PropertiesJson TEXT NULL, CorrelationId TEXT NULL,
      MachineName TEXT NULL); BEGIN`);
    const insert = db.prepare(`INSERT INTO MindAttic_Log (TimestampUtc, Level, Application, Category, Message,
      MessageTemplate, Exception, MachineName) VALUES (?, ?, ?, ?, ?, ?, ?, 'E2E-PC')`);
    for (const row of rows)
      insert.run(
        at(row.minute),
        row.level,
        row.application ?? appId,
        row.category ?? null,
        row.message,
        row.template ?? null,
        row.exception ?? null,
      );
    db.exec("COMMIT");
  } finally {
    db.close();
  }
}

/** A store's file with this content, whatever it is. */
function makeStoreFile(appId: string, content: string): void {
  mkdirSync(dirname(storeFile(appId)), { recursive: true });
  writeFileSync(storeFile(appId), content);
}

// ---- Starting the app ----

/** Folders for one Reader. Windows gives .NET the profile's own folder whatever LOCALAPPDATA says, so the whole profile
 * moves: Main and the UiHost then agree on where the discovery file is, and nothing of this machine is read.
 * The kit's launcher sets MINDATTIC_VAULT_ROAMING_ROOT to `roaming`, which Main and the UiHost use for stores and settings. */
function makeFolders(): AppFolders {
  const root = mkdtempSync(join(tmpdir(), "logreader-e2e-"));
  const made = {
    root,
    userData: join(root, "user-data"),
    localAppData: join(root, "home", "AppData", "Local"),
    roaming: join(root, "roaming"),
  };
  for (const folder of [
    made.userData,
    made.localAppData,
    join(root, "home", "AppData", "Roaming"),
    made.roaming,
    join(root, "temp"),
  ])
    mkdirSync(folder, { recursive: true });
  return made;
}
const removeFolders = () => {
  rmSync(folders.root, { recursive: true, force: true, maxRetries: 20, retryDelay: 250 });
};

const movedProfile = () => ({
  USERPROFILE: join(folders.root, "home"),
  APPDATA: join(folders.root, "home", "AppData", "Roaming"),
  TEMP: join(folders.root, "temp"),
  TMP: join(folders.root, "temp"),
});

const settingsFile = () => join(folders.roaming, APP_NAME, "settings.json");
const readSettings = () => JSON.parse(readFileSync(settingsFile(), "utf8")) as { lastAppId?: string | null };
function saveSettings(settings: { lastAppId?: string; sqlServerDatabases?: string }): void {
  mkdirSync(dirname(settingsFile()), { recursive: true });
  writeFileSync(settingsFile(), JSON.stringify(settings));
}

const discoveryFile = () => join(discoveryFolderIn(folders, APP_NAME), "uihost.json");
const backendPid = () => (JSON.parse(readFileSync(discoveryFile(), "utf8")) as { pid: number }).pid;
function isRunning(pid: number): boolean {
  try {
    process.kill(pid, 0);
    return true;
  } catch {
    return false;
  }
}
const backendRuns = () =>
  /MindAttic\.Log\.Reader\.UiHost/i.test(execFileSync("tasklist", ["/fo", "csv", "/nh"], { encoding: "utf8" }));

/** Starts the built Reader and waits until its app picker is filled. */
async function openReader(): Promise<LaunchedApp> {
  await expect
    .poll(backendRuns, {
      message: "Close the Electron Log Reader first: its UiHost runs once per user.",
      timeout: 20_000,
    })
    .toBe(false);
  const launched = await launchApp({ appPath: APP, folders, env: movedProfile(), timeoutMs: 60_000 });
  try {
    await expect(launched.window.locator("#sourceLabel")).not.toHaveText(/^(Loading apps\.\.\.|No app selected|)$/, {
      timeout: 90_000,
    });
  } catch (error) {
    console.log(launched.mainConsole.slice(-20).join("\n"));
    await launched.close();
    throw error;
  }
  return launched;
}

function attachOnFailure(): void {
  // eslint-disable-next-line no-empty-pattern -- Playwright reads the fixtures it needs from this pattern.
  test.afterEach(async ({}, testInfo) => {
    if (!testFailed(testInfo)) return;
    await attachScreenshots(testInfo, reader.app);
    await attachConsoles(testInfo, reader);
  });
}

// ---- The page ----

const byId = (id: string) => reader.window.locator(`#${id}`);
const status = () => byId("statusLabel");
/** The drawn cells of one column of the results, top to bottom. */
const cells = (column: string) =>
  byId("grid").locator(`[role=gridcell][aria-colindex="${String(COLUMNS.indexOf(column) + 1)}"]`);
const issueCells = (column: number) => byId("issuesBody").locator(`[role=gridcell][aria-colindex="${String(column)}"]`);
const openRow = (index: number) =>
  byId("grid")
    .locator(`[data-index="${String(index)}"] [aria-colindex="1"]`)
    .click();

async function pick(selectId: string, option: string): Promise<void> {
  await byId(selectId).click();
  await reader.window.getByRole("option", { name: option, exact: true }).click();
  await expect(byId(selectId)).toContainText(option);
}

async function clickQuery(): Promise<void> {
  // A click while a query runs does nothing.
  await expect(byId("btnQuery")).not.toHaveAttribute("aria-busy", "true", { timeout: 40_000 });
  await byId("btnQuery").click();
}

async function expectMessages(messages: readonly string[]): Promise<void> {
  await expect(cells("Message")).toHaveText([...messages]);
  await expect(status()).toHaveText(`${String(messages.length)} row(s)`);
}

/** E2E.Alpha with no filter, and no detail open. */
async function showAlpha(): Promise<void> {
  if (await byId("btnCloseDetail").isVisible()) await byId("btnCloseDetail").click();
  for (const id of ["fSince", "fUntil", "fApplication", "fCategory", "fSearch"]) await byId(id).fill("");
  await byId("fMax").fill("500");
  await pick("fLevel", "(any)");
  await pick("appSelect", "E2E.Alpha");
  await clickQuery();
  await expectMessages(ALPHA_MESSAGES);
}

// One Reader for the whole group: each test starts from showAlpha, and a failure starts a fresh one.
test.describe("the Reader on made-up log stores", () => {
  attachOnFailure();
  test.beforeAll(async () => {
    test.setTimeout(180_000);
    folders = makeFolders();
    makeStore("E2E.Alpha", ALPHA);
    makeStore("E2E.Beta", BETA);
    makeStore("E2E.Big", BIG);
    makeStoreFile("E2E.Empty", "");
    saveSettings({ lastAppId: "E2E.Alpha" });
    reader = await openReader();
  });
  test.afterAll(async () => {
    await reader.close();
    removeFolders();
  });

  test("opens as MindAttic.Log Reader at 1200 x 800 with the last app selected and nothing queried", async () => {
    const { app, window } = reader;
    expect(await window.title()).toBe("MindAttic.Log Reader");
    expect(await app.evaluate(({ BrowserWindow }) => BrowserWindow.getAllWindows()[0]?.getSize())).toEqual([1200, 800]);
    await expect(byId("appSelect")).toContainText("E2E.Alpha");
    await expect(byId("sourceLabel")).toHaveText(storeFile("E2E.Alpha"));
    await expect(status()).toBeEmpty();
    await expect(byId("grid")).toHaveAttribute("aria-rowcount", "1");
    await expect(byId("fMax")).toHaveValue("500");
  });

  test("the picker lists every app in the redirected stores, and the page is given only a key and a label", async () => {
    await byId("appSelect").click();
    const listed = await reader.window.getByRole("option").allTextContents();
    await reader.window.keyboard.press("Escape");
    // The app under test logs too, once it has something to say.
    expect(listed.filter((name) => name !== APP_NAME)).toEqual([
      EVERY_APP,
      "E2E.Alpha",
      "E2E.Beta",
      "E2E.Big",
      "E2E.Empty",
    ]);

    const { sources, failures } = await callHost<{ sources: Record<string, string>[]; failures: unknown[] }>(
      reader.window,
      "logreader.apps.list",
      {},
    );
    expect(failures).toEqual([]);
    for (const source of sources) {
      expect(Object.keys(source).sort()).toEqual(["appId", "key", "label", "store"]);
      if (source.key === "*") expect(source.label).toMatch(/^\d+ app logs in every store$/);
      else expect(source.label).toBe(storeFile(source.appId ?? ""));
    }
  });

  test("choosing an app queries it and saves it as the app shown at start", async () => {
    await showAlpha();
    await pick("appSelect", "E2E.Beta");
    await expectMessages(["Request 19 failed", "beta ready"]);
    await expect(byId("sourceLabel")).toHaveText(storeFile("E2E.Beta"));
    await expect.poll(() => readSettings().lastAppId).toBe("E2E.Beta");
    expect(await hostState(reader.window, "logreader.settings")).toEqual({ lastAppId: "E2E.Beta" });
  });

  test("the grid shows the same columns, newest first, with a badge for each level", async () => {
    await showAlpha();
    await expect(byId("grid").locator(".ma-datagrid__header-text")).toHaveText(COLUMNS);
    await expect(cells("Timestamp (UTC)")).toHaveText(ALPHA.map((row) => at(row.minute)).reverse());
    await expect(cells("Level")).toHaveText([
      "Information",
      "Fatal",
      "Error",
      "Error",
      "Warning",
      "Information",
      "Debug",
      "Verbose",
    ]);
    await expect(cells("Application").first()).toHaveText("E2E.Alpha.Helper");
    await expect(cells("Category").nth(1)).toHaveText("Alpha.Core");
    const badges = cells("Level").locator(".ma-badge");
    for (const [index, kind] of ["info", "bad", "bad", "bad", "warn", "info", "neutral", "neutral"].entries())
      await expect(badges.nth(index)).toHaveClass(new RegExp(`ma-badge--${kind}`));
  });

  test("Since and Until are native date and time boxes that filter the rows", async () => {
    await showAlpha();
    for (const id of ["fSince", "fUntil"]) await expect(byId(id)).toHaveAttribute("type", "datetime-local");
    await byId("fSince").fill(picked(3));
    await clickQuery();
    await expectMessages(ALPHA_MESSAGES.slice(0, 5));
    await byId("fUntil").fill(picked(5));
    await clickQuery();
    await expectMessages(["Request 18 failed", "Request 17 failed", "disk_low on D"]);

    // Text that is not a time can't be typed, and the host refuses one.
    await byId("fSince").fill("");
    await byId("fSince").pressSequentially("soon");
    await expect(byId("fSince")).toHaveValue("");
    await expect(
      callHost(reader.window, "logreader.logs.query", { sourceKey: "E2E.Alpha", filter: { sinceUtc: "soon" } }),
    ).rejects.toMatchObject({ code: -32602 });
  });

  test("Min level keeps that level and above", async () => {
    await showAlpha();
    await byId("fLevel").click();
    await expect(reader.window.getByRole("option")).toHaveText([
      "(any)",
      "Verbose",
      "Debug",
      "Information",
      "Warning",
      "Error",
      "Fatal",
    ]);
    await reader.window.keyboard.press("Escape");
    for (const [level, count] of [
      ["Verbose", 8],
      ["Debug", 7],
      ["Information", 6],
      ["Warning", 4],
      ["Error", 3],
      ["Fatal", 1],
    ] as const) {
      await pick("fLevel", level);
      await clickQuery();
      await expect(status()).toHaveText(`${String(count)} row(s)`);
    }
    await expectMessages(["line one line two"]);
  });

  test("Application, Category and Message filter, with % and _ taken as typed", async () => {
    await showAlpha();
    await byId("fApplication").fill("E2E.Alpha.Helper");
    await clickQuery();
    await expectMessages(["helper says hi"]);
    await byId("fApplication").fill("E2E.Nobody");
    await clickQuery();
    await expect(status()).toHaveText("0 row(s)");
    await expect(byId("grid")).toContainText("No rows");
    await byId("fApplication").fill("");

    await byId("fCategory").fill("Job");
    await clickQuery();
    await expectMessages(["disk_low on D", "job 100% done"]);
    await byId("fCategory").fill("");

    await byId("fSearch").fill("0%");
    await clickQuery();
    await expectMessages(["job 100% done"]);
    await byId("fSearch").fill("_");
    await clickQuery();
    await expectMessages(["disk_low on D"]);
  });

  test("Enter in a filter box queries", async () => {
    await showAlpha();
    for (const [id, text, messages] of [
      ["fSearch", "Request", ["Request 18 failed", "Request 17 failed"]],
      ["fCategory", "Config", ["config read"]],
      ["fApplication", "E2E.Alpha.Helper", ["helper says hi"]],
    ] as const) {
      await byId(id).fill(text);
      await byId(id).press("Enter");
      await expectMessages(messages);
      await byId(id).fill("");
    }
  });

  test("Max takes 1 to 5000, and 5000 rows draw only those in view", async () => {
    await showAlpha();
    await byId("fMax").fill("3");
    await clickQuery();
    await expectMessages(ALPHA_MESSAGES.slice(0, 3));
    await byId("fMax").fill("0");
    await byId("fMax").press("Tab");
    await expect(byId("fMax")).toHaveValue("1");
    await byId("fMax").fill("9999");
    await byId("fMax").press("Tab");
    await expect(byId("fMax")).toHaveValue("5000");

    await pick("appSelect", "E2E.Big");
    await expect(status()).toHaveText("5000 row(s)", { timeout: 30_000 });
    await expect(byId("grid")).toHaveAttribute("aria-rowcount", "5001");
    await expect(cells("Message").first()).toHaveText("big 5000");
    expect(await cells("Message").count()).toBeLessThan(100);
  });

  test("every app is searched at once", async () => {
    await showAlpha();
    await byId("fSince").fill(picked(0));
    await byId("fUntil").fill(picked(9));
    await pick("appSelect", EVERY_APP);
    await expect(byId("sourceLabel")).toHaveText(/^\d+ app logs in every store$/);
    await expect(status()).toHaveText("10 row(s)", { timeout: 30_000 });
    await expect(byId("grid")).toHaveAttribute("aria-rowcount", "11");
    await expect(cells("Application").nth(0)).toHaveText("E2E.Beta");
    await expect(cells("Application").nth(2)).toHaveText("E2E.Alpha.Helper");
    await expect(byId("failures")).toHaveCount(0);
    // The same failure in two apps is one issue.
    await expect(issueCells(1).first()).toHaveText("3");
    await expect(issueCells(3).first()).toHaveText("E2E.Alpha, E2E.Beta");
  });

  test("errors are grouped into issues, and clicking one searches for its message", async () => {
    await showAlpha();
    await expect(byId("issuesTitle")).toHaveText("2 issue(s) in these results");
    await expect(issueCells(1)).toHaveText(["2", "1"]);
    await expect(issueCells(2)).toHaveText(["Error", "Fatal"]);
    await expect(issueCells(4)).toHaveText([at(5), at(6)]);
    await expect(issueCells(5)).toHaveText([
      "Request {Id} failed | System.TimeoutException: too slow",
      "line one line two",
    ]);
    await expect(issueCells(5).first().locator("span")).toHaveAttribute(
      "title",
      `First seen ${at(4)}\nRequest 18 failed`,
    );

    // A message over two lines is found too.
    await issueCells(1).nth(1).click();
    await expectMessages(["line one line two"]);

    await byId("fSearch").fill("config");
    await clickQuery();
    await expectMessages(["config read"]);
    await expect(byId("issues")).toHaveCount(0);
  });

  test("a clicked row opens its JSON beside the grid, and x closes it", async () => {
    await showAlpha();
    await openRow(2);
    for (const text of [
      '"message": "Request 18 failed"',
      '"messageTemplate": "Request {Id} failed"',
      '"exception": "System.TimeoutException: too slow\\n   at Alpha.Net.Send()"',
      '"machineName": "E2E-PC"',
      `"timestampUtc": "${at(5)}"`,
    ])
      await expect(byId("detailContent")).toContainText(text);
    const detail = await byId("detailPane").boundingBox();
    const grid = await byId("grid").boundingBox();
    if (!detail || !grid) throw new Error("The grid or the detail pane is not shown.");
    expect(Math.abs(detail.width - 480)).toBeLessThan(40);
    expect(grid.x + grid.width).toBeLessThanOrEqual(detail.x);

    await openRow(3);
    await expect(byId("detailContent")).toContainText('"message": "Request 17 failed"');
    await byId("btnCloseDetail").click();
    await expect(byId("detailPane")).toHaveCount(0);
  });

  test("Escape closes an open dropdown first, then the detail", async () => {
    await showAlpha();
    await openRow(4);
    await expect(byId("detailPane")).toBeVisible();
    await byId("fLevel").click();
    await expect(reader.window.getByRole("option", { name: "Fatal" })).toBeVisible();
    await reader.window.keyboard.press("Escape");
    await expect(reader.window.getByRole("option")).toHaveCount(0);
    await expect(byId("detailPane")).toBeVisible();
    await reader.window.keyboard.press("Escape");
    await expect(byId("detailPane")).toHaveCount(0);
  });

  test("an empty store is no failure, and an unknown app is the call's error", async () => {
    await showAlpha();
    await pick("appSelect", "E2E.Empty");
    await expect(status()).toHaveText("0 row(s)");
    await expect(byId("grid")).toContainText("No rows");
    await expect(byId("failures")).toHaveCount(0);

    await expect(
      callHost(reader.window, "logreader.logs.query", { sourceKey: "C:\\somewhere\\else.db", filter: {} }),
    ).rejects.toMatchObject({ code: -32602 });
  });

  test("the page's errors and the UiHost's output are recorded in the Reader's own log store", async () => {
    await reader.window.evaluate(() => {
      setTimeout(() => {
        throw new Error("e2e page error");
      });
    });
    const logged = (text: string) => {
      const db = new DatabaseSync(storeFile(APP_NAME), { readOnly: true });
      try {
        const row = db
          .prepare("SELECT COUNT(*) AS n FROM MindAttic_Log WHERE Application = ? AND Message LIKE ?")
          .get(APP_NAME, `%${text}%`);
        return Number(row?.n);
      } finally {
        db.close();
      }
    };
    await expect.poll(() => logged("e2e page error")).toBeGreaterThan(0);
    await expect.poll(() => logged("UiHost startup:")).toBeGreaterThan(0);
  });
});

test.describe("log stores that can't be read", () => {
  const PASSWORD = "e2e-made-up-password";

  attachOnFailure();
  test.beforeAll(async () => {
    test.setTimeout(180_000);
    folders = makeFolders();
    makeStore("E2E.Good", [{ minute: 1, level: 2, message: "still readable" }]);
    makeStore("E2E.Locked", [{ minute: 2, level: 2, message: "was locked" }]);
    makeStore("E2E.Missing", [{ minute: 3, level: 2, message: "gone" }]);
    makeStoreFile("E2E.Broken", "not a database. ".repeat(512));
    // Nothing listens on port 1, so this server never answers.
    saveSettings({
      sqlServerDatabases: `Server=127.0.0.1,1;User Id=e2e;Password=${PASSWORD};Connect Timeout=1;TrustServerCertificate=true`,
    });
    reader = await openReader();
  });
  test.afterAll(async () => {
    await reader.close();
    removeFolders();
  });

  test("each is named with the reason beside the rows of the others, and never with a password", async () => {
    test.setTimeout(120_000);
    const failures = byId("failures").locator("li");
    await expect(failures).toHaveText([/^sqlserver \(127\.0\.0\.1,1\/.+\): .+/]);

    // Only the made-up stores' rows, not what the app logs about itself.
    await byId("fUntil").fill(picked(9));
    rmSync(storeFile("E2E.Missing"));
    const lock = new DatabaseSync(storeFile("E2E.Locked"));
    try {
      lock.exec("BEGIN EXCLUSIVE");
      await clickQuery();
      // The locked store is waited on for 5 s.
      await expect(status()).toHaveText("Querying...");
      await expect(status()).toHaveText("1 row(s)", { timeout: 30_000 });
      await expect(cells("Message")).toHaveText(["still readable"]);
      await expect(byId("failures")).toContainText("4 log store(s) could not be read in full:");
      await expect(failures).toHaveText([
        /^sqlserver /,
        /^E2E\.Broken \(.+\): .*not a database/,
        /^E2E\.Locked \(.+\): .*locked/,
        /^E2E\.Missing \(.+\): The log file is missing or can't be opened\.$/,
      ]);
      await expect(failures.nth(1)).toContainText(storeFile("E2E.Broken"));
      expect(await reader.window.content()).not.toContain(PASSWORD);
      expect(
        JSON.stringify(await callHost(reader.window, "logreader.apps.list", {}, { timeoutMs: 30_000 })),
      ).not.toContain(PASSWORD);
    } finally {
      lock.close();
    }

    await clickQuery();
    await expect(cells("Message")).toHaveText(["was locked", "still readable"], { timeout: 30_000 });
    await expect(failures.filter({ hasText: "E2E.Locked" })).toHaveCount(0);
  });

  test("an unreadable store alone says so in the grid instead of looking empty", async () => {
    await pick("appSelect", "E2E.Broken");
    await expect(status()).toHaveText("0 row(s)");
    await expect(byId("grid")).toContainText("No rows that could be read");
    await expect(byId("failures")).toContainText("E2E.Broken");
  });
});

test.describe("the UiHost", () => {
  attachOnFailure();
  test.beforeAll(async () => {
    test.setTimeout(180_000);
    folders = makeFolders();
    makeStore("E2E.Alpha", ALPHA);
    saveSettings({ lastAppId: "E2E.Alpha" });
    reader = await openReader();
  });
  test.afterAll(async () => {
    await reader.close();
    removeFolders();
  });

  test("is started again when it stops: a banner shows meanwhile and the rows stay", async () => {
    test.setTimeout(150_000);
    await clickQuery();
    await expectMessages(ALPHA_MESSAGES);
    const banner = reader.window.locator(".ma-connection-banner");
    await expect(banner).toHaveCount(0);

    const stopped = backendPid();
    process.kill(stopped);
    await expect(banner).toBeVisible();
    await expect(byId("grid")).toHaveAttribute("aria-rowcount", String(ALPHA.length + 1));

    await expect(banner).toHaveCount(0, { timeout: 90_000 });
    expect(backendPid()).not.toBe(stopped);
    await byId("fSearch").fill("config");
    await expect(async () => {
      await clickQuery();
      await expect(cells("Message")).toHaveText(["config read"], { timeout: 5_000 });
    }).toPass({ timeout: 40_000 });
  });

  test("ends with the window: closing it leaves no process", async () => {
    const pids = [backendPid(), reader.app.process().pid ?? 0];
    expect(pids.map(isRunning)).toEqual([true, true]);
    const closed = reader.app.waitForEvent("close");
    await reader.window.close();
    await closed;
    await expect.poll(() => pids.map(isRunning), { timeout: 30_000 }).toEqual([false, false]);
  });
});

test.describe("answers no made-up store can give, from a scripted host", () => {
  attachOnFailure();
  let stopHost: () => Promise<void>;

  /** Main finds the scripted host by its discovery file, as it finds a running UiHost, and starts none of its own. */
  async function openOn(sources: readonly Record<string, string>[]): Promise<void> {
    folders = makeFolders();
    const host = await new FakeHost({
      token: "e2e-token",
      state: { "logreader.settings": { lastAppId: null } },
      methods: {
        "logreader.apps.list": () => ({ sources, failures: [] }),
        "logreader.app.select": () => ({}),
        "logreader.logs.query": () => {
          throw BridgeError.fromRpc({ code: -32602, message: "Unknown source 'gone'." }, "logreader.logs.query");
        },
      },
    }).start();
    const removeDiscovery = await writeFakeHostDiscovery(discoveryFolderIn(folders, APP_NAME), host);
    stopHost = async () => {
      await removeDiscovery();
      await host.stop();
    };
    reader = await launchApp({ appPath: APP, folders, env: movedProfile(), timeoutMs: 60_000 });
  }
  test.afterEach(async () => {
    await reader.close();
    await stopHost();
    removeFolders();
  });

  test("no app at all says where the Reader looked", async () => {
    await openOn([]);
    await expect(byId("appSelect")).toContainText("(no apps found under %APPDATA%\\MindAttic\\Logging", {
      timeout: 30_000,
    });
    await expect(byId("sourceLabel")).toHaveText("No app selected");
    await byId("btnQuery").click();
    await expect(status()).toHaveText("Error: Choose an app first.");
  });

  test("a SQL Server app shows its server without credentials, and a refused query shows in the status", async () => {
    await openOn([{ key: "Shop (sql01/Logs)", store: "sqlserver", appId: "Shop", label: "sql01/Logs" }]);
    await expect(byId("appSelect")).toContainText("Shop (sql01/Logs)", { timeout: 30_000 });
    await expect(byId("sourceLabel")).toHaveText("sql01/Logs");
    await byId("btnQuery").click();
    await expect(status()).toHaveText("Error: Unknown source 'gone'.");
    await expect(status()).toHaveClass(/logs-error/);
  });
});

test.describe("without a window", () => {
  test("--write-settings-manifest seeds the settings, writes the manifest and exits without starting a server", () => {
    folders = makeFolders();
    try {
      const printed = execFileSync(UIHOST, ["--write-settings-manifest"], {
        encoding: "utf8",
        env: appEnvironment(folders, movedProfile()),
        timeout: 50_000,
        windowsHide: true,
      });
      const manifest = join(folders.roaming, APP_NAME, "settings.manifest.json");
      expect(printed.trim()).toBe(manifest);
      expect(readSettings()).toMatchObject({ searchSecondsPerApp: 5 });
      const text = readFileSync(manifest, "utf8");
      expect(text).toContain(APP_NAME);
      for (const label of ["App shown at start", "SQL Server log databases", "Every-app search seconds per app"])
        expect(text).toContain(label);
      expect(existsSync(discoveryFile())).toBe(false);
    } finally {
      removeFolders();
    }
  });

  test("CONTRACT.md lists every method and state path, and SPEC.md the port's stories", () => {
    const listed = readFileSync(join(REPO, "docs/electron/CONTRACT.md"), "utf8");
    for (const name of [...Object.keys(contract.methods), ...Object.keys(contract.state)])
      expect(listed).toContain(`| \`${name}\` |`);
    const spec = readFileSync(join(REPO, "docs/SPEC.md"), "utf8");
    for (const story of ["T85", "T106", "T108", "T111", "T114", "T116"]) expect(spec).toContain(`M.LOGS-${story}`);
  });

  test("the services need neither WPF nor WebView2, and run.ps1 builds and starts the Electron app beside the WPF one", () => {
    const core = readFileSync(join(REPO, "MindAttic.Log.Reader.Core/MindAttic.Log.Reader.Core.csproj"), "utf8");
    expect(core).not.toMatch(/<UseWPF>true|Include="Microsoft\.Web\.WebView2/i);
    const plan = JSON.parse(readFileSync(join(REPO, ".agent/publish.json"), "utf8")) as Record<string, unknown>;
    expect(plan).toMatchObject({
      kind: "electron",
      app: "src/MindAttic.Log.Reader.Electron",
      beside: ["MindAttic.Log.Reader/MindAttic.Log.Reader.csproj"],
    });
    expect(readFileSync(join(REPO, "run.ps1"), "utf8")).toContain("Exe = 'MindAttic.Log.Reader.Electron.exe'");
  });
});
