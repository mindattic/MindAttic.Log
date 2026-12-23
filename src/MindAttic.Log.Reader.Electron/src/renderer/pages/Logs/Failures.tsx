import "./logs.css";

export interface StoreFailure {
  readonly source: string;
  readonly label: string;
  readonly message: string;
}

export interface FailuresProps {
  readonly failures: readonly StoreFailure[];
}

/** The log stores that could not be read, by name, so their missing rows never look like an empty log (M.LOGS-T136). */
export function Failures({ failures }: FailuresProps) {
  if (failures.length === 0) return null;
  return (
    <section id="failures" className="logs-failures logs-error" role="alert">
      <div>{`${String(failures.length)} log store(s) could not be read in full:`}</div>
      <ul>
        {failures.map((f, index) => (
          <li key={index}>
            <strong>{f.source}</strong>
            {` (${f.label}): ${f.message}`}
          </li>
        ))}
      </ul>
    </section>
  );
}
