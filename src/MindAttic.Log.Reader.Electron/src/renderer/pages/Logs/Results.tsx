import { useMemo } from "react";
import { Badge } from "@mindattic/electron-react";
import { DataGrid, type DataGridColumn } from "@mindattic/electron-react/rich";
import { LEVEL_NAMES } from "./FilterBar";
import "./logs.css";

export interface LogEntry {
  readonly id: number;
  readonly timestampUtc: string;
  readonly level: number;
  readonly application: string;
  readonly category: string | null;
  readonly message: string;
  readonly messageTemplate: string | null;
  readonly exception: string | null;
  readonly propertiesJson: string | null;
  readonly correlationId: string | null;
  readonly machineName: string | null;
}

const LEVEL_KINDS = ["neutral", "neutral", "info", "warn", "bad", "bad"] as const;

export function levelName(level: number): string {
  return LEVEL_NAMES[level] ?? String(level);
}

/** A level as the old page's level-<Name> colours: dim below Information, warn, bad for Error and Fatal. */
export function LevelBadge({ level }: { readonly level: number }) {
  return <Badge kind={LEVEL_KINDS[level] ?? "neutral"}>{levelName(level)}</Badge>;
}

const COLUMNS: readonly DataGridColumn<LogEntry>[] = [
  { key: "timestampUtc", header: "Timestamp (UTC)", width: 210 },
  {
    key: "level",
    header: "Level",
    width: 110,
    type: "number",
    align: "start",
    format: (v) => levelName(Number(v)),
    render: (row) => <LevelBadge level={row.level} />,
  },
  { key: "application", header: "Application", width: 200 },
  { key: "category", header: "Category", width: 220 },
  { key: "message", header: "Message", width: 600 },
];

export interface ResultsProps {
  readonly entries: readonly LogEntry[];
  readonly loading: boolean;
  /** A queried store could not be read, so no rows does not mean no logs. */
  readonly incomplete: boolean;
  readonly onOpen: (entry: LogEntry) => void;
}

/** The results grid (wwwroot/index.html table#grid): a clicked row opens its detail. */
export function Results({ entries, loading, incomplete, onOpen }: ResultsProps) {
  const keys = useMemo(() => new Map(entries.map((row, index) => [row, `${String(row.id)}-${String(index)}`])), [entries]);
  return (
    <DataGrid
      id="grid"
      className="logs-grid"
      rows={entries}
      columns={COLUMNS}
      rowKey={(row) => keys.get(row) ?? String(row.id)}
      showFilters={false}
      selectionMode="single"
      onSelectionChange={(selected) => {
        const [key] = selected;
        const entry = entries.find((row) => keys.get(row) === key);
        if (entry) onOpen(entry);
      }}
      onActivate={onOpen}
      persistKey="logreader-columns-grid"
      label="Log entries"
      emptyText={loading ? "Querying..." : incomplete ? "No rows that could be read" : "No rows"}
    />
  );
}
