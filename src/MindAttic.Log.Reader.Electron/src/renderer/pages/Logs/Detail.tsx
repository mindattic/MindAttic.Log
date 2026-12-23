import { useEffect } from "react";
import { Button, Card } from "@mindattic/electron-react";
import { CodeBlock } from "@mindattic/electron-react/rich";
import type { LogEntry } from "./Results";
import "./logs.css";

export interface DetailProps {
  readonly entry: LogEntry;
  readonly onClose: () => void;
}

/** A clicked row as JSON (wwwroot/index.html div#detailPane); x or Escape closes it. */
export function Detail({ entry, onClose }: DetailProps) {
  useEffect(() => {
    // On window, so it runs after the kit's own handlers: an open menu or dropdown takes Escape and marks it handled.
    const onKeyDown = (event: KeyboardEvent) => {
      if (event.key !== "Escape" || event.defaultPrevented) return;
      event.preventDefault();
      onClose();
    };
    window.addEventListener("keydown", onKeyDown);
    return () => {
      window.removeEventListener("keydown", onKeyDown);
    };
  }, [onClose]);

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
