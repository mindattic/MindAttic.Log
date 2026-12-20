import { DataGrid, type DataGridColumn } from "@mindattic/electron-react/rich";
import { LevelBadge, levelName } from "./Results";
import "./logs.css";

export interface LogIssue {
  readonly shape: string;
  readonly level: number;
  readonly count: number;
  readonly applications: readonly string[];
  readonly firstSeenUtc: string;
  readonly lastSeenUtc: string;
  readonly sampleMessage: string;
}

const COLUMNS: readonly DataGridColumn<LogIssue>[] = [
  { key: "count", header: "Count", width: 80, type: "number" },
  {
    key: "level",
    header: "Level",
    width: 110,
    type: "number",
    align: "start",
    format: (v) => levelName(Number(v)),
    render: (row) => <LevelBadge level={row.level} />,
  },
  { key: "applications", header: "Applications", width: 220, value: (row) => row.applications.join(", ") },
  { key: "lastSeenUtc", header: "Last seen (UTC)", width: 210 },
  {
    key: "shape",
    header: "Issue",
    width: 600,
    render: (row) => <span title={`First seen ${row.firstSeenUtc}\n${row.sampleMessage}`}>{row.shape}</span>,
  },
];

export interface IssuesProps {
  readonly issues: readonly LogIssue[];
  /** A clicked issue: search for its sample message. */
  readonly onSearch: (issue: LogIssue) => void;
}

/** The results' errors grouped by shape, most frequent first (wwwroot/index.html section#issues, M.LOGS-T60); hidden when none. */
export function Issues({ issues, onSearch }: IssuesProps) {
  if (issues.length === 0) return null;
  return (
    <section id="issues" className="logs-issues">
      <div id="issuesTitle" className="logs-muted">
        {`${String(issues.length)} issue(s) in these results`}
      </div>
      <DataGrid
        id="issuesBody"
        className="logs-issues__grid"
        rows={issues}
        columns={COLUMNS}
        rowKey={(row) => row.shape}
        showFilters={false}
        selectionMode="single"
        onSelectionChange={(keys) => {
          const [key] = keys;
          const issue = issues.find((row) => row.shape === key);
          if (issue) onSearch(issue);
        }}
        onActivate={onSearch}
        persistKey="logreader-columns-issues"
        label="Issues"
      />
    </section>
  );
}
