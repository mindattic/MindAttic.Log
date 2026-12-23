import type { KeyboardEvent } from "react";
import { Button, FormRow, NumberBox, Select, Textbox } from "@mindattic/electron-react";
import "./logs.css";

export interface FilterValues {
  /** Local time from the picker, e.g. "2026-12-19T08:00"; empty is no bound. */
  readonly since: string;
  readonly until: string;
  /** "" is any level, else a LogSeverity number. */
  readonly minLevel: string;
  readonly application: string;
  readonly category: string;
  readonly search: string;
  readonly max: number;
}

export const DEFAULT_FILTER: FilterValues = {
  since: "",
  until: "",
  minLevel: "",
  application: "",
  category: "",
  search: "",
  max: 500,
};

export const LEVEL_NAMES = ["Verbose", "Debug", "Information", "Warning", "Error", "Fatal"] as const;

const LEVEL_OPTIONS = [
  { value: "", label: "(any)" },
  ...LEVEL_NAMES.map((name, level) => ({ value: String(level), label: name })),
];

/** The browser's calendar and time picker, as the WPF page had; the kit's Textbox passes it through but does not type it. */
const TIME_INPUT = "datetime-local" as "text";

/** A local time as ISO 8601 UTC; null when empty, undefined when it is not a time. */
export function toUtc(text: string): string | null | undefined {
  const trimmed = text.trim();
  if (!trimmed) return null;
  const time = new Date(trimmed);
  return Number.isNaN(time.getTime()) ? undefined : time.toISOString();
}

export interface FilterBarProps {
  readonly value: FilterValues;
  readonly onChange: (value: FilterValues) => void;
  readonly onQuery: () => void;
  readonly busy: boolean;
  /** Row count, "Querying..." or the error. */
  readonly status: string;
  readonly error: boolean;
}

/** The filter bar (wwwroot/index.html section#filters): times, min level, application, category, message, max rows. */
export function FilterBar({ value, onChange, onQuery, busy, status, error }: FilterBarProps) {
  const set = (patch: Partial<FilterValues>) => {
    onChange({ ...value, ...patch });
  };
  const onEnter = (e: KeyboardEvent) => {
    if (e.key === "Enter") onQuery();
  };
  return (
    <section id="filters" className="logs-bar">
      <FormRow label="Since" controlId="fSince" error={toUtc(value.since) === undefined ? "Not a time" : undefined}>
        <Textbox
          type={TIME_INPUT}
          value={value.since}
          onValueChange={(since) => {
            set({ since });
          }}
          onKeyDown={onEnter}
        />
      </FormRow>
      <FormRow label="Until" controlId="fUntil" error={toUtc(value.until) === undefined ? "Not a time" : undefined}>
        <Textbox
          type={TIME_INPUT}
          value={value.until}
          onValueChange={(until) => {
            set({ until });
          }}
          onKeyDown={onEnter}
        />
      </FormRow>
      <FormRow label="Min level" controlId="fLevel">
        <Select
          options={LEVEL_OPTIONS}
          value={value.minLevel}
          onValueChange={(minLevel) => {
            set({ minLevel });
          }}
        />
      </FormRow>
      <FormRow label="Application" controlId="fApplication">
        <Textbox
          placeholder="e.g. MindAttic.Launcher"
          value={value.application}
          onValueChange={(application) => {
            set({ application });
          }}
          onKeyDown={onEnter}
        />
      </FormRow>
      <FormRow label="Category" controlId="fCategory">
        <Textbox
          placeholder="contains..."
          value={value.category}
          onValueChange={(category) => {
            set({ category });
          }}
          onKeyDown={onEnter}
        />
      </FormRow>
      <FormRow label="Message" controlId="fSearch">
        <Textbox
          placeholder="contains..."
          value={value.search}
          onValueChange={(search) => {
            set({ search });
          }}
          onKeyDown={onEnter}
        />
      </FormRow>
      <FormRow label="Max" controlId="fMax">
        <NumberBox
          min={1}
          max={5000}
          value={value.max}
          onValueChange={(max) => {
            set({ max: max ?? DEFAULT_FILTER.max });
          }}
        />
      </FormRow>
      <Button id="btnQuery" variant="primary" busy={busy} onClick={onQuery}>
        Query
      </Button>
      <span id="statusLabel" className={error ? "logs-error" : "logs-muted"} role="status">
        {status}
      </span>
    </section>
  );
}
