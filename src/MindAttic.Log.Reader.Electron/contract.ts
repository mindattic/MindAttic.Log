import { defineContract, t } from "@mindattic/electron-bridge/contract";

const level = t.integer().describe("LogSeverity: 0 Verbose, 1 Debug, 2 Information, 3 Warning, 4 Error, 5 Fatal.");

/** One app in one store as the renderer sees it (ReaderPage.Source): never a file path to rewrite or a connection string. */
const source = t.object({
  key: t.string().describe("The id the renderer sends back; '*' searches every app."),
  store: t.string(),
  appId: t.string(),
  label: t.string().describe("Where the logs live, without credentials."),
});

/** A log store that could not be read, or only in part (LogStoreFailure, M.LOGS-T136). */
const failure = t.object({
  source: t.string().describe("The source key, or the kind of store when its apps could not be listed."),
  label: t.string().describe("Where the logs live, without credentials."),
  message: t.string().describe("Why it could not be read."),
});

/** The filter bar (LogFilter). */
const filter = t.object({
  sinceUtc: t.optional(t.nullable(t.string().describe("ISO 8601 UTC time."))),
  untilUtc: t.optional(t.nullable(t.string().describe("ISO 8601 UTC time."))),
  minLevel: t.optional(t.nullable(level)),
  application: t.optional(t.nullable(t.string())),
  category: t.optional(t.nullable(t.string().describe("Contains."))),
  searchText: t.optional(t.nullable(t.string().describe("Message contains."))),
  maxResults: t.optional(t.integer().describe("Rows to load; 500 when left out.")),
});

const entry = t.object({
  id: t.integer(),
  timestampUtc: t.string().describe("ISO 8601 UTC time."),
  level,
  application: t.string(),
  category: t.nullable(t.string()),
  message: t.string(),
  messageTemplate: t.nullable(t.string()),
  exception: t.nullable(t.string()),
  propertiesJson: t.nullable(t.string()),
  correlationId: t.nullable(t.string()),
  machineName: t.nullable(t.string()),
});

/** Errors in the results grouped by shape, most frequent first (LogIssues.Group, M.LOGS-T60). */
const issue = t.object({
  shape: t.string(),
  level,
  count: t.integer(),
  applications: t.array(t.string()),
  firstSeenUtc: t.string().describe("ISO 8601 UTC time."),
  lastSeenUtc: t.string().describe("ISO 8601 UTC time."),
  sampleMessage: t.string(),
});

/**
 * The one contract both sides are typed by: the renderer's host hooks and the UiHost's methods. Each method replaces
 * a WebView2 message of MindAttic.Log.Reader (docs/ELECTRON-PORT.md); an unknown source or a bad
 * time is the call's error (was onError). A store that cannot be read is not: it is named in the result's failures,
 * beside what the other stores answered.
 */
export default defineContract({
  name: "MindAtticLogReader",
  namespace: "MindAttic.Log.Reader.Contract",
  methods: {
    "logreader.apps.list": {
      params: t.object({}),
      result: t.object({ sources: t.array(source), failures: t.array(failure) }),
      description: "Every app in every log store, '(every app)' first when there is any (was ready, then onApps).",
    },
    "logreader.app.select": {
      params: t.object({ key: t.string().describe("A source key from apps.list.") }),
      result: t.object({}),
      description: "Saves the app shown at start, LastAppId (was selectApp).",
    },
    "logreader.logs.query": {
      params: t.object({ sourceKey: t.string().describe("A source key from apps.list, or '*'."), filter }),
      result: t.object({ entries: t.array(entry), issues: t.array(issue), failures: t.array(failure) }),
      description: "The entries the filter keeps in one source or every source, and their errors grouped (was query, then onResults and onIssues).",
    },
  },
  state: {
    "logreader.settings": t.object({
      lastAppId: t.nullable(t.string().describe("The source key to select at start.")),
    }),
  },
});
