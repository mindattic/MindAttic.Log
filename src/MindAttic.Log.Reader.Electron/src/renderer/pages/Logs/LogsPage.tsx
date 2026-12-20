import { useEffect, useState } from "react";
import { FormRow, Select, useConnectionState } from "@mindattic/electron-react";
import { host } from "../../host";
import { DEFAULT_FILTER, FilterBar, toUtc, type FilterValues } from "./FilterBar";
import "./logs.css";

const NO_APPS = "(no apps found under %APPDATA%\\MindAttic\\Logging or the configured SQL Server databases)";

/** The Reader window (MindAttic.Log.Reader wwwroot/index.html): the app picker and filter bar over the UiHost's logs. */
export function LogsPage() {
  const settings = host.useHostState("logreader.settings");
  const connected = useConnectionState().state === "open";
  const apps = host.useHostCall("logreader.apps.list");
  const selectApp = host.useHostCall("logreader.app.select");
  const logs = host.useHostCall("logreader.logs.query");
  const [key, setKey] = useState<string>();
  const [filter, setFilter] = useState<FilterValues>(DEFAULT_FILTER);
  const [problem, setProblem] = useState<string>();

  useEffect(() => {
    if (!connected) return;
    void apps.call({});
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [connected]);

  const sources = apps.data?.sources;
  const lastAppId = settings?.lastAppId;
  useEffect(() => {
    if (!sources || key !== undefined) return;
    setKey(sources.find((s) => s.key === lastAppId)?.key ?? sources[0]?.key);
  }, [sources, lastAppId, key]);

  const runQuery = (sourceKey: string | undefined = key) => {
    if (!sourceKey) {
      setProblem("Choose an app first.");
      return;
    }
    const sinceUtc = toUtc(filter.since);
    const untilUtc = toUtc(filter.until);
    if (sinceUtc === undefined || untilUtc === undefined) {
      setProblem("Since and Until take a time such as 2026-12-19 08:00.");
      return;
    }
    setProblem(undefined);
    void logs.call({
      sourceKey,
      filter: {
        sinceUtc,
        untilUtc,
        minLevel: filter.minLevel === "" ? null : Number(filter.minLevel),
        application: filter.application || null,
        category: filter.category || null,
        searchText: filter.search || null,
        maxResults: filter.max,
      },
    });
  };

  const onSelect = (next: string) => {
    setKey(next);
    void selectApp.call({ key: next });
    runQuery(next);
  };

  const source = sources?.find((s) => s.key === key);
  const failure = problem ?? (apps.error ?? selectApp.error ?? logs.error)?.message;
  const status = failure
    ? `Error: ${failure}`
    : !connected
      ? "Connecting to the backend..."
      : logs.loading
        ? "Querying..."
        : logs.data
          ? `${String(logs.data.entries.length)} row(s)`
          : "";

  return (
    <div className="logs-page">
      <header id="toolbar" className="logs-bar">
        <FormRow label="App" controlId="appSelect">
          <Select
            options={(sources ?? []).map((s) => ({ value: s.key, label: s.key === "*" ? s.appId : s.key }))}
            value={key ?? null}
            onValueChange={onSelect}
            placeholder={sources?.length === 0 ? NO_APPS : undefined}
            emptyText={NO_APPS}
          />
        </FormRow>
        <span id="sourceLabel" className="logs-muted">
          {source?.label ?? (sources === undefined && connected ? "Loading apps..." : "No app selected")}
        </span>
      </header>
      <FilterBar
        value={filter}
        onChange={setFilter}
        onQuery={() => {
          runQuery();
        }}
        busy={logs.loading}
        status={status}
        error={failure !== undefined}
      />
    </div>
  );
}
