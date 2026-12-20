import { Button, Card } from "@mindattic/electron-react";
import { CodeBlock } from "@mindattic/electron-react/rich";
import type { LogEntry } from "./Results";
import "./logs.css";

export interface DetailProps {
  readonly entry: LogEntry;
  readonly onClose: () => void;
}

/** A clicked row as JSON (wwwroot/index.html div#detailPane). */
export function Detail({ entry, onClose }: DetailProps) {
  return (
    <Card
      id="detailPane"
      className="logs-detail"
      title="Entry"
      actions={
        <Button id="btnCloseDetail" iconOnly icon={"\u00D7"} label="Close" variant="text" onClick={onClose} />
      }
    >
      <div id="detailContent">
        <CodeBlock lang="json" code={JSON.stringify(entry, null, 2)} />
      </div>
    </Card>
  );
}
